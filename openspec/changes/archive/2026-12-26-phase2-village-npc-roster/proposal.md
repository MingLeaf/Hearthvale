# Proposal

## Why

Village 目前只有米拉一名可观察 NPC，玩家无法看到 GDD 要求的五人村庄人口，也没有面向玩家的中文 NPC 面板来查看身份、位置、需求与活动。当前 Debug 面板直接暴露给玩家且依赖默认拉丁字体，无法作为正式玩家界面。

本 Change 一次性接入四名只展示不行动的新 NPC，提供室外酒馆驻留锚点、五人中文 NPC 面板与头像，并将旧开发调试面板对玩家隐藏，使村庄人口与玩家查看体验先形成可验证的静态基线，为后续行为、对话与存档保留清晰边界。

## What Changes

- 扩展 `NpcOccupation` 为 `Farmer / Blacksmith / Merchant / TavernKeeper / Woodcutter`，新增四名 NPC 的稳定 `NpcId`、中文显示名、职业与初始室外锚点。四名新 NPC 是轻量静态居民：Prefab 仅含 `Visual`（Animator 循环 Idle）+ `NpcStaticResident`（持 `NpcDefinitionAsset` 与初始疲劳/社交初值），无 `CharacterController`/`NpcMotor`/`NpcRuntimeAgent`/`NpcNavigationRuntime`，不注册进 `NpcSimulationCoordinator`，不接 Needs/Utility/日程/占座/移动，位置不随时间变化；窗口 11 接行为时再升级为完整 agent。
- 从 Quaternius Ultimate Animated Character Pack 新增导入四个与现有 `Worker_Male/Female` 区分明显的 FBX，逐个建立独立 Generic Avatar、Idle 动画、项目自有 URP Lit 材质、静态居民 Prefab 与含初始疲劳/社交字段的 `NpcDefinitionAsset`；不假设跨骨架 retarget。
- 在正式场景新增两个仅 Transform 的室外锚点：`anchor.tavern.keeper_post`（酒馆老板上班位）与 `anchor.tavern.keeper_door`（住处门口），使批准锚点总数由 19 增至 21；更新 Location Registry、Village Navigation Validator、Village Art Validator、相关 EditMode/PlayMode 断言与调试路线列表。
- 新增玩家可见的 UGUI + TMP 中文 NPC 面板（默认可见，提供中文“村民”按钮切换显隐）：五个 NPC 各一个模型渲染头像与中文名/职业；点击头像或条目展开详情，显示身份、位置、状态、统一 NEEDS 两栏（FATIGUE / SOCIAL，0–100，两位小数）、ACTIVITY（米拉真实活动/阶段/目标；其余四人 IDLE/NOT ACTIVE 且标注 STATIC）、中文对话选项按钮与只读对话历史空状态。米拉 NEEDS 读取真实 `NpcRoutineDriver`；四名静态居民显示配置初始疲劳/社交值（默认 10.00 / 60.00）并明确标注 STATIC（不随时间变化、非模拟值），不使用 N/A/--。面板数据只读 Coordinator/Driver/NavigationRuntime 与 `NpcStaticResident`，不新增可变业务状态源。
- 引入 Noto Sans SC Regular（SIL OFL 1.1）字体文件、OFL 许可证文本与 TMP 3.0.7 动态 SDF 字体资产，赋给 NPC 面板并可作为 fallback。
- 将旧 `NpcNavigationPanel` 对玩家隐藏（建议 CanvasGroup alpha=0、interactable=false、blocksRaycasts=false，保持 GameObject 激活以不破坏现有 PlayMode 测试），并记录后续设置页迁移方向。
- 不实现：LLM、真实对话/对话行为、四名新 NPC 的行为、存档、设置页、玩家 HUD 重做、经济/委托、新活动类型、NavMesh 重烘焙（除非锚点导致必须且先报告）。

- 范围修订（D11）：在观察模式（仅 `CameraMode.Observer` 且 `Phase==StableObserver`）下点击 NPC 头像或条目时，将观察相机一次性对焦到该 NPC（Pivot = 该 NPC 世界位置 + 居民相机目标高度，复用现有 `CameraSystemConfig`/`CameraRigController` 的 resident yaw/pitch/distance/targetHeight，不新造参数）；只对焦一次、不跟随（米拉移动后镜头不动）；对焦位姿经现有观察安全求解（地图边界 clamp、碰撞/抬升/最终路径验证，无安全解保持最后安全位姿并在面板小字可见失败原因）；Resident 点头像只展开详情不动相机、观察进入/返回过渡期间点击忽略；聚焦后成为“最后观察位姿”，退出观察再进入恢复它（D-026 语义）。纯数学位姿计算放 `ObserverCameraMath`，经 `TryRequestObserverFocus(Vector3 worldPoint, out reason)` 显式命令接线，相机系统不反向依赖 NPC 领域。

