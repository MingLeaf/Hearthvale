# Spec Delta

## MODIFIED Requirements

### Requirement: Runtime debug UI exposes read-only NPC routine state

现有 NPC Navigation 开发调试区 SHALL 将旧的只读 `ROUTINE` 行替换为两行只读状态：`NEEDS` 显示当前 `fatigue` 与 `social` 数值（保留两位小数），`ACTIVITY` 显示当前活动、当前阶段、目标锚点、最近一次切换原因与最近失败原因；当当前活动声明了 approach 锚点时，`ACTIVITY` 行还 SHALL 在 TARGET 与 REASON 之间显示 `VIA <approachAnchorId>`。两行 MUST 从当前活动驱动与权威运行状态读取真实值，MUST NOT 提供需求或活动命令按钮，也不得把固定时段或调试测试路线伪装成 Needs/Utility 自主决策。

#### Scenario: Live routine state is visible

- **GIVEN** 正式 Village 启动且米拉需求/活动配置有效
- **WHEN** NPC Navigation 调试区刷新
- **THEN** `NEEDS` 行显示 `fatigue` 与 `social` 的当前两位小数值，`ACTIVITY` 行显示真实当前活动、阶段、目标锚点、最近切换原因和失败/OK 状态，且不再显示旧 `ROUTINE | PERIOD ...` 固定日程文本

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

