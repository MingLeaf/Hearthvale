# Design

## Context

本设计基于 `main @ 8c309f2`（`phase2-npc-roster-behavior` 收尾、工作树干净、无活跃 Change）。当前事实：

- 五名 NPC 均为完整 agent，由 `NpcSimulationCoordinator` 持有；Needs/Utility/日程在 `Hearthvale.Agents`（`noEngineReferences`，仅依赖 `Hearthvale.Core`），运行驱动/导航位于 `Hearthvale.Presentation`。
- `NpcRosterView` 当前直接禁止四个 `dialogueButtons` 交互并固定写入“暂无对话记录”；它同时承担名册、详情和观察对焦，已有稳定帧 key 缓存。
- `RuntimeScenePolicy` 使用精确自定义组件路径白名单；`Village/DebugCanvas/NpcRosterPanel` 已批准 `NpcRosterView`，其按钮/历史文本使用 Noto Sans SC 动态 TMP 字体。
- `WorldRuntimeSession.CurrentSnapshot` 提供唯一权威时间快照；UI/对话不得创建第二时钟。现有 `WorldClock`、`WorldRuntimeSession`、Player、Camera、NPC 导航/日程契约不变。
- 项目没有统一 JSON 解析依赖的可直接引用保证；`com.unity.nuget.newtonsoft-json` 只是 MCP 传递依赖，不能作为本次纯 C# 层依赖。不能引入真实 Provider、API Key、网络或持久化。

需求见 `proposal.md` 与两份 Delta Specs；本设计只说明如何满足它们。

## Goals / Non-Goals

**Goals:**

- 以最小、可替换、可单测的纯 C# 层实现 Provider 抽象、Mock、调度、结构化校验、重试与内存历史。
- 在现有 NPC 面板内打通四按钮 Mock 对话，来源清晰、失败可见、可重试、按 NPC/会话隔离且不阻塞主线程。
- 以明确状态机和版本/标识检查处理排队、并发、超时、取消、重试、过期、重复交付及场景重载。
- 保持稳定帧零 Provider 调用、零历史重算/格式化；不触碰 NPC 模拟、世界时钟、相机和导航。

**Non-Goals:**

- 不抽象通用 Agent Planner/Behavior Tree、长期记忆/RAG、Embedding、SQLite、真实 HTTP/SDK、自由文本输入、NPC 间对话、委托执行或存档。
- 不建立独立 `Cognition` 程序集；本 Change 的历史只是当前面板会话的对话记录，不是认知记忆，也不参与模型 Prompt。
- 不新增 UI 框架、滚动视图、Prefab、字体/头像资产或全局面板重做；复用现有四个按钮与历史文本对象。
- 不修改 `WorldClock`、`WorldRuntimeSession`、`NpcSimulationCoordinator`/`NpcRoutineDriver`/导航接口、Player、Camera、场景布局、锚点或 NavMesh。

## Decisions

### D1. 一个纯 C# `Hearthvale.LLM` 程序集，依赖方向固定

新增 `Assets/_Project/Scripts/LLM/Hearthvale.LLM.asmdef`：

- `noEngineReferences: true`，references 仅 `Hearthvale.Core`；不引用 Agents、World、Presentation、Unity、Newtonsoft、网络 SDK。
- `Hearthvale.Presentation` 增加对 `Hearthvale.LLM` 的单向引用。依赖方向为：

        Core <- LLM
        Core <- Agents
        Core <- World
        Core, World, Agents, LLM <- Presentation
        ... <- EditModeTests / PlayModeTests

- 纯 C# 层承载：Provider 契约与 Mock、不可变请求/结果契约、超时调度、解析/校验/一次修复、每 NPC 对话状态/历史、会话运行时和测试注入接口。
- 表示时间时只使用 `Hearthvale.Core.WorldTime.WorldTimeSnapshot`；NPC 身份在 LLM 层用字符串稳定键与 `{DisplayName, OccupationDisplayName}` 最小资料，不反向引用 `Hearthvale.Agents`。
- 备选“再建 `Hearthvale.Cognition` 放历史”被否：当前没有记忆、检索、反思或持久化，需要的是面板会话记录；提前建立空泛认知层违反 KISS/YAGNI。未来出现认知记忆时再由独立 Change 将认知状态与 Provider 边界分开。

