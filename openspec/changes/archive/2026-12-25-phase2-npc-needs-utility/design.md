# Design

## Context

本设计基于 `main @ 0c226cb`、已归档的 `phase2-npc-runtime-navigation`、`phase2-npc-daily-routine` 与正式 Specs。现有能力已提供唯一权威时间、EventBus、地点/锚点 Registry、本地 NavMesh、`NpcNavigationRuntime.TryMoveTo/TryCancel`、`NpcSimulationCoordinator`、唯一米拉实体和只读 `ROUTINE` 调试行。当前固定日程把 08:00–17:00 直接映射到工作点、17:00–次日 08:00 直接映射到住宅入口，尚不能表达需求变化与 Utility 选择。

工作树已有四份与本 Change 无关的 Phase 1 证据脏文件（两张 occlusion-fade PNG、两份 VILLAGE_VALIDATION_REPORT.md）；本规划不改动、不暂存它们。当前无活跃 Change，Phase 2 仍处于进行中。

## Goals / Non-Goals

**Goals:**

- 交付一个可玩、可计算、可测试的单 NPC 本地决策闭环：权威时间 → 需求变化 → 可用活动/Utility 评分 → 活动状态机 → 现有导航执行 → 可见结果。
- 保持决策/需求/占用为 `Hearthvale.Agents` 纯 C#，并用批准的默认参数得到确定的单日与多日结果，默认稳态自然产生偶发 LeaveRest。
- 只升级现有驱动、配置资产与调试文本，不新增第二驱动者、不改变 NavMesh/建筑/碰撞/核心时间与导航位移。

**Non-Goals:**

- 不实现饥饿、财富、LLM、Behavior Tree 库、对话、委托、经济、认知/记忆、存档、持久化占用或其余四名 NPC。
- 不实现通用多 NPC 调度框架、座位队列/预约/等待/容量、动画资源、场景重排、NavMesh 重烘焙或室内状态。
- 不修改 `WorldClock`、`WorldRuntimeSession`、`PlayerController`、Camera、`NpcNavigationRuntime` 的位移算法或现有失败语义。

## Decisions

### D1. 纯 C# 领域边界与原位升级策略

`Hearthvale.Agents` 保持 `noEngineReferences`，承担所有业务决策：

- 需求状态与演化（`fatigue`、`social`，范围 `0..100`）。
- 活动声明、可用性过滤、Utility 评分与固定 tie-break。
- 轻量活动状态机（`Idle / GoTo / Doing / Blocked / Interrupted / Completed / Failed`）。
- `AnchorOccupancy` 纯内存占用表（`AnchorId -> NpcId`）。

`Hearthvale.Presentation` 只做适配与执行：

- **保留现有 `NpcRoutineDriver` 类型和唯一路径 `Village/Npcs/FarmerMira`**，将其内部职责升级为：读取权威快照/小时事件、推进纯状态机、查询 Registry/共享占用、检测外部调试覆盖、调用 `NpcNavigationRuntime.TryMoveTo/TryCancel`，并把真实状态提供给调试 UI。它不是第二驱动者，不保存独立时间，也不直接写 Transform。
- **原位扩展现有 `NpcRoutineConfigAsset` 与 `Assets/_Project/Configs/Npcs/NpcRoutine_Farmer_Mira.asset`**，保留脚本/资产 `.meta` GUID 与场景引用；内容由固定时段表迁移为需求、速率、阈值、Utility、活动时段与锚点配置。移除已无用的固定 `NpcRoutineSchedule` 定义和旧测试，避免两套配置/决策源。
- `NpcSimulationCoordinator` 持有每个已绑定运行时唯一一份 `AnchorOccupancy`，在首次绑定/会话重建/禁用时重建或清空，并向该运行时内的驱动只读暴露；不新建场景组件，不改导航位移算法。
- `RuntimeScenePolicy` 不新增类型或路径，因此 `village-greybox` 不需要 Delta。调试区 `Needs`/`Activity` 文本仍属于批准的 `Village/DebugCanvas/NpcNavigationPanel` 子树标准 UI 类型。

这样可避免为重命名制造新的场景脚本引用、额外 GUID 风险或第二个驱动组件，同时把“Routine”理解为由需求/Utility 驱动的日常作息。

### D2. 需求语义、公式、帧分布不变性与同时刻去重

语义固定为：`fatigue` 越高越疲劳，`social` 越高社交越满足；二者始终 clamp 到 `0..100`。默认初始值和速率全部来自配置资产：

