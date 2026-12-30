# Proposal

## Why

`phase3-llm-provider-dialogue` 已打通纯 C# Mock Provider、异步调度、结构化校验和每 NPC 内存历史，但玩家只能点四个固定按钮，`intent` 由按钮写死；历史只显示最近 3 个位置，没有完整历史入口；无论玩家站在哪里都能隔着整个村庄点对话，与“玩家靠近居民才能自然交谈”的 MVP 体验不符。本轮在不接入真实 Provider、记忆或委托的前提下，把对话入口升级为“居民模式下自由输入 + 靠近才能对话 + 可查看完整内存历史”的最小可玩闭环。

## What Changes

- **自由输入与模型判定意图**：在 `NpcRosterPanel` 增加中文 TMP InputField（支持中文输入法）+ 发送按钮/回车提交；保留现有“打招呼/闲聊/询问/告别”四按钮作为快捷短语（点击直接发送固定台词并附快捷选项提示）。玩家输入先经 Trim、非空、≤100 个 Unicode 文本元素、拒绝控制字符校验；非法输入显示可见原因且不提交。Provider 请求契约改为携带玩家自由文本与可选快捷选项提示，`intent`（continue/leave）由模型决定；Mock 按输入文本确定性规则判定（含告别词→leave，其余→continue），仍原样标注 `MOCK`。
- **历史按钮与独立历史面板**：NPC 面板增加中文“历史”按钮，打开新的独立 UGUI 历史面板（背景 + ScrollRect 滚动内容 + TMP 文本 + 关闭按钮），显示当前选中 NPC 的完整内存历史；每 NPC 历史上限由 64 提高到 128。历史面板打开时新消息到达会刷新；切换 NPC 时跟随当前选中；鼠标位于历史面板上时滚轮/右键旋转不得驱动观察相机（复用现有 UI 指针屏蔽规则并补测试）。主面板历史区保持最近 3 个显示位置 + “… 更早 N 条”，稳定帧不重复格式化。
- **靠近才能对话 + 模式限制（仅居民模式）**：只有居民模式且玩家控制可用才能发起对话；观察模式稳定态与过渡期对话按钮/输入框/发送按钮禁用，观察稳定态输入框占位符显示“观察模式不能对话”，过渡期与控制不可用同样经占位符显示可见原因（不写入状态行）；点头像仅展开/对焦；NPC 不会主动向玩家发起对话。居民模式下点击对话或发送时，若玩家与目标 NPC 平面距离 ≤ 交谈距离（默认 2.5 m，可配置）立即提交；否则玩家角色经 `NavMesh.CalculatePath` + 现有站立/段校验选择有效停靠点，由 `CharacterController` 自动走近（不传送、不穿模、受 WorldClock 暂停/倍率约束），到达交谈距离后再提交对话请求。自动接近期间手动移动输入、切换观察模式、切换选中 NPC 或新的对话请求即中断并显示原因；到达后目标 NPC 已走远最多重算一次，仍不在交谈距离、不可达、被阻挡或超时则可见失败并恢复玩家控制，不无限重试。
- **Unity 接线与策略**：通过 Unity Editor/MCP 修改正式 `Village.unity`：在现有 `NpcRosterPanel` 下增加输入框/发送/历史按钮/状态行，新增独立历史面板对象，并在 `Village/Player` 挂接自动接近控制器；`RuntimeScenePolicy` 精确登记新运行时组件与新标准 UI 类型；保留现有 GUID、对象与 `.meta`。输入框获得焦点时同时抑制玩家 Gameplay 输入与观察相机输入，避免键入 WASD 驱动角色。
- **明确不做**：真实 Provider/网络/API Key、NPC↔NPC 对话与会话模型、记忆/RAG/反思、好感度、委托/动作执行、存档/持久化、自由镜头/HUD 重做、Behavior Tree、语音、NPC 主动发起对话、新导航烘焙或锚点调整、新第三方依赖。

## Capabilities

### New Capabilities

- `dialogue-approach`: 居民模式且玩家控制可用时的“靠近才能对话”行为：距离阈值、停靠点选取、自动接近状态机、暂停/倍率、中断、目标移动后最多一次重算、不可达/阻挡/超时失败与恢复控制。

### Modified Capabilities

- `llm-dialogue-provider`: Provider 请求契约改为携带玩家自由文本与可选快捷选项提示，`intent` 由模型判定，Mock 按文本确定性规则返回意图；新增玩家自由输入校验；每 NPC 历史上限提高并记录玩家消息来源（快捷短语/自由输入）。
- `village-npc-roster-ui`: NPC 面板增加中文自由输入框、发送方式、历史按钮与独立历史面板、观察模式禁用原因与可见的输入/接近状态；主面板历史区保留最近 3 个位置 + “更早 N 条”。
- `player-controller`: 玩家控制权新增“受控自动接近”模式，仍由 `PlayerController`/`PlayerMotor` 唯一驱动 `CharacterController`，手动输入/切模式即取消并恢复输入权威。

## Impact

- 代码与程序集：修改 `Hearthvale.LLM`（请求契约、Mock 规则、玩家输入校验、历史上限/来源）、`Hearthvale.Presentation`（`NpcDialoguePanelController`、`NpcRosterView` 只读接口、`PlayerController`、`PlayerInputReader`、`RuntimeScenePolicy`，新增自动接近控制器与纯 C# 接近状态机）；不新增程序集或第三方包。`Hearthvale.Presentation` 仍单向依赖 `Hearthvale.LLM`；核心规则保持纯 C#、可 EditMode 测试。
- 场景与 UI：仅 Apply 获批后通过 Unity Editor/MCP 修改正式 `Village.unity` 的现有 `NpcRosterPanel`、新增 `Village/DebugCanvas/NpcDialogueHistoryPanel` 与 `Village/Player` 上的自动接近控制器；复用现有 Noto Sans SC 动态 TMP 字体与 UGUI，不新增 Prefab、字体、头像或第三方资源。保留场景 GUID 与现有对象引用；回滚时移除新增 UI 对象/组件/绑定并恢复 `RuntimeScenePolicy`、`PlayerController` 与对话控制器旧行为即可。
- 依赖与兼容性：不新增包、SDK、原生库或 API Key；使用 Unity 2022.3 既有 UGUI `TMP_InputField`、`ScrollRect`、`RectMask2D`、`ContentSizeFitter`（不使用布局组，全部手摆 RectTransform）与 AI Navigation `1.1.7` 的 `NavMesh.CalculatePath`。Input System only（`activeInputHandler: 1`）下 TMP 3.0.7 输入框走 `BaseInput` → legacy `Input`，可能直接抛 `InvalidOperationException` 且中文 IME 组合可能不可用：Apply 首步先做 Editor Play Mode 最小 `TMP_InputField` 门，场景接线后再做 Windows Development Build 真实 `InputRow` 实测，任一失败立即停止报告，不悄悄退化为仅英文、不切输入后端、不加依赖。
- 数据与存档：历史仍只在当前面板运行实例内存中，上限由 64 提高到 128，场景重载清空；无数据库、存档格式或迁移。自动接近只移动玩家实体，不改变 NPC 权威状态、WorldClock 或存档。
- 架构：自动接近复用现有 `NpcNavigationSpaceValidator` 站立/段校验与 `PlayerMotor` 子步移动；`PlayerController` 保持玩家输入与位移权威；不修改 `WorldClock`、`WorldRuntimeSession`、NPC Needs/Utility/日程/导航、相机模式状态机、锚点或 NavMesh。