### D2. Provider 契约与确定性 Mock 行为

`ILLMProvider` 只暴露 `ProviderId`、`ProviderKind`（`Mock`/`External`）与 `Task<LLMProviderResponse> GenerateAsync(LLMProviderRequest request, CancellationToken cancellationToken)`。`LLMProviderRequest` 仅含：

- NPC 显示名、职业显示名；
- 固定对话选项 `Greeting | SmallTalk | Inquire | Farewell` 与该选项的当前玩家固定台词；
- `Attempt`（1 或 2）与可选的通用校验反馈码。

请求契约不含 `NpcId`、会话实例、修订号和请求 ID；这些只保存在调度器关联元数据中，不传给 Provider。Provider 不接收历史台词、记忆、好感度、Needs、活动、位置、其他 NPC 或世界快照。

默认 `MockLLMProvider::GenerateAsync` 行为：

- 不创建网络客户端、不读环境变量/API Key、不写文件；始终返回 Mock 来源类型。
- 每个固定选项有 4 条确定性中文模板变体；按 `(显示名, 职业, 选项)` 在 Provider 实例内维护一个非认知的循环计数，仅用于避免同一选项连续重复命中重复校验，不读取历史、不改变 Prompt，也不进入其他系统。
- 模板只使用当前名字/职业且不作可执行承诺：打招呼/闲聊返回 `continue`，询问明确说明只是 Mock、不能接受委托或安排行动（仍为 `continue`），告别返回 `leave`。`leave` 只是意图字段，不关闭任何行为。
- 可选测试脚本以有序步骤覆盖默认行为：每步可定义 `TaskCompletionSource`/门控等待、通过注入延迟完成、在等待后抛出 `LLMProviderUnavailableException` 或任意异常、返回指定原始字符串；脚本耗尽后的额外调用必须抛出可见的不可用异常，不能静默返回合法文本。所有等待均接收并协作观察 `CancellationToken`。

Provider 输入只含最小资料这一设计使 Mock 与未来真实 Provider 使用同一契约；来源字段在成功与失败结果中都保留 Provider ID/类型，UI 始终显示 `MOCK` 或真实 Provider 类型，不冒充真实 LLM。

### D3. 调度器状态机、并发、超时、取消与失败语义

纯 C# `LLMDialogueScheduler` 由所有者线程创建并显式驱动；公开的提交、取消、排空与释放都要求所有者线程，后台线程只执行 Provider 并在锁内写入线程安全完成队列，绝不调用回调。默认参数（同时写入测试契约）：

| 参数 | 默认值 | 理由 |
|---|---:|---|
| `MaxConcurrentRequests` | 2 | 允许少量并发，避免 Mock/未来 I/O 占用主线程或无限开线程 |
| `MaxQueuedRequests` | 8 | 五名 NPC 各至多一个待处理请求仍留有余量；满队列即时可见拒绝 |
| `RequestTimeout` | 5 秒真实时间 | 从请求被接受开始计时，覆盖排队与最多两次 Provider 调用 |
| `MaxProviderAttempts` | 2 | 初次 + 至多一次修复；仅非法输出触发 |
| `MaxRawPayloadCharacters` | 4,096 | 防止超大原始响应进入解析器 |
| `MaxSpokenTextElements` | 200 | 可读短台词上限（按 Unicode 文本元素计） |
| `RecentDuplicateWindow` | 3 | 最近三条成功 NPC 台词做规范化完全重复检测 |
| `MaxHistoryEntriesPerNpc` | 64 | 内存与 UI 展示有界；完整条目供当前会话回溯 |
| `MaxCompletionsDrainedPerFrame` | 4 | 主线程每帧处理有界，避免完成风暴卡帧 |