| 配置项 | 默认值 |
|---|---:|
| 初始 `fatigue` / `social` | `10` / `60` |
| Work | `fatigue +8`、`social -7`（每权威游戏小时） |
| TavernSocial | `fatigue +0`、`social +20` |
| HomeRest | `fatigue -3.5`、`social +0` |
| LeaveRest | `fatigue -20`、`social +0` |

`HomeRest` 有意只做夜间部分恢复，使疲劳可跨日累积；`LeaveRest` 是专用白天恢复，速率更高。二者共享住宅入口不等于共享恢复速率。所有数值在配置中，校验器只检查符号、有限值、阈值与最坏时长约束，不把默认数值硬编码进逻辑。

“权威游戏小时”是 `WorldTimeSnapshot.TotalGameSeconds` 的 3600 秒差值，不新建时钟。仅 `Doing` 阶段按活动速率演化；`GoTo`、`Blocked`、过渡态与暂停态不积分需求。纯状态机以绝对权威时间为游标，推进算法为：

1. 对目标区间收集并排序所有触发时间点：整点边界、活动时段结束、请假进入/恢复阈值与其他配置中断点。
2. 按单一权威时间戳去重；同一时刻的多个触发只保留一次切分点。
3. 从上一时间戳积分到该时刻恰好一次，应用活动结束/阈值状态转换。
4. 在该时刻最多执行一次 Utility 决策与最多一次导航提交，再进入下一时间段。

因此给定同一组时间戳化活动段，单次长推进与任意/不规则多帧推进结果一致；整点与阈值/活动结束同刻时不会双积分或双提交。暂停时权威总秒数不变，推进为零，不产生决策点。到达/失败是显式离散事件；驱动只传入观察到的权威快照，状态机不自行计时。

### D3. 活动可用性、Utility 与 tie-break

四个活动按固定枚举顺序 `Work(0)、TavernSocial(1)、HomeRest(2)、LeaveRest(3)` 参与平分裁决（分数高者胜；仅完全相等时序号小者胜，不使用 epsilon 或容器遍历顺序）。

默认可用时段与目标：

| 活动 | 时段（起始含、结束不含） | 锚点 |
|---|---|---|
| Work | 每日 `08:00–17:00` | `anchor.farm.field_work` |
| TavernSocial | 每日 `17:00–22:00` | 依次 `anchor.tavern.seating_01`、`anchor.tavern.seating_02`，均占用则 `anchor.tavern.entrance` |
| HomeRest | 每日 `17:00–次日 08:00` | `anchor.farm.house_entrance` |
| LeaveRest | Work 时段内，仅满足请假阈值且配置的 `4` 小时预算可在 `17:00` 前完成时 | `anchor.farm.house_entrance` |

Utility 使用配置中的基础分与两个权重：

`score(option) = base + fatigueWeight * (fatigue / 100) + socialDeficitWeight * ((100 - social) / 100)`

默认值：

| 活动 | base | fatigueWeight | socialDeficitWeight |
|---|---:|---:|---:|
| Work | `60` | `-20` | `-10` |
| TavernSocial | `20` | `0` | `100` |
| HomeRest | `25` | `15` | `0` |
| LeaveRest | `25` | `100` | `0` |

可用性先于评分：按配置时段过滤，再按 `AnchorOccupancy` 解析可占用目标；无可占用目标的候选不参与评分。没有可用候选时进入可见 `Blocked(NoAvailableActivity)` 并等待下一决策点，不排队、不等待释放。

调参校验：在 `fatigue=0`、`social=100` 的 17:00 状态，Tavern 得分为 `20`、HomeRest 为 `25`，因此完全休息且社交满足的米拉会回家而不是无意义地去酒馆。默认工作日 08:00–17:00 后 `fatigue=82`、`social=0`，Tavern 为 `120`、HomeRest 为 `37.3`，所以默认 17:00 仍确定选择 TavernSocial。具体数值作为默认资产与测试断言维护，不在核心逻辑中硬编码。批准的调参为：仅将 HomeRest 的 fatigueUtilityWeight 从 100 降为 15，LeaveRest 保持 100，以避免酒馆期间因高疲劳过早回家，同时保留工作时段高疲劳请假的优先级。

### D4. 请假边界、4 小时预算与默认稳态可达性

默认 `leaveEnterFatigueThreshold=80`、`leaveReturnFatigueThreshold=40`、`maxLeaveAbsenceHours=4`、`LeaveRest=-20 fatigue/hour`。LeaveRest 候选在工作时段内满足以下条件之一才可用：

1. 尚未处于 LeaveRest、`fatigue >= 80`，并且从当前权威时刻到 `17:00` 至少剩余配置的 `4` 小时预算；
2. 已处于 LeaveRest 且 `fatigue > 40`。

