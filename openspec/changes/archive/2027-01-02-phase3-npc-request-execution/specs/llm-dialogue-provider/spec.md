# Spec Delta

## MODIFIED Requirements

### Requirement: Structured dialogue responses are strictly validated before display

Provider 返回的原始内容 SHALL 在显示或写入历史前解析为带有必填 `text`（字符串）与 `intent`（`continue` 或 `leave`）的 JSON 对象。只有启用赴约能力的玩家自由文本轮次允许额外包含可选 `request` 对象；该对象 MUST 恰含字符串 `type`（仅 `go_to`）与 `place`（游戏提供的规范公开地点键，精确匹配）。缺省表示普通对话。快捷短语和 NPC↔NPC 台词仍只接受双字段契约。解析与校验 MUST：限制原始载荷不超过 4,096 个字符；拒绝缺失、重复或额外字段、错误类型与非法 JSON；去除首尾空白；仅清除一个与当前 NPC 名字匹配且后接 `:` 或 `：` 的角色名前缀；清理后的台词 MUST 为 1–200 个 Unicode 文本元素；拒绝换行/控制字符、ASCII 或中文括号以及星号动作标记；拒绝与同一 NPC 最近 `3` 条成功 NPC 台词规范化后完全相同的文本。重复规范化 MUST 忽略大小写、空白、标点与符号，不进行语义相似度判断。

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

#### Scenario: RP01 The optional request is strictly parsed

- **WHEN** 同一有效自由文本轮次分别收到旧双字段 JSON、合法的 `{"text":"我可以去井边等你。","intent":"continue","request":{"type":"go_to","place":"market_well"}}`，以及带 null、数组、缺失/额外/重复嵌套字段、错型、未知 type/place 或附加时长的版本
- **THEN** 旧回复有效但不产生候选，只有合法对象产生候选，其余返回结构化非法输出错误。未启用能力的轮次即使收到同一合法对象也以非法输出处理

### Requirement: Invalid output receives at most one repair attempt and failures stay explicit

仅结构化解析或校验失败 MAY 触发一次自动修复重试，单请求最多 `2` 个逻辑生成轮次（首次与修复），单服务最多调用两次，`auto` 可额外进行一次单向服务切换，全链最多三次实际调用；重试 MUST 使用同一总超时预算和通用校验错误反馈，不得向 Provider 增加记忆、好感度或完整历史。修复台词仍非法时 MUST 以 `InvalidOutput` 可见失败结算，不发布非法台词、不伪造正常模型回复，也不使用冒充正常回复的固定兜底。不可用与传输超时 MUST NOT 触发同服务重发，只有 `auto` 中 DeepSeek 失败且尚有余量时才允许换用 Ollama。总超时、取消、释放和意外程序异常 MUST NOT 自动重试或回退，允许调用方稍后发起新请求。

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

- **WHEN** Provider 返回「好，我这就去」并附白名单外目的地，修复轮分别返回合法对象、仍非法的对象或省略 request 的普通回复
- **THEN** 只对合法对象继续游戏受理；非法首轮台词从不发布。其余修复结果以已有 `InvalidOutput` 结算，不显示 NPC 承诺、不创建行为，原总预算耗尽则以 `Timeout` 结算

### Requirement: Per-NPC dialogue history is isolated, bounded, and in-memory only

每个 NPC SHALL 拥有按稳定 `NpcId` 隔离的内存历史；每条记录 MUST 包含唯一消息标识、说话者（玩家/本 NPC/其他 NPC/系统）、文本、意图（`continue`/`leave`/无）、来源（快捷短语、自由输入、Provider 标识与类型或 NPC 对话）、追加时的权威世界时间快照，以及失败时的结构化失败分类与原因；NPC↔NPC 记录还 MUST 标注对方 `NpcId` 与显示名。每 NPC 默认最多保留 `128` 条记录，超出时移除最旧记录；完整内存历史 MUST 可被历史面板读取。历史 MUST NOT 持久化、写入数据库或成为 Needs/Utility/日程/导航/认知输入。玩家对话发给 Provider 的上下文 MUST 仅包含 NPC 显示名、职业、玩家本次发言文本、可选快捷选项提示、尝试序号及通用修复反馈，启用了赴约能力的轮次另允许公开地点键与中文称呼及候选格式说明；NPC↔NPC 台词来源的上下文仅包含双方显示名/职业与上一句（如有）；二者均不包含历史、记忆或好感度。

