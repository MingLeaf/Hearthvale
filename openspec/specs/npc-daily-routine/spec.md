# npc-daily-routine Specification

## Purpose

为单名 NPC 提供按配置可用时段、疲劳/社交需求、Utility 活动选择与内存锚点占用驱动的确定性日常行为，使玩家无需调试命令即可观察工作、酒馆、在家休息、请假与跨日循环，同时保持现有导航、时间与场景边界不变。

## Requirements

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

### Requirement: Routine decisions are deterministic and engine-independent

需求与 Utility 决策层 SHALL 位于不引用 Unity 的纯 C# 程序集，输入仅包含配置、不可变权威时间快照、当前需求/活动状态与内存占用查询，输出仅包含活动选择、目标锚点 ID、阶段转换和失败原因。决策 MUST NOT 读取或修改 Unity 场景对象、Transform、玩家、相机或权威时钟，且相同输入 MUST 产生相同选择。

#### Scenario: Same time always yields the same intent

- **GIVEN** 同一有效配置、相同需求数值、相同当前活动与相同占用快照
- **WHEN** 在 Day 1 或后续日期相同局部时刻分别评估决策
- **THEN** 两次产生相同活动、相同目标锚点、相同评分与相同 tie-break 结果

#### Scenario: Decision layer has no engine dependency

- **WHEN** 审计需求、Utility、活动状态机和 `AnchorOccupancy` 所在程序集
- **THEN** 程序集保持 `noEngineReferences`，不引用 UnityEngine、Presentation、World 或导航运行时，也不能直接写权威世界状态

### Requirement: Routine configuration is validated before activation

米拉的日常配置 SHALL 声明初始需求、各活动速率、Utility 基础值/权重、请假阈值与最大上午预算、四个活动的合法时段、目标锚点候选列表及酒馆回退锚点。配置 MUST 在运行前校验数值有限且语义合法、阈值满足 `0 <= return < enter <= 100`、最坏请假恢复不超过 `4` 小时、每个时段至少有一个基础活动、锚点 ID 合法且全部存在于 Location Registry；非法配置 MUST 可见失败并阻止活动决策与导航提交，不得静默回退。

#### Scenario: Valid Mira configuration activates

- **GIVEN** 批准默认配置包含合法的初始需求、活动速率、Utility 权重、请假阈值/预算、时段以及存在的 Work、两处酒馆座位、酒馆入口与住宅入口锚点
- **WHEN** 正式 Village 启动并初始化唯一驱动
- **THEN** 配置校验通过，驱动绑定现有导航运行时，并在初始化快照上建立首个合法活动

#### Scenario: Invalid configuration fails visibly

- **GIVEN** 任一初始需求越界、速率非有限或符号不符、阈值顺序非法、最坏请假超过 4 小时、时段无法覆盖 24 小时、锚点列表为空或任一锚点不在 Registry
- **WHEN** 正式 Village 启动并初始化驱动
- **THEN** 驱动记录具体配置/锚点错误，拒绝把 `IsBound` 置真且不发出导航命令，`NEEDS` 与 `ACTIVITY` 行显示 `UNAVAILABLE` 及原因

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

### Requirement: Routine hour callback exceptions are contained

活动驱动的时间边界回调 SHALL 捕获自身处理过程中的异常，并把异常转换为 `ACTIVITY` 可见失败原因；异常 MUST NOT 重新抛回权威时间控制器或时间发布链，不得造成 `TimePublicationException`。

#### Scenario: Callback exception does not poison time publication

- **GIVEN** 活动驱动在处理 `GameHourChanged` 时发生异常
- **WHEN** 权威时间控制器继续发布该时间边界及后续边界
- **THEN** 异常被驱动记录为 `ACTIVITY` 失败，时间发布链不产生由该回调引起的 `TimePublicationException`，后续时间事件仍可被处理

### Requirement: Routine driver lifecycle is explicit and remountable

唯一活动驱动 SHALL 在场景卸载重载、组件禁用再启用或 `WorldRuntimeSession` 重建时释放旧订阅、旧需求/活动状态和其持有的锚点占用，重新绑定当前有效 session 与导航运行时，且不重复提交命令、不继承旧活动/旧失败原因。

