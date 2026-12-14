# world-time-runtime Specification

## Purpose

为 Hearthvale 提供唯一、可复现、可验证的权威模拟时间、受控时间命令、强类型同步 EventBus 与生命周期安全的昼夜表现基础，使后续玩法系统共享单一时间和事件来源，同时明确失败与数值边界。

## Requirements

### Requirement: Simulation time has one authoritative representation

World Runtime SHALL expose exactly one authoritative simulation time initialized from validated configuration. `WorldClock` SHALL be the sole source of authoritative day, hour, minute, second, fractional remainder, pause state and selected scale. No presentation, UI or gameplay component may maintain a competing clock or independently accumulate simulation time.

#### Scenario: Default runtime starts at the configured time
- **WHEN** runtime initializes with the approved default configuration
- **THEN** the authoritative snapshot reports Day 1, 08:00, 1x, not paused, and day-night presentation samples that same snapshot

#### Scenario: Presentation and UI cannot establish another clock
- **WHEN** the runtime advances or displays authoritative state
- **THEN** day-night presentation and debug UI derive their state from the WorldClock snapshot or controlled time commands and expose no independent time accumulator

### Requirement: Clock ownership and advancement are exclusive

`WorldBootstrap` SHALL be the only owner that advances time in a normal Village scene, using Unity unscaled real time. Ordinary consumers and UI SHALL access runtime through read-only snapshots and controlled pause or scale commands and SHALL NOT mutate clock state directly.

#### Scenario: Bootstrap is the sole advancement owner
- **WHEN** the Village runtime is active
- **THEN** exactly one initialized WorldBootstrap invokes the authoritative `Advance` path, and all other runtime consumers only read snapshots or issue approved commands

#### Scenario: Direct uncontrolled mutation is unavailable
- **WHEN** a consumer outside the owner attempts to change authoritative time state
- **THEN** no public mutable clock state or bypass command is available, and approved command paths validate the request before changing state

### Requirement: Time accumulation preserves fractional remainder

The clock SHALL use one `double` total-game-seconds value and Kahan compensation. Each valid advance SHALL add the complete scaled real-time delta without truncating per-frame remainder, and full minute boundaries SHALL be detected from the accumulated total.

#### Scenario: Fractional advances are not discarded
- **WHEN** time is advanced repeatedly by fractional real-time increments whose sum reaches a minute boundary
- **THEN** the boundary is reported exactly once and the unused fractional remainder remains available for the next advance

#### Scenario: Frame distribution does not change clock meaning
- **WHEN** the same total real duration is advanced as one long step or as many smaller steps
- **THEN** both runs report the same discrete day, hour and minute and the same ordered boundary event sequence, with final total seconds matching within the approved numeric tolerance

### Requirement: Boundary events carry their own immutable time snapshots

For each elapsed game minute, runtime SHALL publish `GameMinuteChanged`; for each elapsed full hour it SHALL additionally publish `GameHourChanged`; and for each elapsed midnight it SHALL additionally publish `GameDayChanged`. Every event SHALL carry an immutable `WorldTimeSnapshot` whose value is the specific boundary time, not the final time of the whole advance. At a shared boundary, events SHALL be ordered `Minute -> Hour -> Day`.

#### Scenario: Minute boundary is published once
- **WHEN** one advancement reaches or crosses a minute boundary
- **THEN** exactly one corresponding `GameMinuteChanged` event is published with that minute's immutable snapshot

#### Scenario: Hour and day boundaries use deterministic order
- **WHEN** one advancement crosses midnight
- **THEN** the midnight minute event is followed by the hour event and then the day event, all carrying the same Day 2 00:00 snapshot

#### Scenario: Long advancement publishes every boundary
- **WHEN** a long frame or high scale crosses multiple minutes, hours or days in one advancement
- **THEN** every crossed boundary is published in ascending chronological order without collapsing or skipping boundaries

#### Scenario: Required boundary sequence is exact
- **WHEN** authoritative time advances from Day 1 23:58 to Day 2 00:02 in one request
- **THEN** runtime produces four Minute events, one Hour event and one Day event in chronological order, with correct shared-boundary ordering and per-boundary snapshots