## Capabilities

### New Capabilities

- `village-npc-roster-ui`: 玩家可见的中文 NPC 面板、头像、统一需求/活动只读展示、对话选项占位与只读对话历史空状态。

### Modified Capabilities

- `npc-runtime-navigation`: 五名 NPC 的稳定身份、米拉唯一模拟 agent 与四名轻量静态居民、19→21 锚点清单、地点注册与室外覆盖、Validator 与路线断言。
- `runtime-debug-ui`: 旧 NpcNavigationPanel 对玩家隐藏但保持开发可用/测试兼容；补充其开发专用状态说明。
- `village-greybox`: 正式场景允许五名 NPC（一名农夫 + 四名静态 NPC）、21 个 Transform 锚点与新 NPC 面板子树，禁止项仍排除未批准运行时系统。

## Impact

- 代码：`Hearthvale.Agents`（`NpcOccupation` 扩展与身份校验）、`Hearthvale.Presentation`（NPC 面板视图、轻量静态居民的 `NpcStaticResident` 与动画/暂停处理、面板数据只读适配、旧面板 CanvasGroup 隐藏）、Editor（安装器、Validator、头像渲染工具）。
- 资源：四个新角色 FBX（及各自 .meta）、材质、Idle 动画与 Animator、四个静态居民 Prefab、四个含初始疲劳/社交的 `NpcDefinitionAsset`、两个 Transform 锚点、Noto Sans SC 字体/OFL/TMP 动态 SDF 资产、五张头像 PNG；更新 `docs/THIRD_PARTY_ASSETS.md` 记录新增模型、字体许可、头像生成与文件校验信息。
- 场景：仅通过 Editor 工具修改正式 Village 的 NPC、锚点与 DebugCanvas 子层级；保留场景 GUID、作者布局、碰撞与 NavMesh 数据；不改 NavMesh 除非锚点验证证明必须并先报告。
- 测试：EditMode 覆盖身份/枚举/21 锚点/资源契约/静态居民合同/面板模型；PlayMode 覆盖五名 NPC 存在（1 名模拟 + 4 名静态）、静态居民无行为/无碰撞/位置不随时间变化、`Animator.speed` 随暂停 0/1、NEEDS 初始值+STATIC、米拉现有行为不回归、旧面板隐藏与现有按钮测试仍通过、中文文本渲染。
- 依赖与持久化：不新增第三方 Unity 包；字体仅为静态资源入库。无存档格式变化；无 LLM、无网络。回滚可移除四名静态居民/锚点/面板/字体并恢复 19 锚点断言，不影响米拉与现有导航。


## Scope Revision — D11：观察模式一次性对焦（2026-12-26）

- **新增能力（增量，不新建 Change）**：观察模式点击 NPC 条目/头像，把观察相机一次性对焦到该 NPC；取景复用 Resident 相机的 yaw/俯仰/距离/目标高度参数，不新增相机模式状态机分支。
- **触发条件**：仅当 `CurrentMode==Observer` 且 `Phase==StableObserver`；`Resident` 点击只展开详情、不动相机；进入/返回观察过渡期间点击忽略。
- **一次性语义**：对焦把点击时刻的 NPC 世界位置（+ 居民目标高度）作为观察 Pivot，只生效一次、不跟随目标；目标此后移动镜头保持不动。
- **安全求解**：Pivot 经地图边界 clamp；对焦位姿复用现有观察碰撞/抬升/最终路径验证；不存在安全解时保持最后安全位姿并在面板小字/详情显示失败原因；全程使用 unscaled 时间，不触碰 `WorldClock`、Resident 相机、玩家或 NPC 行为。
- **恢复语义**：聚焦后该位姿成为“最后观察位姿”，退出观察再进入时恢复它（与 D-026 一致）。
- **依赖方向**：纯数学位姿计算放 `ObserverCameraMath`（EditMode 可测）；相机系统只接收世界坐标/高度（`TryRequestObserverFocus(Vector3 worldPoint, out reason)`），不反向依赖 NPC 领域；`NpcRosterView` 在选中/点击时调用该显式命令。
- **不变项**：不实现 LLM、真实对话/对话行为、四名新 NPC 的行为、存档、设置页、玩家 HUD 重做、经济/委托、新活动类型；不重烘焙 NavMesh；旧 `NpcNavigationPanel` 保持 CanvasGroup 隐藏与 `RuntimeDebugUI` 保留。
