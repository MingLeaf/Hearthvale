# Design

## Context

本设计基于 `main @ 9622604`（`phase3-llm-provider-dialogue` 收尾提交、工作树干净、无活跃 Change）。当前事实：

- `Hearthvale.LLM` 是 `noEngineReferences` 纯 C# 程序集（仅依赖 `Hearthvale.Core`），已实现 `ILLMProvider`、`MockLLMProvider`、`DialogueRuntime`、`DialogueConversationStore`、`LLMDialogueScheduler`、`DialogueResponseValidator` 与 `LLMDialogueOptions`；`Hearthvale.Presentation` 单向引用它。
- `LLMProviderRequest` 当前携带 `DialogueOption Option`（`Greeting | SmallTalk | Inquire | Farewell`）、`PlayerUtterance`、`Attempt`、`ValidationFeedbackCode`；`DialogueSourceKind` 只有 `FixedOption | MockProvider | ExternalProvider | System`；`LLMDialogueOptions.MaxHistoryEntriesPerNpc = 64`、`MaxVisibleHistoryEntries = 3`。`MockLLMProvider` 按固定选项模板返回，`continue`/`leave` 由选项写死。
- `NpcDialoguePanelController`（位于 `Village/DebugCanvas/NpcRosterPanel`，`[DefaultExecutionOrder(130)]`）在 `OnEnable` 创建 `DialogueRuntime(new MockLLMProvider())`，只绑定 `rosterView`、`worldRuntime`、`historyText` 与 `dialogueButtons[4]`；`RebuildHistory` 只显示最近 3 个位置加“… 更早 N 条”。`NpcRosterView` 负责名册/详情/观察对焦，`TryGetIdentity` 为 `internal`，`TryGetWorldPosition` 为 `private`。
- `PlayerController`（`[DefaultExecutionOrder(100)]`）是玩家位移唯一权威：`Update` 用 `WorldRuntimeSession.LastSimulationDeltaSeconds` 与 `SimulationFrameIndex` 解析模拟步长，`SetControlEnabled(bool)` 开关输入并停水平速度，随后 `PlayerMotor.Tick(deltaTime)` + `PlayerAnimationDriver.Tick(...)`；`Update` 在 `deltaTime <= 0` 或 `!_controlEnabled` 时提前 return（暂停中不会采样 `ReadIntent()`）。`PlayerMovementConfig.WalkSpeed = 2.1`、`SprintSpeed = 4.8`。`PlayerInputReader` 只按 `_inputEnableRequested`/应用焦点开关 Gameplay Map（`UpdateMapState` 仅在 `SetInputEnabled`/`OnEnable`/`OnApplicationFocus` 调用），**没有文本焦点抑制**；`CameraInputReader` 已有 `IsTextInputFocused()`、`IsPointerOverUi()` 与 `SetExternalTextSuppression(bool)`。
- `CameraSystemController` 暴露 `CurrentMode`、`Phase`、`IsTransitioning`、`StateChanged`、`RequestToggle()`（切换观察时调用 `playerController.SetControlEnabled(false)`）、`TryRequestObserverFocus`。
- `NpcNavigationSpaceValidator` 是纯 C# 类（非 MonoBehaviour，内部 `new`，测试可注入），提供 `TryEvaluateStanding(Vector3, NpcNavigationConfig, out StandingCheckResult)` 与 `TryCheckSegment(Vector3, Vector3, out NpcNavigationFailure)`；`NpcNavigationConfig` 是 ScriptableObject（`NpcSimulationCoordinator.NavigationConfig` 或资产引用）；`NpcSimulationPolicy` 提供 `WalkableAreaMask = 1`、`NavMeshSampleDistanceMeters = 0.30`、`StuckWindowSimulationSeconds = 1.0`、`StuckProgressRatioThreshold = 0.1`、`MaxAutomaticReplansPerCommand = 1`；`NpcSimulationCoordinator` 持有 `PrimaryAgent` 与 `Agents`。
- `RuntimeScenePolicy` 使用精确路径白名单（`CustomRuntimePaths`）与 `StandardUiTypes`（当前仅 `RectTransform`、`Canvas`、`CanvasRenderer`、`CanvasScaler`、`GraphicRaycaster`、`Image`、`Button`、`TextMeshProUGUI`、`EventSystem`、`InputSystemUIInputModule`），标准 UI 还必须在 `Village/DebugCanvas` 或 `Village/EventSystem` 子树内。
- Unity `2022.3.62f3c1`，Input System only（`activeInputHandler: 1`，由 `ProjectFoundationSettingsTests.ActiveInputHandlerIsInputSystemOnly` 断言 `== 1`），TextMeshPro `3.0.7`，AI Navigation `1.1.7`，Noto Sans SC 动态 TMP fallback 字体已存在；场景 GUID 与既有对象引用必须保留。
- **TMP InputField 输入风险事实**：TMP 3.0.7 的 `TMP_InputField.compositionString`/`imeCompositionMode` 读取 `currentInputModule.input`；Input System `1.14.2` 的 `InputSystemUIInputModule` 未设置 `inputOverride`（`BaseInputOverride` 未被引用），回落到 `BaseInput` → legacy `UnityEngine.Input`；在 Input System only 下不仅 IME 组合可能不可用，选中输入框本身就可能抛 `InvalidOperationException`。这决定 D1 的输入实现与 Migration 的 Editor/Windows 双门验证。

需求见 `proposal.md` 与四份 Delta Specs（`dialogue-approach`、`llm-dialogue-provider`、`village-npc-roster-ui`、`player-controller`）；本设计只说明如何满足它们。

## Goals / Non-Goals

**Goals:**

- 在 `NpcRosterPanel` 内以最小改动增加中文自由输入（TMP InputField + 回车/发送按钮）、历史按钮与独立历史面板，同时保留四个快捷短语按钮。
- 将 Provider 请求契约改为“本次玩家发言 + 可选快捷选项提示”，让 `intent` 只来自模型结构化响应；Mock 按文本确定性规则返回意图并继续明确标注 `MOCK`。
- 以纯 C# 校验器、状态机与停靠点数学承载可 EditMode 测试的规则；以薄 MonoBehaviour 适配器完成 Unity 输入、导航与 UI 接线。
- 实现居民模式“靠近才能对话”：已近距离立即提交；超出距离经 `NavMesh.CalculatePath` + 既有站立/段校验选有效停靠点，由 `PlayerController`/`PlayerMotor` 驱动 `CharacterController` 自动走近；可中断、有界失败、最多一次重算、遵守 WorldClock 暂停/倍率。
- 保持稳定帧零 Provider 调用、零每帧寻路、零重复格式化/布局；不触碰 NPC 权威状态、相机状态机、WorldClock 与既有导航契约。

