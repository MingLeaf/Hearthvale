# runtime-debug-ui Specification

## Purpose

提供一个仅用于开发验证的最小运行时界面，使开发者能观察权威游戏时间、控制模拟速度，并在不影响正式时间状态的前提下检查昼夜视觉效果。

## Requirements

### Requirement: Debug UI displays authoritative runtime state distinctly

The runtime debug UI SHALL display the immutable authoritative day, current `HH:mm` time, pause state and active scale, and SHALL NOT maintain an independent clock. The authoritative status SHALL use the stable form `AUTHORITATIVE | Day N | HH:mm | Nx`, with pause represented by the authoritative pause control label.

#### Scenario: Initial display matches runtime
- **WHEN** the Village runtime activates with the default configuration
- **THEN** the UI displays `AUTHORITATIVE | Day 1 | 08:00 | 1x`, identifies the simulation as running, and subsequent authoritative changes update the displayed values

#### Scenario: Failed startup exposes no stale UI state
- **WHEN** runtime initialization fails before activation
- **THEN** the debug UI does not display fabricated active values or claim that a clock is running

### Requirement: Debug UI controls pause and resume through the runtime command boundary

The debug UI SHALL provide one pause/resume action whose label and resulting state reflect the authoritative pause state. The action SHALL call the owning runtime's controlled command interface, SHALL remain operable while simulation time is paused, and SHALL reject command failures visibly.

#### Scenario: Pause control stops simulation
- **WHEN** the user activates Pause from a running 1x or accelerated runtime
- **THEN** the runtime becomes paused, game time and controlled day-night presentation stop advancing, and the UI label offers Resume

#### Scenario: Resume control works while paused
- **WHEN** the user activates Resume while the runtime is paused
- **THEN** the runtime resumes at the previously selected scale without adding paused real time

### Requirement: Debug UI controls supported time scales

The debug UI SHALL provide controls for 1x, 2x, 4x and 10x, prevent or visibly reject unsupported scales, clearly identify the active scale, and route changes through the runtime command boundary.

#### Scenario: Scale control updates runtime

- **WHEN** the user selects 2x, 4x or 10x
- **THEN** the runtime applies that scale immediately, preserves the current game time, and updates the displayed scale and selected control state

#### Scenario: Pause is independent of scale

- **WHEN** the user changes scale while simulation is paused
- **THEN** the new scale is retained for resume and game time does not jump

### Requirement: Debug UI state updates are bounded

The debug UI SHALL update text only when its displayed snapshot or preview state changes and SHALL avoid per-frame text allocation or unconditional text assignment.

#### Scenario: Stable time does not churn display
- **WHEN** simulation remains paused and no displayed control state changes
- **THEN** the UI does not repeatedly rewrite the same status text

#### Scenario: Changed snapshot refreshes display
- **WHEN** day, displayed minute, active scale, pause state or preview state changes
- **THEN** the UI refreshes the affected displayed state once for the observed change

### Requirement: Visual preview is isolated and explicitly labeled

The debug UI SHALL provide a development-only day-night visual preview at the reference times 00:00, 06:00, 12:00 and 18:00. Preview SHALL affect only the day-night presentation, SHALL NOT change authoritative time, pause state or time scale, SHALL NOT publish normal time-transition events, and SHALL display `PREVIEW` together with the selected preview time. The authoritative status SHALL remain visible and distinct from preview status.

#### Scenario: Preview does not alter authoritative time
- **WHEN** the user previews any supported reference time
- **THEN** the authoritative snapshot and displayed authoritative `Day | time | scale` remain unchanged, the preview label reads `PREVIEW | HH:mm`, and no `GameMinuteChanged`, `GameHourChanged` or `GameDayChanged` event is published by the preview

#### Scenario: Preview overrides presentation temporarily
- **WHEN** visual preview is active at a selected reference time
- **THEN** the main directional light, ambient presentation and both approved point lights use that reference sample until preview is exited or replaced by another supported sample, while the fixed NightFill light remains enabled at intensity `0.3`

