# Player Character Resource Import

- Change: `phase1-player-controller`
- Date: 2026-12-13 (Asia/Shanghai)
- Source archive: `download/Ultimate Animated Character Pack.zip`
- Archive bytes: 76,506,651
- Archive SHA-256: `A110049B6ADE0EDC5E155F76ED720126097E8CB834FF8AE44E2085D0A845E3D6`
- License: CC0 1.0 Universal

## Imported Files

| Path | Bytes | SHA-256 |
| --- | ---: | --- |
| `Assets/ThirdParty/Quaternius/UltimateAnimatedCharacterPack/License.txt` | 364 | `83D8959F9FC56353ED571FBE2DC52E4BCD64508E2399501CD45AC2CE3DF0BF8C` |
| `Assets/ThirdParty/Quaternius/UltimateAnimatedCharacterPack/Models/Worker_Male.fbx` | 2,259,980 | `66319EBF1151FFADA21B43F59896B962133F823BB9F4DFF647DBD1A644DB6A34` |

Only these two source files and required Unity `.meta` files were imported from the archive. Blend, OBJ, glTF, Preview and the other 51 characters are absent.

## Unity Import Settings

- Animation type: Generic
- Avatar setup: Create From This Model
- Avatar: `Worker_MaleAvatar`, valid, non-human
- Source clips: 17
- Material import: disabled; project-owned URP Lit materials are assigned in the Player Prefab
- Required clip loop: Idle, Walk, Run
- Apply Root Motion: off

Project-owned loop clips are generated under `Assets/_Project/Animations/Player/` and used by the Animator Controller. The source FBX is not modified.

## Build and Git Strategy

- No Git LFS.
- The downloaded ZIP stays ignored under `/download/`.
- CC0 source files may be tracked; unrelated restricted third-party assets remain local-only.
- No project package or ProjectSettings change was made for this import.