**Non-Goals:**

- 不接入真实 Provider、网络、API Key、模型配置或 Embedding；不建立记忆/RAG/反思/好感度；不做 NPC↔NPC 对话或会话模型。
- 不做委托/动作执行、存档/持久化、Behavior Tree、语音、NPC 主动发起对话、取消按钮、自由镜头或 HUD 重做。
- 不新增 Prefab、字体、头像、第三方包、程序集、NavMesh 烘焙、锚点或 `RuntimeScenePolicy` 之外的新场景策略机制。
- 不修改 `WorldClock`、`WorldRuntimeSession`、`NpcSimulationCoordinator`/`NpcRoutineDriver`/`NpcNavigationRuntime`/`NpcMotor`、相机模式状态机或既有 `CameraInputReader` 规则（除非复用现有 UI 指针屏蔽时测试暴露具体缺口，且只做最小修正）。

## Decisions

### D1. 输入与发送交互：面板内最小扩展，快捷短语直接发送

- `NpcRosterPanel` 右列新增 `InputRow`（`TMP_InputField` + 发送按钮 + “历史”按钮）与独立 `DialogueStatus` 状态行；保留 `Dialogue0..3` 四个快捷短语按钮与既有 `History` 文本区。布局上允许把面板高度由 520 调整到约 560 并把 `FocusNote` 下移，仍保持 760 宽与现有 5 行名册不变。
- `TMP_InputField` 采用单行、`richText = false`、使用既有 Noto Sans SC 动态 fallback 字体，**不设置 `characterLimit`**——避免把超长输入静默截断成“合法”文本；超长由校验器拒绝并提示。`onSubmit`（回车）与发送按钮都走同一提交入口；输入框为空或纯空白时按校验失败提示，不提交。
- 快捷短语按钮保持“点击即发送”：直接发送固定台词并附对应 `QuickOptionHint`，**不覆盖输入框正在编辑的文本**。理由：保留既有单击快捷语义与旧测试的“按钮→回复”路径；若改为“填入输入框”会破坏正在输入的内容并多一步操作。固定台词沿用 `DialogueOptionPrompts`：`你好，{name}。`、`今天过得怎么样？`、`最近有什么需要帮忙的吗？`、`我先走了，回头见。`。
- 玩家输入校验由 `Hearthvale.LLM` 新增纯 C# `DialoguePlayerInputValidator` 承担，返回 `{IsValid, NormalizedText, ErrorCode}`：`Trim` → 非空 → 以 `StringInfo`/`TextElementEnumerator` 计数的 Unicode 文本元素数 ≤ `100` → 拒绝控制字符（C0 `U+0000–U+001F` 含换行/制表/回车、DEL `U+007F`、C1 `U+0080–U+009F`）。快捷短语固定台词同样经该校验。校验失败时状态行显示中文原因、保留输入文本、不提交、不写历史、不创建 pending、不递增修订；合法时以 Trim 后文本提交，输入框在真正提交成功后清空（立即提交或到达后提交）。
- 状态行 `DialogueStatus` 独立于 `historyText`，仅用于显示校验失败、正在接近、取消与失败原因（**不显示观察模式/过渡/控制不可用原因**，避免长文案换行压到 `History`）；观察/过渡/控制不可用原因经输入框 placeholder 显示（观察稳定态“观察模式不能对话”、过渡“相机切换中，暂时不能对话”、控制不可用“玩家控制当前不可用”）；禁用时若输入框有未提交草稿则暂存、恢复可交互时还原；`DialogueStatus` 关闭自动换行，保持单行 360×18（最长校验文案实测 349.4 px 不换行）。只在状态变化时改写文本，稳定帧不重复赋值。
- 输入框焦点抑制必须**同时**覆盖玩家与相机：`PlayerInputReader` 参照 `CameraInputReader` 的 `IsTextInputFocused()` 检测 `EventSystem.current.currentSelectedGameObject` 上的 `TMP_InputField`/`InputField`，并新增 `SetExternalTextSuppression(bool)` 供测试注入；被抑制时关闭 Gameplay Map、`ReadIntent()` 返回零向量；失焦后按当前设备状态重新建立意图，不重放聚焦期间的按键。这样在输入框里键入 WASD/Shift 既不会驱动玩家，也不会被误判为“手动移动输入”而取消自动接近。

### D2. Provider 请求契约变更、意图规则与历史上限

