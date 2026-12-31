# npc-needs-utility Specification

## Purpose

为 Hearthvale 的单名本地 NPC 提供确定性的疲劳/社交需求、Utility 活动选择、轻量活动执行状态与内存锚点占用，使基础日常行为可在无 LLM 和无 Behavior Tree 的条件下运行、失败和验证。NPC↔NPC 对话期间以最小 hold 暂停 Routine 决策与移动，释放后由既有 TryAdvanceTo 补算 Needs，不改变 Needs/Utility 规则。

## Requirements

### Requirement: Needs are bounded and evolve deterministically from simulation time and activity

NPC SHALL maintain `fatigue` and `social` in `0..100`, where higher fatigue means more tired and higher social means more fulfilled. Initial values and per-activity rates SHALL come from configuration. Changes MUST depend only on authoritative simulation time and current activity, freeze while paused, and avoid a second clock or frame-count accumulation. 正式 Village SHALL 对 5 名 agent 同时应用该契约；任一 agent 的失败/不可用 MUST 可见。

#### Scenario: Configured activity rates change the matching need

- **GIVEN** the approved default initial needs and per-activity rates for each of the five agents
- **WHEN** each NPC performs Work, TavernSocial, HomeRest or LeaveRest for authoritative simulated durations
- **THEN** Work raises fatigue and lowers social, TavernSocial restores social, HomeRest and LeaveRest lower fatigue at their configured rates, and every result is clamped to `0..100`

#### Scenario: Frame distribution does not change need results

- **GIVEN** the same starting needs and the same timestamped activity intervals totaling the same authoritative simulation duration for one agent
- **WHEN** the duration is advanced once or split into any number of irregular frame-sized advances
- **THEN** both runs finish with the same fatigue and social values within approved numeric tolerance and with the same ordered decision outcomes

#### Scenario: Paused simulation freezes needs

- **GIVEN** five agents have concrete fatigue and social values
- **WHEN** the authoritative world is paused for any amount of real time
- **THEN** all five agents' values remain unchanged, no decision point is emitted, and resuming continues without catch-up

### Requirement: Available activities use configured windows and anchors

The decision layer SHALL expose Work, TavernSocial, HomeRest and LeaveRest with configured minute-precision start-inclusive/end-exclusive windows, target/fallback/approach anchors and an optional `enabled` flag. Availability MUST come from authoritative time and configuration; disabled activities MUST be excluded from scoring and occupancy. Validation MUST enforce enabled base coverage at all 24 whole hours and minute-level `LeaveRest ⊆ enabled Work`, with failure cases covered by scenarios.

#### Scenario: Default activity windows and anchors are configured

- **GIVEN** the approved default configurations for all five agents
- **WHEN** their four activities are inspected
- **THEN** each NPC's Work, TavernSocial, HomeRest and LeaveRest windows (including minute fields), target anchors, fallback anchors and approach anchors match the approved table in this Change's design, including 5 distinct home anchors, Owen's `16:00–02:30` Work / `02:30–16:00` HomeRest and disabled TavernSocial

#### Scenario: Availability windows filter candidates at boundaries

- **GIVEN** an otherwise valid configuration
- **WHEN** the decision layer evaluates `08:00`, `17:00`, `22:00`, the next day `02:00`, `02:30` and `16:00`
- **THEN** each agent's unavailable activities are filtered before scoring, start times are inclusive while minute-precision end times are exclusive, and disabled activities are excluded regardless of window

#### Scenario: Invalid minute windows or coverage gaps are rejected

- **GIVEN** a declaration with an out-of-range minute, a same-minute start/end, a `LeaveRest` outside `Work`, or an enabled base-activity gap at one of the 24 whole hours
- **WHEN** `NpcNeedsUtilityDefinition.TryCreate` validates the declaration
- **THEN** construction fails with a specific error and no runtime definition is created

#### Scenario: LeaveRest is unavailable outside its fatigue condition

