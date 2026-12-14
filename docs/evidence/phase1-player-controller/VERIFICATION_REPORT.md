# Player Controller Apply Verification Report

> 最终结果见 [最终人工验收](FINAL_ACCEPTANCE.md)：用户已于 2026-12-14 确认全部人工验收通过。最新自动化为 EditMode 120 通过、26 忽略，PlayMode 18 通过、0 失败、1 项显式采集跳过。下方部分数据及图像来自此前版本。

## Status

`phase1-player-controller` automated implementation, full regression and user manual acceptance are complete. The Change is archived; this evidence report is included in the authorized local close-out commit.

Tracked-task status: **59 / 59 complete (100%)**. The user confirmed all remaining calibration, traversal, collision, bridge, area, anchor, animation, reload and occlusion checks on 2026-12-14.

Archive was completed under explicit user authorization. Local Git staging and commit were authorized separately; no push was performed.

## Baseline

- HEAD: `dc6fd14c63b066de548caa050c59b04db9a4103c`
- Previous Change: `phase1-village-scene-replacement`, archived, 44/44 tasks complete.
- Unity `2022.3.62f3c1`, URP `14.0.12`, Input System `1.14.2`.
- Village GUID and Build Settings unchanged.
- Existing unrelated dirty file `docs/evidence/phase1-village-art-integration/VILLAGE_VALIDATION_REPORT.md` hash remains unchanged.

## Implemented Player

- Source: Quaternius CC0 `Worker_Male.fbx`, 2,259,980 bytes, SHA-256 `66319EBF1151FFADA21B43F59896B962133F823BB9F4DFF647DBD1A644DB6A34`.
- License: CC0 1.0, 364 bytes.
- Generic Avatar, 23 bones, 17 imported clips.
- Idle/Walk/Run project-owned loop clips and 1D Speed Blend Tree; Apply Root Motion off.
- Six project-owned URP Lit materials: Vest/Skin/Pants/Shirt/Hat/Face.
- Player Prefab root unit scale; Visual scale `0.53` and Y offset `0.04 m`; measured height `1.797187 m`, Bounds min Y `0.000034 m`.
- CharacterController: Height `1.8 m`, Radius `0.32 m`, Center Y `0.9 m`, Step Offset `0.3 m`, Slope Limit `45°`, Skin Width `0.03 m`.
- Motor substep: `0.05 s`.
- Movement config: Walk `2.1 m/s`, Sprint `4.8 m/s`, Acceleration `14`, Deceleration `20`, Turn `540 °/s`, Gravity `-28 m/s²`.
- Formal scene path: `Village/Player`; temp camera only on `Village/Camera/VillageCamera`.

## Runtime Architecture

- `PlayerInputReader`: project-owned Gameplay Action Map; Move WASD, Sprint Left Shift; owns map enable/disable, callback attach/detach and stale-cache clearing.
- `PlayerLocomotionMath`: planar camera basis, clamped input, target speed, acceleration/deceleration and bounded rotation.
- `PlayerMotor`: sole CharacterController Move authority, gravity/grounding, scaled-delta substeps and actual displacement sampling.
- `PlayerAnimationDriver`: consumes actual horizontal speed and applies the WorldClock multiplier to Animator playback.
- `PlayerController`: reads `WorldBootstrap.Session` pause/scale, computes player simulation delta from unscaled frame delta, and orchestrates input → math → motor → animation.
- Pause freezes player position, gravity, turning, collision advancement and Animator playback.
- `2x/4x/10x` scales player behavior and animation playback.
- `TemporaryPlayerFollowCamera`: fixed world offset, original rotation/FOV, no input/rotation/zoom/mode logic.
- Debug UI actions do not inject Move/Sprint.
- `RuntimeScenePolicy` permits only exact responsibility/path combinations.

## Tests Actually Executed

| Suite | Result | Evidence |
| --- | --- | --- |
| Full EditMode | 146 total, 120 passed, 0 failed, 26 ignored | `logs/player-controller-time-revision-final-editmode.xml` |
| Full PlayMode | 19 total, 18 passed, 0 failed, 1 Explicit graphics capture | `logs/player-controller-time-revision-final-playmode.xml` |
| Targeted WorldClock-driven player | 1 passed, 0 failed | `logs/player-controller-time-revision-playmode.xml` |
| Explicit graphics runtime capture | 1 passed, 0 failed; 33 unique frames | `logs/player-controller-time-revision-runtime-capture.xml` |
| Village Validator | PASS, 0 errors | `VILLAGE_VALIDATION_REPORT.md`, `logs/player-controller-time-revision-final-validator.log` |
| OpenSpec strict validation | Change valid; all strict 8 passed / 0 failed | `OPENSPEC_VALIDATION.txt` |

The previous 26 ignored EditMode cases are unchanged and audited in `IGNORED_TESTS.md`. The explicit PlayMode evidence capture is intentionally separate because it requires a graphics device and writes files.

## Runtime Measurements

- Pause: player position and Animator playback frozen.
- `CurrentSimulationTimeScale`: `0` while paused, `1/2/4/10` when running.
- Same real-time distance: `1x=0.3685 m`, `2x=0.8939 m`, `4x=1.9458 m`, `10x=5.1023 m`.
- Walk maximum actual speed: `2.1074 m/s`.
- Run maximum actual speed: `4.8096 m/s`.
- Final stopped speed: `0.0000 m/s`.
- Animator Speed samples match actual movement speed.
- 33/33 captured frames have unique SHA-256 values.
- Actual movement frames: `runtime-frames/`.
- Animated sequence: `player-walk-run-stop.gif`.
- Static animation/facing evidence: `screenshots/`.
- Per-frame positions/camera/hashes: `runtime-frames/FRAME_MANIFEST.tsv`.

## Scene and Resource Integrity

- Unique Player, MainCamera, EventSystem, WorldBootstrap, DayNightCycle and Debug UI verified.
- PlayerController has a scene override to the unique `Village/WorldRuntime` WorldBootstrap.
- Village GUID and Build Settings unchanged.
- `.meta` audit: no duplicate GUID groups or missing metadata.
- No `Packages/` or `ProjectSettings/` diff.
- No formal Specs or historical archive diff.
- No unrelated Character Pack formats or other characters imported.
- Staged paths: 0; no commit/push/Archive.

## Final Manual Acceptance and Remaining Limits

The user completed the full Play Mode acceptance on 2026-12-14 and explicitly reported: **“全部验收通过”**. `FINAL_ACCEPTANCE.md` and `MANUAL_ACCEPTANCE.md` are authoritative.

Confirmed by the user:

- Both bridges in both directions.
- Ground, paths, slopes, steps, terrain seams, buildings, trees, props, water, cliffs and SafetyBoundary.
- Six functional areas and all 17 anchors.
- Walk/run/turn/stop and animation feel.
- Pause and `1x/2x/4x/10x` scale-driven player behavior.
- Scene reload, cleanup and tree/building occlusion fade.

Remaining limits:

- FPS, Draw Call, CPU/GPU frame time and NavMesh/NPC navigation remain unverified.
- `TemporaryPlayerFollowCamera` is intentionally not the formal Camera System and must be replaced by the approved Camera Change.
- The existing Windows Development build predates the final scene and cannot be used as final build evidence.

## Next Gate

The Player Controller itself has no remaining implementation or manual acceptance blocker. Archive and local Git staging/commit are authorized separately by the user. Any stale documentation found before commit must be corrected rather than hidden.