#### Scenario: Different NPC histories never mix

- **WHEN** 米拉与塞拉分别完成数次对话
- **THEN** 每人的玩家、NPC 与系统记录只出现在各自稳定 `NpcId` 的历史中，双方条目数量和内容互不影响

#### Scenario: History records truthful provenance and time

- **WHEN** 一条玩家快捷短语、一条玩家自由输入、Mock 成功回复和系统失败记录被追加
- **THEN** 每条都包含对应说话者、来源（快捷短语/自由输入/Provider）、文本、意图/无、权威时间快照；失败记录还包含分类与原因，且不会显示成 NPC 发言

#### Scenario: Provider receives no memory or affection context

- **WHEN** 检查任一首次请求、重复请求与校验修复请求的 Provider 输入
- **THEN** 仅存在 NPC 显示名、职业、玩家本次发言文本、可选快捷选项提示、尝试序号与通用校验反馈，启用赴约能力时另有公开地点键、中文称呼与候选格式说明；不存在历史台词、其他 NPC 数据、记忆、好感度或世界状态快照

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

### Requirement: Dialogue execution never mutates the authoritative world or NPC simulation

对话请求提交、Provider 执行、响应校验、历史写入和 UI 展示 SHALL 只读取身份/时间快照并更新对话区内存状态；MUST NOT 调用或修改 `WorldClock`、`WorldRuntimeSession`、Needs/Utility、日程、导航、锚点占用、NPC 或相机、玩家 Transform。发起对话前的玩家自动接近由 `dialogue-approach` 能力单独规定，仅经玩家 `CharacterController` 移动玩家自身，不属于本能力的对话请求链路。仅启用了赴约能力的自由文本轮次可在发布台词前交付经结构校验的候选，候选由 `npc-request-execution` 另行受理、调度与执行；对话层 MUST NOT 下发权威动作。结构化 `intent` 仅作为对话数据记录，`leave` MUST NOT 关闭行为、移动 NPC 或执行任何动作。

#### Scenario: Paused simulation remains untouched by dialogue

- **WHEN** 世界暂停且五名 NPC 位置、需求、活动、导航、占用和时钟快照固定时，玩家为任一 NPC 完成成功、失败和取消对话
- **THEN** 上述所有权威状态与快照保持不变，只有对应 NPC 的内存对话历史与面板文本变化

#### Scenario: Running simulation receives no dialogue-driven command

- **WHEN** 世界以任意批准倍率运行且玩家点击全部快捷短语并发送自由文本，其中 Mock 返回不含赴约候选的 `continue` 或 `leave`
- **THEN** 对话链路不提交新的日程、Utility 或导航命令，不改变 NPC 移动/动画所有权；NPC 仅继续其原有模拟行为

#### Scenario: Dialogue remains available while world time is paused

- **WHEN** 世界暂停且世界时间快照不再前进时玩家点击任一快捷短语或发送合法自由文本
- **THEN** 请求仍按真实时间超时规则完成或失败，记录使用当前不可变权威快照，且不会恢复或推进世界时间

### Requirement: Both external providers use a minimal non-streaming chat contract

真实玩家对话 MUST 使用 UTF-8 JSON POST，携带 model、中文 system 和 user 两条 messages、`stream=false`、`temperature=0.3`，不含 stop 或工具。仅取成功响应首个 `choices[0].message.content` 的非空字符串，按结构化玩家响应契约严格校验 `text`、`intent` 及能力允许时的可选 `request`，意图必须二选一。外层错误和内层非法内容 MUST NOT 作为台词提交。

#### Scenario: Only explicit local proxies may use cleartext DeepSeek

- **WHEN** DeepSeek 基址使用 HTTP，或含用户信息、查询、片段，或返回重定向
- **THEN** 基址 MUST 使用 HTTPS，仅允许字面 `127.0.0.1` 或 `localhost` 作为 HTTP 主机。用户信息、查询或片段均拒绝，不跟随重定向

