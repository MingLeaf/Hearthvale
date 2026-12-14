# phase1-player-controller Apply Baseline

## Git and scope

- HEAD: `dc6fd14c63b066de548caa050c59b04db9a4103c`
- Branch status: see `BASELINE_GIT_STATUS.txt`.
- Known unrelated dirty file: `docs/evidence/phase1-village-art-integration/VILLAGE_VALIDATION_REPORT.md`. It is explicitly preserved and excluded.
- New planning/evidence paths are the only other expected pre-Apply additions.
- Staged Git paths: none.

## Previous Change

- `phase1-village-scene-replacement` archive: `openspec/changes/archive/2026-12-13-phase1-village-scene-replacement/`.
- Tasks: 44 checked, 0 unchecked.
- Verification baseline: EditMode 98 passed / 0 failed / 26 ignored; PlayMode 7 passed / 0 failed; Village Validator PASS; user manual acceptance PASS.

## Technical baseline

| Item | Value |
| --- | --- |
| Unity | 2022.3.62f3c1 (1623fc0bbb97) |
| URP | 14.0.12 |
| Input System | 1.14.2 |
| Village Scene | `Assets/_Project/Scenes/Village.unity` |
| Village GUID | `48d50c9e36743b5478872439d8aacf31` |
| Build Settings | Village is the first and only enabled build scene |
| PlayerSpawn | `Village/Spawn/PlayerSpawn` at `(0.5073166, 0.09123707, -43.26021)` |
| World Runtime | `Village/WorldRuntime` with one WorldBootstrap/DayNightCycle |
| Camera | `Village/Camera/VillageCamera` only main camera |
| EventSystem | `Village/EventSystem` with InputSystemUIInputModule |

## Scene backup

| File | SHA-256 |
| --- | --- |
| `Assets/_Project/Scenes/Village.unity` | `83E5467D24CFC2A7576DB4CDFC1289BD847497E0C35EB23EDB682F2F893C6383` |
| `Assets/_Project/Scenes/Village.unity.meta` | `7F1896D4AB6ACEEAF446B1BAD2B1EC3071B731314079CE42D0E7AB5CB891D511` |
| `backup/Village.pre-player-controller.unity.txt` | matches source |
| `backup/Village.pre-player-controller.unity.meta.txt` | matches source |

## Character source

| Item | Value |
| --- | --- |
| ZIP | `download/Ultimate Animated Character Pack.zip` |
| ZIP bytes | 76,506,651 |
| ZIP SHA-256 | `A110049B6ADE0EDC5E155F76ED720126097E8CB834FF8AE44E2085D0A845E3D6` |
| `FBX/Worker_Male.fbx` bytes | 2,259,980 |
| `FBX/Worker_Male.fbx` SHA-256 | `66319EBF1151FFADA21B43F59896B962133F823BB9F4DFF647DBD1A644DB6A34` |
| `License.txt` bytes | 364 |
| `License.txt` SHA-256 | `83D8959F9FC56353ED571FBE2DC52E4BCD64508E2399501CD45AC2CE3DF0BF8C` |
| License | CC0 1.0 Universal |

## Target existence before Apply

- `Assets/ThirdParty/Quaternius/UltimateAnimatedCharacterPack`: absent
- `Assets/_Project/Input/HearthvaleGameplay.inputactions`: absent
- `Assets/_Project/Configs/PlayerMovementConfig.asset`: absent
- `Assets/_Project/Scripts/Presentation/Player`: absent
- `Assets/_Project/Prefabs/Player/Player.prefab`: absent
- `Assets/_Project/Materials/Player`: absent
- `Assets/_Project/Animations/Player/PlayerLocomotion.controller`: absent

## Protected scope

- Do not modify `Packages/` or `ProjectSettings/`.
- Do not modify OccaSoftware source assets or any third-party source FBX aside from adding the approved Quaternius whitelist.
- Do not modify formal Specs or historical archive.
- Preserve the unrelated dirty validation report unchanged.