# Spec Delta

## MODIFIED Requirements

### Requirement: Conversation options produce labeled mock replies in isolated per-NPC history

NPC 面板 SHALL 保留“打招呼”“闲聊”“询问”“告别”四个中文快捷短语按钮，并新增中文自由文本输入框（TMP InputField，支持中文输入法）、发送按钮与“历史”按钮；点击快捷短语直接发送其固定台词，输入框支持回车或发送按钮提交。玩家输入 MUST 先经校验，非法输入显示可见原因且不提交。成功回复 MUST 明确标注 `MOCK`、Provider 标识、模型判定的意图与权威时间，不得冒充真实 LLM。历史区默认最多显示最近 `3` 条记录（有待处理请求时待处理提示占用其中一个显示位置），更早记录以“… 更早 N 条”计数提示，完整最近 `128` 条保留在该 NPC 的内存历史并可经独立历史面板查看；初始显示“暂无对话记录”，场景重载后清空且不持久化。面板 MUST 提供可见状态行显示校验失败、观察模式禁用与接近/取消/失败原因。

#### Scenario: Four fixed options are enabled with distinct fixed prompts

- **WHEN** 玩家展开任一有效且有身份的 NPC 详情
- **THEN** “打招呼”“闲聊”“询问”“告别”四个快捷短语按钮均可交互，点击分别直接提交 `你好，{name}。`、`今天过得怎么样？`、`最近有什么需要帮忙的吗？`、`我先走了，回头见。` 并附带对应快捷选项提示；同时存在中文自由文本输入框、发送按钮与“历史”按钮

#### Scenario: Clicking a button shows a labeled Mock reply for that NPC

- **WHEN** 玩家为米拉点击“打招呼”并等待 Mock 回复
- **THEN** 米拉历史依次出现玩家固定台词与 NPC 回复；NPC 回复显示 `MOCK` 与具体 Provider 名、`continue` 或 `leave` 意图及世界时间，不显示为真实模型或已执行行为

#### Scenario: Free text is sent with Enter or the send button

- **WHEN** 玩家在输入框输入合法中文文本后按回车或点击发送按钮
- **THEN** 提交 Trim 后的玩家自由文本，历史显示玩家行与带 `MOCK` 来源、模型判定意图和权威时间的回复，输入框文本被清空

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

- **WHEN** 玩家在居民模式且已在交谈距离内点击快捷短语或发送合法文本并得到成功、失败或取消结果，包括 Mock 返回 `leave`
- **THEN** NPC 的位置、Needs、Utility/活动、日程、导航状态、锚点占用与 Transform 均不被对话链路修改；观察/居民相机和旧调试面板行为保持不变

#### Scenario: Out-of-range submission starts approach and reports visible status

- **WHEN** 玩家在居民模式与目标 NPC 距离大于交谈距离时点击快捷短语或发送合法文本
- **THEN** 面板状态行显示正在接近目标，输入框内容保留待发送文本直到到达后提交；接近期间可取消并显示原因，到达后按原请求提交

## ADDED Requirements

### Requirement: Independent history panel shows the selected NPC's complete in-memory history

NPC 面板的“历史”按钮 SHALL 打开独立 UGUI 历史面板（背景、ScrollRect 滚动内容、TMP 文本与关闭按钮），显示当前选中 NPC 的完整内存历史（最多 `128` 条，按时间顺序，含来源/意图/时间/失败原因），空历史显示“暂无对话记录”。历史面板打开期间新消息到达 MUST 刷新；切换选中 NPC 时 MUST 跟随显示当前选中 NPC 的历史；关闭按钮 MUST 关闭面板。鼠标位于历史面板上滚动滚轮或右键旋转 MUST NOT 驱动观察相机缩放或旋转。打开与刷新 MUST 只在历史或选中变化时重建文本，稳定帧 MUST NOT 重复格式化或布局。

#### Scenario: History button opens the full history of the selected NPC

- **WHEN** 玩家在 NPC 面板点击“历史”按钮
- **THEN** 独立历史面板打开并显示当前选中 NPC 的完整内存历史（超过主面板最近 `3` 条的更早记录也可见），标题显示 NPC 名称，默认滚动到最新记录

#### Scenario: New message refreshes an open history panel

- **WHEN** 历史面板打开时当前 NPC 的请求完成并追加新回复或系统失败记录
- **THEN** 历史面板内容刷新并包含新记录，不重复追加旧记录

#### Scenario: Selection change makes the history panel follow the newly selected NPC

- **WHEN** 历史面板打开时玩家在名册中选中另一名 NPC
- **THEN** 历史面板切换显示新选中 NPC 的历史（或该 NPC 的空状态），不残留上一名 NPC 的文本

#### Scenario: Close button closes the history panel

- **WHEN** 玩家点击历史面板的关闭按钮
- **THEN** 历史面板隐藏，主面板与当前对话状态保持不变

#### Scenario: Pointer over the history panel does not drive the observer camera

- **WHEN** 相机处于观察模式稳定态、历史面板打开，鼠标位于历史面板上滚动滚轮或按住右键移动
- **THEN** 观察相机的缩放与旋转保持不变，历史内容可正常滚动

#### Scenario: Stable open history panel does not churn

- **WHEN** 历史面板打开且历史、选中项与待处理状态在连续稳定帧内不变
- **THEN** 历史文本不重复格式化、不重复布局，也不产生 Provider 调用

### Requirement: Dialogue controls are disabled in observer mode with a visible reason

只有居民模式且玩家控制可用时，对话快捷短语按钮、自由文本输入框与发送按钮 SHALL 可交互；观察模式或相机模式过渡期间这些对话入口 MUST 禁用；禁用原因 MUST 经输入框占位符（placeholder）显示（观察稳定态“观察模式不能对话”、过渡“相机切换中，暂时不能对话”、控制不可用“玩家控制当前不可用”），MUST NOT 写入对话框状态行（状态行只显示校验失败、正在接近、取消与失败原因）；禁用期间输入框内的未提交草稿 MUST 暂存并在恢复可交互时原样还原。“历史”按钮与历史面板 MUST 保持只读可用；点击头像或条目 MUST 只展开详情与按既有规则对焦。

#### Scenario: Observer mode disables dialogue controls and explains why

- **WHEN** 相机处于观察模式稳定态，玩家查看 NPC 面板
- **THEN** 四个快捷短语按钮、输入框与发送按钮均不可交互，输入框占位符显示“观察模式不能对话”、对话框状态行不含模式原因，而“历史”按钮仍可打开只读历史面板

#### Scenario: Draft text survives an observer round-trip

- **WHEN** 玩家在输入框输入未提交草稿后切换到观察模式再返回居民模式
- **THEN** 观察期间输入框显示占位符原因且草稿被暂存清空，返回居民可对话后占位符恢复“输入对话…”且草稿原样还原

#### Scenario: Returning to resident mode restores dialogue controls

- **WHEN** 相机从观察模式返回居民模式并完成过渡且玩家控制恢复
- **THEN** 四个快捷短语按钮、输入框与发送按钮恢复可交互，禁用原因清除，玩家可再次发起对话

#### Scenario: Observer selection only expands details and focuses

- **WHEN** 相机处于观察模式稳定态，玩家点击某 NPC 的头像或条目
- **THEN** 该 NPC 详情展开并触发既有一次性对焦，不提交对话、不启动自动接近
