# Verification Report

## Status

`phase1-village-scene-replacement` Apply verification is complete. All 44 tracked Tasks are satisfied. The user explicitly authorized Archive and push on 2026-12-13 after confirming the corrected Tavern wall-lantern placement in Unity.

## Final Verification

| Check | Actual result | Evidence |
| --- | --- | --- |
| Unity compilation and formal scene load | PASS; interactive Unity `2022.3.62f3c1` run loaded the formal scene and executed the full suites | `TEST_RESULTS.md`; user-confirmed Test Runner run |
| Full EditMode suite | 98 passed, 0 failed, 26 ignored, 4.449 s | `Logs/tavern-lantern-wall-placement-final-editmode.xml`; `TEST_RESULTS.md` |
| Full PlayMode suite | 7 passed, 0 failed, 2.071 s | `Logs/tavern-lantern-wall-placement-final-playmode.xml`; `TEST_RESULTS.md` |
| Village Validator | PASS, 0 errors; 2023 Transforms, 1175 Renderers, 2 Materials, 1 Texture, 1175 Meshes, 734 Colliders, 17 anchors, 4 safety-boundary Colliders | `VILLAGE_VALIDATION_REPORT.md`; `Logs/tavern-lantern-wall-placement-final-validator.log` |
| Static collision / Spawn / anchors | PASS; 734 project proxies, authored Colliders disabled, closed four-segment boundary | `COLLISION_VALIDATION_REPORT.md`; `COLLISION_ANCHOR_MEASUREMENTS.tsv` |
| Builder replacement refusal | PASS; scene signature and disk SHA-256 unchanged | `VillageArtToolingTests` in the full EditMode suite |
| Runtime and UI automation | PASS | full PlayMode suite and targeted Runtime evidence |
| Manual Runtime UI interaction | PASS; Pause/Resume, `1x/2x/4x/10x`, four Preview states and Exit Preview accepted | `SCREENSHOT_MANIFEST.md`; `RUNTIME_EVIDENCE.md`; direct user acceptance |
| Night local lights and wall placement | PASS; user confirmed Bonfire visible and Tavern lantern wall-mounted with its local light aligned; model `(9.549, 2.020, -12.170)`, light `(9.549, 2.720, -12.170)` | `RUNTIME_EVIDENCE.md`; `WorldRuntimeSceneIntegrityTests`; direct user acceptance 2026-12-13 |
| Formal Game View evidence | PASS; overview, temporary near-ground view, six areas, five lighting states and Runtime UI captured | `SCREENSHOT_MANIFEST.md`; `screenshots/` |
| Formal Scene View evidence | PASS; region footprints, safety boundary, Collider proxies and 17 anchors captured from actual Scene View | `SCENEVIEW_MANIFEST.md`; `sceneviews/` |
| Project reopen | PASS; user confirmed final Unity reopen check and Console/reference result | `PROJECT_REOPEN.md` |
| Resource authorization and Git scope | PASS; restricted OccaSoftware root stays ignored, 244 files / 21,206,814 bytes, maximum 18,198,316 bytes, no tracked package files, no LFS, no staged paths, no `Packages/` or `ProjectSettings/` change | `GIT_AUDIT.md`; `RESOURCE_GIT_AUDIT.md` |

## Evidence Method Note

The final full suites were executed through Unity's batch Test Runner with XML/log evidence. The user separately completed the required interactive Unity visual check. Per explicit user instruction, 8.4 screenshots were waived and are not represented as evidence.

## Known Constraints

- Static Collider, support and clearance checks do not prove CharacterController movement, AI Navigation, NavMesh baking or NPC pathfinding.
- No Player Controller, camera system, NPC, NavMesh or AI Navigation is implemented by this Change.
- Draw Call, FPS and GPU Frame Time are not measured.
- The tracked historical `docs/evidence/phase1-village-art-integration/VILLAGE_VALIDATION_REPORT.md` was overwritten by an earlier Validator run before the report path was corrected. It is excluded from this Change's commit scope and remains an unrelated dirty file.
- No new 8.4 screenshots were generated per the user's explicit instruction.

## Gate

All 44 tracked Apply tasks are complete. Archive and push were explicitly authorized by the user on 2026-12-13.
