# Spec Delta

## ADDED Requirements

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

## MODIFIED Requirements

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
