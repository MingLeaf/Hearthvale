# village-npc-roster-ui Specification

## Purpose
玩家可见的五名 NPC 名册与详情面板：列出五名 NPC 的头像、中文名与中文职业，展开只读模拟详情（身份、位置与状态、统一 FATIGUE/SOCIAL 需求、ACTIVITY）；对话区提供四个中文快捷短语按钮、中文自由输入（TMP InputField + 回车/发送）与独立历史面板（完整内存历史，上限 128 条，主面板保留最近 3 条 + “… 更早 N 条”），意图由模型按输入文本判定；只有居民模式且玩家控制可用时才能发起对话，超出交谈距离时先经自动接近再提交；观察/过渡/控制不可用原因经输入框占位符显示而不写入状态行；模拟数据只读现有运行时来源，对话历史不参与权威世界状态。历史区与独立历史面板只读展示 NPC↔NPC 记录（对方、来源“NPC 对话”、意图、时间）；玩家向忙碌 NPC 提交时显示可见拒绝且不写历史。

## Requirements

### Requirement: Player-facing Chinese NPC roster panel is read-only

正式 Village SHALL 提供 UGUI + TMP 中文 NPC 面板（默认可见，提供中文“村民”按钮切换显隐），包含五名 NPC 的头像、中文名与中文职业；点击头像或条目 MUST 展开该 NPC 的只读详情。面板的 NPC 身份、位置、需求、活动与模拟状态数据 MUST 只读现有来源：五名 NPC 统一来自 `NpcSimulationCoordinator.Agents`、各自的 `NpcRoutineDriver` 与 `NpcNavigationRuntime`；`NpcDefinitionAsset` 保留身份、职业及初值并追加角色卡字段，不再作为面板模拟值来源，`NpcStaticResident` 已删除。面板的模拟数据 MUST NOT 新增第二可变业务状态源、直接写 Transform 或伪造 NPC 行为；仅允许展示每 NPC 隔离历史，玩家界面 MUST NOT 展示关系数值、内部分档、审计、意愿骰或评估理由。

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

NPC 面板详情 SHALL 对五名 NPC 统一显示 NEEDS 两栏 `FATIGUE` 与 `SOCIAL`（范围 0–100，两位小数）与 ACTIVITY。五名 NPC 均为完整 agent，MUST 全部显示来自对应 `NpcRoutineDriver` 的真实需求、活动、阶段、目标锚点与失败/OK 状态；MUST NOT 再显示 `STATIC` 分支或把 `NpcDefinitionAsset.InitialFatigue/InitialSocial` 当作面板模拟值。`NpcDefinitionAsset.InitialFatigue/InitialSocial` 字段继续保留入库但不再驱动面板展示。临时 Slacking MUST 在原活动区显示“休息/摸鱼”，保留真实目标和状态。MUST NOT 显示 `N/A`/`--` 或伪造活动变化。

#### Scenario: Mira shows live needs and activity

- **WHEN** 玩家展开米拉详情且她的活动驱动已绑定
- **THEN** NEEDS 的 `FATIGUE` 与 `SOCIAL` 显示当前两位小数值，ACTIVITY 显示真实活动、阶段、目标锚点与最近失败/OK 状态，并随权威模拟时间更新

#### Scenario: All five NPCs show live needs without a STATIC marker

- **WHEN** 玩家展开布兰、塞拉、欧文或托马斯的详情
- **THEN** 四名新 NPC 已升级为完整 agent，其 NEEDS/ACTIVITY 与米拉一样显示真实 `NpcRoutineDriver` 数据，不再出现 STATIC 标记或静态初值展示

#### Scenario: Stable detail does not churn

- **WHEN** 显示精度下的需求、活动、位置与状态在连续帧内未变化
- **THEN** 面板不重复格式化或改写相同文本，不逐帧分配新的状态字符串

#### Scenario: Slack is distinct from leaving work

- **WHEN** 选择正在摸鱼、离岗休息、回家和恢复工作的村民
- **THEN** 仅第一种显示“休息/摸鱼”，其余如实区分。复用原控件，不显示好感。

### Requirement: Conversation options produce labeled mock replies in isolated per-NPC history

NPC 面板 SHALL 保留“打招呼”“闲聊”“询问”“告别”四个中文快捷短语按钮，并提供中文自由文本输入框（TMP InputField，支持中文输入法）、发送按钮与“历史”按钮；入口可用时点击快捷短语直接发送其固定台词，输入框支持回车或发送按钮提交。玩家输入 MUST 先经校验，非法输入显示可见原因且不提交。成功回复 MUST 标注实际来源类型与 Provider 标识、模型判定的意图和权威时间。Mock 显示 `MOCK`，外部显示 `PROVIDER` 和实际服务名。历史区默认最多显示最近 `3` 条记录（有待处理请求时待处理提示占用其中一个显示位置），更早记录以“… 更早 N 条”计数提示，完整最近 `128` 条保留在该 NPC 的内存历史并可经独立历史面板查看；初始显示“暂无对话记录”，场景重载后清空且不持久化。面板 MUST 提供可见状态行显示校验失败、接近/取消/失败原因、结束和冷却提示。模式禁用原因沿用输入框占位符。

