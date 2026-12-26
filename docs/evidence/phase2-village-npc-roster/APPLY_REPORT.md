# phase2-village-npc-roster — Apply Report

- Change: `phase2-village-npc-roster`
- 日期: 2026-12-25 (Asia/Shanghai)
- 基线: `main @ a4604f6`（与 origin/main 同步）
- 状态: **实现、自动化验证、构建与启动 smoke 完成；人工 Play Mode 验收（task 6.2）已于 2026-12-26 由老大通过**。随后同步正式 Specs、Archive 并提交（不 push）。
- 说明: 本文件为自动生成的、非人工验收的 Apply 证据；人工视觉验收见 `SCREENSHOTS.md` §3 与 task 6.2（保持未勾，待签认）。

## 1. 范围实现（按评审批准的 9 步）

1. 身份：`NpcOccupation` 扩展 `Farmer/Blacksmith/Merchant/TavernKeeper/Woodcutter`；`NpcDefinitionAsset` 新增只读 `InitialFatigue`/`InitialSocial`（默认 10/60）；四个新定义资产（布兰/塞拉/欧文/托马斯）；米拉定义补 10/60（忽略，改用真实 Driver）。
2. 模型：仅从 `download/Ultimate Animated Character Pack.zip` 导入 4 个 FBX（Viking_Male/OldClassy_Female/Chef_Male/Casual2_Male），各自 Generic Avatar（CreateFromThisModel）、独立循环 Idle clip、最小 AnimatorController（含 Speed 参数但不用于移动）、项目自有 URP Lit 材质、Prefab、`.meta`；未导入整包 52 模型；Apply 中目视确认外观/比例/朝向/落地。
3. 静态居民：`NpcStaticResident`（持 `NpcDefinitionAsset`+初值；只读 session 暂停态设 `Animator.speed` 0/1；无 CC/Motor/AnimationDriver/RuntimeAgent/NavRuntime/Routine）；安装器把 4 人放到 `Village/Npcs/<Name>` 初始锚点；米拉仍唯一 agent。
4. 锚点：新增 `TavernKeeperPost`/`TavernKeeperDoor`（Transform-only，室外可达、NavMesh 合法站立、1m 站立半径、2m 净空）；`LocationRegistryScene` 19→21、`VillageNpcInstaller.AnchorSpecs`、`NpcNavigationDebugView.TestRouteAnchorIds`、`VillageNavigationValidator`/`VillageArtVillageValidator` 同步；Validator 实测见 §4；未重烘焙 NavMesh。
5. 策略/测试契约：`RuntimeScenePolicy` 改为精确路径集合（数组），`NpcRuntimeAgent/NpcMotor/...` 仍仅 `FarmerMira`；4 条 `NpcStaticResident` 精确路径；1 条 `NpcRosterView` 精确路径；无通配；负向覆盖错路径/第 6 个 NPC/未批准类型；逐项更新硬编码 19/唯一 NPC 断言，未删除/放宽/跳过。
6. 字体：Noto Sans SC Regular（OFL 1.1）+ OFL 文本入库 `Assets/_Project/Fonts/`；TMP 3.0.7 动态 SDF 字体资产，赋给面板并追加为 TMP fallback（`TMP Settings.asset` fallback 列表与面板文本均指向该 SDF）。
7. 头像：Editor 工具 `NpcPortraitRenderer` 隔离渲染 5 张 512×512 PNG 到 `Assets/_Project/UI/Portraits/`（统一相机/光照/背景/留白），幂等；逐张检查无缺材质/裁切/可区分。
8. 面板：`Village/DebugCanvas/NpcRosterPanel` + `NpcRosterView`（UGUI+TMP 中文，默认可见，中文"村民"按钮切换）；五条目（头像+中文名+中文职业）点击展开详情：身份、位置与状态、NEEDS 统一 FATIGUE/SOCIAL（米拉真实值；4 人 `10.00/60.00`+STATIC）、ACTIVITY（米拉真实；4 人 IDLE/NOT ACTIVE/STATIC）、对话按钮（打招呼/闲聊/询问/告别，禁用且点击无副作用）、只读历史"暂无对话记录"；数据只读现有来源、稳定帧缓存不逐帧格式化。
9. 旧面板：`NpcNavigationPanel` 加 `CanvasGroup`（alpha=0/interactable=false/blocksRaycasts=false，保持激活）；`RuntimeDebugUI` 保留；现有 PlayMode 测试仍可驱动其按钮/状态。

## 2. 五名 NPC（名字/模型/锚点）

