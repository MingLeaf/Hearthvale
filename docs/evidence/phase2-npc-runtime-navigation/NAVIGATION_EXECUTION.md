# NPC Runtime Navigation Execution Evidence (Phase 2 NPC Runtime & Navigation)

- Change: `phase2-npc-runtime-navigation`
- 验收日期: 2026-12-16 (Asia/Shanghai)
- 运行时入口: `Village/Npcs` 上唯一 `NpcSimulationCoordinator`，唯一 `NpcRuntimeAgent`（`Village/Npcs/FarmerMira`）及其 `NpcNavigationRuntime`。

## 1. 导航模型（实际实现）

- 路径计算：`NpcNavigationRuntime.TryResolveCurrentPath` 使用 `NavMesh.CalculatePath(originNavMeshPoint, targetNavMeshPoint, NpcSimulationPolicy.WalkableAreaMask, _path)`；仅 `PathComplete` 进入 `Moving`。
  - `PathPartial` → `NpcNavigationFailure.PartialPath`，不移动到最近点。
  - `_path` 无效/无角点/非 Complete → `InvalidPath`。
  - 未知锚点/注册表失效/导航网格缺失/世界运行时失效均 fail-fast，不移动。
- 位移权威：`NpcMotor` 内部的 `CharacterController.Move`（配置 height 1.80 / radius 0.32 / center Y 0.90 / stepOffset 0.30 / slopeLimit 45° / skinWidth 0.03 / minMoveDistance 0）；初始化之外没有任何代码直接写 NPC `transform.position` 跑路径、传送或吸附到 NavMesh。转向由 `NpcMotor.RotateTowardsYaw`（360°/s）在移动或到达阶段受控执行。
- 逐角点跟随（`NpcNavigationRuntime.MoveAlongPath`）：
  - `_cornerIndex` 从 1 开始；每个子步 `requestedDistance = min(WalkSpeed * stepTime, distanceToCorner)`，**单子步不会越过当前目标角点**。
  - `stepTime = min(remainingTime, MaxSubstepSeconds=0.05)`；`WalkSpeed = 2.1 m/s`，因此单子步最大水平距离 = 0.105 m。
  - 角点切换容差 `cornerSwitchTolerance = 0.05 m`；只有进入容差后才递增角点并清除当前段检查标记。
  - 到达条件：到目标 NavMesh 点的水平距离 `<= arrivalDistance (0.15 m)`，高度合法，最终 yaw 与锚点 yaw 夹角 `<= 8°`；剩余朝向在模拟步中按受控转向速度旋转，不 snap。
- 局部 NavMesh 与承载面约束（`NpcNavigationSpaceValidator.TryEvaluateStanding`）：
  - `NavMesh.SamplePosition(requestedPosition, sampleDistance=0.30 m, WalkableAreaMask=1)`，要求水平偏差 `<= 0.15 m`、高度偏差 `<= 0.20 m`。
  - 从采样点上方 `supportProbeUp=0.60 m` 向下 `supportProbeDistance=2.0 m` 做 `Physics.RaycastNonAlloc`（Ignore Triggers）；仅接受 `Village/Environment/Collision/Ground|Paths|Bridges` 作为承载面。
  - 可走支撑面要求法线坡度 `<= MaxSupportSlopeDegrees + 0.5° = 45.5°`，且与 NavMesh 高度差 `<= supportHeightTolerance (0.20 m)`。
  - 若中心 probe 只命中陡峭面（如石桥桥面石板间的可攀爬台阶立面），在 NavMesh 点周围 `min(controllerRadius * 0.25, 0.08 m) = 0.08 m` 做 8 向向下探针；仅当陡面本身处于 NavMesh 高度容差内，且环向存在坡度合法、高度差在 `supportHeightTolerance` 内并与陡面高度差 `<= stepOffset (0.30 m)` 的支撑面时，才接受为 Climbable step。否则按 `SupportSlopeExceeded / SupportHeightMismatch / NoSupportSurface` 失败（运行时映射为 `InvalidStandingSurface`）。
  - 该处理仅解决合法可攀爬台阶（实测为两座石桥的 3 cm 石板台阶），不会接受悬崖、墙、河床、建筑或屋顶：这些位置 `SamplePosition`/支撑探针均失败；负向 PlayMode 测试覆盖建筑内部、水域、桥边。
- 线段/切角约束（`NpcNavigationSpaceValidator.TryCheckSegment`）：
  - 每段当前角点方向按 0.20 m 间隔采样，要求每个采样点 `NavMesh.SamplePosition(point, 2.0 m, WalkableAreaMask)` 成功且水平偏差 `<= 0.15 m`；任一样本失败即 `NavMeshBlocked`。
  - 实测用 `NavMesh.Raycast(cornerA, cornerB)` 沿合法路径边界角点会在起点（边界顶点）即返回 0 距离 hit，因此设计允许的“等价”检查采用沿线离散采样 + 水平偏差；逐子步另有当前位置/候选/实际位置的有限采样与承载面检查，防止越界/切角。