#### Scenario: Four fixed options are enabled with distinct fixed prompts

- **WHEN** 居民稳定态且玩家控制可用时，玩家展开任一有效且有身份、无冷却的空闲 NPC 详情
- **THEN** “打招呼”“闲聊”“询问”“告别”四个快捷短语按钮均可交互，点击分别直接提交 `你好，{name}。`、`今天过得怎么样？`、`最近有什么需要帮忙的吗？`、`我先走了，回头见。` 并附带对应快捷选项提示；同时存在中文自由文本输入框、发送按钮与“历史”按钮

#### Scenario: Clicking a button shows a labeled Mock reply for that NPC

- **WHEN** 玩家为米拉点击“打招呼”并等待 Mock 回复
- **THEN** 米拉历史依次出现玩家固定台词与 NPC 回复；NPC 回复显示 `MOCK` 与具体 Provider 名、`continue` 或 `leave` 意图及世界时间，不显示为真实模型或已执行行为

#### Scenario: Free text is sent with Enter or the send button

- **WHEN** 入口可用时玩家在输入框输入合法中文文本后按回车或点击发送按钮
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

- **WHEN** 玩家选中米拉发起请求后立即切换到布兰，随后米拉旧请求返回
- **THEN** 仅米拉历史显示取消，晚到结果丢弃，布兰历史保持不变；重新选中米拉可看到该取消记录

#### Scenario: Scene reload discards outstanding dialogue state

- **WHEN** 请求未完成时 Village 卸载并重新加载
- **THEN** 旧对话控制器被释放、旧请求被取消且其迟到结果被丢弃；新场景五名 NPC 历史均为空并显示“暂无对话记录”

#### Scenario: Stable dialogue display does not churn

- **WHEN** 当前 NPC 的历史、待处理状态与选中项在连续稳定帧内不变，且没有补话或其它计时到期
- **THEN** 面板不重复格式化历史字符串、不重新布局或改写相同文本，也不因稳定帧产生 Provider 调用

#### Scenario: Dialogue buttons never change NPC simulation or camera behavior

- **WHEN** 玩家在居民模式且已在交谈距离内点击快捷短语或发送合法文本并得到成功、失败或取消结果，包括 Mock 或真实服务返回 `leave`
- **THEN** 面板不直接修改 NPC 位置、Needs、Utility/活动、日程、导航、锚点占用或 Transform。游戏独占会话结束、好感、摸鱼与赴约仲裁；观察/居民相机和旧调试面板行为保持不变

#### Scenario: Out-of-range submission starts approach and reports visible status

- **WHEN** 入口可用时玩家在居民模式与目标 NPC 距离大于交谈距离时点击快捷短语或发送合法文本
- **THEN** 面板状态行显示正在接近目标，输入框内容保留待发送文本直到到达后提交；接近期间可取消并显示原因，到达复检通过后按原请求提交

#### Scenario: Both history views show the actual external service

- **WHEN** 玩家使用自由输入或快捷短语，分别得到 DeepSeek 直接回复、Ollama 直接回复和 DeepSeek 失败后 Ollama 的回复
- **THEN** 主面板和打开的独立历史同步标注 `PROVIDER · DeepSeek` 或 `PROVIDER · Ollama`、意图与权威时间。回退时可见 DeepSeek 失败的安全摘要，成功来源只归 Ollama，不标成 MOCK 或 auto

#### Scenario: Waiting and supersession never invent a responding model

- **WHEN** auto 仍在排队，或回退到 Ollama 期间被新请求取代
- **THEN** 排队时仅标注等待策略，不宣称具体模型已回复。取代时系统记录显示可见取消与实际已尝试的来源，迟到结果不再改变历史

#### Scenario: An unavailable external service is never labeled as a Mock outage

- **WHEN** 显式 deepseek 缺 Key，或 auto 的 DeepSeek 不可用且 Ollama 返回 404
- **THEN** 两处历史各展示同一条可重试系统失败，前者说明缺少配置，后者标注两段来源、失败分类、脱敏状态与手动 `ollama pull <model>` 提示，不出现“Mock 服务不可用”、鉴权头或服务原文

#### Scenario: End locks only the old session

- **WHEN** 有效 leave 或沉默收尾后仍停留在详情
- **THEN** 显示“本次对话已结束。”并锁发送入口。冷却期固定提示“对方刚结束交谈，请稍后再聊。”，历史可读。重选不绕过，满 15 秒且其余条件满足才可新开。

#### Scenario: Long replies and follow-ups use existing history

- **WHEN** 收到三句共 300 元素的台词及一次有效补话
- **THEN** 各占一条，补话无玩家行。主区仍 Top 对齐、Ellipsis、不与状态重叠，独立历史可查看完整内容，未新增气泡、按钮或 UI 对象。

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

