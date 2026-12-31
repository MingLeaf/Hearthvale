# Spec Delta

## MODIFIED Requirements

### Requirement: Per-NPC dialogue history is isolated, bounded, and in-memory only

每个 NPC SHALL 拥有按稳定 `NpcId` 隔离的内存历史；每条记录 MUST 包含唯一消息标识、说话者（玩家/本 NPC/其他 NPC/系统）、文本、意图（`continue`/`leave`/无）、来源（快捷短语、自由输入、Provider 标识与类型或 NPC 对话）、追加时的权威世界时间快照，以及失败时的结构化失败分类与原因；NPC↔NPC 记录还 MUST 标注对方 `NpcId` 与显示名。每 NPC 默认最多保留 `128` 条记录，超出时移除最旧记录；完整内存历史 MUST 可被历史面板读取。历史 MUST NOT 持久化、写入数据库或成为 Needs/Utility/日程/导航/认知输入。玩家对话发给 Provider 的上下文 MUST 仅包含 NPC 显示名、职业、玩家本次发言文本、可选快捷选项提示、尝试序号及通用修复反馈；NPC↔NPC 台词来源的上下文仅包含双方显示名/职业与上一句（如有）；二者均不包含历史、记忆或好感度。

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

#### Scenario: NPC-to-NPC records carry speaker, counterpart, and source

- **WHEN** 米拉与布兰完成一段 NPC↔NPC 对话后检查双方历史
- **THEN** 每条记录都标注说话者（本 NPC 或其他 NPC）、对方 `NpcId` 与显示名、来源“NPC 对话”、意图（如有）与权威时间快照，且不会显示成玩家发言

#### Scenario: NPC-to-NPC failure records use neutral text without player retry hints

- **WHEN** 一段 NPC↔NPC 对话因台词校验失败（如重复最近自身台词）而以系统失败记录结算
- **THEN** 双方历史中的该记录文本为中性说明（如“NPC 对话中断：台词校验失败（原因）”），不包含“可再次点击快捷短语或发送消息重试”，并保留来源 Provider、失败分类、原因、对方与权威时间

#### Scenario: NPC-to-NPC records stay within the same bound and isolation

- **WHEN** 一名 NPC 同时拥有玩家对话与 NPC↔NPC 记录且总数超过 128 条
- **THEN** 记录仍按该 `NpcId` 单列隔离并只保留最近 128 条，不影响其他 NPC 的历史

## ADDED Requirements

### Requirement: NPC-to-NPC line source is a synchronous mock seam reusing structured validation, to be extended to async for real LLM

NPC↔NPC 台词 SHALL 由一个台词来源 seam 产生：本 Change 为**同步**离线确定性 Mock 实现，不联网、不读 API Key。每句原始输出 MUST 先经与玩家对话相同的结构化校验（`4,096` 字符、`1–200` 文本元素、拒绝括号/动作/控制字符、最近自身台词去重）后才写入历史或显示；非法/失败 MUST 以可见结果结算，MUST NOT 发布伪造台词。默认 Mock 台词来源 MUST 从确定性起点顺序尝试模板并避开说话者最近自身台词（同输入同输出，无随机/时钟/网络）；全部模板重复时 MUST 如实失败。真实 LLM 需异步请求/完成，未来 LLM Change MUST 把该 seam 扩展为异步（或包装 `LLMDialogueScheduler`），期间 director 节拍与世界规则保持不变。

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