- **GIVEN** the configured fatigue thresholds and a Work-period state below the leave enter threshold
- **WHEN** Work-period candidates are evaluated
- **THEN** LeaveRest is absent from the scored candidate set and Work remains the work-period activity

### Requirement: Utility scoring selects one activity with a fixed tie-break

At an eligible decision point the system SHALL score every available activity from current fatigue and social using configured base values and weights. Selection MUST choose the highest score and break exact ties by the fixed order `Work`, `TavernSocial`, `HomeRest`, `LeaveRest`, independent of configuration list order, frame timing or dictionary iteration.

#### Scenario: Highest utility wins

- **GIVEN** multiple activities are available with distinct calculated scores
- **WHEN** a decision point is evaluated
- **THEN** the highest-scoring activity is selected and the chosen score and reason are observable in the activity state

#### Scenario: Exact ties follow fixed order

- **GIVEN** two available activities calculate exactly equal scores
- **WHEN** a decision point is evaluated repeatedly under different frame distributions
- **THEN** every evaluation selects the activity appearing earlier in `Work`, `TavernSocial`, `HomeRest`, `LeaveRest`

### Requirement: Utility decisions occur only at explicit decision points

Utility SHALL be evaluated only at an authoritative whole-hour boundary, a natural activity end, or a configured interrupt/threshold crossing. Between decision points the system MUST integrate needs and observe navigation results without rescoring. While Doing remains on the same activity and target, an hourly decision SHALL NOT resubmit navigation.

#### Scenario: Stable activity is not rescored between decision points

- **GIVEN** an NPC is Doing Work and no hour boundary, natural end or interrupt threshold is crossed
- **WHEN** multiple simulation frames advance the need values
- **THEN** no new activity decision or navigation submission occurs before the next decision point

#### Scenario: Hourly boundary re-evaluates availability

- **GIVEN** an NPC is Doing an activity and authoritative time reaches a whole hour
- **WHEN** the hour-boundary event is processed
- **THEN** Utility is evaluated once for that boundary, and if Doing still has the same winning activity and target then no navigation command is resubmitted

### Requirement: Blocked activity allows one submission per decision point

After a submitted navigation command fails, is cancelled or is overridden and the activity enters Blocked, the driver MUST NOT retry between decision points. At the next eligible decision point it SHALL evaluate once and allow at most one navigation submission even when the winning activity and target are unchanged. A command that was never submitted because context was unavailable keeps its separate one-shot recovery rule.

#### Scenario: Blocked same winner resubmits once at the next decision point

- **GIVEN** an activity command entered Blocked after path, blocking, stuck or override failure
- **WHEN** multiple frames pass without a decision point
- **THEN** no navigation command is resubmitted; when the next decision point arrives and the same activity and target win again, exactly one new command is submitted

#### Scenario: Doing stable state does not consume blocked retry

- **GIVEN** an NPC is Doing the already-selected activity at its target
- **WHEN** an hourly decision point selects the same activity and target
- **THEN** no navigation command is submitted and the Doing state remains stable

### Requirement: Simultaneous triggers at one authoritative timestamp are deduplicated

When a whole-hour boundary, natural activity end and configured threshold crossing share one authoritative timestamp, the domain SHALL split at that timestamp, sort and de-duplicate triggers, integrate needs at most once and produce exactly one Utility decision with at most one navigation submission. The same timestamp MUST behave identically across frame distributions.

#### Scenario: Leave recovery and hour boundary coincide

- **GIVEN** LeaveRest reaches its configured return threshold at the same authoritative instant as a whole-hour boundary
- **WHEN** the state is advanced to that timestamp in one long step and again in many smaller frames
- **THEN** each run integrates to that timestamp once, completes LeaveRest once, performs exactly one decision and produces the same winner and submission count

#### Scenario: Simultaneous threshold and activity end do not double-submit