状态机：

    Submit ──(容量足够)──> Queued ──(取得并发槽)──> Running ──> PendingDelivery ──> Delivered
       │                    │                         │                 │
       └─(QueueFull)────────┴─(Cancel/Timeout)────────┴─(终态/Dispose)─> Discarded

- `Queued`：FIFO 等待；排队期间也计入 5 秒总超时。队列满时立即返回 `QueueFull`，不进入状态机。
- `Running`：Provider 调用在工作线程执行。第一次解析/校验失败可在同一请求、同一总预算内直接进入修复尝试（Attempt 2），不重新入队；第二次仍非法则 `InvalidOutput`。ProviderUnavailable/UnexpectedFailure/Timeout/Cancelled 自动不重试。
- `PendingDelivery`：每个请求只允许一次终态；完成结果携带请求/会话/修订/NPC 标识与尝试次数进入完成队列。
- `Delivered`：仅所有者线程排空后，由对话控制器做版本匹配并提交历史。
- `Discarded`：过期、重复、Dispose 后或版本不再匹配的结果只丢弃，不写历史。

竞态与终止规则：

- 超时、取消、Provider 完成在锁内竞争 `TryFinalize`，**第一个终态获胜**；之后的完成/取消不会改写分类或重复入队。若超时令牌先触发，迟到的 `OperationCanceledException` 不会二次结算；若成功先结算，之后超时/取消不改变成功结果。
- 超时由可注入的 `ILLMDelay.DelayAsync(TimeSpan, CancellationToken)` 提供；生产使用 `Task.Delay`（真实时间、不受 WorldClock 暂停/倍率影响），测试使用手动时钟直接触发 5 秒超时，避免睡眠型不稳定测试。
- 取消排队请求时不再启动 Provider；取消运行请求会取消 linked `CancellationTokenSource` 并通知 Provider。终态立即进入完成队列，但为维持“实际并发 Provider 调用不超过 2”，并发槽保留到 Provider Task 真正退出；不协作取消的实现会阻塞后续队列并表现为排队超时，这是可见的限制而不是伪装成功。
- Dispose 幂等：标记 disposed、取消 lifetime token、清空未完成队列/完成队列；后台完成检查 disposed 后直接丢弃。旧场景运行的实例不持有任何全局静态回调。
- 分类集合固定为 `QueueFull | Timeout | Cancelled | ProviderUnavailable | UnexpectedFailure | InvalidOutput | StaleDiscarded | Disposed`；日志/历史只显示稳定分类与通用错误，不输出完整 Prompt、原始响应或敏感内容。

### D4. 过期、跨 NPC 与跨场景隔离

每个请求带四个不可变关联值：`RuntimeSessionId`（每次控制器 OnEnable 新建的随机 ID）、`NpcId`（稳定字符串）、`ConversationRevision`（该 NPC 每次新请求/取代时递增）、`RequestId`（唯一单调或 GUID）。`RuntimeSessionId`/修订/请求 ID 不传给 Provider。

所有者线程排空完成时按以下顺序校验，全部通过才可提交：

1. `RuntimeSessionId` 与当前控制器一致；
2. 按结果自己的 `NpcId` 找历史，而不是按当前选中索引；
3. 该 NPC 的当前 pending 存在且 `RequestId`/`ConversationRevision` 完全一致；
4. 该请求终态尚未提交，消息 ID 未出现过。

因此：

- **连点**：新点击取消旧请求、递增修订并清除该 NPC 的旧 pending；旧成功/失败/超时结果都会在第 3 步失效。旧请求在主线程先记录一次可见“已取消（被新请求取代）”，迟到结果只丢弃。
- **切 NPC**：切换详情不修改原 NPC 的 pending 或修订；原请求完成仍只写入原 `NpcId` 历史。当前选中别人时只更新内存状态，不刷新当前历史文本；切回后按修订重建。
- **场景重载**：OnDisable/OnDestroy 先 Dispose 调度器并清除本地 store；新场景创建新 `RuntimeSessionId`/空 store。旧 Provider 即使稍后完成，也会因旧会话且新控制器无引用而被丢弃。
- **重复排空**：请求终态只入队一次，历史提交再按请求/消息标识做幂等保护；重复调用不会追加第二条回复。

