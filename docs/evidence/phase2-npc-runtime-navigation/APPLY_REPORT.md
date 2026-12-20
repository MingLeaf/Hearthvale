# Hearthvale — Phase 2 NPC Runtime & Navigation Apply Report (Round 3 — Bridge Landing HeightMesh Fix)

- Change: `phase2-npc-runtime-navigation`
- 日期: 2026-12-18 (Asia/Shanghai)
- 状态: **实现、自动化、用户人工 Play Mode 验收、正式 Specs 同步与 Archive 全部完成（2026-12-20）**。归档位置 `openspec/changes/archive/2026-12-20-phase2-npc-runtime-navigation/`；已随 `main` 推送至 `origin/main` `231cee1`。既有无关 Phase 1 脏文件未纳入提交。
- 审核前提交的唯一外部审核材料：`D:\codes\Unity\Hearthvale-NPC-Navigation-Review\.md`（上一轮已生成并交付，本轮未改动）。

## 0. 人工验收阻断缺陷修复（2026-12-17）

- 状态：**两个阻断缺陷已修复并通过定向/全量自动化回归；用户已于 2026-12-20 人工验收通过**。Task 9.6 已勾选；该缺陷修复轮当时尚未 Archive，后续最终收尾已完成正式 Specs 同步、Archive 与 push。

### 0.1 摄像机目标异常

- 真实根因：正式 Village 的 `CameraSystemController.playerController`、`CameraRigController.followTarget` 均正确绑定 `Village/Player`；NPC Prefab 不含 `PlayerController`/`PlayerInputReader`/`Camera`，运行时 NPC 导航也不写摄像机。问题来自 Phase 2 证据采集工具 `NpcNavigationEvidenceCapture` 的生命周期：它通过 `[InitializeOnLoadMethod]` 获得 `EditorApplication.update`，启动后切 Observer 并每帧把视角稳定到 NPC；若 Play Mode 被人工停止而不是让采集脚本完整收尾，`SessionState.Active` 标志会残留，下一次 Play Mode 继续用残留采集状态跟随 NPC，表现为摄像目标切换到 NPC。
- 修复：在采集工具中加入 `PlayObserved` 生命周期守卫；检测到 Play Mode 已由用户停止但采集未正常结束时，立即清除 `Active`/`pending capture`/NPC-follow 状态并注销 `EditorApplication.update`，避免污染后续正常 Play Mode。未改动 Phase 1 Camera System 契约，未用每帧强制覆盖目标或禁用摄像机功能掩盖问题。
- 回归：`NpcNavigationPlayModeTests` 新增/加强 3 个用例，验证 `followTarget` 实际字段为 Player、NPC 移动/停止/重规划/禁用启用不切换目标、Player 与 NPC 同时移动时摄像机仍跟随 Player、Resident/Observer 往返稳定、场景重载后重新绑定到新 Player。结果：`17 passed / 0 failed`（`.ai-tools/test-results/npc-playmode-defectfix-3.xml`）。

### 0.2 NPC 视觉朝向与移动方向不一致

- 真实根因：Worker_Female 模型在自身模型空间面朝 +Z（左脚位于 -X、脚尖/膝盖 pole target 朝 +Z，已由 Prefab 层级几何与 `NpcAssetContractTests` 固化）。原始 Apply 的 `NpcNavigationRuntime.MoveAlongPath` 在每个子步内先旋转（360°/s）随即沿路径方向位移；NPC 初始锚点 yaw 90° 与首段路径 heading 约 -103° 相差约 193°，开局约 0.54 s 的转身期间角色一边倒走/侧滑一边旋转。本轮保留并验证了“转向到位后才允许位移”的门控（`ArrivalFacingToleranceDegrees=8°`）。另外本轮早先的错误修复曾误设 `VisualYawOffsetDegrees=180°`，同时朝向测试把位移参数写反，形成假通过；经骨骼几何核实后已恢复 0° 并修正测试方向。
- 修复：`VillageNpcInstaller.VisualYawOffsetDegrees` 恢复为 `0°`；撤销不必要的 `PrefabUtility.UnpackPrefabInstance`，Worker_Female 继续作为嵌套 Prefab 实例；逻辑根仍是唯一运动/旋转权威，`Visual` 仅承担缩放、脚底偏移和稳定的轴向校准。`NpcNavigationRuntime.MoveAlongPath` 的“转向后才移动”门控保留，避免侧滑。
- 回归：修正 `NpcVisualForwardTracksActualMovementThroughStraightAndCornerSegments` 的位移方向，恢复“明显拐点/方向变化”硬断言，并覆盖暂停/恢复、重新规划、1x/10x。最终日志 `stable=3206 corners=5 turns=1 secondLegCorners=3 secondLegTurns=1 maxLogicalVisual=0.00 maxVisualActual=7.66`；`maxVisualActual` 的 7.66° 出现在转弯过渡帧，稳定帧断言仍为 `<15°`，`logicalVisual` 恒为 0°。结果：`17 passed / 0 failed`（`.ai-tools/test-results/npc-playmode-defectfix-3.xml`）。