### Requirement: Boundary comparison is deterministic and tolerance-free

Boundary publication SHALL use one documented comparison rule based on accumulated total seconds and a monotonically increasing last-processed minute index. Floating-point epsilon SHALL NOT cause an early boundary or duplicate publication.

#### Scenario: Exactly reaching a boundary publishes it once
- **WHEN** an advance lands exactly on a minute boundary
- **THEN** that minute event is published once and a subsequent tiny positive advance does not repeat it

#### Scenario: Just before a boundary does not publish early
- **WHEN** accumulated time remains below a minute boundary by a tiny positive amount
- **THEN** the boundary event is not published, and it is published only when accumulated total minutes first reaches or exceeds that boundary

#### Scenario: Consecutive days preserve boundary identity
- **WHEN** runtime advances across multiple consecutive days
- **THEN** each day, hour and minute boundary is published once in chronological order with the correct day snapshot

### Requirement: Event callbacks have explicit current-state semantics

The controller SHALL commit the final clock state for an advance before publishing that advance's boundary events. During any boundary callback, a read of the controller's current snapshot SHALL return the completed post-advance state, while the event's own snapshot SHALL remain the immutable boundary snapshot.

#### Scenario: Callback current state is final for the advance
- **WHEN** a listener reads the controller current snapshot while processing an early boundary from a multi-boundary advance
- **THEN** the current snapshot is the final post-advance state, and the listener can separately inspect the event's earlier immutable boundary snapshot

### Requirement: Time mutation during advancement is rejected

Runtime SHALL prevent reentrant or in-flight mutation. A listener SHALL NOT call `Advance`, change pause state, change time scale or otherwise modify time state while an advance is publishing boundaries. Such a request SHALL fail before state mutation.

#### Scenario: Reentrant advance is rejected
- **WHEN** a boundary listener calls `Advance` during the current advance
- **THEN** the nested request fails visibly without changing time or publishing a second boundary sequence

#### Scenario: Pause or scale mutation during advancement is rejected
- **WHEN** a boundary listener attempts to pause, resume or change scale while an advance is in progress
- **THEN** the request fails before mutation and the original advance continues under its committed state

### Requirement: Invalid and unrepresentable advancement input cannot corrupt time

Advancement SHALL reject invalid, overflowing, over-7-day and out-of-range requests before mutating state or publishing events. The authoritative date SHALL remain within Day `1..1,000,000`, and the clock SHALL NOT truncate valid simulation time.

#### Scenario: Invalid advance leaves state unchanged

- **WHEN** an advancement request contains a negative or non-finite value or produces a non-finite scaled product
- **THEN** the request fails through an observable error, the clock snapshot and scale remain unchanged, and no event is published

#### Scenario: Oversized finite advance is rejected before mutation

- **WHEN** a finite request would exceed 7 game days in one advancement or would exceed the maximum Day and total-seconds range
- **THEN** the request is rejected before any state change, event or partial boundary publication

#### Scenario: Unsupported scale is rejected visibly

- **WHEN** a caller requests a scale other than 1x, 2x, 4x or 10x
- **THEN** the request fails through an observable error, the previous scale remains active, and no time event or boundary transition is produced

### Requirement: Pause and scale preserve simulation continuity

Runtime SHALL support pause and resume without changing selected scale, resetting time or compensating for paused real time. It SHALL support only 1x, 2x, 4x and 10x and change scale without resetting or jumping authoritative time.

#### Scenario: Paused time does not advance

- **WHEN** simulation is paused and real time is advanced through the runtime
- **THEN** authoritative game time and day-night presentation remain unchanged and no boundary event is published

#### Scenario: Resume does not catch up paused duration

- **WHEN** simulation is paused for a real interval, resumed, and then advanced once
- **THEN** game time advances only by the post-resume input

#### Scenario: Pause is independent of scale

- **WHEN** scale changes while paused and simulation later resumes
- **THEN** the new scale is retained and game time does not jump at resume

