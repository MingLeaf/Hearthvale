## MODIFIED Requirements

### Requirement: Routine command submission is bounded by intent and context recovery

活动驱动 SHALL 只在活动或目标发生变化、到达可触发后续执行、或合法决策点需要提交时调用现有导航命令。仅已实际抵达本人工作点且仍在 Work/Doing、未交谈、未邀请、未赴约、未摸鱼、未离休者可进入独立 Slacking 状态。原地休息保留工作占用，找人 MUST 复用现有导航及例程中断机制，离岗释放原占用，不能假报日程抵达。Doing 期间同一活动与目标持续时 MUST NOT 因整点边界重复提交；进入 Blocked 后不得帧间重试，但在下一个决策点即使胜出活动与目标不变也 SHALL 允许最多一次重新提交（TavernSocial 的路线类失败可在活动内立即改选下一目标，安全类失败仍等待下一决策点，见 npc-needs-utility）。上下文尚未就绪且命令未成功提交时，恢复后的首个 Update 对当前选择最多补发一次；路径、阻挡、卡住或超限失败 MUST 保持可读失败并等待下一个决策点。

#### Scenario: Stable intent does not repeat commands

- **GIVEN** 米拉处于 Doing Work 且目标为 `anchor.farm.field_work`
- **WHEN** 多个帧推进或整点边界再次选择相同 Activity 与目标，但未到达新决策点或未改变活动/目标
- **THEN** 驱动不重复评估 Utility 或重复提交导航命令，现有导航状态保持稳定

#### Scenario: Context recovery submits once and succeeds

- **GIVEN** 一个决策点已选出活动与目标，但导航运行时未绑定或 NavMesh/Registry/WorldRuntime 上下文未就绪
- **WHEN** 上下文在后续 Update 恢复
- **THEN** 驱动对当前活动补发一次导航命令并成功提交，随后清除待补发状态，不产生重复命令

#### Scenario: Supplemental command is not repeated

- **GIVEN** 上下文恢复后对当前活动补发的一次命令仍因上下文失败而未成功提交
- **WHEN** 后续帧继续推进且尚未到达下一个决策点
- **THEN** 驱动消费这次补发机会、保留可读失败原因且不再重复提交，直到下一个决策点才重新评估

#### Scenario: Path failure waits for the next boundary

- **GIVEN** 活动导航命令已成功提交，但之后因路径、阻挡、卡住或 `SimulationDeltaExceeded` 失败并进入 Blocked
- **WHEN** 同一活动持续期间继续推进时间
- **THEN** 米拉停在导航安全停止位置且驱动不重试；到下一个整点、活动自然结束或新的中断决策点完成一次评估后，即使胜出活动与目标不变，也最多重新提交一次，随后再次等待下一个决策点

#### Scenario: External debug command is not fought per frame

- **GIVEN** 活动驱动已提交命令并记录其导航 Revision 与目标锚点
- **WHEN** 开发者通过现有调试按钮取消或改发另一导航目标，使运行时的 Revision、目标或取消状态与驱动提交记录不一致
- **THEN** 驱动释放其占用并进入 Blocked/Interrupted 的可读外部调试覆写状态，不立即抢回导航控制，等待下一个决策点再评估并最多恢复提交一次

#### Scenario: Slack requires actual work presence

- **WHEN** 分别在导航途中、非工作点、休息、有效玩家会话、社交邀请或活跃、赴约任一阶段和已有间歇时跨过判定点
- **THEN** 全部不进入新间歇，不积攒机会。欧文在 keeper_post 工作才有资格，keeper_door 休息无资格。

#### Scenario: Work resumes without synthetic arrival

- **WHEN** 原地休息保持目标不变，或期间因日程转换需要离岗
- **THEN** 前者原地恢复，不重发导航或伪造抵达。后者先释放关联邀请、hold 及离岗占用，再按最新选择最多发令一次，只有实际抵达才进入新驻留。

#### Scenario: Slack yields on actual admission

- **WHEN** 发生接近、提交失败、玩家成功提交、赴约受理、用餐或酒馆、回家睡觉、请假等已配置日程切换
- **THEN** 前两项不打断，后续有效事件使间歇让路，既有社交忙碌双拒不变。到期或边界先结束关联社交。解绑清除间歇及持有状态，不影响他人命令。