### 0.3 新增实际视觉证据（非单张静态图）

- 三项确定性 Game View 连续帧采集（`NpcDefectVisualCaptureTests`，`52 total / 51 passed / 1 Explicit skipped / 0 failed`，`.ai-tools/test-results/playmode-defectfix-final.xml`）：
  - `docs/evidence/phase2-npc-runtime-navigation/defect-fix/01-camera-player-static-npc-nearby.gif`（24 帧）：玩家静止、NPC 从南桥附近移动到玩家视野内；manifest 记录 `camera_target=Player`，相机位置最大变化 < 0.1 m，NPC 与玩家距离从 22.6 m 缩短到 12.1 m。
  - `docs/evidence/phase2-npc-runtime-navigation/defect-fix/02-camera-player-and-npc-moving.gif`（24 帧）：Player 与 NPC 同时移动；manifest 每帧 `camera_target=Player`，相机与 Player 距离稳定约 8.8 m，且始终远离 NPC。
  - `docs/evidence/phase2-npc-runtime-navigation/defect-fix/03-npc-walk-turn-arrive.gif`（35 帧）：完整 Debug 路线最后一段 `SmithyEntrance -> WoodlandEdgeWork`，经过中央木桥、>40° 拐点并抵达；每帧 `logical_yaw == visual_yaw == actual_yaw`（稳定段 0.00°），manifest 含到达后 Idle 帧（`Speed=0`，playback=4）。
- 全部连续帧与 `manifest.tsv` 保存在 `defect-fix/` 子目录；`defect-fix` 中的 GIF 由已保存 PNG 离线合成，未安装任何额外依赖。

### 0.4 本轮修改文件（缺陷修复相关）

- `Assets/_Project/Editor/Navigation/VillageNpcInstaller.cs`（Visual 校准恢复 0°、撤销 Prefab 展开）
- `Assets/_Project/Editor/Navigation/NpcNavigationEvidenceCapture.cs`（Play Mode 提前停止时的采集状态守卫）
- `Assets/_Project/Tests/EditMode/NpcAssetContractTests.cs`（Worker_Female +Z 几何方向证据）
- `Assets/_Project/Tests/PlayMode/NpcNavigationPlayModeTests.cs`（摄像机绑定/移动同测/重载、朝向拐点、暂停/倍率测试加强）
- `Assets/_Project/Tests/PlayMode/NpcDefectVisualCaptureTests.cs`（新增连续帧采集与断言，带 `.meta`）
- `Assets/_Project/Editor/VillageArt/VillageArtVillageValidator.cs`（19 锚点期望值，沿用当前 Change 批准范围）
- `Assets/_Project/Scenes/Village.unity`、`Assets/_Project/Prefabs/Npcs/Npc_Farmer_Mira.prefab`（Installer 重新生成后的场景/Prefab 状态）
- `docs/evidence/phase2-npc-runtime-navigation/APPLY_REPORT.md`、`TEST_RESULTS.md`、`CHARACTER_AND_PREFAB.md`（本报告证据同步）

### 0.5 本轮回归结果

- EditMode：`185 total / 159 passed / 0 failed / 26 ignored`，`.ai-tools/test-results/editmode-defectfix-final.xml`，SHA-256 `5E2F400861AFFEC9B0A28C49591166D34CA3A3FFE6859DB69A5C9AE6F65E3AFE`。
- PlayMode：`52 total / 51 passed / 0 failed / 1 Explicit skipped`，`.ai-tools/test-results/playmode-defectfix-final.xml`，SHA-256 `6560818EB966B211D6D7BBDAAC74AE20A693A9BD4B6AF1FC5E2E9815F06DA8EE`。
- VillageNavigationValidator：`errors=0; anchors=19; bridges=2`（`.ai-tools/logs/navigation-validation-defectfix.log`）。
- `check-repository.ps1`：PASS（every Assets entry has `.meta`；no obvious credential/db/secret files）。
- 未重新执行 Windows Build：本轮只改 NPC 视觉/测试与 Editor 证据采集守卫，未改 Windows 运行时核心契约；按“不重复已有效且未受修改影响的耗时验证”要求未重跑。人工验收前如需重新构建产物，可另行执行。

### 0.6 既有 Phase 1 脏文件审计（未回滚）

- 全量 PlayMode 的 `PlayerOcclusionFadePlayModeTests` 会按 Phase 1 既有测试设计重写：
  - `docs/evidence/phase1-camera-system/occlusion-fade/formal-tree-faded.png`：`179480 -> 179050` bytes，SHA-256 前缀 `5C0C90D0BF2EDCD3`。
  - `docs/evidence/phase1-camera-system/occlusion-fade/formal-tree-unfaded.png`：`152223 -> 152309` bytes，SHA-256 前缀 `3BA37E9AE68B7A0D`。
  - `docs/evidence/phase1-village-art-integration/VILLAGE_VALIDATION_REPORT.md`：HEAD 对比 `+2006/-341` 行（Phase 1 既有自动/人工报告差异，未由本 Change 重写）。
  - `docs/evidence/phase1-village-scene-replacement/VILLAGE_VALIDATION_REPORT.md`：HEAD 对比 `+2006/-341` 行（同上；两者在 Apply 基线时即为关联脏文件）。