LeaveRest 在 `fatigue <= 40`、`17:00` 或被打断时完成/结束并立即触发一个决策点；此后 LeaveRest 不再可用，Work 重新成为工作时段候选。`4` 小时预算同时覆盖白天恢复与导航/边界余量，最晚进入时间为 `13:00`；即使从 `fatigue=100` 开始，纯恢复时间为 `(100-40)/20 = 3` 小时，也在上午预算内。晚于预算的阈值穿越不会开启请假，避免请假跨到夜间或变成全天/跨日罢工。

**纯领域与运行时口径**：下述 D4/D5 时刻是纯领域理想值，假设活动已在目标锚点进入 `Doing`，不包含 `GoTo`。运行时 `GoTo` 不积分需求；FarmFieldWork 与 FarmHouseEntrance 之间约 17.2 m 直线，实际路径加转身约 10–12 模拟秒（即 10–12 游戏分钟），往返合计约 10–20 游戏分钟。PlayMode 只断言活动选择、真实到达、当天返工与 4 小时上界，不断言纯领域精确时刻；纯领域七日测试直接使用纯领域时间线。

默认配置下 HomeRest 的夜间恢复不足以每日清零，因此 LeaveRest 在普通默认多日循环中自然可达，而不是只靠注入高初值：

- Day 1 从 `fatigue=10` 工作，`80` 阈值在 `16:45` 到达，但距 `17:00` 仅 0.25h，小于 4h 预算，因此当天不请假；17:00 疲劳为 `82`，Tavern 后夜间 HomeRest `10h × -3.5 = -35`，Day 2 `08:00` 为 `fatigue=47`。
- Day 2 纯领域从 `47` 工作到 `80` 需 `(80-47)/8 = 4.125h`，即 `12:07:30`；距 `13:00` 截止仍有约 42.5 分钟。运行时因 08:00 后先 GoTo 回工作点，Doing 约从 `08:10–08:12` 开始，阈值约在 `12:17:30–12:19:30`，仍留约 40.5–42.5 分钟余量。恢复 `80→40` 需 `2h`，纯领域 `14:07:30` 返回 Work；运行时加上往返 GoTo 后仍在当天返回 Work。
- Day 4 纯领域 `12:03:45` 触发、`14:03:45` 返回 Work；Day 6 纯领域 `11:33:45` 触发、`13:33:45` 返回 Work。七天内 Day 2、Day 4、Day 6 各请假一次，每次 2h，且均在当天回到 Work。
- 七天内 7×9=63 个工作时段小时中仅缺席 3×2=6 小时，`57/63 = 90.5%` 仍在 Work，满足“偶尔请假、多数工作时段在工作、当天返工”。
### D5. 确定性默认结果（单日与多日）

默认 Day 1 从 `08:00` 且米拉已在 `anchor.farm.field_work` 启动，`TryMoveTo` 可直接得到 `Arrived`，因此 `Doing Work` 从 08:00 精确生效：

- 工作 9 小时后：`fatigue = 10 + 9×8 = 82`；`social = clamp(60 - 9×7, 0, 100) = 0`。
- `17:00`：Work 时段结束且 LeaveRest 不可用；TavernSocial 与 HomeRest 可用。
  - `Tavern = 20 + 0×0.82 + 100×1.00 = 120.0`
  - `HomeRest = 25 + 15×0.82 + 0×1.00 = 37.3`
  - **确定性胜者：`TavernSocial`，目标为排序后的第一个空闲座位；在空占用下为 `anchor.tavern.seating_01`。**
- Day 1 `22:00`：若仍在 TavernSocial，则因 TavernSocial 不可用而选择 `HomeRest`；后续日子社交恢复较快时，可能在 19:00–20:00 左右提前离开酒馆回家。无论提前回家与否，每晚至多发生一次 `TavernSocial -> HomeRest` 切换；若已在家则保持 `HomeRest`。这不是振荡，而是社交恢复后的预期确定性结果。
- 次日 `08:00`：HomeRest 不可用，LeaveRest 阈值未达；Work 可用，**选择 `Work`，目标 `anchor.farm.field_work`**。
- 若 17:00 已处于 `fatigue=0`、`social=100`，则 Tavern `20.0` < HomeRest `25.0`，选择 HomeRest。
- 高疲劳起始日（测试注入 `fatigue=100`）08:00：LeaveRest `125.0` 高于 Work `36.0`，选择 LeaveRest；纯领域恢复 3 小时后 fatigue=40，同一天触发决策并回到 Work。运行时 GoTo 会推迟 Doing，但不积分需求，仍在 4 小时预算内当天返工。
- 七天默认纯领域序列中 LeaveRest 自然发生于 Day 2、Day 4 与 Day 6，触发/返回时刻分别为 `12:07:30/14:07:30`、`12:03:45/14:03:45`、`11:33:45/13:33:45`。Day 1 17:00–21:59 整点评分均保持 TavernSocial；后续社交较充足的日子可能在 19:00–20:00 提前回家，但每晚至多一次 TavernSocial->HomeRest，无 A->B->A。运行时只验证活动选择、到达与当天返工，不把这些纯领域时刻作为 PlayMode 精确断言。
### D6. 决策点、去重、Blocked 重提、状态机与调试覆盖