### D5. 结构化响应解析、校验与一次修复

`DialogueResponseValidator` 为纯 C#、无第三方依赖的平面 JSON 校验器：

1. 原始内容按字符数检查 `<=4096`；只允许 JSON 对象，不支持 Markdown 代码围栏、数组、嵌套对象或尾随内容。
2. 对象必须恰有两个不重复字符串属性 `text` 与 `intent`；`intent` 的精确值为小写 `continue` 或 `leave`。缺字段、额外字段、重复字段、错误类型、非法 JSON、非法转义/代理项均以结构化码拒绝。
3. `text` 先 `Trim()`；若恰好以一个当前 NPC 名字 + `:` 或 `：` 开头（OrdinalIgnoreCase，只清一次），移除前缀并再次 Trim。按 `StringInfo` 文本元素计长度，要求 `1..200`；拒绝空文本、控制字符/换行。
4. 保守拒绝所有动作标记：ASCII/中文括号 `()[]{}（）［］【】｛｝` 与 `*`。不使用可能误伤正常文本的启发式“解释性话术”正则。
5. 重复规则只比较同一 NPC 最近 3 条成功 NPC 台词：按文本元素做大写不敏感折叠，移除空白、标点、符号与控制/格式字符后比较完全相等；不做语义相似度、词干或模糊匹配。命中时错误码为 `DuplicateOwnReply`。

校验错误码至少区分：`MalformedJson`、`MissingField`、`ExtraField`、`DuplicateField`、`WrongFieldType`、`InvalidIntent`、`EmptyText`、`TooLong`、`ControlCharacter`、`BracketedAction`、`DuplicateOwnReply`、`PayloadTooLarge`。

修复规则：

- 仅当第一次 Provider 返回成功但解析/校验失败时，调度器在同一请求内以 `Attempt=2` 和通用校正反馈码再次调用同一 Provider；不重新入队，不重置 5 秒总超时，不附上历史或原始非法台词以外的内容（通用码即可）。
- 第二次合法才提交一次成功结果，历史记录 `Attempts=2`；第二次仍非法则 `InvalidOutput`（保留最后校验码作为失败原因），不追加 NPC 台词，也不用固定台词冒充正常回复。
- ProviderUnavailable、Timeout、Cancelled、UnexpectedFailure 不自动重试；用户重新点击固定选项即发起新的 `RequestId` 请求。

### D6. 对话状态与内存历史模型

`DialogueConversationStore` 是所有者线程专用的纯 C# 状态，不引用 Unity、不持久化。每个 `NpcId` 拥有一个 `DialogueConversation`：

- `Revision`：每次接受新请求/取消旧 pending 递增。
- `PendingRequest`：当前至多一个 `{RequestId, Revision, Option, PlayerMessageId}`；不同 NPC 可各自拥有待处理请求。
- `Messages`：有界列表（默认最多 64 条）。每条 `DialogueMessage` 包含：唯一 `MessageId`、`NpcId`、`Speaker`（`Player | Npc | System`）、`Text`、`Intent`（`Continue | Leave | None`）、`SourceKind`（`FixedOption | MockProvider | Provider | System`）、`ProviderId`、追加时的不可变 `WorldTimeSnapshot`、可选 `FailureCode`/`FailureReason`、可选 `RequestId`/`Attempts`。
- 当追加超过 64 条时移除最旧记录；不从已移除记录恢复任何认知信息。最近三条成功 NPC 文本只从当前内存列表提取。

流程与语义：

