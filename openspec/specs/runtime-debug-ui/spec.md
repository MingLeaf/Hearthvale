# runtime-debug-ui Specification

## Purpose

提供一个仅用于开发验证的最小运行时界面，使开发者能观察权威游戏时间、控制模拟速度，并在不影响正式时间状态的前提下检查昼夜视觉效果。

## Requirements

### Requirement: Debug UI displays authoritative runtime state distinctly

The runtime debug UI SHALL display the immutable authoritative day, current `HH:mm` time, pause state and active scale, and SHALL NOT maintain an independent clock. The authoritative status SHALL use the stable form `AUTHORITATIVE | Day N | HH:mm | Nx`, with pause represented by the authoritative pause control label.

#### Scenario: Initial display matches runtime
- **WHEN** the Village runtime activates with the default configuration
- **THEN** the UI displays `AUTHORITATIVE | Day 1 | 08:00 | 1x`, identifies the simulation as running, and subsequent authoritative changes update the displayed values

#### Scenario: Failed startup exposes no stale UI state
- **WHEN** runtime initialization fails before activation
- **THEN** the debug UI does not display fabricated active values or claim that a clock is running

### Requirement: Debug UI controls pause and resume through the runtime command boundary

The debug UI SHALL provide one pause/resume action whose label and resulting state reflect the authoritative pause state. The action SHALL call the owning runtime's controlled command interface, SHALL remain operable while simulation time is paused, and SHALL reject command failures visibly.

#### Scenario: Pause control stops simulation
- **WHEN** the user activates Pause from a running 1x or accelerated runtime
- **THEN** the runtime becomes paused, game time and controlled day-night presentation stop advancing, and the UI label offers Resume

#### Scenario: Resume control works while paused
- **WHEN** the user activates Resume while the runtime is paused
- **THEN** the runtime resumes at the previously selected scale without adding paused real time

### Requirement: Debug UI controls supported time scales

The debug UI SHALL provide controls for 1x, 2x, 4x and 10x, prevent or visibly reject unsupported scales, clearly identify the active scale, and route changes through the runtime command boundary.

#### Scenario: Scale control updates runtime

- **WHEN** the user selects 2x, 4x or 10x
- **THEN** the runtime applies that scale immediately, preserves the current game time, and updates the displayed scale and selected control state

#### Scenario: Pause is independent of scale

- **WHEN** the user changes scale while simulation is paused
- **THEN** the new scale is retained for resume and game time does not jump

### Requirement: Debug UI state updates are bounded

The debug UI SHALL update text only when its displayed snapshot or preview state changes and SHALL avoid per-frame text allocation or unconditional text assignment.

#### Scenario: Stable time does not churn display
- **WHEN** simulation remains paused and no displayed control state changes
- **THEN** the UI does not repeatedly rewrite the same status text

#### Scenario: Changed snapshot refreshes display
- **WHEN** day, displayed minute, active scale, pause state or preview state changes
- **THEN** the UI refreshes the affected displayed state once for the observed change

### Requirement: Visual preview is isolated and explicitly labeled

The debug UI SHALL provide a development-only day-night visual preview at the reference times 00:00, 06:00, 12:00 and 18:00. Preview SHALL affect only the day-night presentation, SHALL NOT change authoritative time, pause state or time scale, SHALL NOT publish normal time-transition events, and SHALL display `PREVIEW` together with the selected preview time. The authoritative status SHALL remain visible and distinct from preview status.

#### Scenario: Preview does not alter authoritative time
- **WHEN** the user previews any supported reference time
- **THEN** the authoritative snapshot and displayed authoritative `Day | time | scale` remain unchanged, the preview label reads `PREVIEW | HH:mm`, and no `GameMinuteChanged`, `GameHourChanged` or `GameDayChanged` event is published by the preview

#### Scenario: Preview overrides presentation temporarily
- **WHEN** visual preview is active at a selected reference time
- **THEN** the main directional light, ambient presentation and both approved point lights use that reference sample until preview is exited or replaced by another supported sample, while the fixed NightFill light remains enabled at intensity `0.3`

#### Scenario: Exiting preview restores authoritative presentation
- **WHEN** the user exits visual preview
- **THEN** day-night presentation immediately returns to the sample derived from the current authoritative time, the preview label returns to `PREVIEW | OFF`, and authoritative time is not changed or replayed

#### Scenario: Unsupported preview time is rejected
- **WHEN** a caller requests a preview time outside the four approved reference times
- **THEN** the request fails visibly and the active authoritative or preview presentation remains unchanged

### Requirement: Debug UI uses configured Input System UI and approved TMP resources

The debug UI SHALL use `InputSystemUIInputModule`, consistent with the project's Input System only configuration, and SHALL NOT use legacy input APIs. If TextMeshPro Essential Resources are required, only the official TMP `3.0.7` Essential Resources package may be imported; Examples & Extras and additional fonts SHALL NOT be imported.

#### Scenario: Project input mode remains compatible
- **WHEN** the Scene EventSystem and debug controls are inspected or exercised in Play Mode
- **THEN** the EventSystem uses `InputSystemUIInputModule`, no legacy input API is referenced by runtime debug code, and the project remains Input System only

#### Scenario: TMP resource scope is bounded
- **WHEN** TMP resources are present in the repository
- **THEN** every imported TMP file is attributable to the official TextMeshPro `3.0.7` Essential Resources package, its `.meta` file is present, and no Examples & Extras or additional font asset is imported

### Requirement: Debug UI controls are verified as actual interactions

Automated PlayMode coverage or documented manual Game View acceptance SHALL activate the actual UI controls through their configured event path. Directly invoking the business methods without exercising the corresponding UI control SHALL NOT be accepted as button-interaction evidence.

#### Scenario: Actual pause and scale buttons operate

- **WHEN** PlayMode acceptance exercises the pause, resume, 1x, 2x, 4x and 10x buttons through their `onClick` path
- **THEN** the resulting authoritative state and displayed label match the selected action

#### Scenario: Actual preview buttons operate

- **WHEN** PlayMode acceptance exercises each preview button and the Exit Preview control through their `onClick` path
- **THEN** only presentation changes for an active preview, the `PREVIEW` label reflects the selected time, and Exit Preview restores the authoritative presentation

### Requirement: Debug UI lifecycle is scene-bound and leak-free

The debug UI SHALL be owned by the current Village world runtime, release its runtime subscriptions and button listeners on shutdown, and create no duplicate UI or stale listener after scene unload and reload.

#### Scenario: Reload creates one active UI
- **WHEN** Village is unloaded and loaded again in Play Mode
- **THEN** the reloaded scene has exactly one active runtime debug UI for its world runtime and no surviving listener from the prior scene

#### Scenario: Shutdown leaves no interactive residue
- **WHEN** the runtime shuts down or Village unloads
- **THEN** old UI controls no longer mutate any disposed clock or event bus, old subscriptions are disposed, and the UI visibly reports that runtime state is unavailable