- 本轮未擅自回滚用户已有修改；这 4 个文件仍保留当前工作区状态。

### 0.7 仍未完成 / 未验证

- Task 9.6 人工 Play Mode 验收：**用户 2026-12-20 确认通过，已勾选**。
- 上一轮剩余的 `1.5 / 4.5 / 5.6 / 5.8 / 7.5 / 8.4` 仍未完成（本轮未扩大范围去执行它们）。
- 未做 Windows 新构建；未重新导出外审 Markdown（本轮只更新 Apply/Test/角色证据）。
- 当前自动化不能替代人工确认“摄像机不再在玩家/NPC 间切换”的主观连续观感；自动化证据仅证明绑定、位置和连续帧语义。
- 附记（不在本轮缺陷范围）：调查中尝试用 `FarmFieldWork -> MarketBonfire` 直达路径拍摄时，NPC 在 (-2.41, 0.06, 0.08) 附近因 `SupportHeightMismatch`（NavMesh y=0.212 vs 支撑面 y=0.011，delta=0.2011 略高于 0.20 容差）触发 `InvalidStandingSurface`。该路径不在获批 19 锚点 Debug 路线内；本轮未改动导航容差或该处数据，记录为后续 NavMesh/容差核查项（已由下方 0.8 的 HeightMesh 修复解决）。

### 0.8 桥边 HeightMesh 修复（2026-12-18，人工验收补充）

- 用户反馈：整体运行正常，但地图上存在卡住 NPC 的点位（例如桥边），导致寻路失败；建议把地图烘焙成网格。现场截图/日志定位：`Bridge2` 东端桥边 `(-2.401, 0.060, 0.081)`，命令目标 `anchor.market.stall_01`，初始化锚点 `FarmFieldWork`。
- 事实核对：项目已有本地烘焙的 NavMesh（`Navigation/Generated/Resources/Navigation/VillageNavMesh.asset`，运行时由 `VillageNavMeshLoader` 加载），此前的问题是 NavMesh 高度近似值不准，不是缺少烘焙流程。
- 根因：`buildHeightMesh=false` 时该点 `NavMesh.SamplePosition` 返回 `y=0.2127`，而 `Environment/Collision/Bridges/bridge2` 东端坡面实际支撑高度约 `0.012–0.013`，差值约 `0.200m` 略高于 `SupportHeightTolerance=0.20m`，触发 `SupportHeightMismatch -> InvalidStandingSurface`（不是寻路 `PathPartial`）。
- 修复：`VillageNavMeshBaker` 固定 `BuildHeightMesh=true`，烘焙设置 `settings.buildHeightMesh=true`，manifest 写入 `"buildHeightMesh": true` 并在 `SettingsMatch` 校验；`VillageNpcInstaller`、场景 `NavMeshSurface.m_BuildHeightMesh` 同步为 `true/1`。未放宽容差、未改运行时运动或寻路契约。
- 重烘焙与 MCP 复核：`VillageNavMesh.asset` 生成成功（`sources=895, vertices=9384, triangles=4248`，主几何指纹不变）；重烘焙后 `NavMeshData.hasHeightMeshData=true`，`SamplePosition` 在故障点返回 `y=0.0502`，与支撑面差约 `0.038m < 0.20m`；`FarmFieldWork -> MarketStall01` 为 `PathComplete`。
- 回归：EditMode 新增 `VillageNavigationTests.PreciseHeightMeshKeepsBridge2EastLandingStandable`；PlayMode 新增 `NpcNavigationPlayModeTests.FarmFieldWorkToMarketStall01ArrivesAcrossBridge2Landing`（实际行走抵达，`failure=None`）。最终 EditMode `186 total / 160 passed / 0 failed / 26 ignored`（`editmode-heightmesh-final.xml`）；PlayMode `53 total / 52 passed / 0 failed / 1 Explicit skipped`（`playmode-heightmesh-final.xml`）；Validator `errors=0; anchors=19; bridges=2`。
- 构建复核：`scripts/ai/unity.ps1 build-windows` 成功（`147002813 bytes, 00:00:09.0563568`）；构建产物启动存活 12 秒，日志有 `CameraSystemController` 初始化且无异常（`.ai-tools/logs/build-smoke-heightmesh-player-2.log`）；未做新的视觉人工验收。
- 本小节修改文件：`Assets/_Project/Editor/Navigation/VillageNavMeshBaker.cs`、`Assets/_Project/Editor/Navigation/VillageNpcInstaller.cs`、`Assets/_Project/Scenes/Village.unity`、`Assets/_Project/Tests/EditMode/VillageNavigationTests.cs`、`Assets/_Project/Tests/PlayMode/NpcNavigationPlayModeTests.cs`、本地 ignored 生成物、本证据文档。用户 2026-12-20 确认人工复验通过，Task 9.6 已勾选；该轮提交后，最终收尾已完成正式 Specs 同步、Archive 与 push。

