# Proposal

## Why

Phase 2 已有可运行的权威时间、首名 NPC、地点注册与室外导航，但米拉仍只能通过开发调试按钮移动，玩家在正常游玩中看不到任何自主日常节奏。本 Change 在不引入 Needs、Utility AI 或 Behavior Tree 的前提下，交付一个最小、确定性、可观察的单 NPC 日程闭环，为后续自主行为框架提供第一个真实驱动来源。

## What Changes

- 新增米拉的确定性日常日程：08:00–17:00 意图为在 `anchor.farm.field_work` 工作停留；17:00 意图为移动到 `anchor.farm.house_entrance` 并停留过夜；次日 08:00 意图为移动回 `anchor.farm.field_work`，形成全天循环。
- 新增纯 C# 日程决策层：输入仅为权威时间快照中的日/小时（或等价时段输入），输出当前意图（停留当前工作点、移动到指定锚点、原地停留）；不引用 Unity、导航运行时、场景对象或 NPC 可变状态。
- 新增最小 Presentation 驱动组件：只在日程意图变化时调用现有 NPC 导航命令；导航失败后停在原地并保留可读失败原因，直到下一个日程边界才重新尝试，不每帧重试、不无限重算、不直接写 Transform。
- 新增小型 ScriptableObject 日程配置，保存时段边界与锚点 ID；米拉配置放在 `Assets/_Project/Configs/Npcs/`。启动时校验配置非空、时段合法、单调不重叠、锚点存在；非法配置可见失败，不静默回退。
- 复用唯一 `WorldRuntimeSession` / `WorldClock`：通过 `GameHourChanged` 或权威快照比较检测日程变化；不创建第二时钟，不修改 `WorldClock`、`WorldRuntimeSession`、`PlayerController`、Camera 或现有导航核心契约；时间边界回调内不调用暂停、倍率或推进命令。
- 扩展现有 NPC Navigation 调试区，增加只读 ROUTINE 状态行，显示当前时段、意图、目标锚点和最近一次日程驱动失败原因；沿用现有有界刷新，不新增每帧字符串分配。
- 将新增运行时组件登记到 `RuntimeScenePolicy` 的精确路径；组件放在 `Village/Npcs/FarmerMira` 节点，不新增第二 NPC、不修改建筑、锚点坐标、NavMesh 烘焙源、碰撞或第三方资源。
- 增加 EditMode 纯 C# 日程测试与正式 Village PlayMode 集成测试；PlayMode 在 10x 下从 08:00 运行到 17:00，验证不点击任何调试按钮即可自动到达住宅入口，并覆盖失败路径与次日回工作点。

明确不做：Needs 数值、Utility 评分框架、Behavior Tree 库、LLM、对话、委托、经济、存档、进屋隐藏/碰撞关闭/抽象室内、酒馆活动、其余四名 NPC、新动画资源、NavMesh 重烘焙、场景重排。

## Capabilities

### New Capabilities

- `npc-daily-routine`: 定义单 NPC 确定性日常日程、配置校验、意图选择、权威时间驱动、导航失败重试边界和玩家可见的作息循环。

### Modified Capabilities

- `runtime-debug-ui`: NPC Navigation 开发调试区增加只读 ROUTINE 状态行，并保持有界刷新与真实状态来源。
- `village-greybox`: 正式 Village 的精确运行时组件清单纳入唯一日程驱动组件，并继续拒绝未批准运行时系统。

## Impact

- 代码：`Hearthvale.Agents` 新增纯 C# 日程类型；`Hearthvale.Presentation` 新增最小驱动组件并扩展现有 NPC 调试视图与 `RuntimeScenePolicy`。不修改 Core/World/Player/Camera/导航位移权威。
- 资源：新增米拉日程 ScriptableObject 及 `.meta`，配置路径为 `Assets/_Project/Configs/Npcs/`；正式 Village 需在既有 `Village/Npcs/FarmerMira` 节点挂载驱动组件并绑定配置与导航运行时。
- 测试：新增/扩展 EditMode 纯日程、配置资产、场景策略与调试 UI 测试；新增 PlayMode 正式 Village 10x 日程验收测试。
- 依赖与兼容：不新增第三方依赖，不改存档格式，不改 NavMesh 数据。回滚可移除新增类型、配置、场景组件引用和测试，不影响既有 NPC 导航能力。
