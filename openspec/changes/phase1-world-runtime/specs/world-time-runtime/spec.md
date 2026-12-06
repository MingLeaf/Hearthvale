# Spec Delta

## Purpose

为 Hearthvale 提供可复现的权威模拟时间、可控制的时间推进、强类型事件分发与生命周期安全的昼夜表现基础，使后续玩法系统共享单一时间与事件来源。

## ADDED Requirements

### Requirement: Simulation time has one authoritative representation

World runtime SHALL expose one authoritative simulation time initialized from validated configuration, retaining day, hour, minute, fractional time remainder, pause state and selected time scale. Default configuration SHALL start at Day 1, 08:00, with 1x mapping one real second to sixty game seconds; no presentation or gameplay component may maintain a competing clock.

#### Scenario: Default runtime starts at the configured time
- **WHEN** runtime initializes with the approved default configuration
- **THEN** the authoritative time reports Day 1, 08:00, an effective scale of 1x, is not paused, and the day-night presentation samples that time

#### Scenario: Fractional advances are not discarded
- **WHEN** time is advanced repeatedly by fractional real-time increments whose sum reaches a minute boundary
- **THEN** the boundary is reported exactly once and the unused fractional remainder remains available for the next advance

#### Scenario: Frame distribution does not change clock meaning
- **WHEN** the same total real duration is advanced as one long step or as many smaller steps
- **THEN** both runs report the same discrete day, hour and minute and publish the same ordered boundary events, within the approved fractional-time tolerance

### Requirement: Pause and resume preserve simulation time

The runtime SHALL support pausing and resuming simulation without changing the selected time scale, resetting time, or compensating for paused real time after resume.

#### Scenario: Paused time does not advance
- **WHEN** simulation is paused and real time is advanced through the runtime
- **THEN** authoritative game time and day-night state remain unchanged and no time-boundary event is published

#### Scenario: Resume does not catch up paused duration
- **WHEN** simulation is paused for a real-time interval, resumed, and then advanced once
- **THEN** game time advances only by the post-resume input and the paused interval is not added retroactively

### Requirement: Time scale changes are explicit and bounded

The runtime SHALL support only 1x, 2x and 4x simulation scales, expose the active scale, and change scale without resetting or jumping authoritative time.

#### Scenario: Selected scale controls advancement
- **WHEN** the active scale is changed from 1x to 4x and the same real-time duration is advanced before and after the change
- **THEN** the post-change advancement covers four times the game duration without changing the current discrete time at the instant of the scale change

#### Scenario: Unsupported scale is rejected visibly
- **WHEN** a caller requests a scale other than 1x, 2x or 4x
- **THEN** the request fails through an observable error, the previous scale remains active, and no time event or boundary transition is produced

### Requirement: Invalid advancement input cannot corrupt time

The runtime SHALL reject negative, NaN or infinite real-time advances before changing authoritative state or publishing events.

#### Scenario: Invalid advance leaves state unchanged
- **WHEN** an advancement request contains a negative or non-finite real-time value
- **THEN** the request fails through an observable error, the clock snapshot remains unchanged, and no event is published

### Requirement: Boundary events cross every elapsed boundary

For each elapsed game minute, the runtime SHALL publish `GameMinuteChanged`; for each elapsed full hour it SHALL additionally publish `GameHourChanged`; and for each elapsed midnight it SHALL additionally publish `GameDayChanged`. Events for a single advancement SHALL be ordered by elapsed time and, at a shared boundary, by minute, hour, then day.

#### Scenario: Minute boundary is published once
- **WHEN** one advancement moves time exactly across a minute boundary
- **THEN** exactly one corresponding `GameMinuteChanged` event is published with the resulting structured time state

#### Scenario: Hour and day boundaries use deterministic order
- **WHEN** one advancement crosses midnight
- **THEN** events are published in chronological order with the midnight minute event before the hour event before the day event, and no crossed boundary is skipped

#### Scenario: Long advancement publishes every boundary
- **WHEN** a long frame or high scale crosses multiple minutes, hours or days in one advancement
- **THEN** the runtime publishes every crossed boundary in ascending time order rather than collapsing them into a single event

### Requirement: Time control state changes are observable events

Changing pause state SHALL publish `SimulationPauseChanged` with the resulting paused state, and changing scale SHALL publish `TimeScaleChanged` with the resulting scale. Reapplying the same state SHALL NOT emit a duplicate transition event.

#### Scenario: Pause transition is observable
- **WHEN** simulation changes from running to paused
- **THEN** one `SimulationPauseChanged` event reports the paused state and the authoritative snapshot reflects the same state

#### Scenario: Redundant state change is silent
- **WHEN** a caller requests the already active pause state or time scale
- **THEN** the state remains valid and no duplicate transition event is published

### Requirement: Time snapshots support future restoration without implementing persistence

The runtime SHALL expose a consistent read-only time snapshot containing the information required to restore day, time-of-day, fractional remainder, pause state and scale. This Change SHALL NOT create, read or write a save format.

