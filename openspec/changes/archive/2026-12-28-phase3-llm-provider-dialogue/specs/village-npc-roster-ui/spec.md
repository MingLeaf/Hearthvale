# Spec Delta

## MODIFIED Requirements

### Requirement: Player-facing Chinese NPC roster panel is read-only

正式 Village SHALL 提供 UGUI + TMP 中文 NPC 面板（默认可见，提供中文“村民”按钮切换显隐），包含五名 NPC 的头像、中文名与中文职业；点击头像或条目 MUST 展开该 NPC 的只读详情。面板的 NPC 身份、位置、需求、活动与模拟状态数据 MUST 只读现有来源：五名 NPC 统一来自 `NpcSimulationCoordinator.Agents`、各自的 `NpcRoutineDriver` 与 `NpcNavigationRuntime`；`NpcDefinitionAsset` 仅保留身份/职业/初值字段，不再作为面板模拟值来源，`NpcStaticResident` 已删除。面板的模拟数据 MUST NOT 新增第二可变业务状态源、直接写 Transform 或伪造 NPC 行为；仅对话区 MAY 维护不参与模拟的每 NPC 内存历史。

#### Scenario: Roster panel is visible by default and toggled by the 村民 button

- **WHEN** 正式 Village 进入 Play Mode 且玩家查看 Game View
- **THEN** 中文 NPC 面板默认可见；玩家点击中文“村民”按钮后可在显示/隐藏之间切换，`RuntimeDebugUI` 与时间/模式控制保留不变

#### Scenario: Five NPCs are listed with portraits and Chinese identity

- **WHEN** 玩家查看 NPC 面板
- **THEN** 面板列出五名 NPC，每项包含独立头像 PNG、中文显示名与中文职业（米拉/农夫、布兰/铁匠、塞拉/商人、欧文/酒馆老板、托马斯/樵夫）

#### Scenario: Selecting a portrait or row expands details

- **WHEN** 玩家点击任意 NPC 的头像或条目
- **THEN** 该 NPC 详情被展开，显示中文名、中文职业、稳定 `NpcId`、当前位置与状态；切换到另一 NPC 时详情随之切换，不保留上一个 NPC 的数据

#### Scenario: Missing or invalid runtime data is visible

- **WHEN** Coordinator、NavigationRuntime 或某名 NPC 的 `NpcRoutineDriver` 不可用
- **THEN** 对应字段显示明确的不可用/原因状态，不显示伪造的数值、活动或成功状态

## REMOVED Requirements

### Requirement: Conversation controls and history are explicit non-functional placeholders

**Reason**: 四个对话按钮与空历史占位由 `phase3-llm-provider-dialogue` 替换为离线 Mock 对话交互；继续保留禁用按钮将无法验证 Provider、调度、校验、失败与隔离行为。

**Migration**: 保留现有“打招呼”“闲聊”“询问”“告别”按钮与历史文本对象，但启用按钮并接入新的面板对话控制器。尚无消息的 NPC 继续显示“暂无对话记录”；旧占位禁用与“点击无副作用”规格由下方新要求替代，任何点击仍不得修改模拟状态。

## ADDED Requirements

### Requirement: Conversation options produce labeled mock replies in isolated per-NPC history

NPC 面板 SHALL 保留“打招呼”“闲聊”“询问”“告别”四个中文固定选项和历史区，MUST NOT 增加自由文本输入框。按钮按固定顺序分别提交玩家台词：`你好，{name}。`、`今天过得怎么样？`、`最近有什么需要帮忙的吗？`、`我先走了，回头见。`；请求 Prompt 仅包含当前 NPC 中文名、中文职业与该固定台词，不包含记忆、好感度、历史或其他 NPC 数据。点击后 MUST 在该 NPC 的独立内存历史中追加玩家固定台词；成功回复 MUST 明确标注 `MOCK`、Provider 标识、意图与权威时间，不得冒充真实 LLM。历史区默认最多显示最近 `3` 条记录（有待处理请求时，待处理提示占用其中一个显示位置），更早记录以“更早 N 条”计数提示，完整最近 `64` 条保留在该 NPC 的内存历史中；初始显示“暂无对话记录”，场景重载后清空且不持久化。

#### Scenario: Four fixed options are enabled with distinct fixed prompts

- **WHEN** 玩家展开任一有效且有身份的 NPC 详情
- **THEN** “打招呼”“闲聊”“询问”“告别”四个按钮均可交互，且点击分别提交 `你好，{name}。`、`今天过得怎么样？`、`最近有什么需要帮忙的吗？`、`我先走了，回头见。`，不存在自由文本输入控件

#### Scenario: Clicking a button shows a labeled Mock reply for that NPC

- **WHEN** 玩家为米拉点击“打招呼”并等待 Mock 回复
- **THEN** 米拉历史依次出现玩家固定台词与 NPC 回复；NPC 回复显示 `MOCK` 与具体 Provider 名、`continue` 或 `leave` 意图及世界时间，不显示为真实模型或已执行行为

#### Scenario: Empty history and per-NPC isolation are visible

- **WHEN** 玩家首次打开任一 NPC，或分别与两名 NPC 对话后切换选择
- **THEN** 无记录且无待处理请求的 NPC 显示“暂无对话记录”；有记录的 NPC 显示自己的消息序列，不混入另一 NPC 的任何消息或待处理状态

#### Scenario: Provider failure, timeout, and cancellation are visible and retryable

- **WHEN** 当前 NPC 的请求因 `ProviderUnavailable`、非法输出、`Timeout`、`Cancelled` 或队列拒绝结束
- **THEN** 对应 NPC 历史追加系统失败记录，包含来源、失败分类与“可再次点击对话选项重试”提示，不追加伪造 NPC 台词；玩家再次点击任一固定选项会发起新的请求并在成功后正常显示，无需新增自由输入或额外调试按钮

#### Scenario: Rapid clicks keep only the newest request

- **WHEN** 玩家在第一个请求完成前连续点击同一 NPC 的多个对话选项
- **THEN** 被取代的请求在该 NPC 历史中显示可见的取消原因，其迟到结果被丢弃；只有最后一个请求可追加 NPC 回复，消息顺序与点击顺序一致且不重复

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

- **WHEN** 玩家点击任一固定选项并得到成功、失败或取消结果，包括 Mock 返回 `leave`
- **THEN** NPC 的位置、Needs、Utility/活动、日程、导航状态、锚点占用与 Transform 均不被对话链路修改；观察/居民相机和旧调试面板行为保持不变