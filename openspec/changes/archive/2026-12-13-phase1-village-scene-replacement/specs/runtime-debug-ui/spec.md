# Spec Delta

## MODIFIED Requirements

### Requirement: Debug UI controls supported time scales

The debug UI SHALL provide controls for 1x, 2x, 4x and 10x, prevent or visibly reject unsupported scales, clearly identify the active scale, and route changes through the runtime command boundary.

#### Scenario: Scale control updates runtime

- **WHEN** the user selects 2x, 4x or 10x
- **THEN** the runtime applies that scale immediately, preserves the current game time, and updates the displayed scale and selected control state

#### Scenario: Pause is independent of scale

- **WHEN** the user changes scale while simulation is paused
- **THEN** the new scale is retained for resume and game time does not jump

### Requirement: Debug UI controls are verified as actual interactions

Automated PlayMode coverage or documented manual Game View acceptance SHALL activate the actual UI controls through their configured event path. Directly invoking the business methods without exercising the corresponding UI control SHALL NOT be accepted as button-interaction evidence.

#### Scenario: Actual pause and scale buttons operate

- **WHEN** PlayMode acceptance exercises the pause, resume, 1x, 2x, 4x and 10x buttons through their `onClick` path
- **THEN** the resulting authoritative state and displayed label match the selected action

#### Scenario: Actual preview buttons operate

- **WHEN** PlayMode acceptance exercises each preview button and the Exit Preview control through their `onClick` path
- **THEN** only presentation changes for an active preview, the `PREVIEW` label reflects the selected time, and Exit Preview restores the authoritative presentation
