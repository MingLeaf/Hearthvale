# llm-dialogue-provider Specification

## Purpose

提供与 Unity 表现层解耦的纯 C# LLM Provider、异步请求调度、结构化对话响应校验与每 NPC 内存历史，使离线 Mock 对话可重复验证，超时、取消和非法输出保持可见，过期结果不能写入错误 NPC，同时保证不阻塞主线程、不修改权威世界状态。并支持 NPC↔NPC 成对短对话的同步 Mock 台词来源与双方镜像历史（来源 NpcConversation、对方标注、中性失败文案）。

## Requirements

### Requirement: Offline Mock provider is deterministic, replaceable, and truthfully identified

系统 SHALL 通过可替换的 Provider 契约发起对话生成，玩家对话默认启用离线确定性 Mock，仅显式选择真实模式才可按配置访问 DeepSeek 或 Ollama。Mock 和 NPC↔NPC 同步台词来源 MUST NOT 发起真实网络请求、读取 API Key 或伪装为真实 LLM。每个 Provider 结果 MUST 暴露稳定的 Provider 标识及来源类型（Mock 或外部 Provider），供历史与 UI 原样标注。玩家发言轮次的 Provider 请求 MUST 携带玩家本次发言文本（自由输入或快捷短语固定台词）与可选的快捷选项提示，且不得由提示决定意图。补话 MUST 使用独立的无玩家发言轮次，不填造玩家台词或快捷提示。Mock Provider MUST 支持测试注入延迟/阻塞、超时、取消协作、异常和非法输出，并按脚本顺序产生确定性结果。

#### Scenario: Default Mock dialogue is offline and deterministic

- **WHEN** 两个全新运行实例以相同身份、角色卡、意愿判定、相同玩家输入文本和相同调用顺序使用默认 Mock Provider
- **THEN** 两次返回的原始结果序列相同，整个过程不创建网络客户端、不读取 API Key，且结果来源标记为 Mock

#### Scenario: Mock behavior is injectable for failure paths

- **WHEN** 测试为 Mock Provider 依次配置阻塞后完成、抛出不可用异常、返回非法载荷和返回合法载荷
- **THEN** Provider 按配置顺序逐次产生对应行为；阻塞调用仅在测试释放或取消后结束，取消令牌被协作观察，未配置的额外调用可见失败而不是静默返回成功

#### Scenario: Provider source is never misrepresented

- **WHEN** 消费者读取任一成功或失败结果
- **THEN** 结果包含稳定 Provider 标识与 Mock/外部来源类型；Mock 结果明确标注为 Mock，外部结果标注实际服务，未调用服务的调度或配置失败只标明对应阶段，不伪造调用来源

#### Scenario: Mock follows the current speaker

- **WHEN** 五人分别进入首轮、补话与要求结束轮次
- **THEN** 离线模板按本人风格和语气档位输出，补话可追问、换题或告别，命中时按当前原因婉拒或告别，无网络和假玩家行。

### Requirement: Asynchronous scheduling is bounded, main-thread safe, and lifecycle complete

对话请求 SHALL 由纯 C# 调度器在后台执行，并通过所有者线程显式排空完成队列交付结果。正式 UI 默认限制为最多 `2` 个并发 Provider 调用、最多 `8` 个排队请求，单请求自接受到终态采用真实时间总预算，Mock 默认 `5` 秒，真实模式默认 `30` 秒且可配置，覆盖排队、所有传输、回退、校验与修复；队列满时 MUST 立即返回可见的 `QueueFull` 失败。后台线程 MUST NOT 调用任何 Unity 对象、UI 回调或对话历史写入；稳定帧 MUST NOT 发起 Provider 调用。

#### Scenario: Concurrency and queue limits are enforced

- **WHEN** 测试同时提交 11 个均阻塞的请求且并发上限为 2、排队上限为 8
- **THEN** 任意时刻最多 2 个 Provider 调用处于活动状态，按接受顺序最多再排队 8 个，第 11 个立即以 `QueueFull` 失败，且不覆盖或丢弃已接受请求

#### Scenario: Timeout produces one terminal outcome without blocking the owner

- **WHEN** 一个已接受请求在可注入时钟推进到配置的总截止点后仍未完成，或多个请求同时阻塞
- **THEN** 每个到期请求只产生一次 `Timeout` 终态、取消底层调用，未开始的任务不再运行，未退出的调用继续占用并发槽直到实际退出；所有者线程在等待期间仍可正常渲染与推进帧，不会同步等待 Provider

#### Scenario: Cancellation reaches queued and running work

- **WHEN** 调用方取消一个排队请求或一个已开始执行的请求
- **THEN** 排队请求不再启动，运行请求收到取消令牌并以 `Cancelled` 终态结算；取消幂等，迟到成功结果不会再被交付为成功

#### Scenario: Exceptions are classified and never swallowed