- **GIVEN** a threshold interrupt and a natural activity end resolve to the same authoritative timestamp
- **WHEN** the domain and driver process that timestamp
- **THEN** only one decision is produced and at most one navigation command is submitted for that timestamp

### Requirement: Default afternoon choice is deterministic and well-behaved

Under the approved default configuration, Mira SHALL select TavernSocial at Day 1 `17:00` after the default Work period, select HomeRest at `22:00`, and select Work at Day 2 `08:00`. If fatigue is already zero and social is already full at `17:00`, the configured Utility values MUST prefer HomeRest over TavernSocial rather than send a fully rested, socially fulfilled NPC to the tavern.

#### Scenario: Default 17:00 selects TavernSocial

- **GIVEN** Mira has performed Work from Day 1 `08:00` to `17:00` under the approved default configuration
- **WHEN** the `17:00` decision point is evaluated
- **THEN** TavernSocial outscores HomeRest and is selected without requiring external input

#### Scenario: Rested socially fulfilled state prefers HomeRest

- **GIVEN** authoritative time is `17:00`, fatigue is zero and social is full under the approved default configuration
- **WHEN** TavernSocial and HomeRest are scored
- **THEN** HomeRest has the higher score and is selected

#### Scenario: Default evening and next morning close the day

- **GIVEN** Day 1 choices follow the approved default configuration
- **WHEN** the `22:00` and Day 2 `08:00` decision points are evaluated
- **THEN** `22:00` selects HomeRest at `anchor.farm.house_entrance` because TavernSocial is unavailable, and `08:00` selects Work at `anchor.farm.field_work` because HomeRest is unavailable

### Requirement: LeaveRest is naturally occasional and returns to work the same day

LeaveRest SHALL be available only during Work hours when configured fatigue and remaining-time conditions hold, and MUST end at the configured return threshold so Work becomes selectable again. The approved default configuration MUST produce occasional same-day-return LeaveRest episodes while keeping most Work-window time in Work and bounding recovery to the configured four-hour morning window.

#### Scenario: Default single day does not trigger leave

- **GIVEN** Day 1 starts with the approved default needs and performs the default Work period
- **WHEN** fatigue evolves to `17:00`
- **THEN** the leave enter threshold is not reached, so LeaveRest is not selected on Day 1

#### Scenario: Default seven-day loop naturally includes bounded leave

- **GIVEN** a pure-domain run starts with the approved default configuration and advances seven consecutive days
- **WHEN** the full steady loop is evaluated
- **THEN** LeaveRest occurs at least once, every LeaveRest completes and returns to Work later the same day, and more than half of all Work-window time is spent in Work

#### Scenario: Runtime GoTo delay does not invalidate the pure-domain timeline

- **GIVEN** the pure-domain timeline predicts a LeaveRest episode and runtime GoTo shifts the start of Doing by about 10–20 game minutes without integrating needs
- **WHEN** PlayMode executes the approved default or high-fatigue scenario
- **THEN** the test asserts activity selection, real arrival, same-day Work return and the four-hour bound, but does not assert the pure-domain exact trigger or recovery timestamps
#### Scenario: High initial fatigue permits bounded leave and same-day return

- **GIVEN** Day 1 starts at `08:00` with maximum fatigue under the approved default configuration
- **WHEN** LeaveRest is selected and performs configured daytime recovery
- **THEN** fatigue reaches the return threshold within the configured four-hour budget, LeaveRest completes, and Work is selectable again before `17:00` on the same day

#### Scenario: Leave cannot start when recovery would overrun work

- **GIVEN** the current Work hour no longer leaves enough time for the configured maximum leave absence before `17:00`
- **WHEN** leave availability is evaluated even if fatigue is at or above the enter threshold
- **THEN** LeaveRest is unavailable and the NPC does not enter an evening-long leave or carry a strike over into another day

### Requirement: Anchor occupancy is in-memory, exclusive and released on every exit

