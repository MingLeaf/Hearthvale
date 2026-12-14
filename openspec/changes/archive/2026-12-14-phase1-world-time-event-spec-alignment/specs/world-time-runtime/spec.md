# Spec Delta

## MODIFIED Requirements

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