状态机先过滤可用活动，再评分/决胜，并把选择转换为 `GoTo` 或（已在目标时）`Doing`：

- 决策点仅包括：权威整点边界（订阅 `GameHourChanged`）、活动自然结束（17:00/22:00/08:00 或 LeaveRest 达返回阈值）、以及被打断（配置阈值穿越、切换活动或外部覆写触发后的下一决策点）。普通 `Update` 只推进需求和观察到达/导航状态，不逐帧评分。
- **同一权威时刻去重**：整点、阈值、活动结束等触发按 D2 合并；先积分/状态转换一次，再做唯一决策，最多提交一次导航。
- `GoTo`：已占用目标锚点并成功向现有 `NpcNavigationRuntime` 提交一次命令；等待 `Arrived`。若已在目标，导航返回 `Arrived`，同刻进入 `Doing`。
- `Doing`：保持占用，按当前活动速率演化需求直到下一决策点。整点重新评估后若胜出活动/目标仍相同，不重复提交导航。
- 活动应改变时：先释放旧占用，再按占用/顺序规则取得新锚点，进入 `Interrupted` 原因并提交新命令；同一活动且目标相同不重复提交。
- **Blocked 重提规则（唯一规则）**：路径、阻挡、卡住、取消、外部调试覆写或 `SimulationDeltaExceeded` 使活动进入 `Blocked` 后，帧间绝不重试；到下一个决策点完成一次评估时，即使胜出活动/目标与失败前完全相同，也允许最多提交一次 `TryMoveTo`。若该次仍失败，再次等待下一个决策点。Doing 稳定期间不消耗该重提机会。
- **上下文未就绪**且 `TryMoveTo` 尚未成功提交：记录待补发状态；恢复后的首个 `Update` 对当前选择最多补发一次并消费该机会；之后仍失败则转入 Blocked 并等待下一个决策点，下一决策点仍按 Blocked 规则最多重提一次。
- **外部调试命令覆盖检测**：驱动在成功提交时保存 `submittedRevision` 与 `submittedTargetAnchorId`。后续 Update 若导航运行时 `Revision` 与保存值不同，或 `TargetAnchorId` 不再等于驱动目标，或运行态变为 `Cancelled`，则判定为调试按钮/测试路线覆盖；驱动释放占用、进入 `Blocked/Interrupted` 并记录 `ExternalDebugCommand`，不立即抢回命令。`NpcNavigationRuntime` 自身的一次有界自动重算不递增 Revision 且保持目标，不会被误判。到下一个决策点，驱动按 Blocked 规则重新评估并至多恢复提交一次。
- `GameHourChanged`/驱动回调内自捕获异常并转为 `ACTIVITY` 可见失败，不重新抛回时间发布链；回调中绝不调用暂停、倍率或推进命令。
- 10x 长帧导致 `SimulationDeltaExceeded`：不捕获为正常、不自动重试、不恢复旧路径；测试遇到即失败。
- 服务/配置错误不静默降级；无模型依赖，因此不存在网络超时/取消分支。

### D7. `AnchorOccupancy` 与酒馆选座

`AnchorOccupancy` 是无 Unity 依赖、单线程主线程使用的确定性字典：