## 1. 范围与约束落实情况

- 首名 NPC：`npc.farmer.mira`（显示名“米拉”，Occupation = Farmer，初始锚点 `anchor.farm.field_work`），Worker_Female 项目自有 Generic Avatar + URP Lit 材质 + 项目自有 Idle/Walk/Run clip 和 1D Speed Blend Tree。
- 新增纯 C# `Hearthvale.Agents`（`noEngineReferences: true`，仅依赖 `Hearthvale.Core`），实现 StableId / NpcIdentity / LocationId-AnchorId 分离 / LocationRegistry / 导航状态与失败契约 / NpcSimulationPolicy。
- 现有 17 个锚点全部保留；新增 `FarmFieldWork`、`WoodlandEdgeWork`，总 19。`SmithyAnvilWork` 按批准允许范围做局部修正：`(7.659, 0.000, -9.725)` → `(6.875, 0.029, -9.724)`（约 0.784 m，为使原位置成为合法室外 NavMesh 站立点）。所有 19 锚点仍为 Transform-only，位于室外可达区域。
- 正式 Village 注入：唯一 `LocationRegistryScene`、`VillageNavMeshLoader`、`NavMeshSurface`（`navMeshData = null`）、`NpcSimulationCoordinator`、唯一 `NpcRuntimeAgent`（`Village/Npcs/FarmerMira`）、`NpcNavigationDebugView`（`Village/DebugCanvas/NpcNavigationPanel`）。`RuntimeScenePolicy` 精确白名单扩展，`VillageArtVillageValidator` 与 `VillageReplacementSpatialInstaller` 更新。
- 导航：`NavMesh.CalculatePath + CharacterController` 单一移动权威；不新增 NavMeshLink/室内/门/传送；建筑 Collider 保持原碰撞与禁用状态（作者 1173 个 Collider 仍禁用）；无自研 A*/ORCA/RVO/复杂 steering/动态 NavMesh。
- 时间：不改 `WorldClock` / `WorldRuntimeSession` / `PlayerController` / Camera 核心契约；`NpcSimulationCoordinator` 在 `WorldBootstrap` 之后按 `(session, SimulationFrameIndex)` 每实体每帧至多消费一次；最大子步 0.05 s、基础速度 2.1 m/s、单帧上限 5.0 模拟秒；超限/非法 fail-fast（首个导航子步之前），无积压/补偿/传送；普通暂停非错误；禁用重启用/session 重建/NavMesh 失效重新绑定。
- 动画：Moving 按实际位移/模拟秒驱动 Speed；Idle/Arrived/Blocked/Cancelled 速度归零且正常播放 Idle；Pause 冻结 playback 保持姿态；恢复不补播；超限/失败清移动动画；`AnimatorUpdateMode.Normal`、`AlwaysAnimate`、`applyRootMotion = false`。
- 范围未扩大：未实现 Needs、Utility AI、Behavior Tree、LLM、动态避障、回家、睡眠、抽象室内状态、对话、经济、记忆、持久化、室内美术/门/场景传送。
- NavMesh 本地生成：`Assets/_Project/Navigation/` 与 `.meta` 在 `.gitignore`；烘焙命令 + 精确来源过滤 + 来源/几何指纹 + 构建前缺失/过期检查 + 恢复文档齐全；不把生成数据提交 Git。

## 2. 本轮 Apply 实际修改与新增文件

### 修改的现有文件（tracked）

- `.gitignore`（新增本地 NavMesh 忽略规则）
- `Assets/_Project/Editor/Automation/CommandLineBuild.cs`（构建前本地 NavMesh + Validator 检查）
- `Assets/_Project/Editor/Hearthvale.ProjectFoundation.Editor.asmdef`、`Assets/_Project/Scripts/Presentation/Hearthvale.Presentation.asmdef`、`Assets/_Project/Tests/EditMode/Hearthvale.ProjectFoundation.EditModeTests.asmdef`、`Assets/_Project/Tests/PlayMode/Hearthvale.ProjectFoundation.PlayModeTests.asmdef`（引用 Hearthvale.Agents / UnityEngine.AIModule / Unity.AI.Navigation）
- `Assets/_Project/Editor/VillageArt/VillageArtVillageValidator.cs`、`Assets/_Project/Editor/VillageReplacement/VillageReplacementSpatialInstaller.cs`（19 锚点/NPC 兼容）
- `Assets/_Project/Scenes/Village.unity`（导航/NPC/UI/锚点/场景绑定）
- `Assets/_Project/Scripts/Presentation/RuntimeScenePolicy.cs`（精确白名单）
- `Assets/_Project/Tests/EditMode/PlayerSceneIntegrityTests.cs`、`RuntimeScenePolicyTests.cs`、`ThirdPartyAssetContractTests.cs`、`VillageArtToolingTests.cs`、`VillageLayoutTests.cs`（19 锚点/NPC/依赖适配）
- `Packages/manifest.json`、`Packages/packages-lock.json`（`com.unity.ai.navigation 1.1.7`）
- `ProjectSettings/NavMeshAreas.asset`（Agent Type 0 参数）