#### Scenario: Scene unload and reload creates a fresh routine driver

- **GIVEN** 正式 Village 中的活动驱动已绑定当前 session 并可能持有锚点占用
- **WHEN** Village 卸载并重新加载
- **THEN** 旧订阅和占用被释放，新场景只有一个活动驱动绑定新 session，并按配置初始需求与当前权威时间建立首个活动，不继承旧失败原因

#### Scenario: Disable and re-enable rebind without duplicate commands

- **GIVEN** 活动驱动已绑定并缓存活动、需求与占用
- **WHEN** 驱动组件被禁用后重新启用
- **THEN** 旧订阅、待补发状态与占用被清理，驱动重新绑定当前有效 session 和导航运行时；同一活动目标最多发生一次幂等提交且不产生重复位移

#### Scenario: Session rebuild uses the new session only

- **GIVEN** `WorldRuntimeSession` 重建且活动驱动仍持有旧订阅
- **WHEN** 驱动检测到绑定会话变化
- **THEN** 旧订阅与占用被释放，驱动只使用新 session 快照重新初始化，不消费旧 session、不继承旧需求、活动或失败原因

### Requirement: Routine behavior is observable without debug commands

在正式 Village 中，玩家 SHALL 能在不点击任何 NPC 调试按钮的情况下观察米拉按需求与 Utility 完成默认一天：08:00 工作，17:00 选择酒馆；若仍在酒馆，则 22:00 因可用性收束回家；若社交恢复后已提前回家，则保持休息，次日 08:00 返回工作；默认多日稳态循环 SHALL 自然出现偶尔 LeaveRest 并在当天返回 Work，多数工作时段仍在 Work。该行为 MUST 使用现有室外导航与动画状态，不瞬移、不修改建筑碰撞、不进入室内、不隐藏实体或关闭碰撞；高疲劳请假与满座回退 MUST 可通过受控自动化配置验证。

#### Scenario: Normal play observes the routine

- **GIVEN** 正式 Village 从默认 Day 1 `08:00` 启动且米拉配置有效
- **WHEN** 玩家仅观察 Game View 并使用权威 10x 倍率推进到 17:00、22:00 与 Day 2 08:00
- **THEN** `ACTIVITY` 行与真实移动依次显示 Work、TavernSocial、HomeRest、Work，米拉通过现有导航到达对应目标，无需点击任何 NPC 调试按钮；后续夜晚若社交恢复使 HomeRest 提前胜出，则至多发生一次 TavernSocial 到 HomeRest 切换且无 A->B->A

#### Scenario: Default multi-day loop includes occasional bounded leave

- **GIVEN** 使用批准默认配置连续运行七个权威日
- **WHEN** 纯领域与驱动按所有决策点和到达检查执行
- **THEN** 序列中自然出现 LeaveRest，至少一次在当天返回 Work，并且整个七日内多数 Work-window 时间仍为 Work，而不是全天罢工或每日缺席

#### Scenario: High fatigue morning is bounded and returns to work

- **GIVEN** 自动化以批准默认配置允许的最高初始疲劳启动同一天 `08:00` 的米拉，且 LeaveRest 成为最高分候选
- **WHEN** 米拉前往住宅入口并完成 LeaveRest 恢复
- **THEN** 她在同一天 `17:00` 前回到 Work，且整个请假序列不超过配置批准的一个上午（最多 4 小时）；不会进入全天罢工或跨日不返工状态

#### Scenario: Full tavern seating falls back without waiting

- **GIVEN** 自动化在 `17:00` 决策前用合成占用持有 `anchor.tavern.seating_01` 与 `anchor.tavern.seating_02`
- **WHEN** 默认配置的米拉评估并选择 TavernSocial
- **THEN** 米拉直接选择 `anchor.tavern.entrance` 并提交现有导航命令，该回退为单腿（不带 approach 腿），不排队、不预约座位、不等待占座者离开

#### Scenario: Existing navigation safety remains authoritative

- **GIVEN** 米拉按需求驱动的活动移动
- **WHEN** 导航经过道路、桥梁或建筑附近
- **THEN** 现有室外导航安全、碰撞、动画和到达规则保持不变，活动驱动不通过传送、吸附或关闭碰撞来制造到达假象