#### Scenario: Ten-times scale preserves authoritative continuity

- **WHEN** the caller changes from another supported scale to 10x
- **THEN** the authoritative time is preserved, subsequent advancement uses exactly ten times the scaled input, and pause or preview state is not implicitly changed

### Requirement: Time control state changes are observable events

Changing pause or scale state SHALL publish `WorldTimeControlChanged` with the immutable post-change `WorldTimeSnapshot`. The snapshot MUST carry the full resulting pause state and selected scale so consumers can identify which control state actually changed by comparing the event snapshot with their previous state or by inspecting the changed field. Events SHALL be emitted only when state actually changes; every actual pause or scale change SHALL be observable exactly once.

#### Scenario: Actual pause or scale change is observable once
- **WHEN** an approved pause or scale change alters state
- **THEN** exactly one `WorldTimeControlChanged` event is published with an immutable post-change snapshot containing the new `IsPaused` and `TimeScale`

#### Scenario: Pause change is distinguishable from the snapshot
- **WHEN** a caller changes only the pause state
- **THEN** the published snapshot reports the new pause state while retaining the unchanged selected scale

#### Scenario: Scale change is distinguishable from the snapshot
- **WHEN** a caller changes only the time scale
- **THEN** the published snapshot reports the new scale while retaining the pause state that was active at command commit

#### Scenario: Redundant command does not publish
- **WHEN** a caller requests the already active pause state or scale
- **THEN** no duplicate `WorldTimeControlChanged` event is published and state remains unchanged

### Requirement: Time boundary publication failures are explicit and non-silent

After committing an advance, runtime SHALL attempt every generated boundary exactly once in order. An EventBus failure for one boundary SHALL NOT prevent attempts for later boundaries. Runtime SHALL aggregate and surface failures after all boundaries have been attempted and SHALL NOT automatically replay or duplicate an already attempted boundary.

#### Scenario: One failed boundary does not skip later boundaries
- **WHEN** publishing an early boundary throws an EventBus or listener error
- **THEN** runtime still attempts each later boundary from the same advance exactly once and then surfaces an aggregate error

#### Scenario: Failed publication does not cause replay
- **WHEN** an advance has completed with a surfaced boundary publication error
- **THEN** a subsequent advance continues after the last processed minute and does not republish boundaries already attempted

### Requirement: TypedEventBus is instance-owned and strongly typed

EventBus SHALL provide `Subscribe<TEvent>`, `Publish<TEvent>` and disposable subscription handles without static global registration, string topics, inheritance scanning, asynchronous queues or cross-thread middleware.

#### Scenario: Concrete event type routes only matching subscriptions
- **WHEN** subscribers listen to different concrete event types and one type is published
- **THEN** only subscribers of that exact type are invoked

#### Scenario: Bus instances are isolated
- **WHEN** two EventBus instances exist and one publishes
- **THEN** subscriptions of the other instance are not invoked

### Requirement: TypedEventBus enforces owner-thread operations

EventBus SHALL record its owner managed thread. Subscribe, Publish, subscription cancellation and EventBus disposal from a different thread SHALL fail visibly without invoking subscribers or silently queueing work.

#### Scenario: Background publish is rejected
- **WHEN** an event is published from a thread other than the owner thread
- **THEN** the publication fails visibly without invoking subscribers or being queued implicitly

#### Scenario: Background cancellation is rejected
- **WHEN** a subscription is disposed from a non-owner thread
- **THEN** cancellation fails visibly and the subscription remains owned by the original bus until valid cancellation or bus disposal

### Requirement: Duplicate subscriptions are rejected deterministically

Subscribing the same event type and delegate twice to one EventBus instance SHALL fail through an observable error and leave the original subscription active. Other distinct delegates SHALL retain subscription order.

#### Scenario: Duplicate delegate is not invoked twice
- **WHEN** the same delegate subscribes twice to one event type and the event is published
- **THEN** the second subscription is rejected, the handler is invoked once, and the error is reported

### Requirement: Subscription changes during publication are predictable