- 获取前筛选：按配置顺序选第一个当前无其他 owner 的座位；两座都占用则选入口。获取在 `TryMoveTo` 提交前完成，避免同一帧两个 NPC 选同一空位。占用从提交持续经过到达/`Doing`，不是等待队列。
- 同一 `AnchorId` 只允许一个 `NpcId`；同 owner 重复获取幂等，其他 owner 获取失败；仅 owner 可释放。
- 离开、取消、导航失败、上下文关闭、活动切换、外部调试覆盖、组件禁用、场景卸载及 session 重建均释放对应占用；`NpcSimulationCoordinator` 在会话/运行时销毁时清空全部占用，绝不跨 session 或存档保留。
- 满座直接回退 `anchor.tavern.entrance`；若入口也不可用，则该候选不可用并可见 Blocked，不建队列/第二容量层。
- **可选 `approachAnchorId` 与两腿接近（方案 A）**：活动可为座位目标声明可选 approach 锚点；Mira 的 TavernSocial 设 `approachAnchorId = anchor.tavern.entrance`。选中座位且声明了 approach 时，状态机建模两腿：第一腿先到 approach，`Arrived` 后再提交第二腿到座位；**座位占用必须在第一腿提交前取得**。满座回退入口为单腿（无 approach 腿）。任一腿失败（NavMeshBlocked/Stuck/SimulationDeltaExceeded/取消等）一律按 Blocked 规则：释放占用、进入 Blocked、帧间不重试、下一决策点最多重提一次。`approachAnchorId` 必须为合法 AnchorId、不得与座位目标重复，且必须存在于 LocationRegistry；允许与 `fallbackAnchorId` 同值（同一入口在有座两腿与满座单腿两种语义下复用）。不得为此修改 `NpcNavigationRuntime` 的段预检或位移算法；回退导航核心后 `anchor.tavern.entrance → anchor.tavern.seating_01/seating_02` 实测直达，失败与取证见 `docs/evidence/phase2-npc-needs-utility/NAVIGATION_PATH_ISSUE.md`。

### D8. 配置与启动校验

`NpcRoutineConfigAsset` 仍为唯一配置入口，资产位于 `Assets/_Project/Configs/Npcs/NpcRoutine_Farmer_Mira.asset`。纯配置声明校验与 Registry 绑定校验分两层，并保留为两条独立可验证要求：

1. 定义校验：四个活动各出现一次；初始/阈值在 `0..100` 且 `0 <= return < enter <= 100`；所有速率/Utility 数值有限；Work 必须增加疲劳并降低社交，TavernSocial 只恢复社交，HomeRest 与 LeaveRest 必须降低疲劳且不改变社交；`maxLeaveAbsenceHours` 合法且 `(100 - return) / abs(leaveRestFatigueRate) <= maxLeaveAbsenceHours <= 4`；时段为合法 `0..23` 整数且非空/开始≠结束；每个小时至少有一个基础（Work/Tavern/HomeRest）候选；锚点 ID 合法、列表非空、列表内唯一，酒馆入口不与座位候选重复；可选的 `approachAnchorId`（若声明）必须是合法 AnchorId、不得与任一目标重复。
2. 场景绑定校验：所有工作/酒馆座位/回退/住宅锚点都必须存在于 `LocationRegistryScene`，导航运行时与 `WorldRuntimeSession` 必须已绑定。失败时驱动不绑定、不提交任何命令，`NEEDS`/`ACTIVITY` 显示具体字段或缺失锚点原因。

默认值非法或缺失不会回退到硬编码默认；默认值只存在于已批准的配置资产中。

### D9. 调试 UI 与有界刷新

复用 `NpcNavigationDebugView` 与现有 `NpcNavigationPanel`，把旧 `Routine` 文本对象替换为 `Needs` 与 `Activity` 两个 TMP 文本对象，格式保持 ASCII、稳定且可读：

- `NEEDS | FATIGUE 82.00 | SOCIAL 0.00`
- `ACTIVITY | PHASE Doing | CURRENT Work | TARGET anchor.farm.field_work | REASON HourlyDecision | OK`；当前活动声明了 approach 锚点时，在 TARGET 与 REASON 之间显示 `VIA anchor.tavern.entrance`，例如 `ACTIVITY | PHASE GoTo | CURRENT TavernSocial | TARGET anchor.tavern.seating_01 | VIA anchor.tavern.entrance | REASON HourlyDecision | OK`
- 不可用时为 `NEEDS | UNAVAILABLE | <reason>` 与 `ACTIVITY | UNAVAILABLE | <reason>`。

缓存比较对象为：两位小数显示值、活动枚举、阶段、目标锚点、approach 锚点、最近切换原因和失败文本；只有变化时才格式化并调用 `SetTextIfChanged`，稳定帧零字符串分配/零重复赋值。不增加需求/活动按钮，不把调试路线标为 Utility 结果。

### D10. 测试与人工验收设计

