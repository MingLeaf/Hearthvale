# Player Controller Evidence Index

> 最终结果：EditMode 146 total / 120 passed / 0 failed / 26 ignored；PlayMode 19 total / 18 passed / 0 failed / 1 Explicit。用户于 2026-12-14 确认全部人工验收通过。

## Baseline and Approval

- `APPROVAL.md`: user approval and prohibited actions.
- `BASELINE.md`: Git, Unity, scene, third-party and target-path baseline.
- `BASELINE_GIT_STATUS.txt`: pre-Apply status snapshot.
- `PROTECTED_BASELINE.sha256.tsv`: protected file hashes.
- `ROLLBACK.md`: rollback boundary and order.
- `backup/Village.pre-player-controller.unity.txt`
- `backup/Village.pre-player-controller.unity.meta.txt`

## Resource and Asset Measurement

- `RESOURCE_IMPORT.md`: CC0 source, imported whitelist, hashes and Git strategy.
- `ASSET_MEASUREMENTS.json`: machine-readable Avatar, Bounds, materials and movement values.
- `CALIBRATION.md`: measured character/controller/animation configuration.
- `PLAYER_SCREENSHOT_MANIFEST.tsv`: sampled visual evidence metadata.
- `screenshots/`: Idle, Walk, Run and front/footing renders.

## Automated Verification

- `TEST_RESULTS.md`: full test results and failure classification.
- `IGNORED_TESTS.md`: baseline ignored-test audit.
- `logs/`: EditMode XML/log, PlayMode XML/log, capture XML/log, validator log, install and evidence logs.
- `OPENSPEC_VALIDATION.txt`: final strict Change and all-project validation output.
- `runtime-frames/FRAME_MANIFEST.tsv`: 33-frame actual Play Mode movement/animation measurements.
- `runtime-frames/frame-000.png` … `frame-032.png`: actual graphics-enabled Play Mode frames.
- `player-walk-run-stop.gif`: 33-frame animated runtime sequence.
- `VILLAGE_VALIDATION_REPORT.md`: final static Validator report captured before restoring historical evidence files.

## Requirements and Manual Acceptance

- `REQUIREMENT_TRACEABILITY.md`: Requirement → evidence mapping.
- `RUNTIME_EVIDENCE.md`: runtime visual/frame evidence description.
- `MANUAL_ACCEPTANCE.md`: user Play Mode traversal and animation acceptance script.
- `VERIFICATION_REPORT.md`: final implementation, test, acceptance and limitation summary.
- `IMPLEMENTATION_CHECKPOINT.md`: final closure checkpoint for the approved time revision and collision repairs.
- `COLLISION_MANUAL_FIX.md`: historical manual house-collider and riverbank repair guide; fully covered by final acceptance.
- `GIT_AUDIT.md`: final scope/GUID/meta/Git audit.

## Status Rule

The user completed and recorded manual acceptance in `MANUAL_ACCEPTANCE.md`; `FINAL_ACCEPTANCE.md` is authoritative. The Change is complete and archived; automation remains complementary evidence, not a substitute for the recorded user acceptance.