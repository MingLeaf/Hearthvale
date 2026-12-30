# Spec Delta

## MODIFIED Requirements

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

## ADDED Requirements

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
