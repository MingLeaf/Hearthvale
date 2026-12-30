# llm-dialogue-provider Specification

## Purpose

提供与 Unity 表现层解耦的纯 C# LLM Provider、异步请求调度、结构化对话响应校验与每 NPC 内存历史，使离线 Mock 对话可重复验证，超时、取消和非法输出保持可见，过期结果不能写入错误 NPC，同时保证不阻塞主线程、不修改权威世界状态。

## Requirements

### Requirement: Offline Mock provider is deterministic, replaceable, and truthfully identified

系统 SHALL 通过可替换的 Provider 契约发起对话生成，并在本 Change 中仅启用离线确定性 Mock Provider。正式对话链路 MUST NOT 发起真实网络请求、读取 API Key 或伪装为真实 LLM；每个 Provider 结果 MUST 暴露稳定的 Provider 标识及来源类型（Mock 或外部 Provider），供历史与 UI 原样标注。Provider 请求 MUST 携带玩家本次发言文本（自由输入或快捷短语固定台词）与可选的快捷选项提示，且不得由提示决定意图。Mock Provider MUST 支持测试注入延迟/阻塞、超时、取消协作、异常和非法输出，并按脚本顺序产生确定性结果。

#### Scenario: Default Mock dialogue is offline and deterministic

- **WHEN** 两个全新运行实例以相同身份、相同玩家输入文本和相同调用顺序使用默认 Mock Provider
- **THEN** 两次返回的原始结果序列相同，整个过程不创建网络客户端、不读取 API Key，且结果来源标记为 Mock

#### Scenario: Mock behavior is injectable for failure paths

- **WHEN** 测试为 Mock Provider 依次配置阻塞后完成、抛出不可用异常、返回非法载荷和返回合法载荷
- **THEN** Provider 按配置顺序逐次产生对应行为；阻塞调用仅在测试释放或取消后结束，取消令牌被协作观察，未配置的额外调用可见失败而不是静默返回成功

#### Scenario: Provider source is never misrepresented

- **WHEN** 消费者读取任一成功或失败结果
- **THEN** 结果包含稳定 Provider 标识与 Mock/外部来源类型；Mock 结果在历史与面板中明确标注为 Mock，不显示成真实模型回复

### Requirement: Asynchronous scheduling is bounded, main-thread safe, and lifecycle complete

对话请求 SHALL 由纯 C# 调度器在后台执行，并通过所有者线程显式排空完成队列交付结果。正式 UI 默认限制为最多 `2` 个并发 Provider 调用、最多 `8` 个排队请求，单请求自接受到终态的总超时为 `5` 秒真实时间（覆盖排队与全部尝试）；队列满时 MUST 立即返回可见的 `QueueFull` 失败。后台线程 MUST NOT 调用任何 Unity 对象、UI 回调或对话历史写入；稳定帧 MUST NOT 发起 Provider 调用。

#### Scenario: Concurrency and queue limits are enforced

- **WHEN** 测试同时提交 11 个均阻塞的请求且并发上限为 2、排队上限为 8
- **THEN** 任意时刻最多 2 个 Provider 调用处于活动状态，按接受顺序最多再排队 8 个，第 11 个立即以 `QueueFull` 失败，且不覆盖或丢弃已接受请求

#### Scenario: Timeout produces one terminal outcome without blocking the owner

- **WHEN** 一个已接受请求在可注入时钟推进到 5 秒后仍未完成，或多个请求同时阻塞
- **THEN** 每个到期请求只产生一次 `Timeout` 终态、取消底层调用并释放其排队/运行责任；所有者线程在等待期间仍可正常渲染与推进帧，不会同步等待 Provider

#### Scenario: Cancellation reaches queued and running work

- **WHEN** 调用方取消一个排队请求或一个已开始执行的请求
- **THEN** 排队请求不再启动，运行请求收到取消令牌并以 `Cancelled` 终态结算；取消幂等，迟到成功结果不会再被交付为成功

#### Scenario: Exceptions are classified and never swallowed

- **WHEN** Provider 抛出已分类不可用异常、任意其他异常，或返回无法满足契约的内容
- **THEN** 结果分别标记为 `ProviderUnavailable`、`UnexpectedFailure` 或 `InvalidOutput`，不崩溃主线程、不静默当作成功，且失败原因可被历史记录

