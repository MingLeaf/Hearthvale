# NPC Simulation Time Integration Evidence (Phase 2 NPC Runtime & Navigation)

- Change: `phase2-npc-runtime-navigation`
- 验收日期: 2026-12-16 (Asia/Shanghai)
- 原则：`NpcSimulationCoordinator` 只消费 `WorldRuntimeSession`（`(session, SimulationFrameIndex)`），不改动 `WorldClock`/`WorldRuntimeSession`/`PlayerController`/`WorldTimeConfig` 的权威时间契约；不使用 `Time.timeScale`。

## 1. 现有 WorldRuntimeSession 时间事实

- `WorldBootstrap.Update` 调用 `_session.Advance(Time.unscaledDeltaTime)`；`WorldRuntimeSession.Advance` 将日历增量写入 `LastSimulationDeltaSeconds = (TotalGameSeconds 增量) / gameSecondsPerRealSecond (60)`，并递增 `SimulationFrameIndex`；暂停时 `TotalGameSeconds` 不变，`LastSimulationDeltaSeconds = 0`。
- 倍率 `WorldTimeScale.One/Two/Four/Ten` 乘在日历增量上，因此同样真实时间下模拟推进量随倍率线性变化：1x 为 `unscaledDelta`，10x 为 `10 * unscaledDelta`。
- **现有 `WorldRuntimeSession` / `WorldClock` 没有“每帧最大模拟秒/子步”语义的截断或长帧限制**：`WorldClock.Advance` 只在单次游戏日历增量超过 `maxAdvanceGameDays`（配置 7 天 = 604,800 游戏秒 = 10,080 模拟秒）时抛出 `ArgumentOutOfRangeException`（该限制是日期范围防溢出，不是帧步长限制）。`WorldBootstrap` 捕获并 `Debug.LogException`，时钟不推进。
- 因此“单帧 5.0 模拟秒上限、0.05s 子步、fail-fast、不补偿”由 NPC 侧 `NpcSimulationPolicy`/`NpcNavigationConfig`/`NpcSimulationCoordinator` 独立实现，不修改世界时间。

## 2. NpcSimulationCoordinator 初始化与执行顺序

- 场景执行顺序：`CameraSystemController (-20)` → `PlayerController (100)` → `LocationRegistryScene (105)` → `NpcSimulationCoordinator (110)` → `NpcNavigationDebugView (115)`。
- `NpcSimulationCoordinator.OnEnable()`：在 PlayMode 下重置 `_isBound=false`、`_boundSession=null`、`_lastConsumedSimulationFrameIndex=long.MinValue`。
- `Start()` 调用 `TryBindIfPossible()`。
- `TryBindIfPossible()`（任一前置失败 → 记录 `InitializationError` 并返回 false，不消费输入）：
  1. `WorldBootstrap.IsInitialized` 且 `Session != null`。
  2. `LocationRegistryScene.IsInitialized`（19 锚点与 8 地点）。
  3. `VillageNavMeshLoader` 激活且已加载（必要时尝试 `TryLoad`：Resources 加载本地 `Navigation/VillageNavMesh`，要求唯一 `NavMeshSurface` 的 `agentTypeID == 0`，`surface.navMeshData = data; surface.AddData()`，校验 `NavMesh.CalculateTriangulation()` 非空）。
  4. `NpcNavigationConfig.TryValidate` 通过。
  5. `npcAgents` 非空；对每个 `NpcRuntimeAgent` 解析 `NpcDefinitionAsset`（`TryResolveDefinition`）→ 生成 `NpcDefinition`；检查 NpcId 唯一、Occupation 有效。
  6. 对每个 runtime 调用 `NpcNavigationRuntime.TryBind(agent, definition, config, registry, loader, bootstrap, out error)`：配置 `NpcMotor` 的 `CharacterController` 参数；`NpcAnimationDriver.TryInitialize`；首次绑定把 NPC 放在初始锚点的合法支撑面（`SupportPosition + 0.04 m`，再次校验站立合法）；`NpcNavigationStateMachine` 重置。
  7. 绑定 `_boundSession = session`、`_lastConsumedSimulationFrameIndex = long.MinValue`、`_isBound = true`。