- **WHEN** 单服务或回退链的最后一个 Provider 抛出已分类不可用异常、任意其他异常，或返回无法满足契约的内容
- **THEN** 结果分别标记为 `ProviderUnavailable`、`UnexpectedFailure` 或 `InvalidOutput`，不崩溃主线程、不静默当作成功，且失败原因可被历史记录

#### Scenario: Disposal cancels outstanding work and suppresses delivery

- **WHEN** 所有者在请求排队或运行期间销毁调度器
- **THEN** 所有未完成请求被取消、队列被清空，Dispose 幂等；释放后任何后台完成都不得进入完成队列或触发所有者回调

#### Scenario: Completions are delivered only on the owner thread

- **WHEN** Provider 在后台线程完成一个请求
- **THEN** 后台只写入线程安全完成队列；只有所有者线程显式排空时才执行历史提交与 UI 更新，后台线程不访问 Unity 对象

### Requirement: Structured dialogue responses are strictly validated before display

发布前 MUST 严格校验 ≤4096 字符的 JSON 对象，必含字符串 `text` 和 `intent`（`continue` 或 `leave`）。仅启用赴约的玩家自由文本轮可另含 `request` 或 `requestDeclined:true`，两者互斥。台词清理后须为 1–300 个 Unicode 文本元素、一至三句，禁止动作、括号、换行、控制字符与最近三条自身成功台词的规范化重复。

#### Scenario: Valid structured response is accepted and cleaned

- **WHEN** Provider 返回 `{"text":"米拉：你好，旅行者。","intent":"continue"}` 且当前 NPC 名为米拉
- **THEN** 先检查控制字符，再去首尾空白，仅清除一个与本人名字匹配且后接 `:` 或 `：` 的前缀并再次去首尾空白。校验通过，显示文本为 `你好，旅行者。`，意图为 `continue`

#### Scenario: Length and field contract are enforced

- **WHEN** 响应为空文本、超过 300 个文本元素、缺少字段、包含额外字段、重复字段、非法 JSON、`intent` 非 `continue`/`leave` 或原始载荷超过 4,096 字符
- **THEN** 响应被拒绝并给出对应结构化校验错误，不截断成伪合法台词，也不进入 NPC 对话历史

#### Scenario: Stage directions and controls are rejected

- **WHEN** 台词原文（含首尾）或清理后的文本包含 `()`、`[]`、`{}`、`（）`、`［］`、`【】`、星号动作标记或换行/控制字符
- **THEN** 校验失败并报告可见的非法输出原因，不把动作描写显示为说话台词

#### Scenario: Recent duplicate own reply is rejected

- **WHEN** 候选台词与同一 NPC 最近 3 条成功 NPC 台词之一在忽略大小写、空白、标点和符号后完全相同
- **THEN** 校验以 `DuplicateOwnReply` 失败；不做语义相似度判断，语义相似但规范化文本不同的台词不因本规则被拒绝

#### Scenario: RP01 The optional request is strictly parsed

- **WHEN** 同一有效自由文本轮次分别收到旧双字段 JSON、合法的 `{"text":"我可以去井边等你。","intent":"continue","request":{"type":"go_to","place":"market_well"}}`，以及带 null、数组、缺失/额外/重复嵌套字段、错型、未知 type/place 或附加时长的版本
- **THEN** 旧回复有效但不产生候选。request 必须恰含两个字符串 type（仅 go_to）和 place（精确匹配游戏提供的规范公开键），只有合法对象产生候选，其余返回结构化非法输出错误。未启用能力的轮次即使收到同一合法对象也以非法输出处理

#### Scenario: Multi-sentence replies remain a single message

- **WHEN** 分别输入 200、201、300、301 个文本元素，包含组合字符及合法两句或三句，再测四句或边缘换行
- **THEN** 按 。？！.?! 分隔非空句段，连续终止符只算一处，末尾非空段也计数。前三个长度通过，后一个长度、四句及换行失败。通过的每条仅追加一条消息，整条参与最近三条去重，不分气泡。

#### Scenario: A declined proposal is explicit

- **WHEN** 可赴约自由文本收到 true 婉拒标记，或收到 false、字符串、null、重复、和 request 并存、快捷短语、补话、NPC 间台词等无权限轮次带标记
- **THEN** 仅首种合法，产生婉拒信号而无地点执行，其余均非法。

### Requirement: Invalid output receives at most one repair attempt and failures stay explicit

仅结构化解析或校验失败 MAY 触发一次自动修复重试，单请求最多 `2` 个逻辑生成轮次（首次与修复），单服务最多调用两次，`auto` 可额外进行一次单向服务切换，全链最多三次实际调用；重试 MUST 使用同一总超时预算和通用校验错误反馈，保持原角色卡、对象好感与档位、工作和疲劳档、补话上下文与意愿指令不变，不重掷，不增加记忆、旧输出或历史。修复台词仍非法时 MUST 以 `InvalidOutput` 可见失败结算，不发布非法台词、不伪造正常模型回复，也不使用冒充正常回复的固定兜底。不可用与传输超时 MUST NOT 触发同服务重发，只有 `auto` 中 DeepSeek 失败且尚有余量时才允许换用 Ollama。总超时、取消、释放和意外程序异常 MUST NOT 自动重试或回退，允许调用方稍后发起新请求。

