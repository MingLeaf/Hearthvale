# Spec Delta

## MODIFIED Requirements

### Requirement: Mira follows a deterministic daily routine

米拉 SHALL 按配置的可用时段、需求变化与确定性 Utility 评分选择日常活动，并通过现有室外导航执行。默认配置下 Day 1 `08:00` 选择 Work（`anchor.farm.field_work`），`17:00` 选择 TavernSocial（首选 `seating_01`，抵达时先到先得，满座实时回退共享入口）；若 `22:00` 仍在 TavernSocial，则因 TavernSocial 不可用切换 HomeRest（`anchor.farm.house_entrance`）；若社交恢复使其提前回家，则保持 HomeRest，Day 2 `08:00` 返回 Work。该行为 MUST 不依赖 LLM、Behavior Tree、玩家输入或调试按钮。

#### Scenario: Work period stays at the farm field

- **GIVEN** 正式 Village 从默认 Day 1 `08:00` 启动、配置有效且米拉已在 `anchor.farm.field_work`
- **WHEN** 初始决策点完成评估并确认到达
- **THEN** 当前活动为 Work、阶段为 Doing，目标为 `anchor.farm.field_work`，米拉在该锚点停留而不因调试 UI 未被点击而停止

#### Scenario: Evening boundary starts the walk home

- **GIVEN** 默认配置下米拉从 `08:00` 持续 Work 且权威时间到达 `17:00`
- **WHEN** `17:00` 决策点评估可用活动
- **THEN** TavernSocial 胜出，米拉以 `anchor.tavern.seating_01` 为首选目标（出发时不预占，抵达时先到先得；被占则实时改选 `seating_02`，两座均被占则实时改选共享 `anchor.tavern.entrance`，不等待整点）；并先以 `anchor.tavern.entrance` 为 approach 第一腿、到达后再前往座位；两座均被占用时直接以单腿前往 `anchor.tavern.entrance` 回退，入口可多人共享且不登记 owner

#### Scenario: Next morning returns to work

- **GIVEN** 米拉已按 `17:00` 结果选择 TavernSocial 或回退入口，且未因社交恢复提前回家
- **WHEN** `22:00` 与 Day 2 `08:00` 决策点依次处理
- **THEN** `22:00` 因 TavernSocial 不可用而选择 HomeRest 并走向 `anchor.farm.house_entrance`，Day 2 `08:00` 因 HomeRest 不可用而选择 Work 并走回 `anchor.farm.field_work`

#### Scenario: Social recovery may end tavern time before closing

- **GIVEN** 米拉在某个晚上处于 TavernSocial 且社交恢复使 HomeRest 获得更高 Utility
- **WHEN** 后续整点决策点评估活动
- **THEN** 米拉切换到 HomeRest 并前往 `anchor.farm.house_entrance`；该晚至多发生一次 TavernSocial 到 HomeRest 的活动切换，不出现 A->B->A 振荡，之后 HomeRest 持续到次日 08:00


### Requirement: Routine command submission is bounded by intent and context recovery

活动驱动 SHALL 只在活动或目标发生变化、到达可触发后续执行、或合法决策点需要提交时调用现有导航命令。Doing 期间同一活动与目标持续时 MUST NOT 因整点边界重复提交；进入 Blocked 后不得帧间重试，但在下一个决策点即使胜出活动与目标不变也 SHALL 允许最多一次重新提交（TavernSocial 的路线类失败可在活动内立即改选下一目标，安全类失败仍等待下一决策点，见 npc-needs-utility）。上下文尚未就绪且命令未成功提交时，恢复后的首个 Update 对当前选择最多补发一次；路径、阻挡、卡住或超限失败 MUST 保持可读失败并等待下一个决策点。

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