#### Scenario: Exiting preview restores authoritative presentation
- **WHEN** the user exits visual preview
- **THEN** day-night presentation immediately returns to the sample derived from the current authoritative time, the preview label returns to `PREVIEW | OFF`, and authoritative time is not changed or replayed

#### Scenario: Unsupported preview time is rejected
- **WHEN** a caller requests a preview time outside the four approved reference times
- **THEN** the request fails visibly and the active authoritative or preview presentation remains unchanged

### Requirement: Debug UI uses configured Input System UI and approved TMP resources

The debug UI SHALL use `InputSystemUIInputModule`, consistent with the project's Input System only configuration, and SHALL NOT use legacy input APIs. If TextMeshPro Essential Resources are required, only the official TMP `3.0.7` Essential Resources package may be imported; Examples & Extras and additional fonts SHALL NOT be imported.

#### Scenario: Project input mode remains compatible
- **WHEN** the Scene EventSystem and debug controls are inspected or exercised in Play Mode
- **THEN** the EventSystem uses `InputSystemUIInputModule`, no legacy input API is referenced by runtime debug code, and the project remains Input System only

#### Scenario: TMP resource scope is bounded
- **WHEN** TMP resources are present in the repository
- **THEN** every imported TMP file is attributable to the official TextMeshPro `3.0.7` Essential Resources package, its `.meta` file is present, and no Examples & Extras or additional font asset is imported

### Requirement: Debug UI controls are verified as actual interactions

Automated PlayMode coverage or documented manual Game View acceptance SHALL activate the actual UI controls through their configured event path. Directly invoking the business methods without exercising the corresponding UI control SHALL NOT be accepted as button-interaction evidence.

#### Scenario: Actual pause and scale buttons operate

- **WHEN** PlayMode acceptance exercises the pause, resume, 1x, 2x, 4x and 10x buttons through their `onClick` path
- **THEN** the resulting authoritative state and displayed label match the selected action

#### Scenario: Actual preview buttons operate

- **WHEN** PlayMode acceptance exercises each preview button and the Exit Preview control through their `onClick` path
- **THEN** only presentation changes for an active preview, the `PREVIEW` label reflects the selected time, and Exit Preview restores the authoritative presentation

### Requirement: Debug UI lifecycle is scene-bound and leak-free

The debug UI SHALL be owned by the current Village world runtime, release its runtime subscriptions and button listeners on shutdown, and create no duplicate UI or stale listener after scene unload and reload.

#### Scenario: Reload creates one active UI
- **WHEN** Village is unloaded and loaded again in Play Mode
- **THEN** the reloaded scene has exactly one active runtime debug UI for its world runtime and no surviving listener from the prior scene

#### Scenario: Shutdown leaves no interactive residue
- **WHEN** the runtime shuts down or Village unloads
- **THEN** old UI controls no longer mutate any disposed clock or event bus, old subscriptions are disposed, and the UI visibly reports that runtime state is unavailable

### Requirement: Runtime mode UI displays the active camera mode and controls

现有 `Village/DebugCanvas` UI SHALL 在保留权威时间、倍率和预览界面的同时，显示当前居民/观察模式、模式切换提示，以及两种模式各自的简洁操作说明。模式文本 MUST 只反映当前有效模式或切换状态，不得由 UI 独立推断或保存与模式控制不同的状态。

#### Scenario: Resident mode state is visible

- **WHEN** 正式 Village 运行时处于居民模式
- **THEN** UI 显示居民模式名称、`V` 或按钮切换观察模式的提示，以及 WASD 移动、Left Shift 跑步的操作说明，现有时间与预览信息仍可见

#### Scenario: Observer mode state is visible

- **WHEN** 正式 Village 运行时处于观察模式
- **THEN** UI 显示观察模式名称、返回居民模式的提示，以及 WASD 移动、Left Shift 加速、右键旋转、滚轮缩放的操作说明，现有时间与预览信息仍可见