### 新增资产 / 代码（全部带 `.meta`，`check-repository.ps1` PASS）

- 角色源：`Assets/ThirdParty/Quaternius/UltimateAnimatedCharacterPack/Models/Worker_Female.fbx`（+ `.meta`；CC0）。
- 项目配置：`Assets/_Project/Configs/NpcNavigationConfig.asset`、`Assets/_Project/Configs/Npcs/Npc_Farmer_Mira.asset`。
- 动画：`Assets/_Project/Animations/Npc/Farmer_Idle.anim`、`Farmer_Walk.anim`、`Farmer_Run.anim`、`FarmerLocomotion.controller`。
- 材质：`Assets/_Project/Materials/Npc/Farmer_{Vest,Skin,Pants,Shirt,Hat,Face,Hair}.mat`（7 个 URP Lit）。
- Prefab：`Assets/_Project/Prefabs/Npcs/Npc_Farmer_Mira.prefab`。
- 纯 C# Agents（`Assets/_Project/Scripts/Agents/`）：`Hearthvale.Agents.asmdef`、`StableId.cs`、`NpcIdentity.cs`、`LocationRegistry.cs`、`NpcNavigationContracts.cs`。
- 运行时（`Assets/_Project/Scripts/Presentation/Navigation/`）：`LocationRegistryScene.cs`、`NpcNavigationConfig.cs`、`VillageNavMeshLoader.cs`、`NpcNavigationSpaceValidator.cs`、`NpcNavigationRuntime.cs`、`NpcSimulationCoordinator.cs`、`NpcNavigationDebugView.cs`。
- 运行时（`Assets/_Project/Scripts/Presentation/Npc/`）：`NpcDefinitionAsset.cs`、`NpcRuntimeAgent.cs`、`NpcMotor.cs`、`NpcAnimationDriver.cs`；`Assets/_Project/Scripts/Presentation/Hearthvale.Presentation.AssemblyInfo.cs`（InternalsVisibleTo tests）。
- Editor 工具（`Assets/_Project/Editor/Navigation/`）：`VillageNpcInstaller.cs`、`VillageNavMeshBaker.cs`、`VillageNavigationValidator.cs`、`NpcNavigationEvidenceCapture.cs`。
- 测试：`Assets/_Project/Tests/EditMode/NpcAgentsDomainTests.cs`、`NpcAssetContractTests.cs`、`VillageNavigationTests.cs`；`Assets/_Project/Tests/PlayMode/NpcNavigationPlayModeTests.cs`。

> 说明：`WorkerFemaleProbe.cs` 与 `NavigationDiagnostics.cs` 属本轮临时诊断脚本，验证完成后已删除（不进入最终文件清单）。

### 本轮新增证据/文档（`docs/evidence/phase2-npc-runtime-navigation/`）

`APPLY_BASELINE.md`（已有）、`CHARACTER_AND_PREFAB.md`、`ANCHOR_STATIC_AUDIT.tsv`、`ANCHOR_AUDIT.tsv`、`BRIDGE_AUDIT.tsv`、`NAVIGATION_EXECUTION.md`、`SIMULATION_TIME.md`、`NAVIGATION_BAKE_AND_RECOVERY.md`、`LOCAL_NAVIGATION_REBUILD.md`、`TEST_RESULTS.md`、`APPLY_REPORT.md` 及 `screenshots/01–12*.png` + `NPC_CAPTURE_MANIFEST.tsv`。

## 3. 重点验收结果（实际）

### 3.1 19 锚点与双桥

- Validator（`.ai-tools/logs/final-navigation-validation.log`）：`errors=0; anchors=19; bridges=2`；19 个锚点全部 `COMPLETE`（录入见 `ANCHOR_AUDIT.tsv` / `ANCHOR_STATIC_AUDIT.tsv`）。
- 双桥（`BRIDGE_AUDIT.tsv`）：
  - `bridge` W→E 与 E→W：`PathComplete`，`crossesOwnBridge=True`
  - `bridge2` W→E 与 E→W：`PathComplete`，`crossesOwnBridge=True`
- PlayMode `FullDebugTestRouteReachesNineteenAnchorsAndBothBridges` 通过：实际全部到达 19 锚点并实际穿过两桥（`screenshots/06-south-bridge.png`、`07-central-bridge.png`）。
- 负向：建筑内部/屋顶、水域/河床、桥边、悬崖、地图外采样不可走；水域排除未误伤桥面。