- `Update()` 每帧：
  1. 未绑定 → `TryBindIfPossible()`；失败则 return。
  2. `ValidateBoundContext`：上下文中 `WorldBootstrap`/`Session`/`IsDisposed`、Registry、Loader（激活+已加载）有效，且 `ReferenceEquals(_boundSession, session)`；任何失效 → `UnbindWithFailure(failure)`：关闭所有 runtime（`Shutdown()`）、通知 `HandleContextUnavailable(failure)`（state → Failed，清空移动动画），记录一次性警告，`_isBound=false`（下次 Update 可重新绑定）。
  3. 帧去重：`session.SimulationFrameIndex <= _lastConsumedSimulationFrameIndex` 时 return（同一模拟帧不会重复消费）。
  4. 记录 `_lastConsumedSimulationFrameIndex = frameIndex`；读取 `session.LastSimulationDeltaSeconds`、`Time.unscaledDeltaTime`（非有限/负值归零）与 `snapshot.IsPaused`。
  5. `ConsumeSimulationFrame(delta, unscaledDelta, isPaused)`：
     - `isPaused == true` → 对每个 runtime `TickPaused()`（冻结 Animator playback，不产生移动，**不视为错误**）。
     - `!navigationConfig.TryValidateSimulationDelta(delta)` → 对每个 runtime `HandleInvalidSimulation(deltaFailure)`（`InvalidSimulationDelta` 或 `SimulationDeltaExceeded`，停止并清空移动动画），**不进入任何导航子步**。
     - 否则对每个 runtime `TickSimulation(delta, unscaledFrameDelta)`。
- 每实体每帧最多一次：`NpcNavigationRuntime.TickSimulation` 内部再做上下文健康检查与 delta 校验后，才进入 `PathPending` 解析或 `Moving` 的 `MoveAlongPath`；`PathPending` 仅在 `TryResolveCurrentPath` 调用一次 `NavMesh.CalculatePath`。

## 3. 5.0 模拟秒/帧与 0.05s 子步

- 常量来源：`NpcSimulationPolicy.MaxSimulationSecondsPerFrame = 5.0f`、`MaxMovementSubstepSeconds = 0.05f`、`WalkSpeedMetersPerSecond = 2.1f`；同时序列化到 `NpcNavigationConfig.asset`（`maxSimulationSecondsPerFrame = 5`, `maxSubstepSeconds = 0.05`, `walkSpeed = 2.1`），`TryValidate` 要求 `maxSimulationSecondsPerFrame >= maxSubstepSeconds`。
- 含义：`NpcSimulationCoordinator` 单次消费的模拟时间增量上限为 5.0 模拟秒/帧。这是“安全上限 + fail-fast 契约”，不是运行时预算截断器：若 `delta > 5.0`，直接在**第一个导航子步之前**判 `SimulationDeltaExceeded`（不移动部分距离、不积压、不补偿、不传送）。
- 换算参考：5.0 模拟秒 = 1x 下 5.0 真实秒 = 2x 下 2.5 真实秒 = 4x 下 1.25 真实秒 = 10x 下 0.5 真实秒。
- 移动子步：`stepTime = min(remainingTime, 0.05)`；`requestedDistance = min(2.1 * stepTime, distanceToCurrentCorner)` → 单子步最大水平距离 0.105 m，且不会越过当前目标角点；单帧 5.0 模拟秒最多 100 个子步（不含最后的朝向旋转子步，其同样受 `maxSubstepSeconds` 约束）。
- 超出 5.0 或非法（NaN/Inf/负数）时：`HandleInvalidSimulation` → `Fail(failure)` + `StopImmediatelyForFailure()`，Animator playback 与 Speed 归零，不残留旧移动动画。
- 正常暂停：`TickPaused` → `FreezeForPause()`（`animator.speed = 0`，保持姿态，位置/朝向不变）；恢复后 `TickSimulation` 只消费恢复后的 delta，不补播暂停期间动画、不产生跳变。
- 避免与权威时间失步：NPC 不自行计时、不缓存积压时间、不使用 `Time.deltaTime`/`timeScale`；每帧以 `(BoundSession, session.SimulationFrameIndex, session.LastSimulationDeltaSeconds)` 为唯一输入；同帧重复 Update 被帧索引去重；session 失效/重建时不消费旧 session 状态（见下）。

## 4. 生命周期与重绑定（实测覆盖）

- `NpcSimulationCoordinator.OnDisable()` → `ShutdownBoundRuntime()`（runtime `Shutdown()`：state 重置、清路径、停止移动与动画）；重新启用且 session 仍有效时更新会重新绑定。
- session 被销毁/重建/被替换：`ValidateBoundContext` 失败或 `ReferenceEquals` 不匹配 → `UnbindWithFailure(WorldRuntimeUnavailable)`；下一帧检查通过后 `TryBindIfPossible()` 绑定新 session。`NpcRuntimeAgent` 保留 `HasEverPlacedAtInitialAnchor` 的当前合法位置（重新绑定会验证当前位置站立合法，否则返回初始化错误），不依赖只在 `Start()` 执行一次。
- NavMesh 不可用/被关闭：`VillageNavMeshLoader` 未加载或失活 → `NavMeshUnavailable`；旧数据不被消费；恢复有效本地数据后重新绑定。
- 不改动 `WorldClock`、`WorldRuntimeSession`、`PlayerController`、Camera 契约（`git diff` 未包含这些文件）。

