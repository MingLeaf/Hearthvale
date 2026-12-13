# Git Audit

## Current Scope

- Initial audit date: 2026-12-11; final scope re-audit: 2026-12-12 (Asia/Shanghai).
- Git HEAD: `816cb580b03eba700c841f6eda7dcd1050334083`.
- Staged files: none.
- No git add, commit or push was performed by this Change implementation.
- The worktree contains pre-existing user changes and this Change's uncommitted implementation. This report does not claim a clean public commit range.

## Final Scope Re-Audit (2026-12-12)

| Check | Actual result |
| --- | --- |
| Git HEAD | `816cb580b03eba700c841f6eda7dcd1050334083` |
| Staged paths | 0 |
| Git LFS tracked paths | 0 |
| Tracked files under restricted OccaSoftware root | 0 |
| Restricted package files / bytes / maximum file | 244 / 21,206,814 / 18,198,316 |
| Restricted package `.meta` files | 126 |
| Exact ignored source FBX and Demo Scene | Confirmed by `.gitignore` line 85 |
| `Packages/` and `ProjectSettings/` changes | 0 |
| Git add / commit / push performed | No |

- The generated replacement validation report now belongs at `docs/evidence/phase1-village-scene-replacement/VILLAGE_VALIDATION_REPORT.md`; the copied current PASS report SHA-256 is `2CF51B9122D62253330F374BBE8F4452B4E86FE75B31A3D11255B68049CDD07C`.
- The tracked historical `docs/evidence/phase1-village-art-integration/VILLAGE_VALIDATION_REPORT.md` was overwritten by an earlier Validator run before the report path was corrected. It is not part of the intended public change scope and must be restored to its Git HEAD content before any future `git add` unless the user explicitly approves retaining the replacement report there. No destructive restore was attempted in this Apply.

## Restricted Asset Policy

- Package: OccaSoftware Low Poly Fantasy Village Environment `0.1.0`, `com.occasoftware.low-poly-fantasy-village`.
- License basis: Standard Unity Asset Store EULA, Extension Asset; free acquisition is not treated as CC0 or public redistribution permission.
- Restricted root: `Assets/ThirdParty/OccaSoftware/LowPolyFantasyVillage/` is ignored by `.gitignore` line 85.
- Ignored package metadata: `.gitignore` line 86 ignores the package root `.meta`.
- The 244-file / 21,206,814-byte imported footprint is retained locally, not staged or committed.
- `git ls-files 'Assets/ThirdParty/OccaSoftware/LowPolyFantasyVillage/**'` returned no entries.
- `git check-ignore` confirmed the source FBX path is excluded by the exact package-root rule.
- No Git LFS configuration was added and no `.gitattributes` LFS rule exists.
- Local import steps are recorded in `LOCAL_IMPORT_REHEARSAL.md`, `RESOURCE_MIGRATION.md`, `docs/LOCAL_THIRD_PARTY_IMPORT.md` and `docs/THIRD_PARTY_ASSETS.md`.

## Baseline Files

- `ProjectSettings/ProjectVersion.txt`: Unity `2022.3.62f3c1 (1623fc0bbb97)`.
- `Packages/manifest.json`: URP `14.0.12`, Input System `1.14.2`.
- `ProjectSettings/EditorBuildSettings.asset`: only `Assets/_Project/Scenes/Village.unity`, enabled, GUID `48d50c9e36743b5478872439d8aacf31`.
- `Packages/` and `ProjectSettings/` do not appear in `git diff --name-only` for this Change.
- Author Demo Scene and FBX are inside the ignored restricted package root and have no staged/tracked change from this Change.

## Changed Tracked Paths Currently Visible

- `.gitignore`
- `Assets/_Project/Editor/Hearthvale.ProjectFoundation.Editor.asmdef`
- `Assets/_Project/Editor/VillageArt/VillageArtVillageBuilder.cs`
- `Assets/_Project/Editor/VillageArt/VillageArtVillageValidator.cs`
- `Assets/_Project/Scenes/Village.unity`
- `Assets/_Project/Tests/EditMode/GreyboxMaterialTests.cs`
- `Assets/_Project/Tests/EditMode/Hearthvale.ProjectFoundation.EditModeTests.asmdef`
- `Assets/_Project/Tests/EditMode/VillageArtToolingTests.cs`
- `Assets/_Project/Tests/EditMode/VillageLayoutTests.cs`
- `Assets/_Project/Tests/PlayMode/Hearthvale.ProjectFoundation.PlayModeTests.asmdef`
- `Assets/_Project/Tests/PlayMode/VillageSmokeTests.cs`
- `README.md`
- `docs/DECISIONS.md`
- `docs/ROADMAP.md`
- `docs/TDD.md`
- `docs/THIRD_PARTY_ASSETS.md`
- `docs/evidence/phase1-village-art-integration/BUILD_EVIDENCE.md`
- `docs/evidence/phase1-village-art-integration/VILLAGE_VALIDATION_REPORT.md`
- `openspec/specs/village-greybox/spec.md`
- `openspec/specs/village-presentation/spec.md`
- Deleted active copies under `openspec/changes/phase1-world-runtime/` correspond to the separately archived prior Change. This Change did not archive or mix archives.

## Untracked Project-Owned and Evidence Paths

- Runtime/config/editor/tests additions under `Assets/_Project/`.
- Required TextMeshPro Essential Resources under `Assets/TextMesh Pro/`, added by the Runtime UI dependency.
- This Change's OpenSpec planning and evidence directories.
- Evidence from the separately archived `phase1-world-runtime` and `phase1-engineering-regression-guards` Changes.

## Final Requirement

Before eventual Git inclusion, review the exact project-owned file list, keep the restricted OccaSoftware root ignored, and repeat staged/tracked checks. No restricted raw asset or asset-data derivative may be added without clear redistribution authority. LFS remains disabled unless separately approved.