#### Scenario: One repair recovers invalid output

- **WHEN** 第一轮取得的非空台词校验失败，修复轮次在同一超时预算内返回合法响应
- **THEN** 只提交第二次的合法台词一次，请求记录尝试次数 2，第一次非法文本不出现在界面或历史

#### Scenario: Second invalid output becomes explicit failure

- **WHEN** 首次和修复轮次都返回非法台词，或修复重试触及原始总超时
- **THEN** 请求以一次 `InvalidOutput` 或 `Timeout` 终态失败并显示原因，不追加 NPC 成功台词，不产生固定告别或任何看似模型成功的回复

#### Scenario: Transport-like failure is not silently retried

- **WHEN** 单服务模式的 Provider 第一次即抛出不可用异常、返回超时或被取消
- **THEN** Provider 只被调用一次，结果以对应失败分类可见结算；用户可再次点击对话选项发起新的请求

#### Scenario: RP02 An illegal destination cannot publish a promise

- **WHEN** Provider 返回「好，我这就去」并附白名单外目的地，修复轮分别返回合法对象、仍非法的对象或省略 request 的普通回复或仅带婉拒标记的回复
- **THEN** 只对合法对象继续游戏受理；非法首轮台词从不发布。其余修复结果以已有 `InvalidOutput` 结算，不显示 NPC 承诺、不创建行为，原总预算耗尽则以 `Timeout` 结算

### Requirement: Per-NPC dialogue history is isolated, bounded, and in-memory only

每个 NPC SHALL 拥有按稳定 `NpcId` 隔离的内存历史；每条记录 MUST 包含唯一消息标识、说话者（玩家/本 NPC/其他 NPC/系统）、文本、意图（`continue`/`leave`/无）、来源（快捷短语、自由输入、Provider 标识与类型或 NPC 对话）、追加时的权威世界时间快照，以及失败时的结构化失败分类与原因；NPC↔NPC 记录还 MUST 标注对方 `NpcId` 与显示名。每 NPC 默认最多保留 `128` 条记录，超出时移除最旧记录；完整内存历史 MUST 可被历史面板读取。历史 MUST NOT 持久化、写入数据库或成为 Needs/Utility/日程/导航/认知输入。回复、修复和补话 MUST 仅使用当前角色和互动白名单，禁止发送历史。NPC 间同步 Mock 仅取双方身份、上一句、当前说话者风格、意愿结果和本地去重所需数据。唯一历史例外为真实玩家会话结束时单独评估。

#### Scenario: Different NPC histories never mix

- **WHEN** 米拉与塞拉分别完成数次对话
- **THEN** 每人的玩家、NPC 与系统记录只出现在各自稳定 `NpcId` 的历史中，双方条目数量和内容互不影响

#### Scenario: History records truthful provenance and time

- **WHEN** 一条玩家快捷短语、一条玩家自由输入、Mock 成功回复和系统失败记录被追加
- **THEN** 每条都包含对应说话者、来源（快捷短语/自由输入/Provider）、文本、意图/无、权威时间快照；失败记录还包含分类与原因，且不会显示成 NPC 发言

#### Scenario: Provider receives no memory or affection context

- **WHEN** 检查独立结束评估的输入，或检查任何回复轮次对非当前对象的数据隔离
- **THEN** 评估仅有裁剪发言，无记忆或好感上下文。回复轮次仍禁记忆、其他关系及账本，仅放行本人对当前对象的值与语气档。

#### Scenario: Reply context contains only the current persona and interaction

- **WHEN** 检查任一首次请求、重复请求与校验修复请求的 Provider 输入
- **THEN** 仅有公共规则、本人显示名、职业、性格、喜欢、讨厌、风格、自身标签、对当前对象的好感值与语气档、工作标志、疲劳档位和命中要求与原因（如有），以及本次玩家发言、可选快捷提示、尝试序号、通用反馈。可赴约轮另有规范公开键、中文称呼及候选/婉拒格式。补话用沉默秒数与指令替代玩家输入。无历史、记忆、其他人资料、概率公式、初值、完整账本或世界快照。

#### Scenario: History is bounded and non-persistent

- **WHEN** 单个 NPC 超过 128 条记录，或 Village 卸载并重新加载
- **THEN** 超出上限时只移除该 NPC 最旧记录；新场景所有 NPC 历史初始为空并显示“暂无对话记录”，旧会话记录不可恢复

#### Scenario: NPC-to-NPC records carry speaker, counterpart, and source