#### Scenario: Disposal cancels outstanding work and suppresses delivery

- **WHEN** 所有者在请求排队或运行期间销毁调度器
- **THEN** 所有未完成请求被取消、队列被清空，Dispose 幂等；释放后任何后台完成都不得进入完成队列或触发所有者回调

#### Scenario: Completions are delivered only on the owner thread

- **WHEN** Provider 在后台线程完成一个请求
- **THEN** 后台只写入线程安全完成队列；只有所有者线程显式排空时才执行历史提交与 UI 更新，后台线程不访问 Unity 对象

### Requirement: Structured dialogue responses are strictly validated before display

Provider 返回的原始内容 SHALL 在显示或写入历史前解析为仅含 `text`（字符串）与 `intent`（`continue` 或 `leave`）的 JSON 对象。解析与校验 MUST：限制原始载荷不超过 4,096 个字符；拒绝缺失、重复或额外字段、错误类型与非法 JSON；去除首尾空白；仅清除一个与当前 NPC 名字匹配且后接 `:` 或 `：` 的角色名前缀；清理后的台词 MUST 为 1–200 个 Unicode 文本元素；拒绝换行/控制字符、ASCII 或中文括号以及星号动作标记；拒绝与同一 NPC 最近 `3` 条成功 NPC 台词规范化后完全相同的文本。重复规范化 MUST 忽略大小写、空白、标点与符号，不进行语义相似度判断。

#### Scenario: Valid structured response is accepted and cleaned

- **WHEN** Provider 返回 `{"text":"米拉：你好，旅行者。","intent":"continue"}` 且当前 NPC 名为米拉
- **THEN** 校验通过，显示文本为 `你好，旅行者。`，意图为 `continue`

#### Scenario: Length and field contract are enforced

- **WHEN** 响应为空文本、超过 200 个文本元素、缺少字段、包含额外字段、重复字段、非法 JSON、`intent` 非 `continue`/`leave` 或原始载荷超过 4,096 字符
- **THEN** 响应被拒绝并给出对应结构化校验错误，不截断成伪合法台词，也不进入 NPC 对话历史

#### Scenario: Stage directions and controls are rejected

- **WHEN** 清理后的文本包含 `()`、`[]`、`{}`、`（）`、`［］`、`【】`、星号动作标记或换行/控制字符
- **THEN** 校验失败并报告可见的非法输出原因，不把动作描写显示为说话台词

#### Scenario: Recent duplicate own reply is rejected

- **WHEN** 候选台词与同一 NPC 最近 3 条成功 NPC 台词之一在忽略大小写、空白、标点和符号后完全相同
- **THEN** 校验以 `DuplicateOwnReply` 失败；语义相似但规范化文本不同的台词不因本规则被拒绝

### Requirement: Invalid output receives at most one repair attempt and failures stay explicit

仅结构化解析或校验失败 MAY 触发一次自动修复重试，因此单请求最多调用 Provider `2` 次；重试 MUST 使用同一总超时预算和通用校验错误反馈，不得向 Provider 增加记忆、好感度或完整历史。第二次仍失败时 MUST 以 `InvalidOutput` 可见失败结算，不发布非法台词、不伪造正常模型回复，也不使用冒充正常回复的固定兜底。Provider 不可用、超时、取消和意外异常 MUST NOT 自动重试，允许调用方稍后发起新请求。

#### Scenario: One repair recovers invalid output

- **WHEN** 第一次 Provider 输出非法，第二次在同一超时预算内返回合法响应
- **THEN** 只提交第二次的合法台词一次，请求记录尝试次数 2，第一次非法文本不出现在界面或历史

#### Scenario: Second invalid output becomes explicit failure

- **WHEN** Provider 两次都返回非法输出，或修复重试触及原始总超时
- **THEN** 请求以一次 `InvalidOutput` 或 `Timeout` 终态失败并显示原因，不追加 NPC 成功台词，不产生固定告别或任何看似模型成功的回复

#### Scenario: Transport-like failure is not silently retried

- **WHEN** Provider 第一次即抛出不可用异常、返回超时或被取消
- **THEN** Provider 只被调用一次，结果以对应失败分类可见结算；用户可再次点击对话选项发起新的请求

### Requirement: Per-NPC dialogue history is isolated, bounded, and in-memory only

