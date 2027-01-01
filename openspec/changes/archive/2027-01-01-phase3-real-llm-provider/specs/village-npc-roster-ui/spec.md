# Spec Delta

## MODIFIED Requirements

### Requirement: Conversation options produce labeled mock replies in isolated per-NPC history

NPC 面板 SHALL 保留“打招呼”“闲聊”“询问”“告别”四个中文快捷短语按钮，并提供中文自由文本输入框（TMP InputField，支持中文输入法）、发送按钮与“历史”按钮；点击快捷短语直接发送其固定台词，输入框支持回车或发送按钮提交。玩家输入 MUST 先经校验，非法输入显示可见原因且不提交。成功回复 MUST 标注实际来源类型与 Provider 标识、模型判定的意图和权威时间。Mock 显示 `MOCK`，外部显示 `PROVIDER` 和实际服务名。历史区默认最多显示最近 `3` 条记录（有待处理请求时待处理提示占用其中一个显示位置），更早记录以“… 更早 N 条”计数提示，完整最近 `128` 条保留在该 NPC 的内存历史并可经独立历史面板查看；初始显示“暂无对话记录”，场景重载后清空且不持久化。面板 MUST 提供可见状态行显示校验失败和接近/取消/失败原因。模式禁用原因沿用输入框占位符。

#### Scenario: Four fixed options are enabled with distinct fixed prompts

- **WHEN** 居民稳定态且玩家控制可用时，玩家展开任一有效且有身份的空闲 NPC 详情
- **THEN** “打招呼”“闲聊”“询问”“告别”四个快捷短语按钮均可交互，点击分别直接提交 `你好，{name}。`、`今天过得怎么样？`、`最近有什么需要帮忙的吗？`、`我先走了，回头见。` 并附带对应快捷选项提示；同时存在中文自由文本输入框、发送按钮与“历史”按钮

#### Scenario: Clicking a button shows a labeled Mock reply for that NPC

- **WHEN** 玩家为米拉点击“打招呼”并等待 Mock 回复
- **THEN** 米拉历史依次出现玩家固定台词与 NPC 回复；NPC 回复显示 `MOCK` 与具体 Provider 名、`continue` 或 `leave` 意图及世界时间，不显示为真实模型或已执行行为

#### Scenario: Free text is sent with Enter or the send button

- **WHEN** 玩家在输入框输入合法中文文本后按回车或点击发送按钮
- **THEN** 提交 Trim 后的玩家自由文本，成功时历史显示玩家行与带实际来源（默认 `MOCK`）、模型判定意图和权威时间的回复，输入框文本被清空

#### Scenario: Invalid input shows a visible reason and is not submitted

- **WHEN** 玩家提交空文本、仅空白、超过 `100` 个文本元素或含控制字符的输入
- **THEN** 面板状态行显示可见原因，不提交请求、不写历史、不进入待处理，已有历史与待处理请求保持不变

#### Scenario: Empty history and per-NPC isolation are visible

- **WHEN** 玩家首次打开任一 NPC，或分别与两名 NPC 对话后切换选择
- **THEN** 无记录且无待处理请求的 NPC 显示“暂无对话记录”；有记录的 NPC 显示自己的消息序列，不混入另一 NPC 的任何消息或待处理状态

#### Scenario: Provider failure, timeout, and cancellation are visible and retryable

- **WHEN** 当前 NPC 的请求因 `ProviderUnavailable`、非法输出、`Timeout`、`Cancelled` 或队列拒绝结束
- **THEN** 对应 NPC 历史追加系统失败记录，包含来源、失败分类与可再次发送消息重试的提示，不追加伪造 NPC 台词；玩家再次点击快捷短语或发送合法文本会发起新请求并在成功后正常显示

#### Scenario: Rapid clicks keep only the newest request

- **WHEN** 玩家在第一个请求完成前连续点击快捷短语或发送新的合法文本
- **THEN** 被取代的请求在该 NPC 历史中显示可见的取消原因，其迟到结果被丢弃；只有最后一个请求可追加 NPC 回复，消息顺序与提交顺序一致且不重复

#### Scenario: Switching NPC never writes a pending result to the newly selected NPC

- **WHEN** 玩家选中米拉发起请求后立即切换到布兰，随后米拉请求成功或失败
- **THEN** 结果只写入米拉历史，布兰历史保持不变；重新选中米拉可看到对应结果

#### Scenario: Scene reload discards outstanding dialogue state

- **WHEN** 请求未完成时 Village 卸载并重新加载
- **THEN** 旧对话控制器被释放、旧请求被取消且其迟到结果被丢弃；新场景五名 NPC 历史均为空并显示“暂无对话记录”

#### Scenario: Stable dialogue display does not churn

- **WHEN** 当前 NPC 的历史、待处理状态与选中项在连续稳定帧内不变
- **THEN** 面板不重复格式化历史字符串、不重新布局或改写相同文本，也不因稳定帧产生 Provider 调用

#### Scenario: Dialogue buttons never change NPC simulation or camera behavior

- **WHEN** 玩家在居民模式且已在交谈距离内点击快捷短语或发送合法文本并得到成功、失败或取消结果，包括 Mock 或真实服务返回 `leave`
- **THEN** NPC 的位置、Needs、Utility/活动、日程、导航状态、锚点占用与 Transform 均不被对话链路修改；观察/居民相机和旧调试面板行为保持不变

#### Scenario: Out-of-range submission starts approach and reports visible status

- **WHEN** 玩家在居民模式与目标 NPC 距离大于交谈距离时点击快捷短语或发送合法文本
- **THEN** 面板状态行显示正在接近目标，输入框内容保留待发送文本直到到达后提交；接近期间可取消并显示原因，到达后按原请求提交

#### Scenario: Both history views show the actual external service

- **WHEN** 玩家使用自由输入或快捷短语，分别得到 DeepSeek 直接回复、Ollama 直接回复和 DeepSeek 失败后 Ollama 的回复
- **THEN** 主面板和打开的独立历史同步标注 `PROVIDER · DeepSeek` 或 `PROVIDER · Ollama`、意图与权威时间。回退时可见 DeepSeek 失败的安全摘要，成功来源只归 Ollama，不标成 MOCK 或 auto

#### Scenario: Waiting and supersession never invent a responding model

- **WHEN** auto 仍在排队，或回退到 Ollama 期间被新请求取代
- **THEN** 排队时仅标注等待策略，不宣称具体模型已回复。取代时系统记录显示可见取消与实际已尝试的来源，迟到结果不再改变历史

#### Scenario: An unavailable external service is never labeled as a Mock outage

- **WHEN** 显式 deepseek 缺 Key，或 auto 的 DeepSeek 不可用且 Ollama 返回 404
- **THEN** 两处历史各展示同一条可重试系统失败，前者说明缺少配置，后者标注两段来源、失败分类、脱敏状态与手动 `ollama pull <model>` 提示，不出现“Mock 服务不可用”、鉴权头或服务原文
