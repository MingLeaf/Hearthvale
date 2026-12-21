# Spec Delta

## ADDED Requirements

### Requirement: Runtime debug UI exposes read-only NPC routine state

现有 NPC Navigation 开发调试区 SHALL 增加只读 ROUTINE 状态行，显示当前日程时段、当前意图、目标锚点和最近一次日程驱动失败原因。该行 MUST 从当前日程驱动与导航状态读取真实状态，MUST NOT 提供日程命令按钮，也不得把固定日程显示为 Needs、Utility AI、Behavior Tree 或 LLM 决策。

#### Scenario: Live routine state is visible

- **GIVEN** 正式 Village 启动且米拉日程有效
- **WHEN** NPC Navigation 调试区刷新
- **THEN** ROUTINE 行显示当前时段、意图、目标锚点和最近失败原因，并与实际日程驱动状态一致

#### Scenario: Stable routine state does not churn display

- **GIVEN** 米拉的时段、意图、目标与失败原因在连续帧内没有变化
- **WHEN** 调试区执行常规刷新
- **THEN** ROUTINE 行不重复改写相同文本，也不逐帧分配新的状态字符串

#### Scenario: Routine unavailable is visible

- **GIVEN** 日程配置非法、日程驱动未绑定或导航上下文不可用
- **WHEN** NPC Navigation 调试区刷新
- **THEN** ROUTINE 行显示明确不可用或失败原因，不显示伪造的工作/回家意图，也不提供隐藏失败的控件