1. 点击按钮先在主线程解析当前 NPC 的稳定 `NpcId`、显示名、职业与 `WorldRuntimeSession.CurrentSnapshot`。不可用时不提交，并在历史区显示明确不可用原因，按钮保持禁用。
2. 若该 NPC 已有 pending：先向调度器发 Cancel，并在该 NPC 历史写入系统取消记录（`Cancelled/Superseded`，保留原固定台词和请求标识），清空 pending。随后递增修订、追加玩家固定台词、建立新 pending 并发起新请求。
3. 新请求立即 `QueueFull` 时，直接为该 NPC 追加系统失败记录并清除 pending；否则等待完成。
4. 完成提交时，成功追加 NPC 记录（来源 Provider Kind+ProviderId、意图、尝试次数、完成时权威快照），失败追加系统记录（来源 Provider、失败分类/原因及“可再次点击对话选项重试”）。玩家记录时间取点击时快照；NPC/系统完成记录取所有者线程提交时快照。
5. `leave` 只存在于记录字段和 UI 标签；不改变 selected/行为/世界。

完整历史不进入 Provider、不进入日志原文。调试/测试可读取计数、消息元数据和失败码；界面只显示必要的来源、意图、时间与简短失败原因。

### D7. UI 交互、显示与并发行为

在现有 `Village/DebugCanvas/NpcRosterPanel` 下新增 `NpcDialoguePanelController`（Presentation），保留现有 `NpcRosterView` 负责名册、详情和观察对焦。控制器持有/暴露只读 `NpcRosterView` 的选中身份解析，不再让 `NpcRosterView` 自己禁用四个按钮或写空历史字符串；这样 UI 列表与对话会话职责分离，`NpcRosterView` 不引用 LLM。

按钮与固定台词（数组顺序与现有 `Dialogue0..3` 对象保持）：

| 索引 | 按钮 | 选项 | 玩家固定台词 | Mock 默认意图 |
|---:|---|---|---|---|
| 0 | 打招呼 | Greeting | `你好，{name}。` | `continue` |
| 1 | 闲聊 | SmallTalk | `今天过得怎么样？` | `continue` |
| 2 | 询问 | Inquire | `最近有什么需要帮忙的吗？` | `continue`（明确不接委托/不行动） |
| 3 | 告别 | Farewell | `我先走了，回头见。` | `leave` |

- 不加自由文本输入框；重试就是再次点击任一固定选项；取消由同 NPC 新请求取代旧 pending 触发，不另加第五/六个操作按钮。世界暂停时按钮仍可点击。
- 来源格式统一采用可读中文模板，例如 `[Day 1 08:05] 你（固定台词） > ...`、`[Day 1 08:05] 米拉（MOCK / MockLLMProvider / 意图：继续） > ...`、`[Day 1 08:05] 系统（MOCK / MockLLMProvider / 失败：Timeout） > 未收到回复；可再次点击对话选项重试。`；外部 Provider 后续显示 `PROVIDER / <id>`，不会把 Mock 说成真实 LLM。
- 现有历史文本区域为 360×120、无 `ScrollRect`；为保持可读性，只渲染最新 3 个显示位置（pending 时 pending 提示占其中一位，只显示前 2 条已提交记录），若历史更长先显示 `… 更早 N 条`；完整最近 64 条仍在内存，不新增滚动/布局资产。
- 无记录且无 pending 时显示“暂无对话记录”；有 pending 但无已提交记录时显示 `MockLLMProvider 正在回应…`，完成后被真实成功/失败记录替换。
- 初始空状态“暂无对话记录”和四个按钮的 `interactable` 由 `NpcDialoguePanelController.OnEnable` 负责：成功绑定后先写入空状态，再按当前选中 NPC 的身份与权威时间可用性启用或禁用按钮；`NpcRosterView` 不再调用 `SetHistoryEmpty`、不再移除/添加对话按钮监听，也不再写 `historyText`。
- 选择另一 NPC 只切换渲染视图，不取消/改写原 NPC 的 pending；同一 NPC 连点按 D4 的 latest-wins 处理。按钮在有有效身份/时间时保持可交互（允许连点被测试）；身份/时间不可用则禁用并显示具体原因。
- 历史文本缓存 `(selectedNpcId, conversationRevision, pendingRequestId)` 键，只在键变化时一次性拼接/写 TMP；稳定帧只做整数/引用比较和空完成队列检查，不格式化、不分配列表/字符串、不调用 Provider。