#### Scenario: Transition state is visible and non-interactive

- **WHEN** 摄像机正在居民与观察模式之间过渡
- **THEN** UI 明确显示切换中，模式切换按钮不可提交重复请求，完成后的文本更新为新模式一次

#### Scenario: Mode text updates are bounded

- **WHEN** 模式保持稳定且没有有效状态变化
- **THEN** UI 不逐帧重写模式文本或重新分配操作说明字符串

#### Scenario: Camera initialization failure is visible and non-interactive

- **WHEN** Camera System 因无效配置或缺失引用无法建立有效控制
- **THEN** Mode UI 明确显示 Camera 不可用，模式按钮不可交互，居民/观察操作说明不伪装为可用，同时现有时间/预览 UI 仍显示 World Runtime 的真实状态

### Requirement: Runtime mode UI shares the keyboard mode request path

模式 UI 切换按钮 SHALL 与键盘模式切换入口调用同一模式请求语义，而不是直接修改摄像机 Transform、玩家控制或模式字段。UI 操作 MUST 通过实际 UGUI/Input System 事件路径执行，并保持 EventSystem 使用 `InputSystemUIInputModule`。

#### Scenario: Actual mode button switches modes

- **WHEN** PlayMode 验收通过实际 `Button.onClick` 路径激活模式切换按钮
- **THEN** 产生与按下 `V` 相同的模式请求，按钮在请求后显示正确的过渡或新模式状态

#### Scenario: UI does not bypass mode authority

- **WHEN** 模式按钮被快速重复激活或与键盘切换同时触发
- **THEN** 模式控制按同一防重复语义处理，不由 UI 直接创建第二摄像机状态或同时启用两套输入

### Requirement: Runtime mode UI lifecycle is scene-bound and duplicate-free

模式 UI SHALL 释放其按钮监听和模式状态订阅，并在场景卸载或摄像机系统关闭时停止更新。Village 卸载并重新加载后 MUST 只有当前场景的一个活动模式 UI，不得保留旧按钮、旧文本或旧模式事件。

#### Scenario: Reload creates one mode UI

- **WHEN** Village 在 PlayMode 中卸载并重新加载
- **THEN** 新场景只有一个活动模式 UI，且默认显示居民模式，不接收旧场景按钮或模式事件

#### Scenario: Shutdown removes interactive residue

- **WHEN** 摄像机系统或场景被禁用、关闭或卸载
- **THEN** 模式 UI 解除按钮监听和状态订阅，后续旧操作不能修改新场景模式

### Requirement: Runtime debug UI exposes minimal NPC navigation state

现有 Runtime Debug UI SHALL 提供明确标注为开发调试的 NPC Navigation 区，显示 NPC 的稳定 ID、职业、当前位置、当前目标地点、导航状态和最近失败原因。该区域 MUST 从 NPC 运行时读取状态，不得直接读取并暴露场景层级，也不得把调试信息当作 NPC 自主知识或决策结果。自本 Change 起，旧 `Village/DebugCanvas/NpcNavigationPanel` MUST 对玩家隐藏（不可见、不可交互、不阻挡射线），同时保持 GameObject 激活与组件启用，以保留既有开发调试和自动化测试路径。

#### Scenario: Live NPC state is visible

- **WHEN** 开发者通过直接组件引用或自动化测试访问已隐藏的 NPC Navigation 调试区
- **THEN** 调试区仍显示唯一可行动 NPC 的 `NpcId`、职业、实时位置、当前目标地点、`Idle/PathPending/Moving/Arrived/Failed/Cancelled` 状态和最近失败原因，并在状态变化时进行有界更新

#### Scenario: Stable state does not churn display

- **WHEN** NPC 状态、位置、目标与失败原因在连续帧内没有变化
- **THEN** 调试区不重复改写相同文本，也不逐帧分配新的状态字符串

#### Scenario: Navigation unavailable is visible