#### Scenario: Snapshot is internally consistent
- **WHEN** a snapshot is read during or after normal advancement
- **THEN** its discrete time, fractional remainder and control state match the authoritative clock at the read boundary

#### Scenario: Snapshot does not imply save support
- **WHEN** runtime stops and starts again in this Change
- **THEN** it starts from configured initial time rather than claiming to restore a previous session from persistence

### Requirement: EventBus provides strongly typed instance-scoped subscriptions

The runtime SHALL provide a strongly typed event bus owned by the runtime instance. Consumers SHALL subscribe to event types and publish structured event values without string event identifiers, global static registries or direct runtime mutation.

#### Scenario: Subscriber receives its typed event
- **WHEN** a consumer subscribes to a concrete time event type and that event is published
- **THEN** the subscriber receives the structured event value and unrelated event subscribers are not invoked

#### Scenario: Event ownership ends with runtime
- **WHEN** the runtime instance is disposed or its owning scene unloads
- **THEN** all subscriptions owned by that runtime are invalidated and a later runtime instance does not receive events from the previous instance

### Requirement: Duplicate subscriptions are rejected deterministically

Subscribing the same event type and delegate twice to one EventBus instance SHALL fail through an observable error and SHALL leave the original subscription active.

#### Scenario: Duplicate delegate is not invoked twice
- **WHEN** the same delegate subscribes twice to one event type and the event is published
- **THEN** the second subscription is rejected, the handler is invoked once, and the error is reported

### Requirement: Subscription changes during publication are predictable

EventBus publication SHALL use an immutable subscriber snapshot. A subscription added during a publication SHALL take effect only for a later publication; a subscription cancelled during a publication SHALL not alter the current snapshot but its handle SHALL be invalid afterwards.

#### Scenario: New subscription starts on the next publication
- **WHEN** a listener adds another listener while an event is being published
- **THEN** the newly added listener is not invoked for that publication and is invoked on the next matching publication

#### Scenario: Cancellation during publication is lifecycle-safe
- **WHEN** a listener disposes another subscription while an event is being published
- **THEN** the current publication follows its snapshot, the disposed handle is inactive afterwards, and later publications do not invoke that subscription

### Requirement: EventBus publication is synchronous and reentrancy is ordered

EventBus dispatch SHALL be synchronous on the owning main thread. A nested publication initiated by a listener SHALL execute immediately and complete its current subscriber snapshot before the outer publication resumes.

#### Scenario: Nested publication is depth-first
- **WHEN** a listener of event A publishes event B before returning
- **THEN** all snapshot listeners for B run before the remaining snapshot listeners for A resume

#### Scenario: Background publication is rejected
- **WHEN** an event is published from a thread other than the owning main thread
- **THEN** the publication fails visibly without invoking subscribers or being queued implicitly

### Requirement: Listener failures are isolated and visible

An exception thrown by one EventBus listener SHALL NOT prevent other snapshot listeners from running. Each failure SHALL be reported through the configured error sink, and an error-reporting failure SHALL NOT be silently discarded.

#### Scenario: One failing listener does not block others
- **WHEN** multiple listeners subscribe to one event and one throws
- **THEN** remaining listeners still receive the event and every failure is reported with event and subscriber diagnostic context

#### Scenario: Reporting failure remains visible
- **WHEN** the configured error-reporting path itself throws or is unavailable
- **THEN** the runtime surfaces a fallback observable error rather than swallowing the original listener failure

### Requirement: Day-night presentation follows authoritative time only

Day-night lighting SHALL sample the authoritative simulation time, remain visually continuous across midnight, keep the scene minimally visible at night, and stop changing when simulation is paused. It SHALL reuse the Village directional light and ambient settings without adding a second light or an independent time accumulator.

#### Scenario: Reference times are represented
- **WHEN** authoritative time is at 00:00, 06:00, 12:00 or 18:00
- **THEN** the directional light and ambient environment produce distinct night, dawn, noon and dusk appearances from the approved configuration

#### Scenario: Midnight transition is continuous
- **WHEN** authoritative time advances through 23:59 to 00:00 and onward
- **THEN** light direction, color, intensity and ambient values have no discontinuous visual jump at midnight

#### Scenario: Pause freezes presentation
- **WHEN** simulation is paused while day-night presentation is driven by authoritative time
- **THEN** subsequent real time does not change the lighting state until simulation resumes

### Requirement: World configuration is validated before runtime activation

World time and lighting configuration SHALL be validated before the active runtime begins publishing time events. Invalid initial time, scale, durations, gradients, curves or required scene references SHALL fail runtime activation with a visible diagnostic rather than silently substituting unapproved values.

#### Scenario: Invalid configuration blocks activation
- **WHEN** required configuration fields are invalid or a required light, camera or scene reference is missing
- **THEN** runtime activation fails visibly, authoritative time does not advance, and no partial event subscriptions remain active

#### Scenario: Valid configuration activates once
- **WHEN** runtime activates with valid configuration
- **THEN** exactly one runtime clock, day-night driver and debug UI owner are initialized for the current scene