见 `CHARACTER_AND_PREFABS.md` §1（含五人行、模型 SHA、锚点世界坐标/朝向）。要点：
- 米拉 `npc.farmer.mira` 农夫，唯一 agent，`anchor.farm.field_work` (-45.000,0.000,-29.000)/90。
- 布兰 `npc.blacksmith.bran` 铁匠 `Viking_Male`，`anchor.smithy.anvil_work` (6.875,0.029,-9.724)/170.037。
- 塞拉 `npc.merchant.sela` 商人 `OldClassy_Female`，`anchor.market.stall_02` (14.044,0.000,39.325)/172.488。
- 欧文 `npc.tavernkeeper.owen` 酒馆老板 `Chef_Male`，`anchor.tavern.keeper_post` (2.000,0.091,2.000)/180（本 Change 新增）。
- 托马斯 `npc.woodcutter.tomas` 樵夫 `Casual2_Male`，`anchor.woodland.edge_work` (-25.000,0.000,-1.000)/90。

## 3. 字体

- `Assets/_Project/Fonts/NotoSansSC-Regular.otf`（8,331,336 bytes）SHA-256 `FAA6C9DF652116DDE789D351359F3D7E5D2285A2B2A1F04A2D7244DF706D5EA9`；`OFL.txt`（4,301 bytes）SHA-256 `6A73F9541C2DE74158C0E7CF6B0A58EF774F5A780BF191F2D7EC9CC53EFE2BF2`；SDF `NotoSansSC-Regular SDF.asset` GUID `0d5fd355421ae504b92ce1c5fa1328d0`。来源/许可见 `docs/THIRD_PARTY_ASSETS.md`。

## 4. 锚点 Validator（19→21）影响与实测

- 运行 `VillageNavigationValidator.ValidateFromCommandLine` → `errors=0; anchors=21; bridges=2`（日志 `.ai-tools/logs/nav-validator-apply-final.log`）。
- 21 个锚点全部 `COMPLETE`；`bridge`/`bridge2` 双向 `PathComplete crossesOwnBridge=True`；两个新锚点均 COMPLETE、室外可达、NavMesh 合法。
- 同步更新：`VillageNavigationValidator`、`VillageArtVillageValidator`、`VillageNpcInstaller.AnchorSpecs`、`LocationRegistryScene`、`NpcNavigationDebugView.TestRouteAnchorIds`，以及 `VillageLayoutTests`/`VillageNavigationTests`/`VillageArtToolingTests`/`PlayerSceneIntegrityTests`/`ThirdPartyAssetContractTests`/`NpcNavigationPlayModeTests` 中硬编码 19/唯一 NPC 断言。
- 未重烘焙 NavMesh（21 锚点在既有 NavMesh 上全部合法）。

## 5. 测试（全量 + 定向）

见 `TEST_RESULTS.md` 汇总。关键数字：
- 全量 EditMode：237 / 211 passed / 0 failed / 26 skipped（`.ai-tools/test-results/editmode-full-roster.xml`，SHA-256 `239F30FDEE4EA8E1DE54D40ADB50A06F023E40E302814CB6E8686074A90B259E`）。
- 全量 PlayMode（正式采用）：79 / 78 passed / 0 failed / 1 skipped（`.ai-tools/test-results/playmode-full-roster-r2.xml`，SHA-256 `0896E05CDC1D89E52B6FBA38F2F63AEFB710827E27A0C9FCF2BBDC1EE898C61A`）。
- 首跑全量 PlayMode 唯一失败为既有偶发相机/输入用例（2026-12-21 即已出现、隔离通过、r2 通过），非本 Change 引入，未删/未跳过（详见 TEST_RESULTS §3）。
- 定向 `NpcRosterContractTests` 7/7、`NpcRosterPlayModeTests` 6/6 全通过。

## 6. 构建与启动 smoke

- `CommandLineBuild.BuildWindowsDevelopment`（含构建前 NavMesh + Navigation Validator 校验）→ `Build Finished, Result: Success`；`Windows development build succeeded: Builds/Windows/Hearthvale.exe`（日志 `.ai-tools/logs/build-windows-roster.log`）。
- 启动 smoke：运行 `Builds/Windows/Hearthvale.exe -screen-fullscreen 0`，12s 存活无崩溃；Player 日志显示 `CameraSystemController Initialized mode=Resident`（Village 场景与 Player 正常加载），无异常堆栈；随后手动结束（`.ai-tools/logs/smoke-player.log`）。

## 7. 文件清单（详见 git status）