- **WHEN** 本地 NavMesh 缺失/过期、NavMesh Loader/Location Registry/session 失效或 NPC 初始化失败
- **THEN** 调试区显示明确不可用状态与失败/恢复原因，禁用会产生移动的控件，不显示伪造的 Active 或 Moving 状态；有效 session/NavMesh/Registry 重建后显示重新绑定后的真实状态

#### Scenario: Debug panel is hidden from players without breaking automation

- **WHEN** 正式 Village 进入 Play Mode 且玩家查看 Game View
- **THEN** `NpcNavigationPanel` 的 CanvasGroup 为 `alpha=0`、`interactable=false`、`blocksRaycasts=false`，玩家看不到也点不到它；其 GameObject 仍激活、`NpcNavigationDebugView` 仍启用，现有按钮 `onClick` 与组件测试仍可驱动

### Requirement: Runtime debug UI routes NPC commands through the navigation boundary

NPC 调试区 SHALL 通过实际 UGUI/Input System 按钮路径选择已注册室外 `AnchorId`、发起移动、取消移动并触发明确标注的开发测试路线。按钮 MUST 调用与游戏系统相同的 NPC 导航命令入口，不得直接写 Transform、创建临时路径或跳过合法性检查。

#### Scenario: Valid target selection submits a real command
- **WHEN** 用户通过实际 `Button.onClick` 路径选择有效锚点并提交移动
- **THEN** 导航系统以该 `AnchorId` 接到命令，UI 在同一状态源中显示目标替换、PathPending、Moving、Arrived 或 Failed 结果

#### Scenario: Restarting or cancelling uses the same commands
- **WHEN** NPC 正在移动时，用户通过调试按钮取消或选择另一有效锚点
- **THEN** 当前路径被取消或替换，旧结果不再驱动 NPC，Transform 没有被 UI 直接写入

#### Scenario: Test routes are visibly development-only
- **WHEN** 用户触发内置导航测试路线
- **THEN** UI 明确标注这是开发调试命令，不得显示为农夫需求、Utility AI、Behavior Tree 或 LLM 自主选择，也不得在测试路线完成后声称自主决策已实现

### Requirement: NPC debug controls respect authoritative time, camera modes and lifecycle

NPC 调试区 MUST 只观察并由同一权威 `WorldClock` 与 Camera Mode 状态驱动，不得暂停、恢复、改变倍率或切换摄像机来伪造 NPC 行为。Pause、1x、2x、4x、10x 变化时 MUST 复用现有时间控制入口；场景卸载、NPC 初始化失败或 UI 禁用后 MUST 释放按钮监听与状态引用。

#### Scenario: Pause and scale tests reflect the existing runtime
- **WHEN** 用户通过现有 Pause 与 `1x/2x/4x/10x` 控件改变模拟状态并观察 NPC 调试区
- **THEN** NPC 状态、位置、动画和命令进度按同一权威时间契约变化，调试区不创建第二时钟或覆盖所选倍率

#### Scenario: Camera mode changes leave the same NPC observable
- **WHEN** 用户在 Resident 与 Observer 模式之间切换
- **THEN** 调试区仍显示同一个 NPC、同一命令与同一状态，调试操作不直接控制 Camera 或 Player 输入

#### Scenario: Reload or disable leaves no stale controls
- **WHEN** Village 卸载并重新加载，或 NPC 协调器与调试区被禁用后重新启用
- **THEN** 旧按钮监听与 NPC/Registry/NavMesh/session 引用全部释放，旧场景按钮不能再向新场景或已释放对象提交命令；重新启用后重新绑定当前有效运行时，不显示旧 Revision/目标

### Requirement: Runtime debug UI exposes read-only NPC routine state

