## MODIFIED Requirements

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
