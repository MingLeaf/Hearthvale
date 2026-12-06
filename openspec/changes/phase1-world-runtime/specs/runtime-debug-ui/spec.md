# Spec Delta

## Purpose

提供一个仅用于开发验证的最小运行时界面，使开发者能观察权威游戏时间、控制模拟速度，并在不影响正式时间状态的前提下检查昼夜视觉效果。

## ADDED Requirements

### Requirement: Debug UI displays authoritative runtime state

The runtime debug UI SHALL display the authoritative day, current `HH:mm` time and active scale in the form `Day N | HH:mm | Nx`, using English labels. Displayed values SHALL match the current runtime snapshot and SHALL NOT maintain an independent clock.

#### Scenario: Initial display matches runtime
- **WHEN** the Village runtime activates with the default configuration
- **THEN** the debug UI displays `Day 1 | 08:00 | 1x` and subsequent time or scale changes update the displayed values

#### Scenario: Failed startup exposes no stale UI state
- **WHEN** runtime initialization fails validation before activation
- **THEN** the debug UI does not display fabricated active values or claim that a clock is running

### Requirement: Debug UI controls pause and resume

The debug UI SHALL provide one pause/resume action whose label and resulting state reflect the authoritative pause state. The action SHALL remain operable while simulation time is paused.

#### Scenario: Pause control stops simulation
- **WHEN** the user activates Pause from a running 1x or accelerated runtime
- **THEN** the runtime becomes paused, game time and controlled day-night presentation stop advancing, and the UI label offers Resume

#### Scenario: Resume control works while paused
- **WHEN** the user activates Resume while the runtime is paused
- **THEN** the runtime resumes at the previously selected scale without adding paused real time

### Requirement: Debug UI controls supported time scales

The debug UI SHALL provide controls for 1x, 2x and 4x, prevent or visibly reject unsupported scales, and clearly identify the active scale.

#### Scenario: Scale control updates runtime
- **WHEN** the user selects 2x or 4x
- **THEN** the runtime applies that scale immediately, preserves the current game time, and updates the displayed scale and selected control state

#### Scenario: Pause is independent of scale
- **WHEN** the user changes scale while simulation is paused
- **THEN** the new scale is retained for resume and game time does not jump

### Requirement: Debug UI state updates are bounded

The debug UI SHALL update text only when its displayed snapshot changes and SHALL avoid per-frame text allocation or unconditional text assignment.

#### Scenario: Stable time does not churn display
- **WHEN** simulation remains paused and no displayed control state changes
- **THEN** the UI does not repeatedly rewrite the same status text

#### Scenario: Changed snapshot refreshes display
- **WHEN** day, minute or active scale changes in the authoritative snapshot
- **THEN** the UI refreshes the affected displayed state once for the observed change

### Requirement: Visual time preview is isolated from simulation time

The debug UI SHALL provide a development-only day-night visual preview at the reference times 00:00, 06:00, 12:00 and 18:00. Preview SHALL affect only the day-night presentation, SHALL NOT change authoritative time or control state, and SHALL NOT publish normal time-transition events.

#### Scenario: Preview does not alter authoritative time
- **WHEN** the user previews any supported reference time
- **THEN** the authoritative snapshot and displayed `Day | time | scale` remain unchanged and no `GameMinuteChanged`, `GameHourChanged` or `GameDayChanged` event is published by the preview

#### Scenario: Preview overrides presentation temporarily
- **WHEN** visual preview is active at a selected reference time
- **THEN** the directional light and ambient presentation use that reference sample until preview is exited or replaced by another supported sample

#### Scenario: Exiting preview restores authoritative presentation
- **WHEN** the user exits visual preview
- **THEN** day-night presentation immediately returns to the sample derived from the current authoritative time without changing that time or replaying skipped events

#### Scenario: Unsupported preview time is rejected
- **WHEN** a caller requests a preview time outside the four approved reference times
- **THEN** the request is rejected visibly and the active presentation remains unchanged

### Requirement: Debug UI lifecycle is scene-bound and leak-free

The debug UI SHALL be owned by the current Village world runtime, release its runtime subscriptions and object references on shutdown, and create no duplicate UI or stale listener after scene unload and reload.

#### Scenario: Reload creates one active UI
- **WHEN** Village is loaded, unloaded and loaded again in Play Mode
- **THEN** the reloaded scene has exactly one active runtime debug UI for its world runtime and no surviving listener from the prior scene

#### Scenario: Shutdown leaves no interactive residue
- **WHEN** the runtime shuts down or Village unloads
- **THEN** old UI controls no longer mutate any disposed clock or event bus