### 3.2 运行时偏离/失败与碰撞

- 该 NPC 在 PlayMode 中实际以 `CharacterController.Move` 逐子步移动；每个子步先验证当前位置与候选位置（有限采样 0.30 m，水平≤0.15 m，高度≤0.20 m，真实承载面 probe + 0.08 m 台阶环向探针 + 坡度/高度差检验），Move 后再验真实位置与沿路径有效进展。
- 实测修复的偶发问题：石桥板间 3 cm 石板台阶（78°立面）在中心 probe 命中时误报 `InvalidStandingSurface`；已改为“小台阶可攀爬解析”（仅当陡面在 NavMesh 高度容差内且环向 0.08 m 内有坡度合法的承载面且高差 ≤ stepOffset 0.30 m 才接受），并以 `BridgeDeckStepRisersRemainValidWhileBridgeEdgesStayRejected` 回归（两桥各 12 个 NavMesh 覆盖台阶探针，rejected=0；桥边仍拒绝）。
- 玩家阻挡：`PlayerContactBlocksNpcAndFailsAfterBoundedReplan` 与截图 `08-player-blocked.png` 实测 `state=Failed, failure=BlockedByPlayer`（位置 `(-25.59, 0.03, -1.57)`），无穿透/传送；一次自动重算耗尽后明确失败；新命令从当前位置重规划并成功到达 `FarmHouseEntrance`（`09-arrived-idle-after-recover.png`, `state=Arrived`）。
- `NpcMotor` 碰撞归因修复：单子步多碰撞取“最阻挡”Collider，避免地面命中覆盖玩家命中。

### 3.3 正常 / 10x / 暂停 / 长帧 与耗时

- 2x 正常移动（`02-npc-moving-farm.png`）：`state=Moving`、`speed=2.1000`、`animator_playback=2.0000`；10x 移动（`04-ten-x-moving.png`）：`state=Moving`、`speed=2.1000`、`animator_playback=10.0000`、`time_scale=Ten`。
- 暂停（`03-paused.png`）：`world_paused=true`、`animator_playback=0.0000`、位置/朝向不变、Pause 非错误（PlayMode 测试 `PauseFreezesPositionRotationAnimationAndResumesWithoutJump` 通过）。
- 异常长帧/超限：`PauseIsNotAnErrorAndLongOrInvalidFrameFailsBeforeAnyMovement` 通过——注入 `5.01` 模拟秒（> 5.0 上限）与 `NaN` 均在第一个导航子步前失败（`SimulationDeltaExceeded` / `InvalidSimulationDelta`），位移 < 0.0001 m、Speed/playback 归零；无部分移动/积压/补偿/传送。
- 时间倍率一致性：`ScaleChangesEntitySimulationAndSameSimTimeHasComparableMovementRate` 通过（同真实时间 1x/2x/4x/10x 的模拟推进量按倍率变化；同模拟时间、无阻挡未提前到达条件下移动结果可比）。
- 耗时（实际）：EditMode 全量 6.57 s（185 total）；PlayMode 全量 54.9 s（45 total）；最终重烘焙约 12 s（含启动）；Validator 约 9 s；Windows Build 最终日志构建 6.3 s（含启动 `scripts/ai/unity.ps1` 约 18 s）；证据采集 11 张约 40 s。**未做 GPU/帧耗时 profiler 测量**。

### 3.4 Worker_Female 资源校准

- 源：`Worker_Female.fbx` 2,350,748 bytes，SHA-256 `3C0F386D…073A`；Generic Avatar `Worker_FemaleAvatar`（valid=true, isHuman=false）；17 个源 clip（含 Idle/Walk/Run）；原始 bounds `(1.784779, 3.485863, 1.663525)`，minY `-0.075407`；`visualScale = 0.516371`，`footOffset = 0.078938`（成品视觉高约 1.80 m）。
- 7 个材质槽（Vest/Skin/Pants/Shirt/Hat/Face/Hair）全部映射到项目自有 URP Lit 材质；Prefab Animator `Normal` / `AlwaysAnimate` / `applyRootMotion=false`。
- 细节见 `CHARACTER_AND_PREFAB.md`；实际外观/移动/到达 Idle 见 `screenshots/01`, `02`, `04`, `05`, `09`。

### 3.5 本地 NavMesh 重建与版本控制

- 烘焙源：5 个 Walkable collider（Ground/Paths 2 个/Bridges 2 个）+ 794 Blocker + 96 ModifierBox；最终 `sources=895, vertices=9384, triangles=4248`，`sourceFingerprint=c652fcce…6e72`，`geometryFingerprint=a7dd2ce8…30e9`；连续两次烘焙 manifest 完全一致。
- 生成物：`Assets/_Project/Navigation/Generated/Resources/Navigation/VillageNavMesh.asset`、`NavigationBakeManifest.json` 均在 `.gitignore` 内；场景 `NavMeshSurface.navMeshData = null`，运行时由 `VillageNavMeshLoader` 从 Resources 加载；重新获取仓库后的重建流程见 `LOCAL_NAVIGATION_REBUILD.md`。