- `LLMProviderRequest` 改为：`Profile`、`PlayerUtterance`（本次发言权威文本）、`DialogueOption? QuickOptionHint`（可空提示，仅上下文）、`Attempt`、`ValidationFeedbackCode`；移除会强制语义的 `DialogueOption Option`。请求仍不含 `NpcId`、历史、记忆、好感度、位置或世界快照。
- `ScheduledDialogueRequest.Option` 与 `DialoguePendingInfo.Option` 同步改为可空 `DialogueOption? OptionHint`；`DialogueSourceKind` 追加 `FreeText`（新枚举值放末尾，不改既有值），玩家消息按来源记录为 `FixedOption` 或 `FreeText`，NPC/系统消息来源不变。
- `DialogueRuntime` 新增 `SubmitUtterance(string npcId, LLMNpcProfile profile, string playerUtterance, DialogueOption? quickOptionHint, DialogueSourceKind sourceKind, WorldTimeSnapshot timestamp)`；既有 `SubmitOption` 保留为薄封装：映射固定台词与提示、以 `FixedOption` 调用 `SubmitUtterance`。`GetConversation(npcId).Messages` 已返回完整有界历史，供历史面板读取。
- `LLMDialogueOptions.MaxHistoryEntriesPerNpc` 由 `64` 提高到 `128`；`MaxVisibleHistoryEntries` 保持 `3`。其余调度与校验契约不变：并发 2、排队 8、5 秒总超时（含排队与一次修复）、每帧最多排空 4、FIFO、latest-wins、首个终态获胜、Dispose 幂等、原始 4096 上限、1–200 文本元素、括号/星号/控制字符拒绝、最近 3 条同 NPC 重复检测、仅解析/校验错误可修复一次。
- 默认 `MockLLMProvider` 的确定性意图规则：对 Trim 后的 `PlayerUtterance` 做 `OrdinalIgnoreCase` 子串检查，包含批准告别词集合 `{再见, 拜拜, 告辞, 回头见, 先走了, 下次见, 晚安}` 任一 → `leave`，否则 → `continue`。`QuickOptionHint` 不参与意图判定（“告别”提示 + 不含告别词文本仍返回 `continue`）；告别快捷台词含“先走了/回头见”自然得到 `leave`。
- Mock 模板：**只按解析后的意图选模板，不按 `QuickOptionHint` 选模板**；按 `(显示名, 职业, 意图)` 维护实例内循环计数，`continue` 与 `leave` 各 4 条确定性中文变体（不承诺委托/行动/世界状态变化，模板只引用显示名与职业）。因此“告别提示 + 不含告别词文本”解析为 `continue` 时只会得到 `continue` 模板，不会返回告别式模板。结果继续暴露 `ProviderId = "MockLLMProvider"` 与 `LLMProviderKind.Mock`，UI 原样标注 `MOCK · MockLLMProvider · 意图：继续/离开`。测试脚本注入（门控/延迟、异常、非法载荷、合法载荷、耗尽失败）与协作取消契约保持。
- 失败记录与提示文案从“再次点击对话选项重试”改为“可再次点击快捷短语或发送消息重试”，其余失败分类与“不伪装成功、不追加伪造 NPC 台词”保持不变。

### D3. 历史按钮与独立历史面板结构、滚轮屏蔽与稳定帧

- 新增独立 UGUI 对象 `Village/DebugCanvas/NpcDialogueHistoryPanel`（与 `NpcRosterPanel` 同级，默认 `SetActive(false)`），结构：
  - 根 `RectTransform`；子 `Background`（`Image`，`raycastTarget = true`，半透明深色背景）；
  - `Title`（`TextMeshProUGUI`，显示 `{NPC 名} · 对话历史（N 条）`）；
  - `CloseButton`（`Button` + `Image` + 子 TMP 文本“关闭”）；
  - `ScrollArea`（`ScrollRect`：`horizontal = false`、`vertical = true`、`movementType = Clamped`、`scrollSensitivity ≈ 30`）；
  - `Viewport`（`RectMask2D` + `Image`，`raycastTarget = true`，作为 `ScrollRect.viewport`）；
  - `Content`（`TextMeshProUGUI` 自身作为滚动内容，锚定顶部拉伸、pivot `(0.5, 1)`，加 `ContentSizeFitter`（`verticalFit = PreferredSize`）），作为 `ScrollRect.content`。
  - 所有节点手摆 `RectTransform`（anchors/pivot/sizeDelta/offsets），**不使用 `HorizontalLayoutGroup`、`VerticalLayoutGroup`、`LayoutElement`**；`StandardUiTypes` 只新增 `TMP_InputField`、`ScrollRect`、`RectMask2D`、`ContentSizeFitter` 四个已批准类型。
- 不新增第二个 MonoBehaviour：由现有 `NpcDialoguePanelController` 序列化引用历史面板根、标题、正文、关闭按钮、`ScrollRect`、历史按钮、输入框、发送按钮、状态行、`PlayerController`、`CameraSystemController` 与 `PlayerApproachController`，统一管理生命周期。`OnDisable`/`OnDestroy` 时取消进行中的接近（不再回调已销毁 UI）、清 pending 与待提交文本、清空 `EventSystem` 当前选中（确保输入框失焦）；输入框被禁用或隐藏时同样确保失焦；`Arrived` 回调内只提交对话，不重入 `TryBeginApproach`。理由：历史只是 `DialogueRuntime` 的只读视图，控制器已持有运行时与选中状态；避免新增 `RuntimeScenePolicy` 自定义组件路径与额外事件订阅。
- 行为：点击“历史”按钮打开面板（再次点击不重复创建）；关闭按钮隐藏；打开期间跟随 `rosterView.SelectedIndex` 解析 `NpcId` 并显示该 NPC 完整内存历史（最多 128 条，按时间顺序，含说话者、来源、意图、权威时间、失败分类/原因）；空历史显示“暂无对话记录”；标题含 NPC 名与条数；打开时滚到最新（`verticalNormalizedPosition = 0f`），打开期间有新消息或 pending 变化时刷新并保持/滚到最新；稳定帧仅在 key（`npcId + revision + pendingRequestId + messageCount + isOpen`）变化时重建文本与布局，不做逐帧格式化。
- 主面板历史区保持最近 3 个显示位置（pending 占位占其一）+ “… 更早 N 条”；主面板与历史面板共用同一行格式化器，玩家行区分 `你（快捷短语）>` / `你（自由输入）>`，NPC 行保留 `MOCK · Provider · 意图`，系统行保留失败分类与原因。
- 滚轮/右键屏蔽复用现有规则：`CameraInputReader.ReadObserverInput` 已用 `EventSystem.current.IsPointerOverGameObject()`（`IsPointerOverUi()`）在指针位于 UI 上时把旋转/缩放置零；历史面板的 `Background`、`Viewport`（`Image`）与 `Content` 文本设 `raycastTarget = true`，`ScrollRect` 自身消费滚轮滚动内容。设计不修改相机规则；用 PlayMode 测试在稳定观察模式下验证“鼠标位于历史面板上滚轮滚动内容、右键拖动不改变相机 yaw/distance”。若测试暴露子对象射线未被命中，仅调整历史面板的 `raycastTarget`/遮罩配置，不改 `CameraInputReader` 规则。

### D4. 自动接近：纯 C# 状态机 + 停靠点数学 + 薄适配器

新增三个 `Hearthvale.Presentation` 文件（`Presentation/Player/`，不新建程序集）：

