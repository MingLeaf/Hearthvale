# Spec Delta

## MODIFIED Requirements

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
