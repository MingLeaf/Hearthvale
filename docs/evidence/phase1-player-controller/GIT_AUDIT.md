# Git and Change Scope Audit

- Date: 2026-12-13 (Asia/Shanghai)
- HEAD: `dc6fd14c63b066de548caa050c59b04db9a4103c`
- Branch: `main...origin/main`
- Staged paths: 0
- `git add`, commit, push: not executed
- Archive: not executed

## Protected Scope

- `Packages` / `ProjectSettings` diff: none
- Formal Specs / historical archive diff: none
- No `.gitattributes` or Git LFS change was made by this Change.
- Existing unrelated dirty file hash remains `2CF51B9122D62253330F374BBE8F4452B4E86FE75B31A3D11255B68049CDD07C`: unchanged.

## Scene Identity

- Scene: `Assets/_Project/Scenes/Village.unity`
- GUID: `48d50c9e36743b5478872439d8aacf31`
- Build Settings path/GUID: unchanged
- Current scene SHA-256: `0D5D2EA2FC5E058ABD9E567A91A3BBBD348508F9A0C27B217CA6D9EA9EC5F046`
- Player path: `Village/Player`
- PlayerController worldRuntime override: `Village/WorldRuntime`
- Temporary camera path: `Village/Camera/VillageCamera`

## Metadata Audit

- `.meta` files scanned: 451
- Duplicate GUID groups: 0
- Assets/folders missing `.meta`: 0

## Imported Character Scope

| File | Bytes | SHA-256 |
| --- | ---: | --- |
| `Models/Worker_Male.fbx` | 2,259,980 | `66319EBF1151FFADA21B43F59896B962133F823BB9F4DFF647DBD1A644DB6A34` |
| `License.txt` | 364 | `83D8959F9FC56353ED571FBE2DC52E4BCD64508E2399501CD45AC2CE3DF0BF8C` |

Only Worker_Male, License and required `.meta` are imported from the character archive. No Blend, OBJ, glTF, Preview or other character exists under the target root.

## Large Files

- Maximum imported source file: 2,259,980 bytes.
- Maximum evidence media file: `player-walk-run-stop.gif`, approximately 1.35 MB.
- No new file exceeds the 100 MiB review threshold.

## Diff Formatting Note

`git diff --check` reports normal LF/CRLF conversion warnings and Unity YAML empty serialized-field trailing whitespace. No gameplay/config/test logic depends on those YAML spaces, and the generated scene is retained in Unity-authored form.

## Final Status Snapshot

The full porcelain directory/file list is saved in `GIT_STATUS_FINAL.txt`. Expected tracked modifications are the approved Player scripts/assets/tests, Village scene, RuntimeScenePolicy/Validator adaptation, README and governance/evidence docs. The only unrelated dirty file is the pre-existing `docs/evidence/phase1-village-art-integration/VILLAGE_VALIDATION_REPORT.md`.