- `DialogueApproachStateMachine`（纯 C#）：状态 `Idle → Approaching → (Replanning) → Arrived | Cancelled | Failed`，记录累计模拟时间、停滞窗口、已重算次数与终止原因；`Tick` 只接受调用方传入的模拟步长与位置/路径状态，不读 `Time.time`、不调 NavMesh。
- `ApproachDockingMath`（纯静态）：XZ 平面距离（忽略高度差）、候选停靠点生成与排序、拐角切换与进展比例计算。
- `PlayerApproachController`（`MonoBehaviour`，挂 `Village/Player`）：接收 `NpcDialoguePanelController` 传入的目标 `Transform`（每步读取其实时位置，不接收 `Vector3` 快照）、调用 `NavMesh.SamplePosition` / `NavMesh.CalculatePath` 与内部 `new NpcNavigationSpaceValidator()`（纯 C#，测试可注入）的 `TryEvaluateStanding/TryCheckSegment`、驱动状态机并暴露事件；自身不写 Transform、不直接驱动 `PlayerMotor`。依赖只需 `PlayerController` 与 `NpcNavigationConfig`（ScriptableObject 资产引用，或经 `NpcSimulationCoordinator.NavigationConfig` 取得），不需要 `WorldBootstrap`/`CameraSystemController`/`NpcSimulationCoordinator` 引用。

可配置默认参数（`PlayerApproachController` 序列化字段并校验，测试可通过既有 `InternalsVisibleTo` 内部 setter 覆盖）：

- `TalkDistanceMeters = 2.5f`（玩家与 NPC 的水平 XZ 距离；忽略高度差，与 `dialogue-approach` 规格一致）。
- `DockingRingRadiusMeters = 1.75f`（= `TalkDistance × 0.7`，保证停靠点在交谈距离内留有余量）；`DockingCandidateCount = 8`（8 个方向均匀采样）。
- `CornerSwitchToleranceMeters = 0.15f`（大于 NPC 的 0.05 m，减少 `CharacterController` 半径 0.32 m 下的拐角抖动）。
- `ApproachTimeoutSimulationSeconds = 30f`。
- 停滞判定复用 `NpcSimulationPolicy.StuckWindowSimulationSeconds`（1.0 模拟秒）与 `StuckProgressRatioThreshold`（0.1）；`MaxReplans = 1`（对齐 `NpcSimulationPolicy.MaxAutomaticReplansPerCommand`）。
- 接近目标速度取 `PlayerMovementConfig.SprintSpeed`（4.8 m/s），不新增配置；理由：`WalkSpeed` 2.1 m/s 与 NPC 步速 2.1 m/s 相同，目标行走时永远追不上。加速/减速与转向复用 `PlayerLocomotionMath.StepHorizontalVelocity`/`RotateTowardsDirection`（`TurnSpeedDegrees`），不新增第二套移动参数。

停靠点选取与路径校验（仅开始与批准的重算时执行）：

1. 取目标 NPC 当前 `transform.position`，以 XZ 平面生成 8 个环上候选点，按“距玩家当前位置由近到远”排序（并列时按玩家当前朝向顺时针确定性打破）。
2. 依次对每个候选执行：`NavMesh.SamplePosition(candidate, out hit, NpcNavigationConfig.NavMeshSampleDistance(0.30), WalkableAreaMask)` 成功 → `hit.position` 到 NPC 的 XZ 距离 ≤ `TalkDistanceMeters` → `spaceValidator.TryEvaluateStanding(hit.position, navigationConfig, out standing)` 有效 → `NavMesh.CalculatePath(playerFeet, standing.NavMeshPosition, WalkableAreaMask, path)` 返回 `PathComplete` 且拐角数 ≥ 1 → 路径相邻拐角与首段逐段 `spaceValidator.TryCheckSegment` 通过。
3. 首个全部通过的候选成为停靠点；无候选通过、路径不完整或 NavMesh 不可用 → 立即 `Failed(NoDockingPoint / PathIncomplete / NavMeshUnavailable)`，玩家不移动、不传送、不吸附、不提交请求。

路径推进（每模拟步）：

- 维护拐角索引：玩家 XZ 距离当前拐角 ≤ `CornerSwitchToleranceMeters`，**或已越过当前拐角平面（沿入段方向的投影点积 > 0，用来检测转向半径导致的冲过头）** 时前进到下一拐角；重复/共线拐角由同一规则吸收，避免转身追回旧拐角。期望方向取沿剩余折线约 `1.2 m` 的**前瞻点**（`ApproachDockingMath.DefaultLookaheadMeters`），而非精确拐角；直道目标速度仍为 `PlayerMovementConfig.SprintSpeed`（4.8 m/s）。
- 每步先判定“到达”：玩家与目标 NPC 的 XZ 距离 ≤ `TalkDistanceMeters` → `Arrived`（即使尚未走完拐角，途中进入交谈距离也立即提交）；到达终拐角但距离 > 交谈距离 → 进入目标移动重判（见下）。
- 步进通过 `PlayerController` 的既有模拟步长路径：`StepHorizontalVelocity` → `RotateTowardsDirection` → `motor.SetHorizontalVelocity` → `motor.Tick(deltaTime)` → `animationDriver.Tick(...)`；不直接写 Transform、不传送。

目标移动与重算边界：

- 只在“到达终拐角且距离仍 > 交谈距离”时重判；`replansUsed < 1` 时对 NPC 当前位置重新执行停靠点选取与路径校验，成功则 `replansUsed++`、替换路径继续 `Approaching`；失败 → `Failed(TargetMoved / NoDockingPoint)`。
- 第二次到达后仍不在交谈距离或已重算过一次 → `Failed(TargetMoved)`；不做第三次重算，不每帧寻路。
- 行走过程中目标 NPC 移动不触发即时重算（避免每帧/高频寻路）；若玩家途中进入交谈距离则直接 `Arrived` 并提交。

- **根因与修复（2026-12-30 人工验收后）**：早期实现要求玩家 XZ 距**精确拐角** ≤ 0.15 m 才切换；`SprintSpeed` 4.8 + 加减速 14/20（`StepHorizontalVelocity` 用 `MoveTowards`）使转向半径约 1.6 m、刹车距离约 0.58 m，树旁锐角必然冲过头再转身追回 → 来回打转；且停滞只累加“到当前拐角距离减小量”，绕圈每次靠近都算进展、比例恒 ≥ 0.1 从不触发 `Blocked`，只能等 30 s 超时。现改为“**越过拐角平面即推进 + 折线前瞻转向 + 剩余折线长度净进展停滞判定**”。