只有居民模式、玩家控制可用且未受会话锁与冷却限制时，对话快捷短语按钮、自由文本输入框与发送按钮 SHALL 可交互；观察模式或相机模式过渡期间这些对话入口 MUST 禁用；禁用原因 MUST 经输入框占位符（placeholder）显示（观察稳定态“观察模式不能对话”、过渡“相机切换中，暂时不能对话”、控制不可用“玩家控制当前不可用”），MUST NOT 写入对话框状态行（状态行可显示校验失败、正在接近、取消、失败原因、会话结束与冷却）；禁用期间输入框内的未提交草稿 MUST 暂存并在恢复可交互时原样还原。“历史”按钮与历史面板 MUST 保持只读可用；点击头像或条目 MUST 只展开详情与按既有规则对焦。

#### Scenario: Observer mode disables dialogue controls and explains why

- **WHEN** 相机处于观察模式稳定态，玩家查看 NPC 面板
- **THEN** 四个快捷短语按钮、输入框与发送按钮均不可交互，输入框占位符显示“观察模式不能对话”、对话框状态行不含模式原因，而“历史”按钮仍可打开只读历史面板

#### Scenario: Draft text survives an observer round-trip

- **WHEN** 玩家在输入框输入未提交草稿后切换到观察模式再返回居民模式
- **THEN** 观察期间输入框显示占位符原因且草稿被暂存清空，返回居民可对话后占位符恢复“输入对话…”且草稿原样还原

#### Scenario: Returning to resident mode restores dialogue controls

- **WHEN** 相机从观察模式返回居民模式并完成过渡且玩家控制恢复、未处于冷却
- **THEN** 四个快捷短语按钮、输入框与发送按钮恢复可交互，禁用原因清除，玩家可再次发起对话

#### Scenario: Observer selection only expands details and focuses

- **WHEN** 相机处于观察模式稳定态，玩家点击某 NPC 的头像或条目
- **THEN** 该 NPC 详情展开并触发既有一次性对焦，不提交对话、不启动自动接近

#### Scenario: Mode restoration cannot bypass cooldown

- **WHEN** 冷却期间切入观察模式并在到期前返回居民模式
- **THEN** 模式原因仍在 placeholder，回到居民仍不能发送，草稿暂存，到期且可交互后原样恢复。

### Requirement: NPC-to-NPC records are shown read-only in roster history

NPC 面板的主面板历史区与独立历史面板 SHALL 只读显示所选 NPC 的 NPC↔NPC 记录，并标明对方、来源“NPC 对话”、意图（如有）与权威时间；这些记录同样服从最近 `3` 条 + “… 更早 N 条”与每 NPC `128` 上限。显示 MUST NOT 允许玩家加入或改变对话，稳定帧 MUST NOT 逐帧重复格式化或重新布局。

#### Scenario: History shows NPC-to-NPC lines with counterpart labels

- **WHEN** 玩家选中一名刚参与过 NPC↔NPC 对话的 NPC 并查看主面板或历史面板
- **THEN** 记录以只读方式显示，其他 NPC 台词带对方名字，来源标注为“NPC 对话”，并显示意图（如有）与权威时间

#### Scenario: Main panel keeps latest three with older count

- **WHEN** 所选 NPC 拥有超过 3 条混合的玩家对话与 NPC↔NPC 记录
- **THEN** 主面板只显示最近 3 条并提示“… 更早 N 条”，完整记录仍可在独立历史面板查看

#### Scenario: Read-only display cannot join or alter the conversation

- **WHEN** 玩家在历史面板上查看正进行中的 NPC↔NPC 记录
- **THEN** 面板不提供加入或改变该对话的入口，对话状态与记录保持不变

#### Scenario: Stable history display does not churn

- **WHEN** 历史、选中项与进行状态在连续稳定帧内不变
- **THEN** 历史文本不重复格式化、不重复布局，也不产生台词或 Provider 调用

### Requirement: Player submission to a busy NPC shows a visible rejection and writes no history

当所选目标 NPC 正参与或即将参与 NPC↔NPC 对话时，玩家提交快捷短语或自由文本 MUST 在面板显示可见拒绝原因（如“{name}正在和{other}交谈，稍后再试”），且 MUST NOT 提交请求、MUST NOT 写历史、MUST NOT 进入待处理；若提交时目标空闲但接近途中目标进入对话，则到达前再次校验并同样拒绝（保留草稿），MUST NOT 打断该 NPC↔NPC 对话。

#### Scenario: Quick phrase to a busy NPC is rejected visibly

- **WHEN** 目标 NPC 正在 NPC↔NPC 对话中，玩家点击任一快捷短语
- **THEN** 面板显示可见拒绝原因，该 NPC 历史与待处理状态保持不变

#### Scenario: Free text to a busy NPC is rejected without history

- **WHEN** 目标 NPC 正在 NPC↔NPC 对话中，玩家发送合法自由文本
- **THEN** 面板显示可见拒绝原因，不写历史、不进入待处理，对话继续不受影响

#### Scenario: Arrival-time rejection keeps the draft and writes no history

- **WHEN** 玩家提交时目标空闲并在自动接近途中目标进入 NPC↔NPC 对话，玩家到达后再次校验被拒
- **THEN** 面板显示可见拒绝原因，输入草稿保留、不写历史、不进入待处理，目标 NPC↔NPC 对话继续不受影响