### D8. 主线程接线与 Unity 边界

`NpcDialoguePanelController` 是唯一 Unity 适配器：

- `OnEnable`（主线程）创建纯 C# `DialogueRuntime`（`DialogueConversationStore` + `LLMDialogueScheduler` + 默认 `MockLLMProvider` + `Task.Delay` 计时器）和新 `RuntimeSessionId`，缓存当前选中身份、绑定四个 `Button` 监听，并由控制器负责初始 `historyText = "暂无对话记录"` 与按钮 `interactable` 状态；`NpcRosterView` 不再写历史或控制对话按钮交互。
- 按钮 `onClick` 在主线程捕获 NPC 身份/世界时间快照、构造不可变 `DialogueRequest`、调用调度器 `TrySubmit`；不执行任何 Provider 逻辑或循环等待。
- `Update` 主线程最多排空 4 个完成结果；只有匹配当前会话/修订/请求标识的结果才提交给 store；随后仅在显示键变化时刷新 `historyText`。这是“排空通知”，不是每帧发请求，稳定帧 Provider 调用次数恒为 0。
- `OnDisable`/`OnDestroy` 在主线程解绑监听、取消所有请求、Dispose 调度器并丢弃内存历史；不在后台访问 `MonoBehaviour`、TMP、Transform 或任何 Unity 对象。
- 身份和时间只从现有 `NpcSimulationCoordinator`/`NpcRosterView` 与 `WorldBootstrap.Session.CurrentSnapshot` 只读获得；没有新增世界事件订阅、时钟或静态回调。若世界会话未初始化/已释放，控制器不能提交请求并显示不可用原因。

测试注入点：`hearthvale.llm` 的测试可见接口可替换 `ILLMProvider`、脚本计划、`ILLMDelay` 与调度器参数；Presentation 控制器提供 internal 的 `ReplaceRuntimeForTests(provider, delay, options)`（仅在测试程序集可见）和只读计数/历史快照。测试脚本与手动延迟不进入正式运行路径；正式默认固定为 Mock + real task delay。

### D9. RuntimeScenePolicy、Validator 与场景/资产影响

- `RuntimeScenePolicy.CustomRuntimePaths` 增加一条精确映射：`NpcDialoguePanelController` → `Village/DebugCanvas/NpcRosterPanel`。`NpcRosterView` 的既有精确路径不变；不使用通配符、不扩大 `StandardUiTypes`（仍只用现有 Button/TMP/Image/RectTransform 等标准 UI 类型）。
- `RuntimeScenePolicyTests`/`NpcRosterContractTests` 增加“控制器在批准精确路径时通过、出现在其他路径或额外未批准 MonoBehaviour 时失败”的断言；场景合同断言 `NpcRosterPanel` 恰有一个控制器、四个按钮顺序/中文标签不变、历史文本绑定存在、无自由文本输入控件。
- Apply 时只通过 Unity Editor/MCP 修改 `Assets/_Project/Scenes/Village.unity` 的现有 `NpcRosterPanel`：挂载控制器并绑定 `NpcRosterView`、`WorldBootstrap`（或已有等价只读来源）、`historyText`、四个既有按钮；保留所有原场景对象、GUID、层级和旧 `NpcNavigationPanel` 隐藏状态。不从 YAML 手工拼场景、不改 Prefab、不新增字体/头像/材质、不修改 ProjectSettings/第三方源码。
- `VillageNavigationValidator` 与 `VillageArtVillageValidator` 不需要逻辑改动；Apply 仍运行其回归验证，确认 21 锚点、双桥、净空/碰撞与全部 NPC 行为未受影响。`check-repository` 验证新增 `.meta`、无敏感文件/密钥。
- 不修改 `WorldClock`、`WorldRuntimeSession`、`NpcSimulationCoordinator`、`NpcRoutineDriver`、导航运行时或 `Hearthvale.Agents`；对话没有业务命令路径。

### D10. 测试矩阵