停滞、超时与时间权威：

- 停滞窗口按模拟秒累计（与 `NpcSimulationPolicy.StuckWindowSimulationSeconds = 1.0` 对齐）：以窗口起始与窗口结束时刻的**剩余折线长度净差**为有效进展 `max(0, 起始剩余 − 结束剩余) / (SprintSpeed × 窗口秒数)` < `0.1` → `Failed(Blocked)`；绕圈/摆动不累计净进展，故早期即有界失败（远早于 30 s 超时）；拐角切换或重算后重置窗口基准。
- 超时累计接近开始后的模拟秒，达到 `ApproachTimeoutSimulationSeconds = 30` → `Failed(Timeout)`。
- 所有累计与位移都使用 `PlayerController` 从 `WorldRuntimeSession.LastSimulationDeltaSeconds` 解析出的同一 `deltaTime`：世界暂停时 `deltaTime = 0` → 不移动、不推进超时/停滞窗口、状态保持；`1x/2x/4x/10x` 下移动与超时按同一倍率缩放；不创建第二时钟、不修改 `WorldClock`/`Time.timeScale`。

中断、终态与恢复：

- **手动移动输入**：`PlayerController` 在接近模式下采样 `PlayerInputReader.ReadIntent()`（输入框聚焦时已被 D1 抑制为零）；`Move.sqrMagnitude > 0.000001` 或 `Sprint` 为真 → 以 `ManualInput` 取消，当帧继续走正常输入分支（立即按玩家输入移动，不瞬移）。**暂停时**：`PlayerController.Update` 在 `deltaTime <= 0` 提前 return 之前，若接近激活且 `_controlEnabled`，仍先采样 `ReadIntent()`，检测到手动输入则取消接近并显示原因（暂停中不移动、不推进状态机/超时）。**未武装态**：接近开始先处于未武装态，必须观察到一帧“未抑制且零意图”后才武装——零意图帧仅在 `PlayerInputReader.IsSuppressed` 为 `false` 时计为武装帧（输入框聚焦/外部抑制期间的零意图帧不武装）；未武装期间的非零意图不取消接近（避免玩家提交时仍按住 W 立即误取消）；失焦后仍按住移动键/Shift 时仍为非零意图不取消，需松开并出现未抑制零意图帧后再按才触发 `ManualInput` 取消。
- **切换观察模式/控制禁用**：`CameraSystemController.RequestToggle()` 调用 `PlayerController.SetControlEnabled(false)`；`PlayerController` 在该调用中取消接近（原因映射为 `ModeSwitch` 或 `ControlDisabled`）、清水平速度并保持原地；`TryResetToSpawn` 与 `OnDisable/OnDestroy` 同样取消（`Disposed`，不回调已销毁 UI）。恢复控制后不自动续接近。
- **切换选中 NPC**：`NpcDialoguePanelController` 检测 `rosterView.SelectedIndex` 变化时取消当前接近（`SelectionChanged`），不自动发起新接近。
- **新的对话请求**：居民模式下点击快捷短语或发送合法输入时若已有接近，先取消旧接近（`NewRequest`，不提交旧请求），再按最新请求重新判定距离/启动接近（latest-wins）。
- **终态**：`Arrived` → `PlayerController` 退出接近模式并把控制权交回输入分支（清接近速度，不残留惯性），面板以当前 `WorldTimeSnapshot` 提交原请求（重校验选中 NPC、居民稳定态与文本合法），**`Arrived` 回调内只提交对话，不重入 `TryBeginApproach`**；`Cancelled`/`Failed` → 立即清零水平速度、恢复输入控制、不提交、清 pending，面板状态行显示可见原因，玩家可再次发起重试。设计不新增独立取消按钮。

### D5. PlayerController 保持唯一权威；PlayerInputReader 增加文本焦点抑制

- `PlayerController` 增加内部移动模式 `Input | Approach` 与最小 API：`bool IsApproachActive`、`bool TryBeginApproach()`（仅在已初始化、`ControlEnabled`、非接近态时成功）、`void EndApproach()`；序列化可选引用 `PlayerApproachController approachController`（为空时行为与现状完全一致，旧测试/合成层级不受影响）。
- `PlayerController.Update` 仍是唯一解析 `WorldRuntimeSession.LastSimulationDeltaSeconds`、调用 `PlayerMotor.Tick` 与 `PlayerAnimationDriver.Tick` 的位置：接近模式下先采样手动输入取消（含暂停提前 return 前的采样与“未武装态”规则，见 D4；武装帧判定要求 `PlayerInputReader.IsSuppressed == false`，输入框聚焦/外部抑制期间的零意图帧不武装），否则调用 `approachController.TickApproach(deltaTime)` 取得本步期望水平速度（目标速度 `SprintSpeed`，经 `StepHorizontalVelocity`/`RotateTowardsDirection` 平滑），再走与输入模式完全相同的 Motor/Animation 路径。`Approach` 模式不读相机方向、不消费 Gameplay Map 的移动向量。
- `SetControlEnabled(false)` 在既有“停水平速度 + 禁用输入”之前先取消接近；`SetControlEnabled(true)` 只恢复输入控制，不恢复接近。
- `PlayerInputReader` 增加 `SetExternalTextSuppression(bool)` 与 `IsSuppressed`：`UpdateMapState` 统一判断 `_inputEnableRequested && isActiveAndEnabled && _applicationFocused && !IsSuppressed`（`IsSuppressed = 文本焦点 || _externalTextSuppression`）；文本焦点变化在暂停/控制禁用时也必须更新 Map 状态——通过轮询或 `ReadIntent()` 内先调用 `UpdateMapState()` 实现；`SetExternalTextSuppression` 在 `OnDisable`/`OnDestroy` 清零。被抑制时禁用 Gameplay Map 并返回零意图；失焦后重新启用并读取当前设备状态，不缓存/重放旧按键。`HandleApplicationFocus` 与现有 `SetInputEnabled` 语义保持。

### D6. RuntimeScenePolicy、Validator 与场景改动

