# village-npc-roster-ui Specification

## Purpose
玩家可见的五名 NPC 名册与详情面板：列出五名 NPC 的头像、中文名与中文职业，展开只读模拟详情（身份、位置与状态、统一 FATIGUE/SOCIAL 需求、ACTIVITY），并由离线 Mock Provider 提供四按钮固定对话与按 NPC 隔离的内存历史；模拟数据只读现有运行时来源，对话历史不参与权威世界状态。

## Requirements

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

### Requirement: Detail shows truthful live needs and activity for all five NPCs

NPC 面板详情 SHALL 对五名 NPC 统一显示 NEEDS 两栏 `FATIGUE` 与 `SOCIAL`（范围 0–100，两位小数）与 ACTIVITY。五名 NPC 均为完整 agent，MUST 全部显示来自对应 `NpcRoutineDriver` 的真实需求、活动、阶段、目标锚点与失败/OK 状态；MUST NOT 再显示 `STATIC` 分支或把 `NpcDefinitionAsset.InitialFatigue/InitialSocial` 当作面板模拟值。`NpcDefinitionAsset.InitialFatigue/InitialSocial` 字段继续保留入库但不再驱动面板展示。MUST NOT 显示 `N/A`/`--` 或伪造活动变化。

#### Scenario: Mira shows live needs and activity

- **WHEN** 玩家展开米拉详情且她的活动驱动已绑定
- **THEN** NEEDS 的 `FATIGUE` 与 `SOCIAL` 显示当前两位小数值，ACTIVITY 显示真实活动、阶段、目标锚点与最近失败/OK 状态，并随权威模拟时间更新

#### Scenario: All five NPCs show live needs without a STATIC marker

- **WHEN** 玩家展开布兰、塞拉、欧文或托马斯的详情
- **THEN** 四名新 NPC 已升级为完整 agent，其 NEEDS/ACTIVITY 与米拉一样显示真实 `NpcRoutineDriver` 数据，不再出现 STATIC 标记或静态初值展示

#### Scenario: Stable detail does not churn

- **WHEN** 显示精度下的需求、活动、位置与状态在连续帧内未变化
- **THEN** 面板不重复格式化或改写相同文本，不逐帧分配新的状态字符串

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

### Requirement: Chinese font and portrait assets render correctly in TMP

NPC 面板 SHALL 使用 Noto Sans SC Regular（SIL OFL 1.1）的 TMP 3.0.7 动态 SDF 字体资产，且字体文件与 OFL 许可证文本 MUST 入库。五张头像 MUST 为统一取景、统一光照、512×512 的项目自有 PNG，存于 `Assets/_Project/UI/Portraits/` 并保留 `.meta`。

#### Scenario: Chinese text renders without missing glyphs

- **WHEN** 在正式 Village 打开 NPC 面板并查看所有中文名、职业、状态与按钮
- **THEN** 文本使用 Noto Sans SC 动态 SDF 字体渲染，无 TMP 缺字警告、无豆腐块，字体文件与 OFL 文本均存在

#### Scenario: Portraits are consistent and complete

- **WHEN** 检查五张头像 PNG 与面板显示
- **THEN** 每张均为 512×512、无缺失材质、统一背景/取景/光照，五名 NPC 外观可区分，且 PNG 与 `.meta` 均存在

### Requirement: Observer mode selection requests a one-shot camera focus

NPC 面板在观察模式下点击某 NPC 的头像或条目时，SHALL 向相机系统发出一次性对焦请求，把观察相机对焦到该 NPC 的世界位置；仅在相机处于观察模式且完成进入过渡（StableObserver）时生效。在 Resident 模式下点击头像或条目 MUST 只展开该 NPC 详情、不改变相机；在观察进入/返回过渡期间点击 MUST 被忽略、不改变相机位姿。面板 SHALL 可在详情处以小字显示当前聚焦状态或失败原因，且不得为此新增大型按钮或伪造相机状态。

#### Scenario: Observer selection focuses the observation camera on the clicked NPC

- **WHEN** 相机处于观察模式 StableObserver，玩家点击某 NPC 的头像或条目
- **THEN** 观察相机一次性对焦到该 NPC 的世界位置（复用 Resident 取景参数），该 NPC 详情同时展开；点击另一 NPC 时相机切换到对应位置

#### Scenario: Resident selection only expands details without moving the camera

- **WHEN** 相机处于 Resident 模式，玩家点击某 NPC 的头像或条目
- **THEN** 该 NPC 详情展开，但相机不切换到观察对焦位姿、Resident 跟随与玩家视角不受影响

#### Scenario: Selection during observer transitions is ignored

- **WHEN** 相机正处于进入或返回观察模式的过渡阶段，玩家点击某 NPC 的头像或条目
- **THEN** 详情可按现有规则展开，但相机对焦请求被忽略、不改变进行中的过渡或最终位姿，也不显示误导性的成功状态