- **WHEN** 米拉与布兰完成一段 NPC↔NPC 对话后检查双方历史
- **THEN** 每条记录都标注说话者（本 NPC 或其他 NPC）、对方 `NpcId` 与显示名、来源“NPC 对话”、意图（如有）与权威时间快照，且不会显示成玩家发言

#### Scenario: NPC-to-NPC failure records use neutral text without player retry hints

- **WHEN** 一段 NPC↔NPC 对话因台词校验失败（如重复最近自身台词）而以系统失败记录结算
- **THEN** 双方历史中的该记录文本为中性说明（如“NPC 对话中断：台词校验失败（原因）”），不包含“可再次点击快捷短语或发送消息重试”，并保留来源 Provider、失败分类、原因、对方与权威时间

#### Scenario: NPC-to-NPC records stay within the same bound and isolation

- **WHEN** 一名 NPC 同时拥有玩家对话与 NPC↔NPC 记录且总数超过 128 条
- **THEN** 记录仍按该 `NpcId` 单列隔离并只保留最近 128 条，不影响其他 NPC 的历史

#### Scenario: Post-session evaluation is the sole history exception

- **WHEN** 真实玩家交谈结束且有有效外部回复，检查独立评估和下一次回复
- **THEN** 仅评估可读本会话最近至多 12 条过滤后的玩家及本 NPC 台词，排除其他 NPC、System、敏感内容和其它会话。下一轮回复仍无历史，审计不回填历史。

### Requirement: Stale, duplicate, or cross-session completions cannot be committed

玩家发言、补话与独立评估各请求 SHALL 携带不可变 `NpcId`、会话实例标识、会话修订号和唯一请求标识。完成结果 MUST 仅在所有者线程上、且全部元数据及交谈代次仍匹配该 NPC 当前待处理轮次或独立封存的评估令牌时提交；切换当前选中 NPC 不改变原请求的归属。正式面板的玩家轮次随原绑定失效而取消，取消记录只提交到原 `NpcId`。独立调用方的有效结果仍只提交到原 `NpcId`。被新请求取代、已取消、已超时、重复交付或来自旧场景/旧运行实例的结果 MUST 被丢弃且不得重复追加记录或更新当前选中 NPC 的历史。

#### Scenario: New request supersedes older completion

- **WHEN** 同一 NPC 的第一个请求尚未完成时又点击第二个选项
- **THEN** 第一个请求被取消并向该 NPC 记录可见取消原因；即使其后台结果稍后到达也不会追加 NPC 回复，只有第二个请求可以提交终态

#### Scenario: Selection change does not reroute a pending result

- **WHEN** 玩家为米拉发起请求后立即选中布兰，然后米拉的请求完成
- **THEN** 正式面板只在米拉历史追加取消记录，迟到回复被丢弃，布兰历史保持原样；重新选中米拉可看到对应取消结果

#### Scenario: Scene reload rejects late old results

- **WHEN** 旧 Village 的请求尚未完成时场景卸载并加载新 Village，随后旧 Provider 才完成
- **THEN** 旧结果因会话标识不匹配而被丢弃，新面板历史保持为空，不显示旧 NPC 回复或旧失败

#### Scenario: Duplicate completion is idempotent

- **WHEN** 同一请求终态被重复排空或重复提交
- **THEN** 仅第一次有效提交生效，消息标识防止产生重复历史条目

#### Scenario: Evaluation cannot supersede a turn

- **WHEN** 结束释放绑定，随后切人、换对象实例、重开会话或卸载，再交付旧评估
- **THEN** 正常结束允许独立评估，后续失效则丢弃。评估不占玩家轮次、不覆盖新 pending、不写对话历史。

### Requirement: Dialogue execution never mutates the authoritative world or NPC simulation

对话请求提交、Provider 执行、响应校验、历史写入和 UI 展示 SHALL 只读取经授权的当轮快照并更新对话区内存状态；MUST NOT 调用或修改 `WorldClock`、`WorldRuntimeSession`、Needs/Utility、日程、导航、锚点占用、NPC 或相机、玩家 Transform。发起对话前的玩家自动接近由 `dialogue-approach` 能力单独规定，仅经玩家 `CharacterController` 移动玩家自身，不属于本能力的对话请求链路。仅启用了赴约能力的自由文本轮次可在发布台词前交付经结构校验的候选，候选由 `npc-request-execution` 另行受理、调度与执行；对话层 MUST NOT 下发权威动作。有效 leave MUST 终止会话。对话层仅交付事件，间歇让路、赴约仲裁和好感结算由游戏独占，评估仅提议增量。

#### Scenario: Paused simulation remains untouched by dialogue

- **WHEN** 世界暂停且五名 NPC 位置、需求、活动、导航、占用和时钟快照固定时，玩家为任一 NPC 完成成功、失败和取消对话
- **THEN** 上述所有权威状态与快照保持不变，允许会话和账本结算，模拟计时与移动保持冻结

#### Scenario: Running simulation receives no dialogue-driven command