- `RuntimeScenePolicy.CustomRuntimePaths` 增加 `{ typeof(PlayerApproachController), new[] { "Village/Player" } }`；`StandardUiTypes` **只新增已批准的 4 个类型**：`TMP_InputField`、`ScrollRect`、`RectMask2D`、`ContentSizeFitter`（不新增 `Scrollbar`/`Mask`/布局组）。新增标准 UI 类型仍受 `IsUnderApprovedUiSubtree` 约束，只能出现在 `Village/DebugCanvas` 或 `Village/EventSystem` 子树。
- 不新增第二个自定义 MonoBehaviour；`NpcDialoguePanelController` 仍登记在 `Village/DebugCanvas/NpcRosterPanel`，`PlayerApproachController` 登记在 `Village/Player`。
- `VillageNavigationValidator` 不改：不烘焙 NavMesh、不增删锚点或桥；回归必须仍为 `errors=0; anchors=21; bridges=2`。`VillageArtVillageValidator` 与 `check-repository` 回归通过；不新增 Prefab、字体、头像或第三方资源。
- 场景改动仅在 Apply 获批后通过 Unity Editor/MCP 完成，保留场景 GUID 与现有对象/引用：
  - `Village/DebugCanvas/NpcRosterPanel`：在右列手摆 `RectTransform` 增加 `InputRow`（`DialogueInput` TMP_InputField + `SendButton` + `HistoryButton`）与 `DialogueStatus`（TMP 文本，关闭自动换行以避免长文案换行压到 `History`），**不使用 `HorizontalLayoutGroup`/`VerticalLayoutGroup`/`LayoutElement`**；保留 `Dialogue0..3` 四按钮与 `History` 文本；必要时把面板高度由 520 调到约 560 并下移 `FocusNote`。
  - 新增 `Village/DebugCanvas/NpcDialogueHistoryPanel`（默认 `SetActive(false)`）及 D3 所列子对象；全部手摆 `RectTransform`，只挂 `CanvasRenderer`/`Image`/`Button`/`TextMeshProUGUI`/`TMP_InputField`/`ScrollRect`/`RectMask2D`/`ContentSizeFitter` 等已批准标准 UI 组件，全部使用既有 Noto Sans SC 字体。
  - `Village/Player` 增加 `PlayerApproachController`，只绑定 `PlayerController` 与 `NpcNavigationConfig`（ScriptableObject 资产引用，或经 `NpcSimulationCoordinator.NavigationConfig` 取得；`NpcNavigationSpaceValidator` 由控制器内部 `new`，测试可注入，无需场景引用；不需要 `WorldBootstrap`/`CameraSystemController`/`NpcSimulationCoordinator` 引用）；`PlayerController` 绑定 `approachController`。目标 `Transform` 由对话控制器在发起时传入。
  - `NpcDialoguePanelController` 绑定新字段（`dialogueInputField`、`sendButton`、`historyButton`、`statusText`、`historyPanelRoot`、`historyTitleText`、`historyBodyText`、`historyCloseButton`、`historyScrollRect`、`playerController`、`cameraSystem`、`approachController`）。
  - 完成后刷新资源、等待编译、读取 Console 确认无编译错误/警告新增、无 Missing Script/空引用，并运行场景合同与策略测试。
  - **Windows Development Build 中文 IME 实测门**：场景接线完成后，用真实 `InputRow`（不造临时场景/构建）做 Windows Development Build 并实测 ASCII、拼音组合显示、候选上屏、退格、回车提交与失焦，记录 Console 与结果到 `docs/evidence/phase3-dialogue-input-approach/`；任一 gate 失败立即停止并报告。

### D7. 既有测试迁移与测试矩阵

既有断言迁移（不删除测试、不以删断言通过）：

| 测试 | 迁移 |
| --- | --- |
| `NpcRosterContractTests.NpcDialoguePanelIsBoundWithEnabledFixedOptionsAndEmptyHistory` | 删除“无 `TMP_InputField`”旧断言，改为断言输入框/发送/历史按钮/状态行存在且绑定、历史面板默认隐藏且字段已绑定；保留四按钮标签顺序、可交互与初始“暂无对话记录” |
| `NpcRosterContractTests.RuntimeScenePolicyAcceptsApprovedRosterButRejectsWrongPathExtraNpcAndUnapprovedType` | 扩展 `PlayerApproachController` 正确/错误路径与新标准 UI 类型正/负向断言 |
| `RuntimeScenePolicyTests.*` | 正向层级包含历史面板与新标准 UI 类型；新增“新标准 UI 类型在批准子树外失败”与“`PlayerApproachController` 错路径失败” |
| `NpcRosterPlayModeTests.RosterPanelShowsFiveChineseEntriesWithPortraitsAndLiveDetail` | 同步“存在自由输入框/历史按钮/状态行且居民模式可交互”的新语义 |
| `NpcRosterPlayModeTests.DialogueButtonsProduceRepliesWithoutNpcBehaviorSideEffects` | 用 helper 在**每次提交前**把玩家安全放到目标 NPC **当前**位置 2.5 m 内（或暂停世界）以保持原语义，并断言状态行未出现“正在接近”、未产生寻路；保留按钮→回复与无 NPC 副作用断言 |
| `NpcDialoguePlayModeTests` 既有 7 项 | 用同一 helper 在每次提交前把玩家放到目标 NPC 当前位置 2.5 m 内（或暂停世界），并断言状态行未出现“正在接近”、未产生寻路（非法输出与修复、超时重试、连点最新、切 NPC 路由、重载清空、暂停不改变 NPC、非阻塞与稳定帧）；在此之上新增自由输入、意图、历史面板、观察禁用、自动接近等用例 |
| `CameraSystemInputHandoffPlayModeTests.HeldKeysFocusTextAndMouseInputTransferWithoutDuplicateControl` | 保留；新增输入框聚焦时 `PlayerInputReader` 零意图/玩家不移动、失焦恢复，以及历史面板指针屏蔽滚轮/右键的用例 |
| `NpcRosterObserverFocusPlayModeTests.*` | 保持观察模式点头像仅展开/对焦；确认对话入口禁用不影响该路径 |
| `LlmDialogueDomainTests.*`、`LlmDialogueSchedulerTests.*`、`DialogueRuntimeTests.*` | 适配 `LLMProviderRequest` 可空 `QuickOptionHint`、`SubmitUtterance`、`FreeText` 来源、128 上限、失败文案；保留全部调度/超时/取消/修复/隔离断言；新增输入校验与 Mock 文本意图用例 |

测试矩阵：