每个 NPC SHALL 拥有按稳定 `NpcId` 隔离的内存历史；每条记录 MUST 包含唯一消息标识、说话者（玩家/NPC/系统）、文本、意图（`continue`/`leave`/无）、来源（快捷短语、自由输入或 Provider 标识与类型）、追加时的权威世界时间快照，以及失败时的结构化失败分类与原因。每 NPC 默认最多保留 `128` 条记录，超出时移除最旧记录；完整内存历史 MUST 可被历史面板读取。历史 MUST NOT 持久化、写入数据库或成为 Needs/Utility/日程/导航/认知输入。发给 Provider 的对话上下文 MUST 仅包含 NPC 显示名、职业、玩家本次发言文本、可选快捷选项提示、尝试序号及通用修复反馈，不包含历史、记忆或好感度。

#### Scenario: Different NPC histories never mix

- **WHEN** 米拉与塞拉分别完成数次对话
- **THEN** 每人的玩家、NPC 与系统记录只出现在各自稳定 `NpcId` 的历史中，双方条目数量和内容互不影响

#### Scenario: History records truthful provenance and time

- **WHEN** 一条玩家快捷短语、一条玩家自由输入、Mock 成功回复和系统失败记录被追加
- **THEN** 每条都包含对应说话者、来源（快捷短语/自由输入/Provider）、文本、意图/无、权威时间快照；失败记录还包含分类与原因，且不会显示成 NPC 发言

#### Scenario: Provider receives no memory or affection context

- **WHEN** 检查任一首次请求、重复请求与校验修复请求的 Provider 输入
- **THEN** 仅存在 NPC 显示名、职业、玩家本次发言文本、可选快捷选项提示、尝试序号与通用校验反馈；不存在历史台词、其他 NPC 数据、记忆、好感度或世界状态快照

#### Scenario: History is bounded and non-persistent

- **WHEN** 单个 NPC 超过 128 条记录，或 Village 卸载并重新加载
- **THEN** 超出上限时只移除该 NPC 最旧记录；新场景所有 NPC 历史初始为空并显示“暂无对话记录”，旧会话记录不可恢复

### Requirement: Stale, duplicate, or cross-session completions cannot be committed

每个请求 SHALL 携带不可变 `NpcId`、会话实例标识、会话修订号和唯一请求标识。完成结果 MUST 仅在所有者线程上、且三项元数据仍匹配该 NPC 当前待处理请求时提交；切换当前选中 NPC 不改变原请求的归属，结果仍只提交到原 `NpcId`。被新请求取代、已取消、已超时、重复交付或来自旧场景/旧运行实例的结果 MUST 被丢弃且不得重复追加记录或更新当前选中 NPC 的历史。

#### Scenario: New request supersedes older completion

- **WHEN** 同一 NPC 的第一个请求尚未完成时又点击第二个选项
- **THEN** 第一个请求被取消并向该 NPC 记录可见取消原因；即使其后台结果稍后到达也不会追加 NPC 回复，只有第二个请求可以提交终态

#### Scenario: Selection change does not reroute a pending result

- **WHEN** 玩家为米拉发起请求后立即选中布兰，然后米拉的请求完成
- **THEN** 结果只追加到米拉历史，布兰历史保持原样；重新选中米拉可看到她的回复

#### Scenario: Scene reload rejects late old results

- **WHEN** 旧 Village 的请求尚未完成时场景卸载并加载新 Village，随后旧 Provider 才完成
- **THEN** 旧结果因会话标识不匹配而被丢弃，新面板历史保持为空，不显示旧 NPC 回复或旧失败

#### Scenario: Duplicate completion is idempotent

- **WHEN** 同一请求终态被重复排空或重复提交
- **THEN** 仅第一次有效提交生效，消息标识防止产生重复历史条目

### Requirement: Dialogue execution never mutates the authoritative world or NPC simulation

对话请求提交、Provider 执行、响应校验、历史写入和 UI 展示 SHALL 只读取身份/时间快照并更新对话区内存状态；MUST NOT 调用或修改 `WorldClock`、`WorldRuntimeSession`、Needs/Utility、日程、导航、锚点占用、NPC 或相机、玩家 Transform。发起对话前的玩家自动接近由 `dialogue-approach` 能力单独规定，仅经玩家 `CharacterController` 移动玩家自身，不属于本能力的对话请求链路。结构化 `intent` 仅作为对话数据记录，`leave` MUST NOT 关闭行为、移动 NPC 或执行任何动作。