- **EditMode 纯 C#**：默认/自定义速率、clamp、单段与不规则多帧/跨小时推进一致、暂停冻结；同一权威时刻同时发生整点+阈值/活动结束时只积分一次、只决策一次、只提交一次；时段边界与可用性过滤；评分公式与精确平分顺序；默认 `17:00` Tavern `120.0` > HomeRest `37.3`，`fatigue=0/social=100` 时 HomeRest `25.0` > Tavern `20.0`；默认 Day 1 无 LeaveRest；默认七日纯领域时间线自然出现 LeaveRest（Day 2、Day 4、Day 6），均当天回 Work 且 Work-window 工作占比为 `57/63 = 90.5%`；`80/40/4h` 请假阈值、最大疲劳纯恢复 3h、13:00 后不可进入、晚时段不得请假；两合成 NPC 的占用获取/隔离/释放/满座回退；状态机到达、完成、打断改道、Blocked 下一决策点同胜者重提一次、Doing 稳定不重提、上下文一次补发、取消/失败释放、Revision/Target 不一致检测调试覆盖并使下一决策点恢复。
- **EditMode 资产/场景**：配置资产默认值、非法配置/缺失 Registry 锚点可见失败、唯一 `NpcRoutineDriver` 路径与 `AnchorOccupancy` 生命周期；`Needs`/`Activity` 缓存稳定帧不格式化。
- **PlayMode 正式 Village**：从默认 Day 1 08:00 使用权威 10x 真实时间跑到 Day 2 08:00，验证 17:00 选择 `TavernSocial`/`seating_01` 并真实到达（两腿：先 `anchor.tavern.entrance` 再 seating，`ACTIVITY` 显示 VIA）、22:00 选择 `HomeRest`/`house_entrance`、次日 08:00 回 `field_work`；在回退后的导航核心上另设入口门禁测试 `TavernEntranceApproachCanReachBothSeats` 实测 `entrance → seating_01 → seating_02` 直达（见 `NAVIGATION_PATH_ISSUE.md`）；用内存最高初值配置实测请假后当天回 Work；用共享占用中两个合成 NPC 占满两座，实测入口回退。默认七日偶发请假与防振荡由纯 C# 测试按纯领域时间线执行；PlayMode 不断言纯领域精确时刻，只断言活动选择、真实到达、当天返工与 4 小时上界。保留并更新暂停/倍率/上下文恢复/同刻去重/Blocked 重提/长帧失败回归。
- **人工 Game View 验收**：默认 Village 启动 08:00，打开调试区；10x 看到 `NEEDS` 疲劳上升、社交下降且 `ACTIVITY` 为 Work/Doing/field_work。到约 16:50 切 1x/2x，17:00 必须看到 `CURRENT TavernSocial` 且目标变为某个酒馆座位/入口并真实步行前往；仍留田里或直接回家判不通过。再跑至约 21:50 切低倍率：若仍在酒馆，则 22:00 因 TavernSocial 不可用切 `HomeRest`；若已在 19:00–20:00 提前回家，则保持 `HomeRest`。两者均为预期，但必须实际到达住宅入口，不得瞬移、卡住或酒馆/家来回反复。跑至次日约 07:50 切低倍率，08:00 必须回 `Work` 并回工作点；留在家或来回抖动判不通过。期间暂停一次：`NEEDS` 数值和位置必须冻结，恢复后从原值继续，数值漂移或跳跃判不通过。人工验收记录实际观察，不伪造截图。

### D11. 停滞判定帧率无关化（范围修订；诊断见 `NAVIGATION_PATH_ISSUE.md` §9）

**根因**：`NpcSimulationPolicy.HasMeaningfulPathProgress(progress, requested)` 使用绝对门槛 `max(0.005, requested × 0.1)`。帧率越高 → 每帧 `simDelta` 越小 → `requested = WalkSpeed × min(simDelta, MaxSubstepSeconds)` 越小。1x 时 `requested = 2.1 / fps`：约 400 fps 为 5.25 mm（贴 5 mm 门槛），**>420 fps 必然低于门槛**；本机 CLI batchmode 约 2470 fps → 约 0.85 mm，每帧被判“无有效进展”，累计 1.0 模拟秒后 `HandleStuck`（消耗唯一自动重算）→ 再累计 → `Fail(Stuck)`。转向帧在 `continue` 分支不进入停滞累计（实测 `stuckRiseWhileTurn=0`）。

**规则（替代原逐帧绝对门槛）**：