The system SHALL maintain one in-memory `AnchorOccupancy` mapping an `AnchorId` to at most one `NpcId` per bound runtime. Work, HomeRest, LeaveRest and each tavern seat SHALL have at most one owner. Seats MUST be claimed only on actual arrival, never before departure. `anchor.tavern.entrance` is a shared hall and MUST NOT register an owner. Claims MUST release on leave, cancel, failure, activity switch, shutdown, disable or scene reload and MUST NOT survive a rebuilt session.

#### Scenario: Two synthetic NPCs cannot hold the same anchor

- **GIVEN** an empty occupancy map shared by two synthetic NPCs
- **WHEN** the first acquires a non-shared anchor and the second requests the same anchor
- **THEN** the second acquisition fails, the first owner remains unchanged, and releasing by a non-owner cannot clear the first claim

#### Scenario: Tavern seats are claimed on arrival, not before departure

- **GIVEN** an empty occupancy map and two guests that both select `anchor.tavern.seating_01` as their current target
- **WHEN** both guests are still en route and neither has arrived
- **THEN** `anchor.tavern.seating_01` has no owner; the first guest to arrive acquires it, and the second guest's arrival attempt fails and triggers an immediate target refresh

#### Scenario: Shared tavern entrance registers no owner

- **GIVEN** a TavernSocial guest whose target is `anchor.tavern.entrance`
- **WHEN** the guest arrives and enters Doing, and a second guest also arrives at the same entrance
- **THEN** no exclusive owner is registered for `anchor.tavern.entrance`, and both guests may remain in TavernSocial/Doing simultaneously

#### Scenario: Exit paths release claims

- **GIVEN** an NPC holds an anchor claim (Work, HomeRest, LeaveRest or a tavern seat)
- **WHEN** the activity leaves, is cancelled, fails navigation, switches activity, or the runtime unbinds
- **THEN** the anchor becomes free for another NPC and no stale claim survives scene reload or session rebuild

### Requirement: Tavern seating uses ordered occupancy filtering and entrance fallback

TavernSocial SHALL resolve targets from the configured seat order against `AnchorOccupancy`, falling back to the shared `anchor.tavern.entrance` hall when no seat is free. Guests MAY target the same seat before arrival; the first arrival acquires it and others MUST refresh targets in real time on claim, release or route failure. The entrance hosts multiple guests with no owner. No queues or reservations; `approachAnchorId` two-leg rules stay as below.

#### Scenario: First free seat is chosen in configured order

- **GIVEN** the configured seat order is `seating_01` then `seating_02`
- **WHEN** `seating_01` is already held by another NPC
- **THEN** TavernSocial selects `anchor.tavern.seating_02` without claiming it before arrival

#### Scenario: Full seating falls back immediately

- **GIVEN** both `anchor.tavern.seating_01` and `anchor.tavern.seating_02` are occupied by synthetic NPCs
- **WHEN** Mira evaluates TavernSocial as the winning activity
- **THEN** its target is `anchor.tavern.entrance`, no queue or wait state is created, navigation is submitted through the existing command boundary as a single leg, and the decision carries no approach anchor

#### Scenario: Multiple guests may target the same seat before anyone arrives

- **GIVEN** an empty occupancy map and four guests selecting TavernSocial at the same decision point
- **WHEN** their initial targets and the occupancy table are inspected before any arrival
- **THEN** all four guests may carry `anchor.tavern.seating_01` as their current target, neither seat has an owner, and no reservation, queue or waiting state exists

#### Scenario: First arrival claims a seat and others retarget immediately

- **GIVEN** guests A, B, C and D all target `anchor.tavern.seating_01` and are en route
- **WHEN** A arrives first and acquires `seating_01`, then B arrives and acquires `seating_02`
- **THEN** `seating_01` and `seating_02` each have a unique, distinct owner; C and D immediately retarget to `anchor.tavern.entrance` on their next refresh without waiting for an hour boundary, and no duplicate owner exists

#### Scenario: Released seat is visible on the next refresh