- **WHEN** 世界以任意批准倍率运行且玩家点击全部快捷短语并发送自由文本，其中 Mock 返回不含赴约候选的 `continue` 或 `leave`
- **THEN** 对话链路不提交新的日程、Utility 或导航命令，不改变 NPC 移动/动画所有权；成功提交引起的摸鱼让路或赴约中断仅由游戏按对应规格执行，其余模拟继续

#### Scenario: Dialogue remains available while world time is paused

- **WHEN** 世界暂停且世界时间快照不再前进时玩家点击任一快捷短语或发送合法自由文本
- **THEN** 请求仍按真实时间超时规则完成或失败，记录使用当前不可变权威快照，且不会恢复或推进世界时间

### Requirement: Dialogue intent is decided by the model response, not by the input control

`continue` 或 `leave` 意图 MUST 只来自模型的结构化响应；快捷短语按钮、输入框或任何 UI 控件 MUST NOT 写死、覆盖或推断意图。每轮可主动 leave，命中骰时要求按真实原因拒绝或结束。未命中时的默认 Mock 玩家发言轮 MUST 按玩家输入文本确定性判定：包含批准的告别词（如“再见”“拜拜”“告辞”“回头见”“先走了”“下次见”“晚安”）时返回 `leave`，其余返回 `continue`；快捷选项提示仅作为上下文提示，不得强制意图。有效 leave MUST 结清旧会话，系统沉默收尾只标 System，不能伪称模型意图。

#### Scenario: Intent comes from the model response for quick phrases and free text

- **WHEN** 在未命中时玩家点击“告别”快捷短语（固定台词含告别词）或发送含告别词的合法自由文本，随后在冷却结束后的新会话再点击“打招呼”或发送不含告别词的合法文本
- **THEN** Mock 对前者返回 `leave`、对后者返回 `continue`，面板显示模型返回的意图而不是由控件类型决定

#### Scenario: Quick option hint never forces the intent

- **WHEN** 在未命中时玩家输入不含告别词的合法文本，即使请求附带“告别”快捷选项提示
- **THEN** Mock 返回 `continue`，面板显示“继续”意图

#### Scenario: Model intent is recorded but never executed

- **WHEN** 单独验证 Provider 与校验器返回 leave、continue 或附带候选的结构化意图
- **THEN** 模型层只记录和交付结果，无权直接执行动作、释放导航、修改世界或写账本。合法 leave 的结束语义由游戏在复核归属后落实。

#### Scenario: A valid leave ends the bound conversation once

- **WHEN** 有效玩家会话的 Provider 响应返回 `intent` 为 `leave`
- **THEN** 保留意图并仅追加一次固定结束 System，释放绑定，锁定旧会话并进入 15 模拟秒冷却，不直接移动 NPC。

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

### Requirement: NPC-to-NPC line source is a synchronous mock seam reusing structured validation, to be extended to async for real LLM

NPC↔NPC 台词 SHALL 由一个台词来源 seam 产生：本 Change 为**同步**离线确定性 Mock 实现，不联网、不读 API Key。意愿命中时 MUST 使用真实原因的提前 leave 模板，否则保留原关闭轮次。每轮原始输出 MUST 先经与玩家对话相同的结构化校验（`4,096` 字符、`1–300` 文本元素、拒绝括号/动作/控制字符、最近自身台词去重）后才写入历史或显示；非法/失败 MUST 以可见结果结算，MUST NOT 发布伪造台词。默认 Mock 台词来源 MUST 从确定性起点顺序尝试模板并避开说话者最近自身台词（同输入同输出，无随机/时钟/网络）；全部模板重复时 MUST 如实失败。真实 LLM 需异步请求/完成，未来 LLM Change MUST 把该 seam 扩展为异步（或包装 `LLMDialogueScheduler`），期间 director 节拍与世界规则保持不变。

#### Scenario: Deterministic offline lines are produced and validated

- **WHEN** 同一对 NPC、同一回合序列、同一世界快照与同一最近自身台词列表使用默认同步 Mock 台词来源多次生成台词
- **THEN** 每次得到相同的确定性台词序列（从 `(speaker, listener, turn)` 哈希起点顺序尝试模板，逐条渲染并交 `DialogueResponseValidator` 校验，取第一条通过者），且每句都通过结构化校验，过程中不创建网络客户端、不读取 API Key

#### Scenario: Non-duplicate validation errors fail honestly

- **WHEN** 模板因“重复最近自身台词”之外的校验规则（如括号/动作/控制字符、超长）失败
- **THEN** 该失败如实返回，不被当作重复而跳到下一模板

#### Scenario: Consecutive conversations between the same pair skip recent own lines

- **WHEN** 同一对 NPC 在冷却结束后连续进行至少 3 轮对话，且每轮按确定性回合序列生成台词
- **THEN** 每轮每一句都通过结构化校验并成功写入双方历史，没有任何一句因“重复最近自身台词”而失败；同一说话者的首句不与它最近 3 条自身台词重复，同输入同输出