现有 NPC Navigation 开发调试区 SHALL 将旧的只读 `ROUTINE` 行替换为两行只读状态：`NEEDS` 显示当前 `fatigue` 与 `social` 数值（保留两位小数），`ACTIVITY` 显示当前活动、当前阶段、目标锚点、最近一次切换原因与最近失败原因；当当前活动声明了 approach 锚点时，`ACTIVITY` 行还 SHALL 在 TARGET 与 REASON 之间显示 `VIA <approachAnchorId>`。两行 MUST 从当前活动驱动与权威运行状态读取真实值，MUST NOT 提供需求或活动命令按钮，也不得把固定时段或调试测试路线伪装成 Needs/Utility 自主决策。开发调试区 SHALL 只读提供各 NPC 对玩家及对其他四人的当前值、最近变化来源 Rule/LLM、双方、实际 delta、脱敏原因与权威时间，并区分摸鱼、普通工作和离岗休息。旧面板对玩家隐藏后，上述开发调试信息仍 MUST 可从隐藏的调试区或新 NPC 面板的真实米拉详情中观察，不得被伪造为四名静态 NPC 的状态。

#### Scenario: Live routine state is visible

- **GIVEN** 正式 Village 启动且米拉需求/活动配置有效
- **WHEN** 开发者访问隐藏的 NPC Navigation 调试区或玩家打开新 NPC 面板的米拉详情
- **THEN** `NEEDS` 显示 `fatigue` 与 `social` 的当前两位小数值，`ACTIVITY` 显示真实当前活动、阶段、目标锚点、最近切换原因和失败/OK 状态，且不再显示旧 `ROUTINE | PERIOD ...` 固定日程文本

#### Scenario: Approach anchor is visible as VIA

- **GIVEN** the current activity declares an approach anchor and the drive is in GoTo
- **WHEN** the NPC Navigation debug area refreshes
- **THEN** the `ACTIVITY` line contains `VIA anchor.tavern.entrance` between TARGET and REASON, truthfully reflecting the approach launched for the current activity; when the current activity declares no approach anchor the VIA segment is absent

#### Scenario: Stable routine state does not churn display

- **GIVEN** 显示精度下的疲劳/社交值、活动、阶段、目标、approach 锚点、切换原因与失败原因在连续帧内均未变化
- **WHEN** 调试区执行常规刷新
- **THEN** `NEEDS` 与 `ACTIVITY` 行不重复格式化或改写相同文本，也不逐帧分配新的状态字符串

#### Scenario: Routine unavailable is visible

- **GIVEN** 配置非法、Registry 锚点缺失、活动驱动未绑定或导航上下文不可用
- **WHEN** NPC Navigation 调试区刷新
- **THEN** `NEEDS` 与 `ACTIVITY` 行显示明确的 `UNAVAILABLE` 状态和失败原因，不显示伪造的疲劳/社交数值、活动或成功状态，也不隐藏失败

#### Scenario: Manual debug command remains visibly distinct

- **GIVEN** 米拉当前由需求/Utility 驱动活动
- **WHEN** 开发者通过现有按钮取消或改发一个明确标注的开发测试移动命令
- **THEN** `ACTIVITY` 行显示驱动进入 Blocked/Interrupted 的真实原因，同时目标/命令行继续标注该移动为开发调试命令，不将其显示为 Utility 选择结果

#### Scenario: Developer-only directed affinity

- **WHEN** 开发者检查五人调试数据，依次触发规则和评估变化，切换检查的来源 NPC
- **THEN** 每人可分别核对五个有向值及变化审计，反向不混淆。旧面板仍对玩家隐藏且不拦截输入；玩家详情与历史没有好感数值、内部原因、原始评估或提示词。

#### Scenario: Audit refresh is bounded

- **WHEN** 连续帧无变化，随后切换场景或解绑
- **THEN** 无重复格式化或后台调用。失效时显示不可用，重载无旧审计，无关系写入口。

### Requirement: Old NPC navigation debug panel is hidden without losing development control