#### Scenario: Intent remains a model decision

- **WHEN** 玩家自由发言或使用快捷短语
- **THEN** system 同时给出 continue 和 leave 的 JSON 示例，说明玩家告别或结束对话时必须 leave，否则 continue。不得追加意图提示字段、关键词覆盖或语义重试

#### Scenario: DeepSeek request uses its selected model and per-request authentication

- **WHEN** 选择 DeepSeek 并配置 Key，先使用默认值，再在新场景覆盖 `DEEPSEEK_BASE_URL` 和 `DEEPSEEK_MODEL`
- **THEN** 默认以 `deepseek-flash` 向 `https://api.deepseek.com/chat/completions` 发送，仅本请求使用 Bearer 鉴权。覆盖后使用指定模型和去尾斜杠的基址追加 `/chat/completions`，不重复路径

#### Scenario: Ollama request never inherits cloud headers

- **WHEN** 直接调用 Ollama 或从已鉴权的 DeepSeek 切到 Ollama
- **THEN** 默认以 `qwen2.5:3b` 向 `http://127.0.0.1:11434/v1/chat/completions` 发送，无 Authorization。覆盖 `OLLAMA_HOST` 和 `OLLAMA_MODEL` 时请求指定主机下的 `/v1/chat/completions` 和对应模型

#### Scenario: The prompt has only the current turn and generic repair feedback

- **WHEN** 已有混合历史的 NPC 收到带引号的中文自由文本或快捷短语，并发生修复
- **THEN** 中文提示只含固定输出约束、该 NPC 显示名及职业、本次发言、可选快捷提示、尝试号和通用反馈码；启用赴约能力时仅增补可选候选结构和允许的公开地点键及称呼。玩家文本作为数据保真传递，提示不决定意图，两轮均无旧输出、最近台词、记忆、好感度、其他 NPC 或世界快照

#### Scenario: Malformed envelopes cannot supply dialogue

- **WHEN** 单服务返回空体、非 JSON、缺失或空 choices、首项缺少 message、content 为空白或错型、外层损坏或超限
- **THEN** 一次 `InvalidOutput` 可见失败，不选后续 choice，不截取片段，不在该服务上重复请求

#### Scenario: Only strictly valid inner content is committed

- **WHEN** 首项为非空字符串但含代码围栏、超 4096 字符、额外动作字段、非法意图、清理后不在 1–200 文本元素内、控制符、括号、星号动作或最近三条自身重复
- **THEN** 原内容被拒绝，仅允许一次修复。合法回复按既有规则清理名字前缀；含候选回复需先经过游戏受理裁决，`leave` 不触发任何世界指令

### Requirement: Stale, duplicate, or cross-session completions cannot be committed

每个请求 SHALL 携带不可变 `NpcId`、会话实例标识、会话修订号和唯一请求标识。完成结果 MUST 仅在所有者线程上、且三项元数据仍匹配该 NPC 当前待处理请求时提交；切换当前选中 NPC 不改变原请求的归属。正式面板的玩家轮次随原绑定失效而取消，取消记录只提交到原 `NpcId`。独立调用方的有效结果仍只提交到原 `NpcId`。被新请求取代、已取消、已超时、重复交付或来自旧场景/旧运行实例的结果 MUST 被丢弃且不得重复追加记录或更新当前选中 NPC 的历史。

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

## ADDED Requirements

### Requirement: Offline Mock offers deterministic public destination proposals

启用赴约能力的自由文本 MUST 有确定性的离线识别，依据玩家本次发言及批准的地点键产生结构化候选。快捷提示不得强制候选或意图。Mock 来源标签 MUST 如实呈现，脚本注入的失败路径继续可用。

#### Scenario: RP03 Offline Mock recognizes simple unambiguous requests

- **WHEN** 使用同一 Mock 初始状态和相同的启用轮次，多次发送「请去酒馆等我」或「去井边待一会儿」，并测试无等待表达、否定、同时命中两处以及没有候选能力的轮次
- **THEN** 前两种分别稳定输出 `go_to/tavern` 和 `go_to/market_well`，其余没有候选；全程无需网络或密钥，普通意图规则和 Mock 来源仍准确
