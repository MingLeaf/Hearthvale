# NPC Character, Animation and Prefab Evidence (Phase 2 NPC Runtime & Navigation)

- Change: `phase2-npc-runtime-navigation`
- 验收日期: 2026-12-16 (Asia/Shanghai)
- 首个 NPC: `npc.farmer.mira`（显示名“米拉”，`NpcOccupation.Farmer`，初始锚点 `anchor.farm.field_work`）
- 角色来源: Quaternius `Ultimate Animated Character Pack`（CC0 1.0 Universal），`Assets/ThirdParty/Quaternius/UltimateAnimatedCharacterPack/Models/Worker_Female.fbx`

## 1. Source asset facts

| Item | Measured value |
|---|---|
| Source model | `Assets/ThirdParty/Quaternius/UltimateAnimatedCharacterPack/Models/Worker_Female.fbx` |
| Size | 2,350,748 bytes |
| SHA-256 | `3C0F386DF2A4C487281F9406E7DC08E28F8AB90C9EF44A06C49D62EAF423073A` |
| Source pack license | `License.txt` in same pack, CC0 1.0 Universal (shared with `Worker_Male`) |
| Importer animation type | `ModelImporterAnimationType.Generic` |
| Importer avatar setup | `CreateFromThisModel` |
| Importer material mode | `ModelImporterMaterialImportMode.None`（使用项目自有材质，不导入第三方材质/纹理） |
| Imported clips | 17 个 `CharacterArmature|...` 片段（Idle, Walk, Run, ...） |
| Loop clips | Idle / Walk / Run 在导入设置中启用 Loop Time |
| Source root scale | `(1.000000, 1.000000, 1.000000)` |
| Raw renderer bounds | `(1.784779, 3.485863, 1.663525)` m |
| Raw bounds min Y | `-0.075407` m |

测量来源：Unity Editor 导入探针日志 `.ai-tools/logs/worker-female-probe-materials.log` 与 `.ai-tools/logs/phase2-install-npc-assets.log`。

## 2. Avatar and visual calibration

| Item | Measured value |
|---|---|
| Avatar asset | `Worker_FemaleAvatar`（Generic Avatar） |
| `avatar.isValid` / `avatar.isHuman` | `true` / `false`（不假定与 Worker_Male Humanoid 或动画重定向兼容） |
| Visual scale | `0.516371`（均匀缩放） |
| Visual foot offset | `+0.078938` m Y |
| Resulting visual height | 约 `1.800 m`（3.485863 × 0.516371） |
| Prefab root | 单位缩放；CharacterController height 1.80 / radius 0.32 / center Y 0.90 / stepOffset 0.30 / slopeLimit 45° / skinWidth 0.03 |
| Visual child | `Visual`（FBX 实例），朝向、缩放、脚底偏移只在该子层维护；**2026-12-17 人工验收缺陷修复后 `VisualYawOffsetDegrees=0`** |
| Worker_Female model axis | 自身模型空间面朝 **+Z**：`Foot.L` 位于 -X、`Foot.R` 位于 +X，`Foot.L_end`/`Foot.R_end` 脚尖与 `PoleTarget.*` 均朝 +Z；因此 `Visual` 必须保持 identity 偏航。该几何事实由 `NpcAssetContractTests` 固化，不靠猜测 `transform.forward` |

## 3. Project-owned materials, clips and Animator controller

- 7 个源材质槽 `Vest / Skin / Pants / Shirt / Hat / Face / Hair` 全部重映射为项目自有 URP Lit 材质：
  - `Assets/_Project/Materials/Npc/Farmer_Vest.mat`
  - `Assets/_Project/Materials/Npc/Farmer_Skin.mat`
  - `Assets/_Project/Materials/Npc/Farmer_Pants.mat`
  - `Assets/_Project/Materials/Npc/Farmer_Shirt.mat`
  - `Assets/_Project/Materials/Npc/Farmer_Hat.mat`
  - `Assets/_Project/Materials/Npc/Farmer_Face.mat`
  - `Assets/_Project/Materials/Npc/Farmer_Hair.mat`
- 项目自有循环剪辑与 Animator Controller：
  - `Assets/_Project/Animations/Npc/Farmer_Idle.anim`
  - `Assets/_Project/Animations/Npc/Farmer_Walk.anim`
  - `Assets/_Project/Animations/Npc/Farmer_Run.anim`（可选 Run 已生成，不以此阻断 MVP）
  - `Assets/_Project/Animations/Npc/FarmerLocomotion.controller`（1D Speed Blend Tree，Float 参数 `Speed`）
- Animator 契约：`updateMode = Normal`，`cullingMode = AlwaysAnimate`，`applyRootMotion = false`。
- `NpcAnimationDriver` 行为（实际运行代码）：
  - `Moving`：`Speed` 由 CharacterController 实际水平位移 / 已消费模拟秒驱动（`actualHorizontalSpeed`）；Animator `speed`（playback）按 `consumedSimulationSeconds / unscaledFrameSeconds` 计算。
  - `Idle / Arrived / Blocked / Cancelled` 等停止移动状态：`Speed = 0`，`animator.speed` 恢复为正常播放比例（非暂停时继续 Idle），不冻结在行走姿态。
  - 世界暂停：`FreezeForPause()` 令 `animator.speed = 0`，保持当前姿态；恢复后按新的模拟 delta 计算 playback，不补播暂停期间动画。
  - 超限/初始化失败/上下文不可用：`StopImmediatelyForFailure()` 将 playback 与 Speed 同时归零，不残留旧移动动画。

## 4. Installed assets (project-owned)