`Village/DebugCanvas/NpcNavigationPanel` MUST 使用 CanvasGroup 对玩家隐藏：`alpha=0`、`interactable=false`、`blocksRaycasts=false`；MUST NOT 删除节点、禁用 `NpcNavigationDebugView`、删除按钮引用或移动节点。隐藏配置 MUST 幂等且可在后续设置页迁移时单独恢复。

#### Scenario: CanvasGroup hides the panel from players

- **WHEN** 检查正式 Village 的 `NpcNavigationPanel`
- **THEN** 其 CanvasGroup 存在且 alpha=0、interactable=false、blocksRaycasts=false，Game View 中不显示也不接收鼠标事件

#### Scenario: Developer controls remain testable

- **WHEN** 自动化测试直接调用隐藏面板上的按钮或 `NpcNavigationDebugView` API
- **THEN** 对象仍激活、组件仍启用，现有移动/取消/测试路线与 NEEDS/ACTIVITY 读取仍可用，不因隐藏而改变导航结果

### Requirement: NPC roster panel and old debug panel do not interfere

新 NPC 面板 SHALL 与旧隐藏调试面板共存于批准的 UI 子树中；新面板默认可见并可由中文“村民”按钮切换，现有 `RuntimeDebugUI`/时间与模式控制 MUST 保留不变；两者 MUST 不共享可交互区域、不互相修改状态，旧调试面板保持隐藏。场景 Validator 与 `RuntimeScenePolicy` MUST 同时批准两者且拒绝未批准的 UI/运行时组件。

#### Scenario: Both panels coexist under strict scene policy

- **WHEN** 运行正式 Village 的 `RuntimeScenePolicy` 与 Village Art Validator
- **THEN** 新 NPC 面板路径被批准，旧 `NpcNavigationPanel` 仍被批准且保持隐藏，`RuntimeDebugUI` 保留，新增未批准 UI 或运行时脚本仍被拒绝

#### Scenario: Player interaction only reaches the roster panel

- **WHEN** 玩家在新 NPC 面板点击头像、条目或对话按钮
- **THEN** 只有新面板响应；旧隐藏面板不接收点击，米拉行为与静态 NPC 位置不被改变

### Requirement: RuntimeScenePolicy narrowly exempts runtime-generated TMP helper objects

`RuntimeScenePolicy` SHALL 允许 TMP 3.0.7 在运行时生成且带 `HideFlags.DontSave` 的 `TMP_SubMeshUI`、`TMP_SelectionCaret` 与 `LayoutElement` 辅助对象出现在已批准 UI 路径下，且仅当同一 GameObject 上确实存在 `TMP_SubMeshUI` 或 `TMP_SelectionCaret` 时才豁免；任何被序列化进场景（不带 `DontSave`）的同类型组件或孤立 `LayoutElement` MUST 仍被拒绝。该豁免 MUST NOT 扩大 `StandardUiTypes` 白名单，也 MUST NOT 允许其它未批准运行时 MonoBehaviour。场景改动 MUST 仅经 Unity Editor/MCP 并保留既有 GUID。

#### Scenario: Runtime-generated TMP helper objects are accepted

- **WHEN** TMP 在运行时于已批准 UI 路径下创建带 `HideFlags.DontSave` 的 `TMP_SubMeshUI`、`TMP_SelectionCaret` 或同对象的 `LayoutElement`
- **THEN** `RuntimeScenePolicy` 通过且不报告未批准运行时 MonoBehaviour

#### Scenario: Serialized same-type components and orphan LayoutElement are rejected

- **WHEN** 场景中序列化保存了不带 `DontSave` 的 `TMP_SubMeshUI`/`TMP_SelectionCaret`/`LayoutElement`，或存在不与 TMP 辅助对象同对象的孤立 `LayoutElement`
- **THEN** `RuntimeScenePolicy` 拒绝该场景并报告未批准组件

#### Scenario: Standard UI type whitelist is not widened

- **WHEN** 检查 `RuntimeScenePolicy.StandardUiTypes`
- **THEN** 仍只包含已批准的类型，未新增 `LayoutElement` 或布局组白名单
