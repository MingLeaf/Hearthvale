# Player Controller Test Results

> 最终结果见 [速度实测](GAIT.md)、[树冠遮挡记录](OCCLUSION_FADE.md)、[最终地图边界记录](MAP_BOUNDARY_COVER_FIX.md) 与 [最终人工验收](FINAL_ACCEPTANCE.md)。2026-12-14：EditMode 120 通过、26 忽略；PlayMode 19 项中 18 通过、0 失败、1 项显式采集跳过；用户确认全部人工验收通过。下方数据及图像来自此前版本。

- Date: 2026-12-13 (Asia/Shanghai)
- Unity: `2022.3.62f3c1`
- Scene: `Assets/_Project/Scenes/Village.unity`
- Scene GUID: `48d50c9e36743b5478872439d8aacf31`
- Time contract: WorldClock pause/scale drives player movement, gravity, turning, collision advancement and Animator playback.

## Latest Riverbank Collision Fix

- Date: 2026-12-14 (Asia/Shanghai)
- Scene SHA-256: `601FBD8064C84A0F4DE9EF35E77CDDE4F9C952E99DC0E029DE036E7D14E8B8E2`
- EditMode: 146 total, 120 passed, 0 failed, 26 ignored.
- PlayMode: 19 total, 18 passed, 0 failed, 1 skipped (explicit graphics capture).
- Targeted PlayMode `CharacterControllerCannotCrossRebuiltRiverBankAtFormerEntryGaps`: PASS.
- Targeted PlayMode occlusion fade tests: 2/2 PASS, including formal Village canopy-only occlusion without a trunk hit.
- Targeted EditMode final manual SafetyBoundary geometry and closure: 3/3 PASS.
- Evidence: `RIVERBANK_COLLISION_FIX.md`, `OCCLUSION_FADE.md`, `MAP_BOUNDARY_COVER_FIX.md`.

## Final Full EditMode

- Result: PASS
- Total: 142
- Passed: 116
- Failed: 0
- Ignored: 26
- Duration: 4.775 s
- Structured result: `logs/player-controller-time-revision-final-editmode.xml`
- Log: `logs/player-controller-time-revision-final-editmode.log`
- XML SHA-256: `6206E4A477283297E7B9973DF5D4E45667AE4F48891C03A0BF46038C1D6F843F`

The existing 26 ignored tests remain unchanged and audited in `IGNORED_TESTS.md`.

## Final Full PlayMode

- Result: PASS
- Total: 15
- Passed: 14
- Failed: 0
- Skipped: 1 (explicit graphics evidence capture, not part of default acceptance)
- Duration: 9.685 s
- Structured result: `logs/player-controller-time-revision-final-playmode.xml`
- Log: `logs/player-controller-time-revision-final-playmode.log`
- XML SHA-256: `31EFB2ACCC154ABC4C03CAF590B5C8EBA78EEA21796D25647BAED5CF762B7B59`

Covered behavior includes:

- Formal Village load/render/unload and World Runtime regression.
- Unique player initialization, spawn grounding and camera target.
- Camera-relative walking and actual-speed animation.
- Walk/sprint intent speeds.
- Control disable with held keys and fresh restored intent.
- Representative CharacterController blocker.
- Debug UI button invocation without injecting player movement.
- Scene reload creating exactly one Player/InputReader/temporary camera.
- WorldClock Pause freeze and `1x/2x/4x/10x` player behavior.

## Targeted WorldClock-Driven Player Test

- Test: `WorldClockPauseAndScaleDrivePlayerMovementAndAnimation`
- Result: PASS
- Structured result: `logs/player-controller-time-revision-playmode.xml`
- XML SHA-256: `D77FF191DBF9327FF2CD89E69884DEAC7F9AB43208CDE9503A09BD575D1BE1DB`
- Pause: player position and Animator playback remain frozen.
- `CurrentSimulationTimeScale`: `0` while paused; `1/2/4/10` while running.
- Measured horizontal distance over the same real-time window:
  - `1x`: 0.3685 m
  - `2x`: 0.8939 m
  - `4x`: 1.9458 m
  - `10x`: 5.1023 m

## Explicit Graphics Runtime Capture

- Test: `Hearthvale.Tests.PlayMode.PlayerRuntimeEvidenceCaptureTests.CaptureAutomatedWalkRunAndStopFrames`
- Result: PASS
- Graphics device initialized.
- Structured result: `logs/player-controller-time-revision-runtime-capture.xml`
- XML SHA-256: `1CDA6CC12C3E9B2D4E7D36B8FB58EE267199A80A7CF3D86FA0F3BC37FCAC5572`
- Captured frames: 33 PNG at `640x360`
- Sequence: Idle -> Walk -> Run -> Stop
- Unique frame hashes: 33 / 33
- Walk maximum actual speed: 2.1074 m/s
- Run maximum actual speed: 4.8096 m/s
- Final Stop actual speed: 0.0000 m/s
- Animator Speed matched actual movement samples.
- GIF: `player-walk-run-stop.gif`
- Frame evidence: `runtime-frames/FRAME_MANIFEST.tsv`, `runtime-frames/frame-*.png`

## Village Validator

- Result: PASS, 0 errors
- Transforms: 2060
- Renderers: 1176
- Distinct Materials: 13
- Distinct Textures: 2
- Distinct Meshes: 1175
- Colliders: 735 (734 previous project proxies plus one Player CharacterController)
- Spatial anchors: 17
- Safety-boundary Colliders: 4
- Report: `VILLAGE_VALIDATION_REPORT.md`
- Log: `logs/player-controller-time-revision-final-validator.log`
- Log SHA-256: `1C3E68D9666A93B6C011931652F8824D2627E223BE9CBA4FAB4DBAE1191EC7A2`

## Visual Evidence

- `screenshots/player-idle-follow.png`
- `screenshots/player-walk-state.png`
- `screenshots/player-run-state.png`
- `screenshots/player-front-footing.png`
- `PLAYER_SCREENSHOT_MANIFEST.tsv`

## Failure Classification

- Environment-only messages: LicensingClient signature/protocol/access-token messages during batch startup. They did not affect test discovery, results or exit-code success.
- Runtime test failures: none in final EditMode, full PlayMode or targeted time test.
- Validator errors: none.
- `dotnet build Hearthvale.Presentation.csproj --no-restore`: PASS, 0 errors.
- `dotnet build Hearthvale.ProjectFoundation.PlayModeTests.csproj --no-restore`: PASS, 0 errors.