- **GIVEN** a guest waiting in the shared hall (Doing TavernSocial at `anchor.tavern.entrance`) and a seat owner that releases `anchor.tavern.seating_01`
- **WHEN** the waiting guest's next real-time refresh occurs
- **THEN** the guest immediately retargets to the higher-priority `anchor.tavern.seating_01` and becomes its unique owner after arrival, without waiting for an hour boundary

#### Scenario: Shared entrance hosts multiple guests without HomeRest fallback

- **GIVEN** both seats are occupied and two guests remain in TavernSocial with target `anchor.tavern.entrance`
- **WHEN** both guests arrive at the shared hall
- **THEN** both remain TavernSocial/Doing, neither is forced into HomeRest, no exclusive entrance owner is registered, and no queue or waiting state is created

#### Scenario: Seat target approaches via the declared approach anchor first

- **GIVEN** TavernSocial declares `approachAnchorId = anchor.tavern.entrance` and `anchor.tavern.seating_01` is free
- **WHEN** TavernSocial wins at a decision point
- **THEN** the emitted decision carries approach `anchor.tavern.entrance` and target `anchor.tavern.seating_01`, no seat claim is registered before the first leg is submitted, the first `TryMoveTo` targets the approach anchor, and only after Arrived there is the second leg to the seat submitted

#### Scenario: Approach arrival keeps GoTo and advances to the seat leg

- **GIVEN** a two-leg decision is in GoTo and the navigation runtime reports Arrived at the approach anchor
- **WHEN** the state machine processes that arrival
- **THEN** the phase stays GoTo and the active leg target becomes the seat; when navigation later reports Arrived at the seat the seat is claimed on arrival and the state machine enters Doing

#### Scenario: Either leg failure blocks and releases the seat claim

- **GIVEN** a two-leg TavernSocial decision is in GoTo and has no seat claim (claims occur only on arrival)
- **WHEN** either the approach leg or the seat leg fails from path, blocking, stuck or simulation delta
- **THEN** no seat claim is retained; route failures immediately retry the next tavern target, while safety failures (`SimulationDeltaExceeded`, invalid delta, context or Player block) enter Blocked and retry at most once at the next decision point

#### Scenario: Full seating fallback stays a single leg

- **GIVEN** both seats are occupied by synthetic NPCs and `anchor.tavern.entrance` is shared
- **WHEN** TavernSocial falls back to the entrance
- **THEN** the decision carries no approach anchor and the navigation command is a single leg to `anchor.tavern.entrance`

#### Scenario: Route failure retargets within TavernSocial; safety failures still wait

- **GIVEN** a TavernSocial decision is in GoTo and navigation fails
- **WHEN** the failure is a route failure (`PartialPath`, `InvalidPath`, `PathDeviation`, `NavMeshBlocked`, `BlockedByObstacle`, `Stuck`, `TargetOffNavMesh`)
- **THEN** the state machine immediately attempts the next target in the order `seating_01 → seating_02 → entrance`, and if the entrance also fails it re-scores other activities; no seat claim is retained

#### Scenario: Non-route safety failure stays Blocked

- **GIVEN** a TavernSocial decision is in GoTo and navigation fails with `SimulationDeltaExceeded`, an invalid simulation delta, a context failure or a Player block
- **WHEN** the failure is observed
- **THEN** the activity enters Blocked with the failure visible and no immediate retarget or resubmission occurs until the next decision point

### Requirement: Lightweight activity state machine executes through navigation safely

The state machine SHALL expose GoTo, Doing, Blocked, Interrupted and Completed phases. The NPC MUST enter Doing only after navigation reports Arrived, submit movement through the existing NPC navigation command boundary, avoid direct Transform writes, and release the old occupancy before rerouting on a higher-utility interruption. Two-leg approach behavior is locked by the scenarios below.

#### Scenario: Arrival starts Doing