- 新增（Assets，均有 `.meta`）：4 FBX；4 `*_Idle.anim`+4 `*Idle.controller`；约 29 个 `Assets/_Project/Materials/Npc/<Role>_*.mat`；4 `Npc_<Occupation>_<Name>.asset`；4 `Npc_<Occupation>_<Name>.prefab`；`NpcRosterView.cs`、`NpcStaticResident.cs`；`NpcPortraitRenderer.cs`、`VillageNpcRosterInstaller.cs`；`NpcRosterContractTests.cs`、`NpcRosterPlayModeTests.cs`；`Assets/_Project/Fonts/`（otf+SDF+OFL）；`Assets/_Project/UI/Portraits/`（5 PNG+manifest）。
- 修改：`NpcIdentity.cs`（枚举）、`NpcDefinitionAsset.cs`（初值字段）、`RuntimeScenePolicy.cs`（精确路径数组）、`VillageNpcInstaller.cs`、`VillageNavigationValidator.cs`、`VillageArtVillageValidator.cs`、`VillageReplacementSpatialInstaller.cs`、`NpcNavigationDebugView.cs`、`Npc_Farmer_Mira.asset`、`Village.unity`、`TMP Settings.asset`（fallback）、`docs/THIRD_PARTY_ASSETS.md`、6 个既有测试文件。
- 新增（非 Assets）：`openspec/changes/archive/2026-12-26-phase2-village-npc-roster/`（本 Change 规划文档，已归档）；`docs/evidence/phase2-village-npc-roster/`（本证据）。
- 删除：无业务资源删除。

## 8. 清理

- 已 `git restore` 全量 PlayMode 期间被采集用例重写的已提交证据（`docs/evidence/phase1-camera-system`、`phase2-npc-runtime-navigation/defect-fix/**`、`phase2-observer-camera-collision-fix/building-lift/**`）与构建自动改写的 `Assets/_Project/Settings/Rendering/Hearthvale-URP.asset`。
- 无残留 `InitTestScene*`；`Builds/` 为 Git 忽略。`TMP Settings.asset` 的 fallback 追加属本 Change 合法改动，保留。

## 9. 风险 / 未决

- 6.2 人工 Play Mode 视觉/交互验收已于 2026-12-26 由老大通过（见 §10）；无人工截图，验收为人工 Game View 观察。
- 全量 PlayMode 的相机/输入用例存在既有偶发（非本 Change），已附基线复现证据，未放宽断言。
- 静态居民无碰撞/不参与模拟（按批准范围"只摆放不接行为"），窗口 11 接行为时再升级为完整 agent。
- 若后续人工验收要求调整外观/朝向/配色，可按 `CHARACTER_AND_PREFABS.md` 替代清单替换并记录。

## 10. 人工验收记录（2026-12-26）

- 结论：**人工 Game View 验收通过**（老大 2026-12-26 确认）。
- 观察项：五名 NPC 外观/站位正确；中文 NPC 面板默认可见且“村民”按钮可切换；统一 NEEDS（FATIGUE/SOCIAL）与 ACTIVITY 显示正确（米拉真实值、四名静态居民初值+STATIC）；头像正常；对话按钮禁用且点击无副作用；对话历史空状态“暂无对话记录”；旧 `NpcNavigationPanel` 玩家不可见；中文字体渲染正常无缺字。
- 证据口径：**无人工截图，验收为人工 Game View 观察**；不使用自动头像/截图冒充人工验收证据（自动头像仅作机器生成参考，已标注非人工验收）。


## 附：范围修订 D11 — 观察模式一次性相机对焦（2026-12-26，工作区，未提交）

本 Change 在工作区重开，新增“观察模式点击 NPC 头像/条目一次性对焦”能力（不新建 Change）：
- 纯数学 `ObserverCameraMath.TryCreateFocusPose`（NPC 位置 + 居民目标高度为 Pivot，复用 Resident yaw/pitch/distance，地图边界 clamp X/Z）。
- `CameraRigController.TryFocusObserver`（仅 StableObserver；复用 `ResolveObserverPivot` 与最终位置碰撞校验/抬升，安全失败保持最后安全位姿）与 `CameraSystemController.TryRequestObserverFocus(Vector3, out reason)`（显式命令，成功更新最后观察位姿；不反向依赖 NPC）。
- `NpcRosterView` 点击条目在 Observer Stable 调用对焦，Resident/过渡忽略，小字 `FocusNote` 显示状态/失败原因；installer 接线 `cameraSystem`/`focusStatusText`；`Village.unity` 仅最小新增 FocusNote 并接线。
- 测试（以 CLI 为准）：全量 EditMode 240/214/0/26、全量 PlayMode（v2）84/83/0/1 全绿；前期 MCP 后台两条相机越障失败在 CLI 下均通过、首跑唯一失败为既有输入偶发，隔离 1/1、v2 全绿）——本 Change 引起失败 = 0；退出 Play Mode NRE 在全新 Editor 未跑测试、手动进出 Play Mode 未复现（Editor-only Test Framework 残留，非项目代码）。
- 详见 `docs/evidence/phase2-village-npc-roster/OBSERVER_FOCUS_REVISION.md`。
- 人工验收：老大 2026-12-26 在 Unity Game View 复验通过（一次性对焦、视角同 Resident、不跟随、不穿模、Resident 不切、退出再进恢复；**无人工截图，为人工 Game View 观察**）；tasks 7.8 已勾选。本报告不含自动截图冒充人工验收。