## 4. 最终验证汇总

| 验证 | 结果 |
|---|---|
| EditMode 全量 | 185 total / 159 passed / 0 failed / 26 ignored，6.5701148 s（XML SHA-256 `A07D594F…3D41`） |
| PlayMode 全量 | 45 total / 44 passed / 0 failed / 1 Explicit skipped，54.9097346 s（XML SHA-256 `60AE7491…8130`） |
| Village Navigation Validator | `errors=0; anchors=19; bridges=2`；19 COMPLETE；4 个桥梁方向 PathComplete 且 crossesOwnBridge=True |
| OpenSpec strict | change valid；all `10 passed, 0 failed` |
| check-repository | PASS（.meta 完整、无敏感文件） |
| Windows Development Build | 成功；`Hearthvale.exe` SHA-256 `FA01CCDB…1EB7`；`Windows development build succeeded ... (146752549 bytes, 00:00:06.3000909)` |
| Windows Build 实际启动 | 启动并存活 ≥ 12 s；`CameraSystemController` 初始化日志；无异常/无 TMP 缺字警告；`12-windows-build-smoke.png` 显示 Village + NPC Debug 面板 `STATE Idle` |

（完整逐项记录见 `TEST_RESULTS.md`。）

## 5. 关键设计将/已由实测确认项与残余风险

- **已由 Apply 实测确认**：19 锚点启动/路径可达；双桥双向真实路径与真实 NPC 过桥；石桥台阶解析；玩家阻挡归因与有界失败；暂停/10x/超限注入；禁用重启用/session 重建/NavMesh 失效重绑定；Windows 构建启动。
- **仍需人工 Play Mode 验收**：真实玩家操作与镜头下的移动手感、动画观感、Debug UI 按钮交互（本轮提供了自动采集的截图与 manifest，但最终人工验收由用户进行）。
- **残余风险/未验证假设**：
  1. 配置参数（walkSpeed 2.1、0.05 子步、5.0 上限、容差等）是批准起点，本次未调整；如人工验收认为手感/容差需校准，属后续调整。
  2. 默认 TMP 字体 LiberationSans SDF 不支持中文，因此 Debug UI 状态行不显示中文显示名“米拉”（仅在 `NpcDefinitionAsset` 与领域测试中保留）；若后续 UI 需要中文显示需引入 CJK 字体 fallback（本 Change 不新增美术/字体资源）。
  3. `WorldClock.Advance` 既有“单次 7 天日期上限”行为未改动；极端长帧超过它时仍由 WorldBootstrap 记录异常且时钟不推进，NPC 侧只见 0 delta（非本 Change 范围）。
  4. PlayMode 全量套件中的 `PlayerOcclusionFadePlayModeTests` 会按 Phase 1 既有测试逻辑重写 `docs/evidence/phase1-camera-system/occlusion-fade/formal-tree-*.png`（Apply 基线时这些文件已为既有关联脏文件；本轮未改动其测试）；既有脏文件 `docs/evidence/phase1-village-art-integration/VILLAGE_VALIDATION_REPORT.md` 等保持未触碰。
  5. 最终构建后 Unity URP 管线曾把 `Assets/_Project/Settings/Rendering/Hearthvale-URP.asset` 的 prefilter 字段重写；为保持批准范围，本报告交付前已将其恢复为 HEAD 内容（不进入本 Change diff）；若后续再次执行构建，该自动改动可能复现。
  6. 历史风险记录：缺陷修复轮当时尚未收尾；后续正式 Specs 同步、Archive 与 push 均已获授权并完成，最终状态见 §7。

## 6. 任务完成度（tasks.md 勾选状态）