## 5. 测试设计与实际结果

- EditMode 领域测试（`NpcAgentsDomainTests`，全量套件中通过）：
  - `SimulationPolicyRejectsInvalidAndOversizedDeltas`：0 / 正常 / 5.0 接受；> 5.0、NaN、Inf、负数拒绝；`StuckPolicyUsesMeaningfulPathProgressNotAnySliding` 验证有效路径进展（不把碰撞滑动算作前进）。
  - `NavigationStateMachineHandlesCommandLifecycleAndRevision`、`NavigationStateMachineFailsWithoutInventingSuccess`、`HeadingMathUsesShortestArcAndTolerance`。
- PlayMode（`NpcNavigationPlayModeTests`，全量套件通过）：
  - `PauseFreezesPositionRotationAnimationAndResumesWithoutJump`：暂停时位置/朝向不变、Animator playback = 0；恢复后继续移动无跳变。
  - `PauseIsNotAnErrorAndLongOrInvalidFrameFailsBeforeAnyMovement`：Pause 不产生失败；超限（以及非法）delta 在第一个子步前失败且无位移。
  - `ScaleChangesEntitySimulationAndSameRealTimeAdvancesProportionallyAcrossOneTwoFourTen` 与 `SyntheticSubstepsProduceComparableDisplacementForEqualSimulationTimeAcrossScales`：相同真实时间跨 1x/2x/4x/10x 的模拟推进量符合倍率；相同模拟时间在无阻挡、未提前到达的可比较条件下移动结果一致。
  - `DisableReenableAndSessionRebuildRebindWithoutConsumingStaleState`、`NavMeshUnavailableStopsConsumptionAndValidLocalDataRebinds`：禁用/重启用、session 重建/NavMesh 失效与恢复的重新绑定。
  - `CameraModeSwitchDoesNotResetNpcNavigationOrClock`：相机模式切换不重置 NPC 导航/时钟。
- 实际采集证据（`screenshots/NPC_CAPTURE_MANIFEST.tsv`）：`03-paused.png`（`world_paused=true`, `animator_playback=0.0000`, `state=Moving`）；`04-ten-x-moving.png`（`time_scale=Ten`, `state=Moving`, `speed=2.1000`, `animator_playback=10.0000`）；`05-arrived-idle.png`（`state=Arrived`, `speed=0.0000`）。
- 未验证/局限：未做专门的 GC/帧耗时 profiler 采样；5.0 秒 super-long-frame 仅在测试中以受控 delta 注入验证（真实设备上极长帧会由 Unity/WorldClock 行为影响，本 Change 不修改 WorldClock）。

## 6. 2026-12-20 剩余口径补齐实测（Task 7.5）

批处理 PlayMode 最终结果：`61 total / 60 passed / 0 failed / 1 Explicit skipped`，130.3560592 s（`.ai-tools/test-results/playmode-results.xml`，SHA-256 `1C486DCC8026AE58CD3B7F4325A83BAB931CD155724EFEEEC748896317CB035F`）。`NpcSimulationCoordinator.LastConsumedSimulationDeltaSeconds` 现在与真实消费帧同步写入，用于与权威 session delta 对照。

- 同真实时间 0.5 s：1x → 0.5005 模拟秒（1.001x，0.888 m）；2x → 1.0011（2.001x，1.940 m）；4x → 2.0032（4.001x，4.046 m）；10x → 5.0054（10.006x，9.917 m）。四档稳定速度均 2.100 m/s，`Time.timeScale=1`。
- 同模拟时间：每档重新加载后注入 10×0.05 s＝0.5000 模拟秒；1x/2x/4x/10x 位移均 **0.9450 m**，Animator Speed 参数 2.073、Playback 1.000、状态 Moving。
- Pause 连续 5 帧：模拟计时增量 0、位置增量 0、Animator normalizedTime 增量 0、`Animator.speed=0`、Playback=0；恢复不补偿。
- 10x 真实长帧：主线程阻塞 0.4100 s → Unity unscaled delta 0.4119 s → session 产出与 Coordinator 实际消费均为 **4.1192 模拟秒**；同一帧按子步推进 **7.282 m**，Animator Speed 1.966、Playback 10.000、Moving/None。
- `>5.0` 模拟秒 fail-fast 与 NaN 负向仍通过：首子步前失败，位置与动画无部分提交。
- 口径边界：以上是模拟消费与动画参数的自动化数值证据，不是屏幕帧可见性或主观手感测量。