| Asset | Path |
|---|---|
| NPC 定义 | `Assets/_Project/Configs/Npcs/Npc_Farmer_Mira.asset`（`npc.farmer.mira`, `米拉`, Farmer, `anchor.farm.field_work`） |
| Navigation config | `Assets/_Project/Configs/NpcNavigationConfig.asset` |
| NPC Prefab | `Assets/_Project/Prefabs/Npcs/Npc_Farmer_Mira.prefab` |
| Components | `CharacterController`, `NpcMotor`, `NpcAnimationDriver`, `NpcNavigationRuntime`, `NpcRuntimeAgent` |
| Scene instance | `Village/Npcs/FarmerMira`（`NpcSimulationCoordinator` 位于同一父节点 `Village/Npcs`） |

`NpcNavigationConfig` 当前已序列化数值（作为 Apply 起点，未经人工最终标定）：
`walkSpeed 2.1`, `turnSpeedDegrees 360`, `maxSubstepSeconds 0.05`, `maxSimulationSecondsPerFrame 5`,
`cornerSwitchTolerance 0.05`, `navMeshSampleDistance 0.3`, `maxHorizontalDeviation 0.15`,
`maxVerticalDeviation 0.2`, `supportProbeUp 0.6`, `supportProbeDistance 2`,
`supportHeightTolerance 0.2`, `maxSupportSlopeDegrees 45`, `arrivalDistance 0.15`,
`arrivalFacingToleranceDegrees 8`, `stuckWindowSimulationSeconds 1`,
`maxAutomaticReplansPerCommand 1`, `controllerHeight 1.8`, `controllerRadius 0.32`,
`controllerCenterY 0.9`, `stepOffset 0.3`, `slopeLimit 45`, `skinWidth 0.03`,
`gravity -28`, `groundedVerticalSpeed -2`。

## 4.1 Manual acceptance defect fix (2026-12-17)

- 人工 Play Mode 曾发现 NPC 视觉前向与实际位移不一致。原始 Apply 的 `MoveAlongPath` 每子步边转边位移；初始锚点 yaw 90° 与首段路径 heading 约 -103° 相差约 193°，开局会在约 0.54 s 转身期间倒走/侧滑。缺陷修复保留“转到路径方向（8° 容差）后才位移”的门控；同时核实 Worker_Female 模型自身面朝 +Z，`Visual` 应保持 identity（本轮早先误设的 180° 与反向位移测试假通过均已修正）。
- 修复后 `Visual.localRotation = identity`，逻辑根仍为唯一运动/旋转权威；`Visual` 只承担缩放与脚底偏移。Worker_Female 保持嵌套 Prefab 实例，未用 Prefab 展开作为校准手段。
- 真实几何依据：`Foot.L.x < Foot.R.x`，且 `Foot.*_end - Foot.*` 的局部平面方向与 +Z 点积 > 0.9；见 `NpcAssetContractTests.FarmerPrefabHasNpcOnlyRuntimeContractsAndAnimatorSettings`。
- 运动验证：`NpcVisualForwardTracksActualMovementThroughStraightAndCornerSegments` 覆盖 1x/10x、暂停/恢复、重新规划与明显拐点；最终实测 `maxLogicalVisual=0.00°`、稳定移动帧 `maxVisualActual=7.66°`（转弯过渡帧不纳入稳定断言），到达后 Idle `Speed=0`。
- 连续帧证据：`docs/evidence/phase2-npc-runtime-navigation/defect-fix/03-npc-walk-turn-arrive.gif`（35 帧，中央木桥 + >40° 拐点 + 到达）。

## 5. Actual validation

- EditMode `NpcAssetContractTests`、`NpcAgentsDomainTests` 覆盖定义/材质/动画资源的非空与合同约束。
- PlayMode `NpcNavigationPlayModeTests`：
  - `FormalVillageInitializesOneFarmerAtFarmFieldWork`：断言 Animator `updateMode = Normal`、`cullingMode = AlwaysAnimate`、`applyRootMotion = false`，Prefab/Bounds/初始位置合法。
  - `MoveToAnchorMovesArrivesAndPlaysIdleNotWalk`：到达后 `CurrentSpeed = 0`、`Speed` 参数 0、Animator `speed > 0`（未因到达冻结 Idle）。
  - `PauseFreezesPositionRotationAnimationAndResumesWithoutJump`：暂停冻结 playback/位置/朝向，恢复不跳变。
  - `ScaleChangesEntitySimulationAndSameSimTimeHasComparableMovementRate`：1x/2x/4x/10x 模拟时间与动画播放比例。
  - `DisableReenableAndSessionRebuildRebindWithoutConsumingStaleState`、`NavMeshUnavailableStopsConsumptionAndValidLocalDataRebinds`：禁用/重载/无效 NavMesh 生命周期。
- 截图证据（实际 Unity PlayMode Game View 采集，见 `screenshots/NPC_CAPTURE_MANIFEST.tsv`）：
  - `01-npc-idle-farm.png`：Worker_Female 外观与 Idle（`state=Idle`, `Speed=0`）
  - `02-npc-moving-farm.png`：实际移动（`state=Moving`, `Speed=2.10`）
  - `04-ten-x-moving.png`：10x 倍率移动中
  - `05-arrived-idle.png` / `09-arrived-idle-after-recover.png`：到达后 Idle，Speed=0
  - `06-south-bridge.png` / `07-central-bridge.png`：两座桥桥面移动
- 未验证项：未做逐帧视频级别的脚滑数值测量，仅以实际位移驱动的 `Speed` 参数、截图姿态与运动测试验证；`Run` 动画虽生成但当前移动契约只用 Walk 速度 2.1 m/s。