- 总计 59 项：已勾选 **52 项**；未勾选 **7 项**（`1.5`, `4.5`, `5.6`, `5.8`, `7.5`, `8.4`, `9.6`）。
- 未勾选原因（诚实记录，不把未单独验证的追加步骤标为通过）：
  - `9.6`：正式**用户人工 Play Mode 验收**已于 2026-12-20 确认通过并勾选（辅以 11 张 PlayMode 自动采集截图 + manifest）。
  - `1.5`：回滚/重装步骤已在 `APPLY_BASELINE.md`、`LOCAL_NAVIGATION_REBUILD.md`、`NAVIGATION_BAKE_AND_RECOVERY.md` 记录；运行期缺失/非法诊断由 Loader/Config 代码与测试覆盖；但未实际卸载 `com.unity.ai.navigation` 去演示“包缺失/版本错误”的失败输出，因此不标完成。
  - `4.5`：`VillageNpcInstaller` 为幂等实现（复用既有锚点/对象，不足 19 锚点通过验证）；本轮未再次连续执行两次安装并对比对象数量/GUID/diff 稳定性。
  - `5.6`：构建前本地 NavMesh 检查（`TryValidateLocalForBuild`）已在最终 Windows 构建中实际通过，`LOCAL_NAVIGATION_REBUILD.md` 已提供；但“删除本地生成数据→确认失败→重建→验证”的破坏性演练未在本轮单独执行。
  - `5.8`：Validator + EditMode/PlayMode 已覆盖 19 锚点、双桥双向、建筑/水域/桥边负向、禁止区、一致性与可复现烘焙；任务文本列出的穷尽负向矩阵（缺数据/空数据/错误 Agent/Mask/重复 Surface、Loader 等逐项）未全部以单独测试穷举。
  - `7.5`：1x/10x 实时模拟速率、倍率一致性、暂停冻结、>5.0 模拟秒与 NaN fail-fast 已由 PlayMode 实测；但未额外注入“10x 下 0.4–0.5 s 真实帧（4–5 模拟秒）”长帧用例做移动量测量。
  - `8.4`：`VillageArtVillageValidator` 已扩展并通过正式 Village（0 errors + 相关负向/路径测试）；但任务列出的全部新增负向用例（重复/缺碰撞/额外 Link/锚点缺失/错误本地数据引用）未逐项全部补齐。
## 6. 验收结论与后续（2026-12-20）

1. 用户人工 Play Mode 验收：**已通过（2026-12-20 用户确认）**；不再等待。
2. 历史下一步记录：验收标记与本地提交完成后，正式 Specs 同步、Archive、ROADMAP 更新与 push 已在最终收尾中获授权并完成，见 §7。
3. 后续若发现新问题：按新问题清单做定向修复并重跑对应测试。

## 7. Apply 收尾、正式 Specs 同步与 Archive（2026-12-20，最终状态）

- 状态：`1.5 / 4.5 / 5.6 / 5.8 / 7.5 / 8.4` 已全部实现并实际验证，任务 **59/59**；本节为任务完成度与最终回归的最新事实，前文第 6 节中“仍未勾选/未单独执行”的表述保留为历史记录。
- 实现范围：新增 `scripts/ai/check-navigation-dependencies.ps1`；修复 `VillageNpcInstaller` 重复重建 AnimatorController 的非幂等；增强 `VillageNavMeshBaker` 字段级构建前校验与顺序无关的规范几何哈希；增强 `VillageNavigationValidator` 的禁用区/桥路由测试入口与 Agent 配置诊断；增强 `VillageNavMeshLoader` 恢复提示/可测绑定；`NpcSimulationCoordinator` 同步真实消费 delta；`VillageArtVillageValidator` 增加 NPC/导航/锚点/建筑碰撞/面板装配检查；`NpcNavigationDebugView` 在显示快照稳定时跳过字符串格式化；补齐 EditMode/PlayMode 用例。
- 关键实测：安装器连续两次后 30 个资产哈希、2188 Transform/6808 Component、GUID/19 锚点层级与 git diff 0 差异；真实移走本地 NavMesh 后构建前检查明确失败，重建后通过且连续两次 manifest 一致；10x 真实阻塞 0.41 s 的长帧消费 4.1192 模拟秒并推进 7.282 m；>5 s 仍首子步前失败。
- 正式 Specs：获人工授权后新建 `npc-runtime-navigation`，合并 `runtime-debug-ui` 3 个 Requirements 与 `village-greybox` 1 个 MODIFIED + 1 个 ADDED Requirement；`openspec validate --all --strict` 12/12 通过。随后按新增 Scenario 补齐调试面板稳定帧字符串分配优化，并增加确定性 PlayMode 回归。
- 最终验证：批处理 EditMode `210 total / 184 passed / 0 failed / 26 ignored`；批处理 PlayMode `62 total / 61 passed / 0 failed / 1 Explicit skipped`；正式 Navigation Validator `errors=0; anchors=19; bridges=2`；正式 VillageArt Validator `errors=0`；Windows Development Build 成功（147013257 bytes，00:00:06.4384127 s）。
- `231cee1`：验收后对 `NpcNavigationDebugView` 增加显示快照缓存，稳定帧不再逐帧生成 NPC 调试状态字符串；由新增 PlayMode `DebugViewSkipsStringFormattingWhileStableAndRefreshesOnChanges` 覆盖，并连同正式 Specs 同步提交。该提交已随 `main` push 至 `origin/main`。
- 证据：`REMAINING_TASKS_VERIFICATION.md`、`SIMULATION_TIME.md`、`LOCAL_NAVIGATION_REBUILD.md`、`TEST_RESULTS.md` 与 `.ai-tools/test-results/`。正式 Specs 已同步；Change 已归档至 `openspec/changes/archive/2026-12-20-phase2-npc-runtime-navigation/`；`main` 与 `origin/main` 均为 `231cee1`。
