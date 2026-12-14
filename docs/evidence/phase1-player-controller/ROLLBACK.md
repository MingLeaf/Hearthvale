# phase1-player-controller Rollback

This document describes the rollback boundary for the approved Apply only. Do not execute rollback unless the user explicitly requests it.

## Recovery inputs

- Scene backup: `backup/Village.pre-player-controller.unity.txt`
- Scene metadata backup: `backup/Village.pre-player-controller.unity.meta.txt`
- Baseline: `BASELINE.md`
- Protected hashes: `PROTECTED_BASELINE.sha256.tsv`

Restore backups only after checking that their SHA-256 values still match the baseline.

## Removal order

1. Disable and remove the `TemporaryPlayerFollowCamera` component from `Village/Camera/VillageCamera`.
2. Remove the single `Village/Player` Prefab instance from the formal Village.
3. Restore `RuntimeScenePolicy` allowlist entries and related tests.
4. Remove the player Input Action asset, movement config, Player scripts, tests, materials, Animator Controller, and Player Prefab added by this Change.
5. Remove the approved Quaternius `Worker_Male.fbx`, `License.txt`, and generated aliases under `Assets/ThirdParty/Quaternius/UltimateAnimatedCharacterPack/`.
6. Restore `Assets/_Project/Scenes/Village.unity` and `.meta` from the backups if the scene cannot be cleanly reduced.
7. Restore any local collision-proxy change proven necessary during acceptance, using the recorded before/after bounds and paths.
8. Re-run Unity compilation, full EditMode/PlayMode suites, Village Validator, scene identity checks, and OpenSpec strict validation.

## Preserve

- Formal Village GUID and Build Settings.
- World Runtime hierarchy and contracts.
- 734 pre-Change collision proxies unless a documented local repair is specifically rolled back.
- The unrelated dirty file `docs/evidence/phase1-village-art-integration/VILLAGE_VALIDATION_REPORT.md`.
- All OccaSoftware source assets and historical archives.