- **GIVEN** an activity target has been selected and navigation is PathPending or Moving
- **WHEN** the existing navigation runtime reports Arrived at that target
- **THEN** the state machine transitions GoTo to Doing, retains the claim, and displays the activity as current

#### Scenario: Higher-utility option interrupts and reroutes

- **GIVEN** the NPC is Doing Work and a configured threshold makes LeaveRest outrank Work at a decision point
- **WHEN** the interrupt decision is processed
- **THEN** Work is interrupted, its claim is released, LeaveRest is selected, the house anchor is acquired, and navigation is rerouted without teleporting

#### Scenario: Navigation failure is bounded

- **GIVEN** an active command later fails from path, blocking, stuck or simulation delta
- **WHEN** the failure is observed
- **THEN** the state machine enters Blocked, releases the target claim, keeps the failure visible, and waits for the next decision point instead of retrying every frame

#### Scenario: Ten-times long frame is not swallowed

- **GIVEN** an NPC is moving under the 10x authoritative scale
- **WHEN** a real frame makes the navigation simulation delta exceed the existing per-frame limit
- **THEN** `SimulationDeltaExceeded` remains a visible failure, the activity does not instant-retry or auto-recover, and automated acceptance fails rather than swallowing the error

### Requirement: External debug navigation overrides are detected without per-frame contention

The driver SHALL compare the navigation runtime's current `Revision` and target anchor with the command it submitted. A changed revision or mismatched target/cancel state indicates an external debug command; the driver MUST release its occupancy, enter a readable Blocked or Interrupted phase and refrain from fighting the debug command until the next decision point.

#### Scenario: Revision mismatch marks external override

- **GIVEN** the activity driver submitted a move command and recorded its revision and target
- **WHEN** the navigation runtime revision or target changes because of a debug button command or cancel
- **THEN** the driver releases its claim, records an external-debug override reason, and issues no corrective command during subsequent frames

#### Scenario: Next decision point recovers after debug override

- **GIVEN** a debug override put the activity into Blocked/Interrupted with reason ExternalDebugCommand
- **WHEN** the next authoritative decision point arrives and an activity wins evaluation
- **THEN** the driver may claim the winning target and submit at most one command, resuming normal autonomous control only at that point

### Requirement: Needs utility configuration fails closed when invalid

Before activation the system SHALL validate configured initial values, rates, thresholds, activity windows, candidate/fallback/approach anchors, Utility values and the configured maximum leave duration. Every declared anchor MUST exist in the Location Registry. Any invalid configuration MUST visibly fail initialization, block activity selection and navigation submission, and MUST NOT fall back to hard-coded defaults.

#### Scenario: Invalid rate or threshold is rejected

- **GIVEN** a configuration contains a non-finite or semantically invalid rate, an out-of-range initial need, or a threshold order outside `0 <= return < enter <= 100`
- **WHEN** startup validation runs
- **THEN** initialization reports the specific field error, the driver is unavailable, and no navigation command is submitted

#### Scenario: Invalid approach anchor is rejected

- **GIVEN** an activity declares an approach anchor that is not a valid anchor id, or that duplicates one of its seat targets
- **WHEN** configuration validation runs
- **THEN** construction fails with an error naming the approach field and no runnable definition is produced

#### Scenario: Missing anchor is rejected through the registry boundary

- **GIVEN** a configured Work, tavern, rest or fallback anchor ID is absent from the Location Registry
- **WHEN** the formal Village initializes the driver
- **THEN** initialization fails visibly with the missing anchor ID, no fallback anchor is invented, and Needs and Activity UI report unavailable

### Requirement: Formal Village runs five complete agents with per-NPC routine configurations

正式 Village SHALL 将布兰（铁匠）、塞拉（商人）、欧文（酒馆老板）、托马斯（樵夫）升级为完整 agent，并为其提供独立 `NpcRoutineConfigAsset`。每人 MUST 拥有 `NpcRuntimeAgent`、`NpcMotor`、`NpcAnimationDriver`、`NpcNavigationRuntime`、`NpcRoutineDriver` 与 `CharacterController`；米拉现有配置 MUST 保持不变。MUST NOT 新增行为类型、活动枚举值或第六名 NPC。