#### Scenario: Every template colliding with recent replies fails honestly

- **WHEN** 该意图（`continue` 或 `leave`）的全部模板渲染后都与说话者最近自身台词重复
- **THEN** 该句如实返回 `InvalidOutput` / `DuplicateOwnReply` 失败，双方历史出现可见系统失败记录并结束对话，不发布任何伪造台词

#### Scenario: Invalid output fails visibly without fabrication

- **WHEN** 台词来源返回超长、含括号/动作/控制字符的台词，或返回失败/超时/取消
- **THEN** 该句不写入成功台词，双方历史出现可见失败记录，对话结束，且不追加任何冒充成功的台词

#### Scenario: Real LLM requires extending the seam to async

- **WHEN** 未来引入真实 LLM 台词来源
- **THEN** 该 Change MUST 将同步 seam 扩展为异步请求/完成（或包装 `LLMDialogueScheduler`）并保持 director 节拍、校验/超时/失败可见规则与世界规则不变，而非假定现有同步 seam 可直接照用

### Requirement: Player provider configuration is explicit and fixed for the scene

系统 SHALL 逐项按非空环境变量、仓库外 `Application.persistentDataPath/llm.local.json`、默认值的优先级解析配置。字段为 provider、deepseekApiKey、deepseekModel、deepseekBaseUrl、ollamaHost、ollamaModel、timeoutSeconds。模式 `HEARTHVALE_LLM_PROVIDER`，支持 `mock`、`deepseek`、`ollama`、`auto`。场景启动时固定选择与配置，缺省或空白为 mock，未知模式 MUST 可见失败。真实模式 `HEARTHVALE_LLM_TIMEOUT_SECONDS` 默认 30 秒，可设为 1–300 的整数。配置错误 MUST NOT 使本地模拟或 NPC↔NPC 对话停止。

#### Scenario: Local settings merge per field without blocking Unity

- **WHEN** 文件指定 ollama 和时限，环境仅覆盖模型，或文件缺失、字段为空白
- **THEN** 后台一次读取，不阻塞主线程。各项独立覆盖，缺失和空白回落，默认模型为 `qwen2.5:3b`，未选择服务则为 mock

#### Scenario: Invalid local JSON fails safely

- **WHEN** 需要的文件损坏、不可读或含非法字段类型
- **THEN** 配置失败只显示固定配置名，不回显文件内容、路径、密钥或原始异常，不发错误请求。环境显式 mock 可直接回滚

#### Scenario: Unconfigured and explicit Mock ignore ambient credentials

- **WHEN** 未设模式或指定 mock，机器上已有 Key 和真实服务地址
- **THEN** 使用默认 5 秒的离线 Mock，不读 Key、不创建网络客户端、不探测端点

#### Scenario: Single providers never silently switch

- **WHEN** 显式 deepseek 缺少非空 `DEEPSEEK_API_KEY`，或显式 ollama 无法连接
- **THEN** 前者零 HTTP 调用且提示缺失配置名，后者仅尝试 Ollama，两者均显示服务不可用且不转用其他服务或 Mock

#### Scenario: Invalid configuration is reported safely

- **WHEN** 模式未知、真实时限为零、非整数或超过 300，或指定的单服务地址非法
- **THEN** 玩家收到带配置键名的安全失败，错误值不回显，不发起错误请求，NPC 本地行为继续

#### Scenario: Scene lifetime fixes the configuration

- **WHEN** 场景启动时选中 ollama、时限 25 秒，随后环境变为 deepseek 并反复打开面板
- **THEN** 原场景仍仅用 Ollama 和 25 秒预算，重建场景后才可读取新的进程环境，旧客户端已释放

#### Scenario: Autonomous lines remain offline under real player settings

- **WHEN** 任一真实模式下玩家没有发言且两名 NPC 进行社交对话
- **THEN** NPC 台词仍由同步确定性 Mock 生成，不因社交请求网络或读取凭据，双方镜像历史与中性失败文案不变

### Requirement: Both external providers use a minimal non-streaming chat contract

真实玩家回复与补话 MUST 使用 UTF-8 JSON POST，携带 model、中文 system 和 user 两条 messages、`stream=false`、`temperature=0.3`，不含 stop 或工具。仅取成功响应首个 `choices[0].message.content` 的非空字符串，按结构化玩家响应契约严格校验 `text`、`intent` 及能力允许时的互斥可选 `request` 或 `requestDeclined:true`，意图必须二选一。外层错误和内层非法内容 MUST NOT 作为台词提交。

#### Scenario: Only explicit local proxies may use cleartext DeepSeek

- **WHEN** DeepSeek 基址使用 HTTP，或含用户信息、查询、片段，或返回重定向
- **THEN** 基址 MUST 使用 HTTPS，仅允许字面 `127.0.0.1` 或 `localhost` 作为 HTTP 主机。用户信息、查询或片段均拒绝，不跟随重定向