- **EditMode 规则**：`DialoguePlayerInputValidator`（Trim、空/空白、100 vs 101 文本元素含 CJK/代理对/组合字符、C0/DEL/C1 控制字符、快捷固定台词通过）；Mock 意图与模板（告别词→`leave`、其余→`continue`、提示不强制意图且模板只按解析意图选择、告别提示+普通文本→`continue` 且非告别式模板、相同序列确定性、`MOCK` 标识、模板不承诺行动）；请求契约仅含最小字段；历史 128 上限与来源区分；`DialogueApproachStateMachine`（到达、途中进入距离、超时、暂停冻结、倍率由传入 delta 决定、停滞窗口比例、接近目标速度=`SprintSpeed`、未武装态需一帧未抑制且零意图（`IsSuppressed == false`）后武装、重算一次、二次到达失败、重算失败、取消原因、终态不可再转移、稳定步不产生寻路请求）；`ApproachDockingMath` 与可注入规划器（候选排序、XZ 距离忽略 Y、Sample 失败/站立失败/路径不完整/段校验失败/终距超限的拒绝）；`RuntimeScenePolicy` 与场景合同（对象存在、绑定、默认隐藏、字体/头像保留）。
- **PlayMode 行为**：自由输入经回车与发送按钮→Mock 回复（来源/意图/时间、输入框清空、来源“自由输入”）；快捷短语直接发送且不覆盖输入框；非法输入可见提示且不改历史/pending/修订；告别文本→`leave`、普通文本→`continue`；历史面板打开显示完整 128 上限内历史（>3 条）、滚动、新消息刷新、切换选中跟随、关闭、主面板保持 3 条 + “… 更早 N 条”、稳定帧不重复格式化；观察模式下指针位于历史面板上滚轮/右键不改变相机 yaw/distance 且内容滚动；观察模式稳定态输入框占位符显示“观察模式不能对话”、状态行不含模式原因，过渡期占位符显示“相机切换中，暂时不能对话”、控制不可用占位符显示“玩家控制当前不可用”，带草稿切观察再返回草稿还原，历史仍可用、返回居民恢复、点头像仅展开/对焦；输入框聚焦时 WASD/Shift 不移动玩家且不取消接近、失焦恢复（含暂停/控制禁用时焦点变化仍更新 Map 状态、失焦/禁用后 `SetExternalTextSuppression` 清零）；超出距离→自动接近（目标速度=`SprintSpeed`）→到达提交；近距离立即提交不移动；手动输入/切观察模式/切选中 NPC/新请求中断并显示原因且不提交旧请求；**暂停中按 W 取消接近且玩家不动**；**提交时按住移动键不误取消，出现一帧未抑制零意图武装后再按才取消；输入框聚焦期间键入 WASD/Shift 不计为武装；失焦后仍按住移动键/Shift 时不误取消；松开出现未抑制零意图帧后再按才取消**；不可达/阻挡/超时/目标移动重算一次失败并恢复控制、可再次重试；树旁锐角/绕行有界结束（`Arrived` 或停滞窗口内 `Blocked`，不打转到 30 s 超时；EditMode 轨道模拟为主 + PlayMode 真实 Village 绕障有界终止）；暂停冻结接近与超时、倍率同比例缩放；NPC 位置/Needs/Activity/导航/锚点/Transform 在接近与对话前后不变（暂停与运行态）；场景重载清空历史与接近状态、丢弃迟到回调；稳定帧 Provider 调用数、寻路次数、历史格式化次数不增长；既有全量 EditMode/PlayMode 回归。
- **集成回归**：全量 EditMode/PlayMode、`VillageNavigationValidator`（`errors=0; anchors=21; bridges=2`）、`VillageArtVillageValidator`（PASS/0）、`check-repository`、Windows Development Build + 启动 smoke；在正式 Village Play Mode 抓取自由输入回复、历史面板与自动接近/失败状态的 Game View 截图到 `docs/evidence/phase3-dialogue-input-approach/`，报告明确标注为自动截图、非人工验收。

## Risks / Trade-offs

- **[Input System only 下 TMP InputField 可能直接抛异常且中文 IME 组合不可用]** → 证据：`activeInputHandler: 1`（`ProjectFoundationSettingsTests.ActiveInputHandlerIsInputSystemOnly` 断言 `== 1`）；TMP 3.0.7 `TMP_InputField.compositionString`/`imeCompositionMode` 走 `currentInputModule.input`；Input System 1.14.2 的 `InputSystemUIInputModule` 未设置 `inputOverride`（`BaseInputOverride` 未被引用），回落到 `BaseInput` → legacy `UnityEngine.Input`，在 Input System only 下可能抛 `InvalidOperationException`（不止 IME 组合）。门禁：Apply 最早期先做 Editor Play Mode 最小 `TMP_InputField`（Noto fallback）门，记录选中是否抛异常与 Console 原文、ASCII、拼音组合显示、候选上屏、退格、回车提交、失焦；场景接线后再做 Windows Development Build 真实 `InputRow` 的 IME 实测。**任一 gate 失败立即停止、不进入后续任务、不悄悄退化为仅英文、不切输入后端、不加依赖**，回退方案需负责人另行批准。
- **[自动接近每帧寻路/每帧格式化会违反性能与稳定帧要求]** → 寻路只在开始与最多一次重算时调用；状态/历史文本只在 key 变化时重建；用计数器断言（路径计算次数 ≤ 2、稳定帧格式化与 Provider 调用数不增长）守护。
- **[模拟时间判定导致暂停/倍率/停滞误判]** → 一律使用 `PlayerController` 解析的 `WorldRuntimeSession.LastSimulationDeltaSeconds`，测试通过注入步长与暂停/倍率快照覆盖；不读 `Time.time`/`Time.deltaTime`。
- **[文本焦点未同时抑制玩家输入]** → 输入 WASD 会驱动玩家或误取消接近；`PlayerInputReader` 必须与 `CameraInputReader` 同步实现文本焦点抑制并补 PlayMode 测试。
- **[CharacterController 半径 0.32 m 与 NPC agentRadius/停靠净空不一致导致卡住或穿模]** → 8 候选环 + `TryEvaluateStanding`/`TryCheckSegment` 保守校验；仍失败则可见 `Blocked`/`NoDockingPoint` 并恢复控制，不传送、不关闭 Collider、不改 NPC 绕行契约。
- **[仅按 XZ 距离判定，2.5 m 内隔墙/隔栏仍可对话]** → 与 `dialogue-approach` 规格“水平面距离、忽略高度差”一致；本轮不引入视线遮挡/物理射线检测，避免改变规格与增加复杂度，作为已知限制记录。
- **[接近使用 `SprintSpeed` 4.8 m/s 而非 `WalkSpeed` 2.1 m/s]** → NPC 步速同为 2.1 m/s，用步行速度无法追上行走中的目标（如米拉）；代价是自动接近观感快于正常步行，且不新增配置。
- **[目标移动只重算一次可能让可交谈目标失败]** → 这是有界、可预测的取舍（避免高频寻路）；失败可见且可再次发起重试。
- **[不新增取消按钮]** → 玩家通过手动移动输入、切换观察模式、切换选中 NPC 或发起新请求中断；输入框聚焦时键入不会误取消；接近开始有未武装态（需一帧未抑制且零意图，`IsSuppressed == false`），提交时按住移动键不会立即误取消；暂停中按移动键仍会取消（不移动）；需在状态行明确提示当前正在接近。
- **[历史仅内存且上限 128，长文本可能影响滚动布局]** → 满足当前会话查看与不持久化边界；`ContentSizeFitter` 只在变化时重建，长文本自动换行；不满足长期记忆，留待后续 Change。
- **[场景挂接依赖 Unity Editor/MCP]** → 若不通过 Editor 保存引用会出现 Missing Script/空引用；必须用 MCP/Editor 挂接、检查 Console、运行 Validator/场景合同并实际 Game View 截图，不以 YAML 手改或只写 C# 代替。
- **[既有测试依赖“无自由输入/固定按钮即发”旧语义]** → 明确迁移表，先放置玩家到交谈距离内保持原语义，再新增新行为用例；不删除或跳过断言。
- **[历史面板 UI 指针屏蔽依赖射线命中]** → 复用现有 `IsPointerOverGameObject()` 规则；若 `Content` 文本/遮罩未命中导致滚轮穿透，只调整历史面板的 `raycastTarget`/遮罩，不改相机规则。

