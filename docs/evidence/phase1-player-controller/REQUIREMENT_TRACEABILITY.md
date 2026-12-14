# Requirement Traceability

> 最终结果：EditMode 146 total / 120 passed / 0 failed / 26 ignored；PlayMode 19 total / 18 passed / 0 failed / 1 Explicit。用户于 2026-12-14 确认全部人工验收通过；历史中间结果保留在相应日志与变更记录中。

| Requirement | Status | Evidence |
| --- | --- | --- |
| Player character is an approved and grounded resident | PASS (automated + user manual) | `RESOURCE_IMPORT.md`, `ASSET_MEASUREMENTS.json`, `screenshots/player-front-footing.png`, `PlayerAssetContractTests`, `PlayerSceneIntegrityTests` |
| Gameplay input provides movement and sprint | PASS | `Assets/_Project/Input/HearthvaleGameplay.inputactions`, `GameplayInputContainsOnlyMoveAndSprint`, `ActualMovementFollowsCameraBasisAndDrivesAnimationFromDisplacement`, `SprintControlDisableAndHeldKeyRestoreAreDeterministic` |
| Player control authority can be disabled and restored safely | PASS | `SprintControlDisableAndHeldKeyRestoreAreDeterministic`, `SceneReloadCreatesExactlyOneCleanPlayer` |
| Camera-relative movement is normalized and bounded | PASS | `PlayerLocomotionMathTests`, `ActualMovementFollowsCameraBasisAndDrivesAnimationFromDisplacement` |
| Walk and sprint use calibrated acceleration and turning | PASS (automated + user manual) | `CALIBRATION.md`, `PlayerLocomotionMathTests`, PlayMode tests, `runtime-frames/FRAME_MANIFEST.tsv` |
| CharacterController provides gravity, grounding, and collision-aware traversal | PASS (automated + user manual) | `FormalPlayerInitializesAtSpawnAndRemainsGrounded`, `CharacterControllerCannotPassThroughARepresentativeBlocker`, `MANUAL_ACCEPTANCE.md` |
| Locomotion animation follows actual movement | PASS (automated + user manual) | `PlayerAssetContractTests`, `PlayerControllerPlayModeTests`, `runtime-frames/FRAME_MANIFEST.tsv`, `player-walk-run-stop.gif`, `screenshots/player-*-state.png` |
| Player lifecycle is bound to PlayerSpawn and scene reload | PASS | `FormalPlayerInitializesAtSpawnAndRemainsGrounded`, `SceneReloadCreatesExactlyOneCleanPlayer`, `PlayerSceneIntegrityTests` |
| Player simulation follows authoritative WorldClock | PASS | `WorldClockPauseAndScaleDrivePlayerMovementAndAnimation`, `TEST_RESULTS.md`, `logs/player-controller-time-revision-playmode.xml` |
| Time-contract supersession is explicitly approved | PASS | APPROVAL.md supersession record; MANUAL_ACCEPTANCE.md; FINAL_ACCEPTANCE.md; GAIT.md |
| Real traversal acceptance validates the formal village | **PASS** | `MANUAL_ACCEPTANCE.md`, `FINAL_ACCEPTANCE.md`; user confirmed bridges, areas, anchors, water/cliffs/boundaries and animation |
| Automated verification preserves existing regression coverage | PASS | `TEST_RESULTS.md`, `IGNORED_TESTS.md`, full EditMode/PlayMode XML and logs |
| Village: Lighting and camera frame the formal village | PASS for automated scene/policy | `PlayerSceneIntegrityTests`, `VillageSmokeTests`, `VILLAGE_VALIDATION_REPORT.md`, `TemporaryPlayerFollowCamera` tests |
| Temporary camera fades mapped scene occluders | PASS for automated PlayMode | `PlayerOcclusionFadePlayModeTests`, `OCCLUSION_FADE.md`, occlusion-fade before/after screenshots |
| Tree canopy fades without trunk collider | PASS for automated PlayMode | `CameraRaycastFadesVisualTreeCanopyWithoutPhysicsCollider`, `FormalVillageCanopyFadesWhenRayMissesTrunkCollider` |
| All four boundaries cover mountain bodies | PASS for automated EditMode | `SafetyBoundaryMatchesApprovedManualMountainCover`, `MAP_BOUNDARY_COVER_FIX.md` |
| Village: Scene contains no deferred gameplay systems | PASS for exact allowlist | `RuntimeScenePolicyTests`, `PlayerSceneIntegrityTests`, `VillageArtValidatorRuntimePolicyTests`, Village Validator |