#### Scenario: Intent remains a model decision

- **WHEN** 玩家自由发言或使用快捷短语
- **THEN** system 同时给出 continue 和 leave 的 JSON 示例，要求玩家告别时 leave，其他轮次可继续或主动 leave，意愿命中时明确要求按真实原因拒绝或结束。快捷提示不可覆盖意图，不用本地关键词改判或语义重试

#### Scenario: DeepSeek request uses its selected model and per-request authentication

- **WHEN** 选择 DeepSeek 并配置 Key，先使用默认值，再在新场景覆盖 `DEEPSEEK_BASE_URL` 和 `DEEPSEEK_MODEL`
- **THEN** 默认以 `deepseek-flash` 向 `https://api.deepseek.com/chat/completions` 发送，仅本请求使用 Bearer 鉴权。覆盖后使用指定模型和去尾斜杠的基址追加 `/chat/completions`，不重复路径

#### Scenario: Ollama request never inherits cloud headers

- **WHEN** 直接调用 Ollama 或从已鉴权的 DeepSeek 切到 Ollama
- **THEN** 默认以 `qwen2.5:3b` 向 `http://127.0.0.1:11434/v1/chat/completions` 发送，无 Authorization。覆盖 `OLLAMA_HOST` 和 `OLLAMA_MODEL` 时请求指定主机下的 `/v1/chat/completions` 和对应模型

#### Scenario: The prompt has only the current turn and generic repair feedback

- **WHEN** 已有其他轮次的台词和一次非法输出，检查修复与回退时的对话内容
- **THEN** 除固定公共契约、当前角色卡及当轮获准互动字段外，仅发送本轮数据、尝试号与通用反馈，不带旧消息、旧输出或评估文本。

#### Scenario: One shared contract scopes persona and current-turn data

- **WHEN** 已有混合历史的 NPC 收到带引号的中文自由文本或快捷短语，并发生修复
- **THEN** system 由一份公共 JSON、长度与禁用项规则、当前 NPC 角色卡、当前对象好感与语气档、工作标志、疲劳档和适用的意愿指令组成。user 保真传递本轮发言、可选快捷提示、尝试号、通用反馈及已启用的公开赴约能力。首轮与修复均无旧输出、最近台词、记忆、其他 NPC 或世界快照。

#### Scenario: Malformed envelopes cannot supply dialogue

- **WHEN** 单服务返回空体、非 JSON、缺失或空 choices、首项缺少 message、content 为空白或错型、外层损坏或超限
- **THEN** 一次 `InvalidOutput` 可见失败，不选后续 choice，不截取片段，不在该服务上重复请求

#### Scenario: Only strictly valid inner content is committed

- **WHEN** 首项为非空字符串但含代码围栏、超 4096 字符、额外动作字段、非法意图、清理后不在 1–300 文本元素内、控制符、括号、星号动作或最近三条自身重复
- **THEN** 原内容被拒绝，仅允许一次修复。合法回复按既有规则清理名字前缀；含候选回复需先经过游戏受理裁决，`leave` 不触发任何世界指令

#### Scenario: Silence is a separate input

- **WHEN** 已绑定玩家沉默 X 模拟秒触发补话
- **THEN** 明确说明“玩家已沉默 X 秒，可追问、换话题，或不想聊了可以告别”，无玩家原话、快捷提示或赴约能力。仍用相同校验、总截止点、取消与一次修复。

#### Scenario: Evaluation has its own response contract

- **WHEN** 真实服务结束评估返回合法或损坏的结果
- **THEN** 同一安全传输边界下由最后成功服务独立调用一次，只收整数 delta 与短 reason，按 npc-persona-affinity 裁决。无修复、无回退、无玩家可见失败，不能当作回复。

### Requirement: Auto fails over once within the original deadline

`auto` SHALL 对每个新的玩家请求优先使用已配置 Key 的 DeepSeek，无 Key 时直达 Ollama。两者可用时 DeepSeek 的子时限为出队剩余预算的一半。DeepSeek 不可用、子超时或响应非法时，只要请求仍有效且有时间，MUST 切换到 Ollama，不能返回 DeepSeek。仅内层校验失败可消耗全链唯一修复机会。最终失败 MUST 可见，MUST NOT 降级 Mock。

#### Scenario: DeepSeek success and missing Key have distinct paths

- **WHEN** auto 有 Key 且 DeepSeek 成功，或 auto 无 Key 且 Ollama 成功
- **THEN** 前者只调 DeepSeek，后者只调 Ollama，各只提交一条实际服务回复，无缺 Key 的虚构 HTTP 错误

#### Scenario: A transport or envelope failure preserves the repair budget

- **WHEN** DeepSeek 发生网络错误、401、402、429、5xx、其他非成功状态、空体或外层非法，随后 Ollama 首次返回非法台词
- **THEN** 调用顺序为 DeepSeek 第 1 轮、Ollama 第 1 轮、Ollama 第 2 轮修复。仅最后合法台词可提交，否则显示一次最终失败，无第四次调用