**EditMode（纯规则与合同，主要覆盖 `Hearthvale.LLM`）：**

| 主题 | 必须覆盖 |
|---|---|
| 解析/校验 | 合法 `{text,intent}`；名字 ASCII/全角前缀只清一次；1/200 边界与 0/201；原始载荷上限；非法 JSON、缺/多/重复字段、错误类型、非法 intent/转义；ASCII/中文括号、星号、控制/换行；最近 3 条成功 NPC 台词规范化重复拒绝、第 4 条旧记录不拦截、语义不同不拦截 |
| 修复 | 第一次非法→第二次合法只提交一次且尝试数 2；两次非法→`InvalidOutput` 不产生 NPC 行；ProviderUnavailable/UnexpectedFailure/Timeout/Cancelled 不自动重试 |
| 调度状态机 | 最大 2 并发、队列 8 与第 11 个 `QueueFull`；FIFO；手动时钟在 5 秒触发排队/运行超时且只结算一次；排队/运行取消收到令牌；Dispose 幂等且无后续交付；异常分类 |
| 主线程 | Provider 在线程池运行；后台完成只入队；非所有者线程排空调用被拒绝；空队列/稳定状态无 Provider 调用与无新分配路径 |
| 版本与历史 | `RuntimeSessionId`/`NpcId`/修订/请求 ID 不匹配丢弃；重复结果幂等；两个 NPC 历史隔离；64 条上限；每条来源/时间/意图/失败字段；Provider 输入断言不含历史/记忆/好感度；场景运行时重建清空 |
| 装配与策略 | `Hearthvale.LLM.asmdef` `noEngineReferences=true` 且仅引用 Core；`NpcDialoguePanelController` 精确路径，错误路径/额外类型失败；四个按钮标签/顺序、历史文本绑定；无自由文本；Noto 字体合同保持。`NpcRosterContractTests` 必须把旧“按钮 `interactable==false`”占位断言改为由控制器 `OnEnable` 后的 `interactable==true` 与空状态合同，不删除原测试 |

**PlayMode（正式 Village 真实 UI/生命周期与回归）：**

| 主题 | 必须覆盖 |
|---|---|
| 按钮到回复 | 五名 NPC 均可选；依次点击四个按钮，出现玩家固定台词、Mock 回复、`MOCK`/`MockLLMProvider` 来源与意图；历史替换空状态；无自由文本。既有 `NpcRosterPlayModeTests.DialogueButtonsAndSelectionHaveNoSideEffects` 不删除，改写为 `DialogueButtonsProduceRepliesWithoutNpcBehaviorSideEffects`，原“按钮禁用/固定空串/历史为 0”断言改为“按钮可交互、点击产生玩家行 + Mock 回复、无 NPC 行为副作用”；`RosterPanelShowsFiveChineseEntriesWithPortraitsAndLiveDetail` 与 `FormalVillageHasFiveAgentsAndHiddenLegacyPanel` 的旧禁用/空历史假设一并同步 |
| 失败与重试 | 注入 ProviderUnavailable、两次非法、Timeout、QueueFull、同 NPC 连点 cancellation；系统失败/取消行可见、不伪装 NPC 成功；再次点击同一/任一固定选项可成功重试 |
| 并发与切换 | 门控请求下连点 latest-wins；切 NPC 后完成只写原 NPC，当前新选 NPC 不变；回选可见原结果；不出现跨 NPC 文本 |
| 场景重载 | 请求未完成时卸载/重载 Village，释放旧 Provider 结果后新面板历史为空、无旧回调、无旧文本 |
| 行为隔离与暂停 | 暂停世界并冻结驱动时，成功/失败/取消/`leave` 前后时钟快照、五名 NPC 位置/Needs/Activity/导航/占用/Transform 不变；世界运行时不产生对话驱动的导航/日程命令 |
| 非阻塞与稳定帧 | Provider 门控期间多帧仍推进世界、UI 仍可切换/响应；释放后仅在后续完成排空时刷新；稳定 12+ 帧不增加 Provider 调用/历史格式次数 |
| 视觉与回归 | 在真实 Game View 截图确认中文不豆腐块、来源/失败/重试可读、无裁切；旧面板仍隐藏；观察对焦/五名 agent/21 锚点/导航与艺术 Validator、全量 EditMode/PlayMode、Windows Development Build smoke 按现有验收流程执行并如实记录 |