#### Scenario: Four static residents become complete agents

- **WHEN** 正式 Village 进入 Play Mode 且配置/Registry/NavMesh 有效
- **THEN** 场景恰有 5 名完整 agent（米拉 + 布兰 + 塞拉 + 欧文 + 托马斯），每名均拥有 `NpcRoutineDriver` 且绑定独立配置资产，场景不再存在 `NpcStaticResident`

#### Scenario: Per-NPC configuration validates and binds

- **WHEN** 逐份检查 5 份 `NpcRoutineConfigAsset` 的定义校验、Registry 锚点校验与对应 driver 绑定
- **THEN** 每份配置合法（四个活动各一次、锚点存在、时段覆盖 24 小时、阈值/速率语义正确、Utility 数值有限）且对应 `NpcRoutineDriver` 成功绑定；米拉现有配置保持不变

#### Scenario: Owen disables TavernSocial to protect work hours

- **GIVEN** 欧文（酒馆老板）配置中 `TavernSocial.enabled = false`
- **WHEN** 决策层评估 16:00、次日 02:00、02:30 与次日 16:00
- **THEN** TavernSocial 不参与评分；欧文在 16:00–02:30 为 Work（`anchor.tavern.keeper_post`），02:30 起精确切为 HomeRest（`anchor.tavern.keeper_door`）并保持到次日 16:00，不会被酒馆社交活动抢走工作时段

### Requirement: Tavern seats are first-arrival exclusive and the entrance is a shared hall

共享 `AnchorOccupancy` SHALL 在 5 名完整 agent 间真实生效。Work/HomeRest/LeaveRest 目标与 `anchor.tavern.seating_01`、`anchor.tavern.seating_02` 各仅一个 owner；两个座位 MUST 在实际抵达时抢占，MUST NOT 在出发或提交导航前预占。`anchor.tavern.entrance` SHALL 作为酒馆大厅共享区域，不登记独占 owner，可同时容纳多名 TavernSocial 客人。目标 MUST 在座位被占、释放、路线失败或到达失败时实时更新，不等待整点边界。MUST NOT 新增队列、预约、等待状态或第二容量层。

#### Scenario: Multiple guests may target the same seat before anyone arrives

- **GIVEN** 空 `AnchorOccupancy` 且 4 名客人在 17:00 同时选择 TavernSocial
- **WHEN** 检查出发时目标与占用表
- **THEN** 4 名客人可同时把 `anchor.tavern.seating_01` 作为当前目标，两个座位均未登记 owner；不出现预占、预约或排队

#### Scenario: First arrival claims a seat and others retarget immediately

- **GIVEN** A、B、C、D 都以 `seating_01` 为当前目标且均在前往途中
- **WHEN** A 先抵达并成功取得 `seating_01`，随后 B/C/D 实时刷新目标；B 先抵达并取得 `seating_02`
- **THEN** `seating_01` 与 `seating_02` 各有唯一且不同的 owner；C/D 立即改选 `anchor.tavern.entrance`，无需等待 18:00 等整点边界，不出现重复 owner

#### Scenario: Tavern entrance hosts the remaining guests without HomeRest fallback

- **GIVEN** `seating_01` 与 `seating_02` 已被两名客人独占
- **WHEN** C 与 D 实时刷新 TavernSocial 目标并抵达酒馆
- **THEN** C 与 D 均保持 `TavernSocial`、以 `anchor.tavern.entrance` 为目标并进入共享大厅到达圈；入口无独占 owner，两人不转投 HomeRest、不互相阻塞、不出现队列或等待状态

#### Scenario: Released seat is visible on the next refresh