#### Scenario: An invalid DeepSeek utterance uses the fallback as its only repair

- **WHEN** DeepSeek 首项非空 content 未通过结构化校验
- **THEN** Ollama 仅收到第 2 轮与通用校验码，若仍非法即以 `InvalidOutput` 结束，无额外修复或固定台词

#### Scenario: A provider timeout leaves time for fallback

- **WHEN** 总预算 30 秒，排队 6 秒，DeepSeek 再耗时 12 秒到达子时限并协作退出
- **THEN** 取消该次传输，Ollama 至多使用剩余 12 秒，迟到的 DeepSeek 不得获胜，排队与切换不重置总时限

#### Scenario: A terminal outcome prevents further calls

- **WHEN** 在排队、发送、读取、回退或修复中总预算耗尽、调用方取消、同 NPC 被新请求取代或场景释放
- **THEN** 在途收到取消，未开始的调用不再启动，当前有效终态最多提交一次，已释放或过期的结果不写历史，非协作任务退出前不释放并发槽

#### Scenario: Concurrent requests keep independent provenance

- **WHEN** 两名 NPC 同时收到玩家请求，一条由 DeepSeek 成功，另一条回退至 Ollama 并先完成
- **THEN** 历史按原 NPC 分别记录 `External` 与 `DeepSeek` 或 `Ollama`，回退原因可识别，不因交错完成或下一次请求而改变

#### Scenario: Both services fail without fabricated replies or downloads

- **WHEN** DeepSeek 返回 401，Ollama 返回 404
- **THEN** 一条系统失败记录标明两段实际来源和安全状态，提示检查地址并手动 `ollama pull <model>`，不下载模型、不写成功台词，仍可手动重试

### Requirement: Credentials and service diagnostics stay private

系统 MUST 只把配置密钥用于指定 DeepSeek 请求的鉴权。源码、资产、版本库、发布包、日志、异常、失败原因、历史、UI 输出和证据 MUST NOT 包含 Key 或鉴权头。HTTP 错误仅可使用状态码和最多 80 字符的本地安全摘要，不记录请求体、服务正文或未清洗异常。

#### Scenario: Malicious echoes and exception messages are not exposed

- **WHEN** 假服务在错误正文、异常、额外 JSON 字段或合法台词中回显合成密钥或鉴权头
- **THEN** 所有可见结果、历史和诊断均无该标记或头值，含秘密的台词不发布，不把原文发给下一服务

#### Scenario: Credentials never follow redirects or switch providers

- **WHEN** 已鉴权请求收到指向另一主机的重定向，或 auto 转为 Ollama
- **THEN** 不跟随重定向发送凭据，Ollama 的请求头和消息均无 DeepSeek 密钥

### Requirement: Offline verification and live acceptance remain distinguishable

自动化验证 MUST 使用假传输或假 Provider，禁止访问真实网络或本机 Ollama。真实结果 MUST 另行人工记录，缺少真实环境的场景必须标为未验证。

#### Scenario: Automation ignores real machine settings

- **WHEN** 在已配置 auto 和 Key 的机器上运行现有与新增自动化测试并重载场景
- **THEN** 不读取真实本地文件或 Key，不连接外部或本机服务，测试仅观察受控请求与结果

#### Scenario: Live acceptance is attributable to each service

- **WHEN** 负责人分别检查真实自由输入、切断 DeepSeek 后的回退与双服务失败
- **THEN** 按实际模型与来源分别记录日期、平台、现象与可用的脱敏证据，接受负责人明确确认并标明无截图的情况，区分缺 Key 直达和尝试 DeepSeek 后回退，未执行项与 Mock 成功均不能作为真实通过证据

### Requirement: Offline Mock offers deterministic public destination proposals

未命中拒绝要求且启用赴约能力的自由文本 MUST 有确定性的离线识别，依据玩家本次发言及批准的地点键产生结构化候选。快捷提示不得强制候选或意图。Mock 来源标签 MUST 如实呈现，脚本注入的失败路径继续可用。

#### Scenario: RP03 Offline Mock recognizes simple unambiguous requests

- **WHEN** 未命中拒绝要求且使用同一 Mock 初始状态和相同的启用轮次，多次发送「请去酒馆等我」或「去井边待一会儿」，并测试无等待表达、否定、同时命中两处以及没有候选能力的轮次
- **THEN** 前两种分别稳定输出 `go_to/tavern` 和 `go_to/market_well`，其余没有候选；全程无需网络或密钥，普通意图规则和 Mock 来源仍准确

#### Scenario: Mock can explicitly decline

- **WHEN** Mock 识别酒馆邀约且意愿骰命中
- **THEN** 返回含真实原因和 requestDeclined:true 的告别，不输出 request 或承诺，不改变既有请求。
