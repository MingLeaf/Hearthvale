# Hearthvale Camera System Apply Report

## 1. Baseline and governance

- Camera baseline commit: `5df982c`.
- Player Controller archive commit: `ba5f11d`.
- AI Native tooling commit: `a66adbe`.
- World Time event alignment commit: `823b901`.
- Player Controller remains `59/59` with its approved WorldClock simulation-time contract.
- Camera Change tasks are `45/45`, user acceptance PASS, formal specs synced, and the Change was archived on 2026-12-15 as `openspec/changes/archive/2026-12-15-phase1-camera-system/`. Final implementation is included in the independent local Camera commit; no push was performed.
- Only the current Camera Change planning documents, self-owned Camera implementation, tests, scene integration, evidence, TDD/DECISIONS/ROADMAP synchronization, and explicitly permitted prerequisite commits were changed.

## 2. Implemented architecture

- `CameraSystemController`: owns Resident/Observer mode state, the single `RequestToggle()` entry, input authority handoff, lifecycle cleanup, and mode notifications.
- `CameraInputReader`: exclusively owns cloned ObserverCamera and ModeControl action maps, focus/text/UI suppression, right-mouse rotation state, zoom accumulation, and held-V release latch.
- `PlayerInputReader`: exclusively owns a cloned Gameplay map and samples current device state at read time, preserving held keys across focus and mode handoffs.
- `PlayerController.SetControlEnabled(bool)`: records the authoritative pre-initialization request and only applies that request during `TryInitialize()`.
- `CameraRigController`: LateUpdate follows/observes/transitions with unscaled frame time, a bounded observer Pivot, nearest approved SphereCast obstacles, overlap recovery, path checking, and blocked hard limits.
- `CameraOcclusionFade`: runtime-only material clones and shadow changes; restores all original states on reveal, mode change, disable, and unload.
- `RuntimeModeUI`: minimal resident/observer status, instructions, and one button sharing `RequestToggle()`.
- `CameraSystemConfig`: static ScriptableObject configuration with relation and finite-value validation.
- `TemporaryPlayerFollowCamera`: removed from source, meta, scene, installer, and tests.

## 3. Input and control contract

- Gameplay: WASD Move, Left Shift Sprint.
- ObserverCamera: WASD Move, Left Shift Boost, Mouse Delta Rotate, Right Mouse RotateModifier, Mouse Scroll Y Zoom.
- ModeControl: V ToggleObserver.
- Resident: only Gameplay is enabled; Player receives `SetControlEnabled(true)`.
- Observer: Gameplay disabled and horizontal intent cleared; observer map enabled; gravity/collision remain governed by the existing WorldClock contract.
- Transition: both active movement sources disabled; duplicate toggles are ignored and not queued.
- Focus loss clears movement, rotation, zoom, and toggle state. Text input focus and pointer-over UI suppress camera mouse input. Held V requires a release before another toggle.
- Player and Camera use separate runtime-instantiated InputActionAsset objects, preventing shared map-state ownership.

## 4. Camera behavior and limits

- Zoom input is normalized to one step per `120` raw mouse-scroll units and approaches an exponentially adjusted target distance with `0.14 s` smoothing, preventing a single detent from jumping to the limit.

- Resident is the default stable mode at player spawn.
- Resident framing: yaw `320`, pitch `47`, distance `14`, follow height `1.15`, FOV `45`.
- Observer limits: pitch `25..70`, distance `8..220`, Pivot X `-92..91`, Pivot Z `-105..69`.
- First observer entry uses the full-village overview pivot `(0, 1.5, -18)`, yaw `320`, pitch `50`, distance `220`.
- Re-entry restores the last valid observer pose for the current scene session; scene reload resets to overview.
- Transition duration `0.9 s`, blocked hard limit `2.5 s`; the transition path is collision checked every frame.
- Resident and Observer final positions are checked against approved environment proxy paths. Player colliders, triggers, unrelated proxy paths, water/path-only geometry, and the safety boundary do not participate as camera obstacles.
- Obstruction shortening takes priority over the configured minimum follow distance. Query saturation fails conservatively. Initial camera overlap recovers to a safe resolved position.

## 5. World Runtime time contract

- Camera switching does not call pause, resume, reset, or time-scale mutation.
- Paused state and `1x/2x/4x/10x` scale survive both transitions unless the user independently invokes time UI.
- Running authoritative calendar time continues advancing; paused calendar time remains unchanged.
- Camera movement, rotation, zoom, and transitions consume `Time.unscaledDeltaTime` only.
- `Time.timeScale` remains `1`.
- Automated PlayMode verifies actual accumulated `LastSimulationDeltaSeconds` against authoritative calendar advancement rather than assuming transition start/end times are equal.