- 取消逐帧绝对米数下限；改为**窗口累计比例**：窗口时长沿用 `StuckWindowSimulationSeconds`（1.0 模拟秒）。
- 窗口内对每个有位移请求的子步累计 `requestedSum += requestedDistance`、`progressSum += effectiveProgress`（`effectiveProgress = max(0, remainingBefore − remainingAfter)`，与现语义一致）。
- 窗口累计模拟时长达 1.0 s 时时判定：`ratio = progressSum / requestedSum`；**`ratio < 0.1` → 按 Stuck 处理**（`HandleStuck`，沿用同一有界自动重算：每命令 1 次，预算耗尽 Fail）；`ratio ≥ 0.1` → 清空窗口重新累计。
- 不计入窗口的帧：转向帧（`NpcHeading.IsWithinTolerance` 的 `continue` 分支）、`requestedDistance <= 0` 的帧（角点/到达距离内）、已到达/失败帧。保持现有 `continue` 结构，转向不产生停滞累计。
- 边界：1.0 模拟秒 1x 全速 `requestedSum ≈ 2.1 m`；`ratio ≥ 0.1` 等价于窗口内至少前进约 0.21 m。10x 时窗口按模拟秒不变（真实帧数相应减少）。窗口在 `HandleStuck`/`Fail`/`ClearPath`/`TryMoveTo` 时清零（与现有 `_stuckSimulationSeconds` 一致）。
- 影响：真实阻挡（玩家/障碍）比例 ≈0 → 仍在 1.0 模拟秒后触发 Stuck / BlockedByPlayer（与既有测试一致）；正常行走比例 ≈1.0（任意帧率）→ 不误报。

### D12. 段预检起点：实际位置在路径段上的投影（范围修订；诊断见 `NAVIGATION_PATH_ISSUE.md` §10）

**根因**：`TryCheckSegment(segmentStart.NavMeshPosition, cornerHit.position)` 的起点是 NPC **实际**位置（离上一拐角 c3 可有 `CornerSwitchTolerance = 0.05 m` 切角偏差，并叠加座位到达点偏移）。从该点到下一角点 c4 的直线相对 NavMesh 多边形边缘偏出：在 x≈-4.7..-5.5 与 x≈-11.0..-11.9 两处，`NavMesh.SamplePosition` 最近点水平偏差 0.150–0.207 m，刚越过 0.15 m 容差 → 误报 `NavMeshBlocked`。

**选定方向：从 NPC 实际位置在当前路径段上的投影起算。**

- `_cornerIndex > 0` 时：路径段 = `_corners[_cornerIndex−1] → _corners[_cornerIndex]`；取 `TryEvaluateStanding(transform.position).NavMeshPosition` 在段上的正交投影（clamp t∈[0,1]）为 `segmentStart`；`TryCheckSegment` 的采样间距（0.20 m）、`NavMesh.SamplePosition` 2.0 m 半径与 **0.15 m 水平偏差容差全部不变**。
- `_cornerIndex == 0`（路径第一段）：无上一拐角，保持原行为（以 standing 的 `NavMeshPosition` 为起点）。
- `TryEvaluateStanding(transform.position)` 对实际位置的检查仍保留；`CharacterController.Move` 后的候选/实际位置复核与 Blocked/自动重算语义不变。
- 被否决备选：上一版“上一拐点→当前拐点”完全忽略实际位置（已被审核否决）；“`NavMesh.Raycast` 权威 + 空间校验只管实际位移”实测该有效路径上 `NavMesh.Raycast(from,to)` 起点即 blocked（直线不落在三角化 NavMesh 上），不能作拐角段判据且会丢失逐样本偏差保证；“放宽容差到 0.25–0.3 m”只掩盖边缘（观测峰值 0.151–0.207 对 0.15）并削弱合法边界检查。
- 影响：玩家阻挡不变（由 CharacterController 碰撞 + `IsPlayerCollider` → `BlockedByPlayer` 处理）；桥面不变（端点/间距/容差相同，两桥采样仍逐点校验）；切角仍由 `CornerSwitchTolerance = 0.05 m` 限制，投影仅吸收该 ≤5 cm 偏移，实际位置仍由 `TryEvaluateStanding` 校验。

## Risks / Trade-offs