Publish SHALL use an immutable subscriber snapshot. A subscription added during a publication SHALL take effect only for a later publication; cancellation during publication SHALL not alter the current snapshot, while the handle is invalid for all later publications.

#### Scenario: New subscription starts on the next publication
- **WHEN** a listener adds another listener while an event is being published
- **THEN** the new listener is not invoked for that publication and is invoked on the next matching publication

#### Scenario: Cancellation during publication is lifecycle-safe
- **WHEN** a listener disposes another subscription while an event is being published
- **THEN** the current immutable snapshot still follows its defined execution path, the handle is inactive afterwards, and later publications omit that subscription

### Requirement: EventBus publication is synchronous and depth-first

EventBus dispatch SHALL be synchronous on the owner thread. A nested publication initiated by a listener SHALL execute immediately and complete its current subscriber snapshot before the outer publication resumes.

#### Scenario: Nested publication is depth-first
- **WHEN** a listener of event A publishes event B before returning
- **THEN** all snapshot listeners for B run before the remaining snapshot listeners for A resume

### Requirement: Listener failures are isolated and visible

An exception from one listener SHALL NOT prevent other snapshot listeners from running. Each failure SHALL be reported with event and subscriber context. If `IEventErrorReporter` itself fails, that failure SHALL also remain observable rather than being silently discarded.

#### Scenario: One failing listener does not block others
- **WHEN** multiple listeners subscribe and one throws
- **THEN** remaining listeners receive the event and the failure is reported with diagnostic context

#### Scenario: Reporter failure remains visible
- **WHEN** the configured error reporter throws while processing a listener failure
- **THEN** dispatch completes the remaining listener attempts and surfaces an aggregate error containing both the listener and reporter failures

### Requirement: EventBus disposal has deterministic lifetime semantics

`Dispose` SHALL permanently deactivate an EventBus. Repeated EventBus Dispose and repeated subscription-handle Dispose SHALL be idempotent. If EventBus is disposed during publication, the already captured immutable snapshot SHALL finish while all later Subscribe or Publish operations fail explicitly.

#### Scenario: Publish during Dispose completes its snapshot but later use fails
- **WHEN** a listener disposes EventBus during publication
- **THEN** remaining listeners in the captured snapshot finish, the bus is permanently inactive afterward, and a later Publish or Subscribe fails visibly

#### Scenario: Repeated disposal is safe
- **WHEN** EventBus or a subscription handle is disposed more than once
- **THEN** no duplicate callback, duplicate error or invalid state mutation results

### Requirement: Day-night presentation follows authoritative time only

Day-night lighting SHALL sample authoritative simulation time and stop changing while paused. It SHALL drive only the approved main directional light, Trilight ambient settings, fixed NightFill directional light and exactly two approved point lights, and remain continuous across midnight without adding a light or independent clock.

#### Scenario: Reference times are represented
- **WHEN** authoritative time is at 00:00, 06:00, 12:00 or 18:00
- **THEN** the main directional light, fixed NightFill, ambient environment and two approved point lights produce distinct night, dawn, noon and dusk appearances from approved configuration

#### Scenario: Initial morning remains warm and bright
- **WHEN** authoritative time is the default Day 1 08:00
- **THEN** the scene remains recognizable with warm main directional light, fixed NightFill at intensity `0.3`, the existing formal Village camera framing and both approved point lights disabled

#### Scenario: Midnight transition is continuous
- **WHEN** authoritative time advances through 23:59 to 00:00 and onward
- **THEN** actual directional-light rotation or direction, ambient colors, point-light intensity/enabled state and sampled colors/intensity have no discontinuous visual jump at midnight

#### Scenario: Night keeps minimum global illumination and local landmarks visible
- **WHEN** authoritative or preview presentation reaches 00:00
- **THEN** Trilight ambient values stay at or above the approved minimum visibility sample, NightFill remains enabled and fixed at intensity `0.3`, and both approved point lights are enabled with warm local illumination

