# Spec Delta

## MODIFIED Requirements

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

### Requirement: Runtime debug UI exposes read-only NPC routine state

现有 NPC Navigation 开发调试区 SHALL 将旧的只读 `ROUTINE` 行替换为两行只读状态：`NEEDS` 显示当前 `fatigue` 与 `social` 数值（保留两位小数），`ACTIVITY` 显示当前活动、当前阶段、目标锚点、最近一次切换原因与最近失败原因；当当前活动声明了 approach 锚点时，`ACTIVITY` 行还 SHALL 在 TARGET 与 REASON 之间显示 `VIA <approachAnchorId>`。两行 MUST 从当前活动驱动与权威运行状态读取真实值，MUST NOT 提供需求或活动命令按钮，也不得把固定时段或调试测试路线伪装成 Needs/Utility 自主决策。旧面板对玩家隐藏后，上述开发调试信息仍 MUST 可从隐藏的调试区或新 NPC 面板的真实米拉详情中观察，不得被伪造为四名静态 NPC 的状态。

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

## ADDED Requirements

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
