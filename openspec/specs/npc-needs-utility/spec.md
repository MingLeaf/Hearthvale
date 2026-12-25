# npc-needs-utility Specification

## Purpose

为 Hearthvale 的单名本地 NPC 提供确定性的疲劳/社交需求、Utility 活动选择、轻量活动执行状态与内存锚点占用，使基础日常行为可在无 LLM 和无 Behavior Tree 的条件下运行、失败和验证。

## Requirements

### Requirement: Needs are bounded and evolve deterministically from simulation time and activity

NPC SHALL maintain `fatigue` and `social` in `0..100`, where higher fatigue means more tired and higher social means more fulfilled. Initial values and per-activity rates SHALL come from configuration. Changes MUST depend only on authoritative simulation time and current activity, freeze while paused, and avoid a second clock or frame-count accumulation.

#### Scenario: Configured activity rates change the matching need

- **GIVEN** the approved default initial needs and per-activity rates
- **WHEN** the NPC performs Work, TavernSocial, HomeRest or LeaveRest for authoritative simulated durations
- **THEN** Work raises fatigue and lowers social, TavernSocial restores social, HomeRest and LeaveRest lower fatigue at their configured rates, and every result is clamped to `0..100`

#### Scenario: Frame distribution does not change need results

- **GIVEN** the same starting needs and the same timestamped activity intervals totaling the same authoritative simulation duration
- **WHEN** the duration is advanced once or split into any number of irregular frame-sized advances
- **THEN** both runs finish with the same fatigue and social values within approved numeric tolerance and with the same ordered decision outcomes

#### Scenario: Paused simulation freezes needs

- **GIVEN** an NPC has concrete fatigue and social values
- **WHEN** the authoritative world is paused for any amount of real time
- **THEN** both values remain unchanged, no decision point is emitted, and resuming continues without catch-up

### Requirement: Available activities use configured windows and anchors

The decision layer SHALL expose Work, TavernSocial, HomeRest and LeaveRest with configured start-inclusive/end-exclusive availability windows and configured target anchors, including a configured fallback where applicable. Availability MUST come from authoritative time and configuration rather than hard-coded logic.

#### Scenario: Default activity windows and anchors are configured

- **GIVEN** the approved default configuration
- **WHEN** its four activities are inspected
- **THEN** Work uses `08:00–17:00` at `anchor.farm.field_work`, TavernSocial uses `17:00–22:00` with ordered seats `anchor.tavern.seating_01` then `anchor.tavern.seating_02` and fallback `anchor.tavern.entrance`, HomeRest uses `17:00–next 08:00` at `anchor.farm.house_entrance`, and LeaveRest uses the house anchor only inside Work hours when leave conditions hold

#### Scenario: Availability windows filter candidates at boundaries

- **GIVEN** an otherwise valid configuration
- **WHEN** the decision layer evaluates `08:00`, `17:00`, `22:00` and the next day `08:00`
- **THEN** Work is unavailable at `17:00`, TavernSocial is unavailable at `22:00`, HomeRest is unavailable at `08:00`, and start times are inclusive while end times are exclusive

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

The system SHALL maintain one in-memory `AnchorOccupancy` mapping an `AnchorId` to at most one `NpcId` per bound runtime. An activity SHALL acquire its target before submitting navigation and keep it through arrival and Doing; claims MUST release on leave, cancel, failure, activity switch, context shutdown, component disable or scene reload. Occupancy MUST NOT persist or survive a rebuilt session.

#### Scenario: Two synthetic NPCs cannot hold the same anchor

- **GIVEN** an empty occupancy map shared by two synthetic NPCs
- **WHEN** the first acquires an anchor and the second requests the same anchor
- **THEN** the second acquisition fails, the first owner remains unchanged, and releasing by a non-owner cannot clear the first claim

#### Scenario: Exit paths release claims

- **GIVEN** an NPC holds an anchor claim
- **WHEN** the activity leaves, is cancelled, fails navigation, switches activity, or the runtime unbinds
- **THEN** the anchor becomes free for another NPC and no stale claim survives scene reload or session rebuild

### Requirement: Tavern seating uses ordered occupancy filtering and entrance fallback

TavernSocial SHALL resolve its target by filtering the configured seat order against `AnchorOccupancy` and acquiring the first free seat. If both seats are occupied, it MUST select the configured entrance fallback without queueing, waiting, reserving multiple seats or creating extra capacity. An activity MAY declare an optional `approachAnchorId`; its two-leg and single-leg fallback rules are locked by the scenarios below and `docs/evidence/phase2-npc-needs-utility/NAVIGATION_PATH_ISSUE.md`.

#### Scenario: First free seat is chosen in configured order

- **GIVEN** the configured seat order is `seating_01` then `seating_02`
- **WHEN** `seating_01` is already held by another NPC
- **THEN** TavernSocial selects and acquires `anchor.tavern.seating_02`

#### Scenario: Full seating falls back immediately

- **GIVEN** both `anchor.tavern.seating_01` and `anchor.tavern.seating_02` are occupied by synthetic NPCs
- **WHEN** Mira evaluates TavernSocial as the winning activity
- **THEN** its target is `anchor.tavern.entrance`, no queue or wait state is created, navigation is submitted through the existing command boundary as a single leg, and the decision carries no approach anchor

#### Scenario: Seat target approaches via the declared approach anchor first

- **GIVEN** TavernSocial declares `approachAnchorId = anchor.tavern.entrance` and `anchor.tavern.seating_01` is free
- **WHEN** TavernSocial wins at a decision point
- **THEN** the emitted decision carries approach `anchor.tavern.entrance` and target `anchor.tavern.seating_01`, the seat claim is already acquired before the first leg is submitted, the first `TryMoveTo` targets the approach anchor, and only after Arrived there is the second leg to the seat submitted

#### Scenario: Approach arrival keeps GoTo and advances to the seat leg

- **GIVEN** a two-leg decision is in GoTo and the navigation runtime reports Arrived at the approach anchor
- **WHEN** the state machine processes that arrival
- **THEN** the phase stays GoTo and the active leg target becomes the seat; when navigation later reports Arrived at the seat the state machine enters Doing

#### Scenario: Either leg failure blocks and releases the seat claim

- **GIVEN** a two-leg TavernSocial decision holds the seat claim
- **WHEN** either the approach leg or the seat leg fails from path, blocking, stuck or simulation delta
- **THEN** the state machine enters Blocked, releases the seat claim, keeps the failure visible, and retries at most once at the next decision point

#### Scenario: Full seating fallback stays a single leg

- **GIVEN** both seats are occupied by synthetic NPCs and `anchor.tavern.entrance` is available
- **WHEN** TavernSocial falls back to the entrance
- **THEN** the decision carries no approach anchor and the navigation command is a single leg to `anchor.tavern.entrance`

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