#### Scenario: Paused simulation remains untouched by dialogue

- **WHEN** 世界暂停且五名 NPC 位置、需求、活动、导航、占用和时钟快照固定时，玩家为任一 NPC 完成成功、失败和取消对话
- **THEN** 上述所有权威状态与快照保持不变，只有对应 NPC 的内存对话历史与面板文本变化

#### Scenario: Running simulation receives no dialogue-driven command

- **WHEN** 世界以任意批准倍率运行且玩家点击全部快捷短语并发送自由文本，其中 Mock 返回 `continue` 或 `leave`
- **THEN** 对话链路不提交新的日程、Utility 或导航命令，不改变 NPC 移动/动画所有权；NPC 仅继续其原有模拟行为

#### Scenario: Dialogue remains available while world time is paused

- **WHEN** 世界暂停且世界时间快照不再前进时玩家点击任一快捷短语或发送合法自由文本
- **THEN** 请求仍按真实时间超时规则完成或失败，记录使用当前不可变权威快照，且不会恢复或推进世界时间

### Requirement: Dialogue intent is decided by the model response, not by the input control

`continue` 或 `leave` 意图 MUST 只来自模型的结构化响应；快捷短语按钮、输入框或任何 UI 控件 MUST NOT 写死、覆盖或推断意图。默认 Mock Provider MUST 按玩家输入文本确定性判定：包含批准的告别词（如“再见”“拜拜”“告辞”“回头见”“先走了”“下次见”“晚安”）时返回 `leave`，其余返回 `continue`；快捷选项提示仅作为上下文提示，不得强制意图。意图仍只作为对话数据记录，不执行任何行为。

#### Scenario: Intent comes from the model response for quick phrases and free text

- **WHEN** 玩家点击“告别”快捷短语（固定台词含告别词）或发送含告别词的合法自由文本，随后再点击“打招呼”或发送不含告别词的合法文本
- **THEN** Mock 对前者返回 `leave`、对后者返回 `continue`，面板显示模型返回的意图而不是由控件类型决定

#### Scenario: Quick option hint never forces the intent

- **WHEN** 玩家输入不含告别词的合法文本，即使请求附带“告别”快捷选项提示
- **THEN** Mock 返回 `continue`，面板显示“继续”意图

#### Scenario: Model intent is recorded but never executed

- **WHEN** 任一 Provider 响应返回 `intent` 为 `leave`
- **THEN** 该意图只记录在对话历史与显示中，不关闭对话、不移动 NPC、不改变任何 NPC 行为或世界状态

### Requirement: Player free-text input is validated before submission

玩家自由文本在提交前 MUST 先做 Trim、非空、长度不超过 `100` 个 Unicode 文本元素、拒绝控制字符（含换行、制表与 C0/C1 控制字符）的校验。非法输入 MUST 显示可见原因且 MUST NOT 提交请求、写入历史、创建待处理或递增修订；合法输入 MUST 以 Trim 后文本作为玩家发言传给 Provider。快捷短语固定台词 MUST 同样通过该校验。

#### Scenario: Trimmed valid input is submitted verbatim

- **WHEN** 玩家输入前后带空白的中文文本并发送
- **THEN** 提交的玩家发言为 Trim 后的文本，历史与 Provider 请求均使用该文本

#### Scenario: Empty or whitespace-only input is rejected visibly

- **WHEN** 玩家发送空字符串或仅含空白字符的输入
- **THEN** 面板显示可见原因，不提交请求、不写历史、不进入待处理

#### Scenario: Overlong input is rejected without truncation

- **WHEN** 玩家输入超过 `100` 个 Unicode 文本元素的文本并发送
- **THEN** 面板显示可见原因，不提交请求，也不截断成伪合法文本

#### Scenario: Control characters are rejected

- **WHEN** 玩家输入包含换行、制表或其他控制字符的文本并发送
- **THEN** 面板显示可见原因，不提交请求、不写历史

#### Scenario: Rejected input does not change conversation state

- **WHEN** 当前 NPC 已有历史或待处理请求时玩家输入非法文本
- **THEN** 该 NPC 的历史条数、修订号与待处理请求保持不变，已有待处理请求不被取消