- 单子步执行顺序（`MoveAlongPath`）：
  1. 校验当前位置（`TryEvaluateStanding`）。
  2. 计算候选落点（`transform.position + direction * requestedDistance`，保持水平方向），验证候选落点。
  3. 仅在此之后调用 `NpcMotor.MoveSubstep`（`CharacterController.Move(horizontalDisplacement + up * verticalVelocity * stepSeconds)`）。
  4. 计算实际位移（水平）与剩余路径距离，验证 Move 后的真实位置；若非法则停止并处理。
  5. `NpcSimulationPolicy.HasMeaningfulPathProgress`：以沿路径剩余距离的有效减少（阈值 `max(0.005 m, requestedDistance * 0.1)`）计数，停滞计时 `StuckWindowSimulationSeconds=1.0 s` 只累计在无有效进展的子步上。
- 遇到异常偏离：`HandleTrajectoryIssue(failure)` 立即 `StopHorizontalImmediately()`；若当前位置仍合法且自动重算预算（每命令最多 `MaxAutomaticReplansPerCommand = 1`）未用完，转 `PathPending` 从当前位置重新 CalculatePath；否则进入 `Failed` 并记录明确原因（`OriginOffNavMesh / TargetOffNavMesh / OffNavMesh / InvalidStandingSurface / PathDeviation / NavMeshBlocked / Stuck / ...`）。不吸附、不修改 Transform、不传送、无无限重试。
- 停滞/碰撞处理（`HandleStuck`）：`NpcMotor.OnControllerColliderHit` 记录单子步碰撞，`SelectMostBlockingCollider` 按“与位移方向相对的水平法线分量、排除近垂直地面法线”评分选出最阻挡的 Collider（因此被玩家 CharacterController 阻挡时返回 `BlockedByPlayer`，而不是被地面命中覆盖）。预算内重算一次；预算耗尽后 `Failed`，原因来自 `IsPlayerCollider`（路径 `Village/Player`）→ `BlockedByPlayer`，否则 `BlockedByObstacle`/`Stuck`。
- MVP 边界（未实现）：不做自研 A*、ORCA/RVO、复杂 steering、动态 NavMesh、动态避障、复杂通用框架；玩家挡路的边界面为“物理阻挡 + 最多一次有界重算 + 明确失败”。

## 2. 路径查询频率与有界性

- `NavMesh.CalculatePath` **只在** `TryResolveCurrentPath` 中调用：即命令进入 `PathPending` 时（新命令或自动重算一次）触发；`Moving` 期间逐子步只读已保存的 `_corners` 与本地验证，不重复调用 CalculatePath。
- `NpcSimulationCoordinator` 每实体每帧最多消费一次（`_lastConsumedSimulationFrameIndex` 去重）；超限/非法模拟输入在第一个导航子步前 fail-fast（见 `SIMULATION_TIME.md`）。
- 单帧最长 5.0 模拟秒 × 0.05 s 子步 = 最多 100 个子步；无积压、无补偿、无传送。

## 3. 两座桥与关键运行时证据

- `VillageNavigationValidator`（实际执行，`.ai-tools/logs/final-navigation-validation.log`）：
  - `Village Navigation Validator: errors=0; anchors=19; bridges=2`
  - `bridge` W->E 与 E->W：`status=PathComplete`, `crossesOwnBridge=True`
  - `bridge2` W->E 与 E->W：`status=PathComplete`, `crossesOwnBridge=True`
  - 19 个锚点全部 `COMPLETE`（详见 `ANCHOR_AUDIT.tsv`、`ANCHOR_STATIC_AUDIT.tsv`、`BRIDGE_AUDIT.tsv`）。
- 实机/PlayMode 路线验证 `FullDebugTestRouteReachesNineteenAnchorsAndBothBridges`（PlayMode 失败=0）：NPC 依次抵达 19 个锚点，途中实际穿过两座桥；Debug UI 的测试路线（DEBUG COMMAND ONLY）与自主路线区分。
- 石桥板间台阶回归测试 `BridgeDeckStepRisersRemainValidWhileBridgeEdgesStayRejected`（PlayMode 通过）：扫描 `bridge` 与 `bridge2` 中央走道，每座桥找到 12 个“NavMesh 覆盖、坡度 >45.5°”的石板台阶探针，全部被 `TryEvaluateStanding` 接受（rejected=0），同时桥边探针仍被拒绝。此测试在修复前复现了 PlayMode 中桥面误报 `InvalidStandingSurface` 的问题。
- 玩家阻挡证据：`screenshots/08-player-blocked.png` 与 `screenshots/NPC_CAPTURE_MANIFEST.tsv` 记录 `state=Failed, failure=BlockedByPlayer`，位置 `(-25.59, 0.03, -1.57)`，Player CharacterController 实际阻挡、无穿透/传送；随后 09 截图显示新命令从当前位置重新规划并成功到达 FarmHouseEntrance（`state=Arrived`）。
- 其他 PlayMode 场景测试：`PlayerContactBlocksNpcAndFailsAfterBoundedReplan`（Player 阻挡）、`StandingChecksRejectBridgeEdgeRiverbankAndBuildingCornerInPlayMode`（桥边/河岸/建筑内部负向）、`PauseFreezesPositionRotationAnimationAndResumesWithoutJump`、`PauseIsNotAnErrorAndLongOrInvalidFrameFailsBeforeAnyMovement`、`ScaleChangesEntitySimulationAndSameSimTimeHasComparableMovementRate`、`CameraModeSwitchDoesNotResetNpcNavigationOrClock`、`DisableReenableAndSessionRebuildRebindWithoutConsumingStaleState`、`NavMeshUnavailableStopsConsumptionAndValidLocalDataRebinds`、`DebugUiButtonsDriveMoveCancelAndDevelopmentTestRoute`。