## Risks / Trade-offs

- **[5 秒总超时包含排队和重试]** → Mock 与未来低延迟 Provider 可接受；真实慢模型需要后续 Change 通过配置或专门预算调整，不能在本次偷偷改宽。超时测试用可注入时钟，避免不稳定睡眠。
- **[不协作取消的 Provider 会占住并发槽]** → 终态仍及时可见，但后续请求可能排队超时；这是 `Task` 无法强杀协作任务时的诚实边界。Mock 和契约要求 Provider 观察 Token，并在测试中验证。
- **[无固定兜底会降低对话连续性]** → 本 Change 优先保证失败不冒充成功；失败以系统记录和再次点击重试替代固定告别。未来若需体验兜底，应单独定义来源与行为。
- **[重复只做规范化完全匹配]** → 只能阻止完全重复，不能阻止语义复述；本 Change 不引入 NLP/语义判断，避免误杀和依赖成本。
- **[历史只在内存且 UI 只显示最近 3 个位置]** → 不满足长期记忆/回放，但满足本轮不持久化、不泄漏认知且适配 360×120 既有文本区；64 条模型保留给当前会话和测试，重载清空。
- **[场景挂接依赖 Unity Editor]** → 若不通过 Editor 保存控制器引用，会出现 Missing Script/空引用；必须用 MCP/Editor 挂接、检查 Console、运行 Validator/场景合同并实际 Game View 截图，不以 YAML 手改或只写 C# 代替。
- **[同 NPC 连点会留多条取消记录]** → 这是可见、可重试的真实历史，避免静默丢弃玩家点击；最新请求仍独占 NPC 后续回复，稳定帧不重排。

## Migration Plan

1. 等待负责人审核并明确批准本 Proposal/Design/Specs/Tasks；批准前不进入 Apply，不改场景/资产/正式 Specs/历史归档。
2. Apply 首步新增 `Hearthvale.LLM` 纯 C# 程序集、测试可见注入点与 EditMode 纯规则/调度/历史测试；在 `Hearthvale.Presentation` 加单向引用。
3. 将 `NpcRosterView` 的禁用占位与空历史职责移除或缩到只读显示适配器；新增 `NpcDialoguePanelController` 及 `RuntimeScenePolicy` 精确路径；补 `RuntimeScenePolicy`/场景合同测试。
4. 经 Unity Editor/MCP 在 `Village/DebugCanvas/NpcRosterPanel` 挂接控制器并绑定既有四按钮/历史文本/只读数据源；刷新、等待编译、读取 Console，确认无 Missing Script。
5. 先跑定向 EditMode（纯层与合同）与 PlayMode（按钮/失败/切 NPC/重载/行为隔离/稳定帧），再跑全量相关套件、Navigation/Art Validator、`check-repository` 与 Windows Development Build smoke；进入 Play Mode 实际点按钮并保存成功/失败/来源标注的 Game View 证据。
6. 如出现失败，按 AGENTS 最多三次修复同一假设；不得删除断言、跳过测试或把未验证行为写成通过。最终报告区分已验证、未验证、已知限制与证据路径。
7. 回滚：删除新 `Hearthvale.LLM` 文件夹/`.meta` 与测试引用，移除场景控制器组件/引用并恢复 `NpcRosterView` 旧禁用占位逻辑与 `RuntimeScenePolicy` 条目。无存档/数据库迁移，回滚不触及既有 NPC/世界/相机资产。

## Open Questions

无阻塞 Open Question。真实 Provider 端点/模型、Embedding/Top-K、长期记忆、自由输入和委托执行均明确留待后续 Change；本设计只固定本轮 Mock、超时、校验和内存历史的边界。