- **GIVEN** 一名客人在 `anchor.tavern.entrance` 保持 TavernSocial/Doing，且 `seating_01` 随后被释放
- **WHEN** 下一次实时目标刷新发生
- **THEN** 该客人立即改选优先级更高的 `seating_01`，抵达后成为唯一 owner；不需要等到下一整点

### Requirement: Roster panel shows truthful live needs and activity for all five NPCs

`NpcRosterView` SHALL 对 5 名 NPC 统一显示来自真实 `NpcRoutineDriver` 的 NEEDS 与 ACTIVITY；MUST NOT 再显示 STATIC 分支或把静态初始值当作模拟值。`NpcDefinitionAsset.InitialFatigue/InitialSocial` 继续保留但不再驱动面板展示。

#### Scenario: Every roster entry shows live driver data

- **WHEN** 玩家在面板中依次展开米拉、布兰、塞拉、欧文、托马斯
- **THEN** 每条目 NEEDS/ACTIVITY 均来自对应 `NpcRoutineDriver.CurrentNeeds/CurrentActivity/CurrentPhase/CurrentTarget/ActivityError`，且不出现 STATIC、N/A 或 `--`

#### Scenario: Portraits, Chinese identity, disabled dialogue and empty history are preserved

- **WHEN** 检查面板条目与详情区
- **THEN** 五张头像、中文显示名与中文职业仍显示；对话按钮仍禁用且不产生副作用；历史区仍显示“暂无对话记录”；观察模式点击对焦行为与失败/成功小字反馈保持既有场景语义

### Requirement: Conversation hold suspends routine decisions and movement without changing Needs or Utility rules

NPC↔NPC 对话期间，被 hold 的 NPC 的 Routine SHALL 暂停决策与移动：hold 期间 MUST NOT 发起 Utility 决策、MUST NOT 提交新的导航、MUST NOT 直接写 Transform、MUST NOT 改变锚点占用，其小时决策点 MUST 延迟而非丢弃。释放 hold 时 MUST 由既有 `TryAdvanceTo` 按当前权威时间补算需求并重新决策，且 MUST NOT 强制回到原锚点。Needs/Utility 评分与衰减规则、占用语义 MUST NOT 被修改；hold 仅对处于静止驻留（`Doing`）的 NPC 可用，导航中或离开类状态 MUST NOT 被 hold，场景卸载或重绑 MUST 清除 hold。

#### Scenario: Hold suspends decisions and movement

- **WHEN** 一名处于 `Doing` 的 NPC 被 hold 并跨多个稳定帧
- **THEN** 期间不产生 Utility 决策、不提交导航、不移动、不直接写 Transform，也不改变锚点占用

#### Scenario: Deferred hour-boundary decision is processed once on release

- **WHEN** 被 hold 的 NPC 在对话期间跨越一个整点边界
- **THEN** 该边界决策不在 hold 期间执行，而在释放 hold 后经由既有补算恰好处理一次，不被丢弃也不重复

#### Scenario: Release catches up needs and re-decides

- **WHEN** 经过一段模拟时长后释放 hold
- **THEN** 既有 `TryAdvanceTo` 按当前权威时间与当前活动速率补算 Needs 并重新决策，NPC 不被强制送回原锚点

#### Scenario: Non-stationary or leaving NPCs cannot be held

- **WHEN** 一名 NPC 处于导航中（非 `Doing`）或离开/回家类关键状态
- **THEN** 该系统不会对其应用对话 hold

#### Scenario: Shutdown or rebind clears any hold

- **WHEN** 场景卸载、组件禁用再启用或会话重绑发生时该 NPC 仍处于 hold
- **THEN** hold 状态被清除，重绑后不继承旧 hold 或旧待补算状态

#### Scenario: Hold introduces no conversation activity or need-rate change

- **WHEN** 检查被 hold NPC 期间与释放后的 Needs 计算
- **THEN** 不存在新的“对话”活动类型或对话专用需求速率，Needs 仅按既有时间积分规则变化