#### Scenario: Pause freezes presentation
- **WHEN** simulation is paused while presentation follows authoritative time
- **THEN** subsequent real time does not change the lighting state until simulation resumes

### Requirement: Visual preview is isolated from authoritative simulation

Preview SHALL affect only day-night presentation. Entering, changing or exiting a preview SHALL NOT modify authoritative time, pause state or time scale and SHALL NOT publish normal time boundary events.

#### Scenario: Preview does not alter authoritative state
- **WHEN** a supported preview time is activated
- **THEN** authoritative snapshot, pause state and scale remain unchanged and no `GameMinuteChanged`, `GameHourChanged` or `GameDayChanged` event is published by the preview

#### Scenario: Preview overrides presentation temporarily
- **WHEN** visual preview is active at a selected reference time
- **THEN** the main directional light, ambient presentation and two approved point lights use that reference sample until preview is exited or replaced by another supported sample, while NightFill remains fixed at intensity `0.3`

#### Scenario: Exiting preview restores authoritative presentation
- **WHEN** preview is exited
- **THEN** the main directional light, ambient presentation and both point lights immediately sample the current authoritative snapshot without replaying skipped time events, and NightFill remains fixed at intensity `0.3`

#### Scenario: Unsupported preview time is rejected
- **WHEN** a caller requests a preview outside the approved 00:00, 06:00, 12:00 and 18:00 samples
- **THEN** the request fails visibly and active presentation remains unchanged

### Requirement: World configuration is validated before runtime activation

World time and lighting configuration SHALL be validated before the active runtime begins publishing time events. Invalid initial day/time, scale, conversion, curves, gradients, local-light intensity samples or required scene references SHALL fail activation with a visible diagnostic rather than silently substituting unapproved values.

#### Scenario: Invalid configuration blocks activation
- **WHEN** required configuration fields are invalid or a required config, light, day-night driver, UI or scene reference is missing
- **THEN** runtime activation fails visibly, authoritative time does not advance, no partial subscription remains active, and UI does not display fabricated active values

#### Scenario: Valid configuration activates once
- **WHEN** runtime activates with valid configuration
- **THEN** exactly one runtime clock, EventBus, day-night driver and debug UI owner are initialized for the current scene

### Requirement: World runtime lifecycle is explicit and leak-free

WorldBootstrap SHALL initialize from configuration on each enabled lifecycle, release all runtime subscriptions and owned references on disable or scene unload, and create a fresh session when enabled again. It SHALL not depend on domain reload, uncertain Awake/Start order or stale global state. DayNightCycle SHALL capture the main light, NightFill and local-light baselines together with its RenderSettings baseline on successful initialization and restore only that owned baseline on shutdown.

#### Scenario: Disable then enable starts a fresh configured session
- **WHEN** an initialized WorldBootstrap is disabled and enabled again
- **THEN** old subscriptions and UI bindings are inactive, a fresh clock begins at validated configuration, and presentation owns a valid new baseline

#### Scenario: Unload and reload leaves no stale listener
- **WHEN** Village is unloaded and loaded again in Play Mode
- **THEN** the new scene has one active runtime owner and UI, and no listener from the old EventBus reaches the new runtime

#### Scenario: Failed initialization cleans partial state
- **WHEN** initialization fails after one or more resources were created
- **THEN** all partial subscriptions and owned references are released, diagnostics identify object path and field, and no clock continues advancing

#### Scenario: Duplicate bootstrap cannot run twice
- **WHEN** a scene contains more than one WorldBootstrap
- **THEN** only one deterministic owner advances time and the others visibly fail without creating duplicate runtime or UI

### Requirement: Additive multi-scene runtime is explicitly unsupported

World Runtime SHALL support a single independently loaded Village scene and its unload/reload lifecycle. It SHALL NOT implement a generic multi-scene framework or allow unsupported additive scene combinations to create competing runtime owners.

#### Scenario: Unsupported additive combination is rejected
- **WHEN** runtime detects more than one loaded scene in its supported execution context
- **THEN** WorldBootstrap fails visibly with an explicit unsupported-combination diagnostic and does not advance time