### Requirement: Routine preserves authoritative time and navigation contracts

日常活动与需求演化 SHALL 复用唯一权威时间与现有 NPC 导航执行链，MUST NOT 创建第二时钟、修改 `WorldClock`/`WorldRuntimeSession`/`PlayerController`/Camera 契约、直接写 Transform 或绕过导航合法性校验。时间边界处理内 MUST NOT 调用暂停、倍率或时间推进命令；世界暂停时需求与导航执行 MUST 同时冻结且不视为错误；每名村民 SHALL 有独立固定、散列错相的 115–125 模拟秒摸鱼周期。每个合格桶按 clamp(疲劳/200,5%,50%) 判定一次，仅原地休息持续 30 模拟秒，找人赶路独立限时 90 模拟秒。Needs 沿用工作速率。同一权威时刻的多个触发 MUST 合并为一次积分与一次决策。

#### Scenario: Pause freezes routine movement without failure

- **GIVEN** 米拉正在 Doing 或 Moving 且需求数值可观察
- **WHEN** 玩家暂停权威世界时间
- **THEN** 疲劳/社交数值、导航进度、活动阶段和失败原因保持冻结，恢复后从原值继续，不产生错误、追赶积分或时间跳跃

#### Scenario: Long ten-times frame fails safely without instant retry

- **GIVEN** 米拉正在按活动导航移动且权威倍率为 10x
- **WHEN** 单个真实帧使导航消费的模拟增量超过现有单帧上限
- **THEN** 导航按既有契约进入 `SimulationDeltaExceeded` 失败，活动驱动不做瞬时重试并等待下一个决策点；自动化测试遇到该失败必须直接失败，不得吞掉或自动重试

#### Scenario: Time scale changes only affect progression speed

- **GIVEN** 米拉处于同一活动与需求状态
- **WHEN** 玩家在 1x、2x、4x 或 10x 之间切换权威倍率
- **THEN** 需求变化、决策边界与导航移动只按权威时间加速或减速，不出现重复消费、第二时钟或额外导航命令

#### Scenario: Simultaneous triggers produce one decision

- **GIVEN** 整点边界、活动自然结束或请假恢复阈值在同一权威时间戳同时成立
- **WHEN** 状态机按该时间戳切分并按不同帧分布推进
- **THEN** 每个运行只积分一次、只产生一个 Utility 决策且最多提交一次导航命令，结果一致

#### Scenario: Staggered deterministic opportunities

- **WHEN** 以模拟秒为单位从权威日历原点重放米拉、布兰、塞拉、欧文、托马斯的节拍，跨越同一桶或暂停
- **THEN** 周期/相位依次为 115/32、120/98、121/76、116/54、118/10。仅跨越相位加整数倍周期时判一次，同 ID 同桶重放一致，暂停及重复帧零推进。

#### Scenario: Fatigue and branch boundaries

- **WHEN** 疲劳取 10、50、80、100，命中后分支随机值分别在 0.65 下方和恰为 0.65
- **THEN** 摸鱼概率依次 5%、25%、40%、50%。分支前者只调用一次 talk，后者原地休息。聊天分支无对象、拒绝、不可用、等待 10 秒超时或短聊完成均立即恢复当前日常。

#### Scenario: A shared boundary is consumed once

- **WHEN** 摸鱼或关联社交跨整点、30 秒到期与例程切换重合，比较相同时间轨迹下的无间歇基线
- **THEN** 原工作区间只积分一次，疲劳与社交无额外加减，补算与日程仲裁各一次，无瞬移、虚假抵达或重复占用。间歇不占用赴约行走与停留预算。

#### Scenario: Walk to a stationary peer under routine ownership

- **WHEN** 在岗选择 4 米外目标，跨整点、暂停、倍率变化或赶路到期
- **THEN** 仅提交一次现有导航，途中保持工作速率且不重复积分。当前 XZ ≤4 米且未超过 90 秒时停止自有命令并发邀，同刻抵达优先。无完整路径、超时、目标失效、日程转换或超限失败均停止本次找人。返回必须真实抵达，外部替换命令不得撤销，重绑及卸载无旧占用。