## 6. Automated verification

- EditMode: `166 total / 140 passed / 0 failed / 26 ignored`.
- PlayMode: `32 total / 31 passed / 0 failed / 1 Explicit skipped`.
- EditMode XML SHA-256: `D4BF69D607FADAC7F9602058A136A6504312008DF2681E5B212E512FC1CAD8CA`.
- PlayMode XML SHA-256: `DD29497AB76972E74D94A4E6158560A2F22A9A2C9DBD4843659BFDE088BA3CFB`.
- Test XML paths:
  - `.ai-tools/test-results/editmode-results.xml`
  - `.ai-tools/test-results/playmode-results.xml`
- Village Validator: 0 errors; 2130 transforms, 1176 renderers, 800 colliders, 17 anchors.
- `dotnet build Hearthvale.Presentation.csproj --no-restore`: 0 errors; existing Unity/.NET reference warnings only.
- OpenSpec strict validation: `9 passed / 0 failed`.
- Coverage includes state transitions, config relations, input mapping ownership, initialization order, held W+Shift both directions, V latch, focus/text/UI isolation, observer controls, map limits, nearest obstacle selection, buffer saturation, initial overlap, obstruction transitions, material restoration, actual world-time advancement, invalid config recovery, mid-transition disable, UI button path, and scene reload.

## 7. Real visual evidence

Camera screenshots:
- `docs/evidence/phase1-camera-system/screenshots/resident-mode.png`
- `docs/evidence/phase1-camera-system/screenshots/transition-mid.png`
- `docs/evidence/phase1-camera-system/screenshots/observer-local.png`
- `docs/evidence/phase1-camera-system/screenshots/observer-overview.png`
- `docs/evidence/phase1-camera-system/screenshots/resident-return.png`
- `docs/evidence/phase1-camera-system/screenshots/windows-build-smoke.png`
- `docs/evidence/phase1-camera-system/screenshots/windows-build-smoke-cropped.png`

Occlusion evidence:
- `docs/evidence/phase1-camera-system/occlusion-fade/formal-tree-unfaded.png`
- `docs/evidence/phase1-camera-system/occlusion-fade/formal-tree-faded.png`

World Runtime carryover evidence:
- `docs/evidence/phase1-camera-system/world-runtime-carryover/01-authoritative-baseline.png`
- `02-paused.png`
- `03-time-scale-10x.png`
- `04-preview-midnight.png`
- `05-preview-dawn.png`
- `06-preview-noon.png`
- `07-preview-dusk.png`
- `08-authoritative-restored.png`

All captures are actual Unity Game View images. The screenshot harness invokes the real RuntimeDebugUI `Button.onClick` listeners for pause, resume, scale, and lighting preview actions.

## 8. Windows build and launch smoke

- Output: `Builds/Windows/Hearthvale.exe`.
- Bundle files: `248`; bundle bytes: `145,613,628`.
- EXE SHA-256: `FA01CCDBAA5F74C777609235B99BA8988285B2BF0754445E85BBA268B2E61EB7`.
- `globalgamemanagers` SHA-256: `2BC9BF329F5634BAFBCFF3FF1AE08DD8259DBDABE3DDBA673008011F31EE92B9`.
- Fresh build timestamp: 2026-12-15 12:33 Asia/Shanghai.
- Launch result: process alive and responsive; window title `Hearthvale`.
- Player log confirms:
  - `CameraSystemController Initialized mode=Resident`
  - camera `(6.64, 11.48, -50.57)`
  - player `(0.51, 0.09, -43.26)`
- No exception or null-reference entry was found in the launch log.
- Windows displayed a network firewall permission dialog for the development build; it is an OS network-access prompt, not a Camera/scene failure.

## 9. Manual acceptance

Camera:
- Walk and run through the formal village and inspect follow smoothness, turning, and camera-relative movement.
- Inspect buildings, forests, bridges, cliffs, and object fade/recovery in real time.
- Enter local and full-village observer views, test move/boost/rotate/zoom limits, and repeatedly switch modes.
- Operate the Camera while paused and at `1x/2x/4x/10x`.
- Test UI focus, window focus loss/restore, and held-key release semantics.

World Runtime carryover:
- Observe midnight transition continuity in real time.
- Confirm NightFill, bonfire, and lantern behavior visually.
- Confirm exiting Preview restores lighting to the advancing authoritative world time.
- Confirm Console contains no blocking errors.

User acceptance PASS was recorded on 2026-12-15 after verifying Resident mode, mode switching, collision handling, time controls, and the adjusted smooth Observer wheel zoom. The Change was archived and the implementation committed locally on 2026-12-15; push remains intentionally not executed.