## Migration Plan

1. 等待负责人审核并明确批准本 Proposal/Design/Specs/Tasks；批准前不进入 Apply，不改实现/场景/资产/正式 Specs/历史归档。
2. Apply 首步先做 **Editor Play Mode IME 门**：用最小 `TMP_InputField`（Noto fallback 字体，临时测试对象验证后清理）记录选中是否抛异常及 Console 原文、ASCII、拼音组合显示、候选上屏、退格、回车提交、失焦，写入 `docs/evidence/phase3-dialogue-input-approach/`；失败立即停止报告，不进入后续任务。Windows Development Build 的 IME 实测移到场景接线后（真实 `InputRow`，不造临时场景/构建），失败同样停止报告。
3. `Hearthvale.LLM`：新增 `DialoguePlayerInputValidator`；改造 `LLMProviderRequest`/`ScheduledDialogueRequest`/`DialoguePendingInfo` 为可空提示、新增 `FreeText` 来源与 `SubmitUtterance`；`MaxHistoryEntriesPerNpc` 改 128；`MockLLMProvider` 按文本判定意图并更新模板/失败文案；更新并新增 EditMode 用例。
4. `Hearthvale.Presentation` 纯规则与控制器：新增 `DialogueApproachStateMachine`、`ApproachDockingMath`、可注入停靠点规划器与 `PlayerApproachController`；扩展 `PlayerController`（接近模式、`TryBeginApproach`/`EndApproach`、控制禁用取消）与 `PlayerInputReader`（文本焦点抑制/外部抑制）；补 EditMode 状态机/数学/规划器与输入抑制测试。
5. 扩展 `NpcDialoguePanelController`（输入框、发送、快捷短语、状态行、历史按钮/面板、观察模式门控、提交→接近→到达提交接线）与 `NpcRosterView`（暴露所需只读目标位置/身份）；更新 `RuntimeScenePolicy` 并扩展策略/合同测试。
6. 经 Unity Editor/MCP 修改 `Village.unity`：在 `NpcRosterPanel` 下新增输入框/发送/历史按钮/状态行、新增 `NpcDialogueHistoryPanel`、在 `Village/Player` 挂 `PlayerApproachController` 并完成全部绑定（`PlayerController` + `NpcNavigationConfig`，目标 `Transform` 由对话控制器传入）；刷新、等待编译、读 Console，确认无 Missing Script/空引用且 GUID/既有对象保留。随后用真实 `InputRow` 做 Windows Development Build 中文 IME 门，失败立即停止报告，通过后再进入步骤 7。
7. 先跑定向 EditMode（LLM 契约/校验/历史/状态机/策略/合同）与定向 PlayMode（输入→回复、意图、校验、历史面板与指针屏蔽、观察禁用、自动接近/中断/失败/暂停倍率/稳定帧），再跑全量 EditMode/PlayMode、Navigation/Art Validator、`check-repository` 与 Windows Development Build + smoke；进入 Play Mode 获取自由输入回复、历史面板与接近成功/失败截图，写入 `docs/evidence/phase3-dialogue-input-approach/`。
8. 如失败按 AGENTS 同一假设最多修复三次；不得删断言、跳过测试、清 Console 或把未验证写成通过。最终报告区分已验证、未验证、已知限制与证据路径，运行最终 OpenSpec strict 校验；未获人工验收前不 Archive、不改正式 Specs、不 `git add/commit/push`。
9. 回滚：删除新增的 `Hearthvale.Presentation` 纯规则/控制器文件与测试，移除 `PlayerController`/`PlayerInputReader` 新增模式与抑制、移除 `RuntimeScenePolicy` 新条目，经 Editor 移除场景新增 UI 对象/组件/绑定并恢复 `NpcDialoguePanelController` 旧四按钮实现；无存档/数据库迁移，不触及既有 NPC/世界/相机/导航资产。

## Open Questions

无阻塞 Open Question。真实 Provider/API Key、记忆/RAG/反思、委托与动作执行、存档/持久化、NPC↔NPC 对话、Behavior Tree 与独立取消按钮均明确留待后续 Change；本轮只固定自由输入、完整内存历史、靠近才能对话与有界自动接近的边界。