- [默认数值调参后 HomeRest 夜间恢复不足，疲劳会跨日累积] → 默认七日循环测试锁定“偶发而非每日 LeaveRest、当天返工、多数工作时段在 Work”；若后续调整默认参数改变这些可观察结果或 4 小时边界，需更新正式 Spec delta 与测试证据。
- [17:00 完全满足状态可能误去酒馆] → HomeRest/LeaveRest base 均为 25；HomeRest fatigue 权重为 15，LeaveRest 为 100。`fatigue=0/social=100` 时 HomeRest `25 > Tavern 20`；默认工作日 `social=0/fatigue=82` 时仍由 Tavern `120 > Home 37.3` 胜出，增加专门测试防回归。
- [线性速率与固定阈值可能使长期循环单调] → 默认参数只服务本 MVP 的可验证闭环，全部可配置且测试锁定边界；不引入饥饿/财富或学习系统。
- [需求/占用不持久化] → 本 Change 明确只验证运行时确定性；重载后按配置初值重建是规格行为，后续存档 Change 再设计持久化迁移。
- [Day 1 21:00 TavernSocial 与 HomeRest 的余量很小] → Day 1 21:00 评分为 Tavern 40 对 HomeRest 37.3，余量 2.7；这保证 Day 1 17:00–21:59 均保持酒馆，22:00 才由可用性收束。该小余量由默认数值测试锁定，后续调参若低于 2.7 需重新人工审核。
- [GoTo 不积分需求但会推迟 Doing，可能让运行时晚于纯领域时刻] → 请假阈值降为 80，使 Day 2 运行时阈值仍距 13:00 截止约 40–42 分钟；PlayMode 不断言纯领域精确时刻，只验证选择、到达、当天返工与 4 小时上界，纯领域七日测试使用纯领域时间线。
- [到达/失败是离散外部事件] → 状态机以权威快照时间戳处理事件；纯领域对相同时间戳序列严格帧分布不变，导航/状态变化不在驱动内自行累加时间。
- [共享占用生命周期泄漏会阻塞座位] → 单一 owner（Coordinator）创建/清空，驱动在每条退出路径释放，并由双 NPC 与禁用/session 重建测试覆盖。
- [Blocked 重提可能被表现层误写成每帧重试] → 纯状态机输出 `Blocked` 与下一决策点版本，驱动仅在该版本调用一次导航；EditMode 与 PlayMode 都断言帧间 Revision 不变和下一决策点最多一次重提。
- [调试 UI 高频需求变化可能 churn] → 量化显示精度并缓存全部显示字段，仅在格式化结果实际变化时写 TMP。
- [既有 routine 测试依赖固定 `ROUTINE`/意图] → Apply 时同批删除/替换旧固定日程测试与公开类型，保留时间/导航回归契约，不回退旧行为以保留过时测试。

## Migration Plan

1. 人工审核并批准本 Change 后才进入 Apply；保持当前工作树四份无关脏文件不动。
2. 在 `Hearthvale.Agents` 新增纯需求/Utility/活动状态机/`AnchorOccupancy` 类型后，删除仅服务固定日程的旧文件与公开类型：
   - 删除文件 `Assets/_Project/Scripts/Agents/NpcRoutineSchedule.cs` 与 `.meta`；
   - 删除公开类型 `NpcRoutineIntentKind`、`NpcRoutineIntent`、`NpcRoutinePeriod`、`NpcRoutineDefinition`、`NpcRoutineSchedule`、`NpcRoutinePeriodDeclaration`；
   - `NpcRoutineConfigAsset` 内旧嵌套 `RoutinePeriod`/`periods` 固定日程 schema 迁移为需求/Utility 配置字段，但资产脚本与资产 `.meta` GUID 保留。
3. 删除并替换旧固定日程测试文件，Apply 报告必须列出实际删除清单：
   - 删除 `Assets/_Project/Tests/EditMode/NpcRoutineDomainTests.cs` 与 `.meta`，以新的 `NpcNeedsUtilityDomainTests.cs` 覆盖；
   - 删除 `Assets/_Project/Tests/PlayMode/NpcRoutinePlayModeTests.cs` 与 `.meta`，以新的 `NpcNeedsUtilityPlayModeTests.cs` 覆盖；
   - 更新 `NpcAssetContractTests.cs`、`RuntimeScenePolicyTests.cs` 等仍保留的场景/资产契约测试。
4. 原位扩展 `NpcRoutineConfigAsset` 与米拉配置资产，更新 `NpcRoutineDriver`、`NpcSimulationCoordinator` 的共享占用所有权和 `NpcNavigationDebugView`；通过 Unity Editor 更新现有场景面板的两个文本引用并保留所有 `.meta` GUID。
5. 更新/新增 EditMode 与 PlayMode 覆盖，实际执行并记录计数、XML 路径、Console、删除清单与长帧失败路径；按人工 Game View 脚本验收。
6. 回滚：恢复固定日程版 `NpcRoutineSchedule.cs`、`NpcRoutineDomainTests.cs`、`NpcRoutinePlayModeTests.cs` 及对应 `.meta`，恢复旧配置字段/驱动/场景文本引用并移除新增纯 C# 类型；不触碰时间、玩家、相机、导航位移或第三方资源。无存档/依赖迁移。





