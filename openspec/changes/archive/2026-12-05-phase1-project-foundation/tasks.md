# Tasks

## 1. Preflight and Safety

- [x] 1.1 Record the approved baseline and changed-file allowlist; verify `ProjectSettings/ProjectVersion.txt` is exactly `2022.3.62f3c1`, `git status --short --branch` is understood, and unrelated dirty files are absent before editing.
- [x] 1.2 Save any in-progress Editor work, close the running Unity Editor, and record the pre-change package/settings hashes or recoverable diffs; verify no Unity process is importing, compiling, or in Play Mode for this project before package edits.
- [x] 1.3 Check whether any file under project-root download/ is already tracked; if tracked files exist, stop and report them without deletion or history changes. Otherwise add /download/ to .gitignore and verify the existing art archives are ignored and absent from git status without extracting or modifying them.

## 2. URP Dependency and Render Configuration

- [x] 2.1 Add `com.unity.render-pipelines.universal` at `14.0.12` to `Packages/manifest.json`, reopen Unity once, and verify Package Manager resolves it, `Packages/packages-lock.json` records the approved version, no compile errors appear, and UGUI/TextMeshPro/Test Framework remain available while deferred packages remain absent.
- [x] 2.2 Create `Hearthvale-URP.asset` and `Hearthvale-URP-Renderer.asset` through the Unity Editor with a standard Universal Renderer in Forward mode; verify both assets import cleanly, have valid `.meta` files, and expose no custom renderer feature.
- [x] 2.3 Assign the URP asset in Graphics Settings and as the render-pipeline override for every Quality level; verify each reference resolves to the same valid URP asset and no Built-in pipeline fallback remains.
- [x] 2.4 Create the initial EditMode `ProjectFoundationSettingsTests` for engine version, URP package presence, renderer validity, Graphics/Quality assignments, and Force Text/Visible Meta Files; run the test in Unity Test Runner and record the actual pass/fail output.

## 3. Input System Migration

- [x] 3.1 Add `com.unity.inputsystem` at `1.14.2` to `Packages/manifest.json`, reopen Unity once, and verify the lock file records the approved version, package import completes, and no assembly or Test Framework compilation errors appear.
- [x] 3.2 Set Player Settings Active Input Handling to Input System only, allow the required Editor restart, and verify `ProjectSettings/ProjectSettings.asset` records the new backend, the Editor reopens without input-backend conflict errors, and no old input API code was introduced.
- [x] 3.3 Extend `ProjectFoundationSettingsTests` with package and active-backend assertions; rerun all EditMode tests and verify the Input System check and the existing project-foundation checks pass without skipped or placeholder cases.

## 4. Project Asset Structure and Greybox Materials

- [x] 4.1 Create only the concrete `Assets/_Project/` directories needed by this Change (`Scenes`, `Settings/Rendering`, `Materials/Greybox`, `Tests/EditMode`, and `Tests/PlayMode`) and retain Unity-generated `.meta` files; verify every new asset path is under `Assets/_Project/` and no created folder is empty or unused.
- [x] 4.2 Create a small URP Lit greybox palette under `Assets/_Project/Materials/Greybox/` for ground, roads, market, farm, buildings, timber, roofs, and woodland; verify every material has a supported URP shader, a non-null base-color property, and a distinct role in the scene.

## 5. Village Greybox Scene

- [x] 5.1 Build the ground slab, two main roads, connecting spur roads, central market plaza, and farm footprint using built-in geometry; verify main roads are at least 4 m wide, spur roads at least 3 m wide, named zones are identifiable, and no geometry blocks their routes.
- [x] 5.2 Add the smithy, tavern, residential cluster, fences, farm plots, and perimeter woodland; verify principal building and large-obstacle boundaries keep at least 2 m clear separation and no building or tree intrudes into a road corridor.
- [x] 5.3 Add `PlayerSpawn` on open ground at the south main road, a directional light, and a static `VillageCamera` tagged `MainCamera`; verify the spawn anchor does not overlap a building or tree, the light is directional with soft shadows, and the camera provides a usable angled overview.
- [x] 5.4 Save `Assets/_Project/Scenes/Village.unity` and set it as build scene index `0`; retain `SampleScene` as an asset, verify the Build Settings list contains Village first, and confirm saving created all required scene and material `.meta` files.
- [x] 5.5 Create the minimal PlayMode `VillageSmokeTests` assembly and test that loads Village additively, asserts required roots/zones/materials/light/camera/spawn, and unloads it cleanly; run it in Unity Test Runner and record the actual pass/fail output.

## 6. Acceptance and Documentation

- [x] 6.1 Run the complete applicable EditMode and PlayMode suites in one settled Editor session and verify package resolution, compilation, and all tests pass with no skipped foundation checks.
- [x] 6.2 Enter and exit Play Mode manually in Village and inspect the Game/Scene views for required zones, traversal clearance, usable camera framing, lighting, and absence of pink or missing materials; record the observations as acceptance evidence.
- [x] 6.3 Close and reopen Unity, reopen Village, and verify scene/material/URP references remain valid, all new assets have `.meta` files, and Console has no missing-script, missing-material, or broken-GUID errors introduced by this Change.
- [x] 6.4 Inspect `git status --short --ignored`, the dependency manifests, and `git ls-files -- download 'download/**'`; verify project-root `download/` and its archives are ignored and untracked, and no `Library/`, `Temp/`, `Logs/`, `UserSettings/`, build cache, database, save, or unrelated generated artifact is staged or intended for version control.
- [x] 6.5 After acceptance, add the approved URP/Input System decision record to `docs/DECISIONS.md`, resolve its URP/Input System pending items, and align the current-baseline statements in `docs/TDD.md`; verify each document agrees with the approved design and does not redefine deferred gameplay scope.
- [x] 6.6 Produce the Apply acceptance report with exact changed files, executed commands/tests, manual observations, dependency and `.meta` evidence, unresolved risks, and the next approval step; verify every claim is backed by recorded output and stop before commit or push.

## Workflow Follow-up

- Do not start Apply until the proposal, design, specs, and this task list receive explicit human approval.
- Archive this Change only after every required task is checked with evidence and the accepted behavior matches the formal specs.
- Perform Git commit and push only as a separate explicitly authorized action after implementation acceptance; this planning Change does not authorize either action.

