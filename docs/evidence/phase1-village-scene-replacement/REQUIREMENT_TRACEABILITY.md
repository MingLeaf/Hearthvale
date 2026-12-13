# Requirement Traceability

## Status

All approved Proposal, Design, Delta Spec and Tasks outcomes have been implemented and verified. Automated results, current screenshots and direct human acceptance are recorded below.

## `village-greybox`

| Requirement / Scenario | Implementation | Final evidence |
| --- | --- | --- |
| Required zones and PlayerSpawn | `Landmarks/{Market,Farm,Smithy,Tavern,Residences}`, `Environment/Woodland`, `Spawn/PlayerSpawn` | `LAYOUT_MAPPING.md`; `formal-scene-anchors.png`; user visual acceptance |
| Authored venues reused | Single author `FullScene` plus semantic project wrappers | `SCENE_REPLACEMENT.md`; `LAYOUT_MAPPING.md`; no new large art system |
| Functional mapping recorded | Paths, bounds, visual basis and semantic limitations | `LAYOUT_MAPPING.md`; `FORMAL_SCENE_SPATIAL_NODES.tsv` |
| Camera and four-light structure | One fixed camera, main light, fixed NightFill and two approved local lights | `WorldRuntimeSceneIntegrityTests`; full EditMode/PlayMode suites; user visual acceptance |
| Morning baseline and fixed direction | Day 1 08:00, fixed `(50,330,0)` direction, stable shadows | `WorldTimeRuntimeTests`; `SCREENSHOT_MANIFEST.md`; user acceptance |
| Warm daytime | Dawn/morning/noon/dusk use warm orange-yellow lighting | `time-06-00.png`, `time-08-00.png`, `time-12-00.png`, `time-18-00.png` |
| Deep-blue midnight and visibility | Deep-blue lighting, Trilight ambient, NightFill and two local lights | `time-00-00.png`; user confirmed Bonfire and Lantern visible |
| 17 Transform-only anchors | Exact approved names in five `Anchors` containers | `COLLISION_ANCHOR_MEASUREMENTS.tsv`; full `VillageLayoutTests`; `formal-scene-anchors.png` |
| Anchor support, radius and clearance | Ground tolerance 0.15 m, standing radius 1 m, obstacle clearance 2 m | `COLLISION_VALIDATION_REPORT.md`; `COLLISION_ANCHOR_MEASUREMENTS.tsv` |
| Project-owned collision | 734 project proxies; 1173 authored Colliders disabled | `COLLISION_VALIDATION_REPORT.md`; `VILLAGE_VALIDATION_REPORT.md` |
| Bridges, water and boundary | Two bridges, water surface/banks/bed and four overlapping safety-boundary BoxColliders | static validation report; final Scene View images |
| Static validation does not overclaim gameplay | No CharacterController, NavMesh or NPC pathfinding acceptance claimed | `VERIFICATION_REPORT.md` |
| Legacy Builder fails closed | Replacement ownership guard runs before any scene write; scene hash and Runtime identities remain unchanged | full `VillageArtToolingTests` |
| General validation remains | Scene/GUID, Renderer, material, texture, Collider, anchor, camera, Runtime and lifecycle checks | Validator PASS with 0 errors; full test suites |

## `village-presentation`

| Requirement / Scenario | Implementation | Final evidence |
| --- | --- | --- |
| Author visual layout retained | One `Village/AuthorLayout/Visual/FullScene` instance | `SCENE_REPLACEMENT.md`; user layout acceptance |
| Six areas visually discernible | Existing authored village venues mapped to six semantic regions | six area screenshots; `LAYOUT_MAPPING.md`; user acceptance |
| Woodland retains authored variety | Source scene retained without rebuilding perimeter forest | `woodland.png`; source-resource audit |
| Decorations do not break routes | Proxy generation excludes small decorative blockers and validates clearance | `COLLISION_VALIDATION_REPORT.md` |
| Physical safety boundary closes map | Four enabled, non-Trigger, overlapping invisible BoxColliders | `formal-scene-colliders-and-safety-boundary.png`; static validation |
| Boundary preserves circulation | Spawn, roads, bridges and anchors remain inside protected area | `COLLISION_ANCHOR_MEASUREMENTS.tsv`; static validation |
| Integration wrappers separate visual/collision/anchors | Project-owned wrappers at stable paths | `LAYOUT_MAPPING.md`; full layout tests |
| Third-party source remains untouched | Demo Scene, FBX, materials, textures and `.meta` retained | `RESOURCE_MIGRATION.md`; `GIT_AUDIT.md` |
| Validation reports measured results | Actual Renderer/material/texture/Collider/anchor measurements | `VILLAGE_VALIDATION_REPORT.md` |
| Required Game View evidence | Overview, temporary near-ground view, six regions and Runtime UI | `SCREENSHOT_MANIFEST.md`; `screenshots/` |
| Required lighting evidence | Five time states and midnight local-light confirmation | `screenshots/time-*.png`; direct user acceptance |
| Required Runtime UI evidence | Pause/Resume, `1x/2x/4x/10x`, four Preview controls and Exit Preview | `runtime-ui-controls.png`; `RUNTIME_EVIDENCE.md`; user acceptance |
| Required Scene View evidence | Collider proxies, safety boundary, Spawn and 17 anchors | `SCENEVIEW_MANIFEST.md`; `sceneviews/` |
| Provenance clean | Formal Village GUID recorded; screenshots are not Demo/old Village/concept art | screenshot and Scene View manifests |
| Night landmark visual props | `HV_Market_Bonfire` and `HV_Tavern_Lantern` use the approved project Prefabs at stable paths | `WorldRuntimeSceneIntegrityTests`; `LAYOUT_MAPPING.md` |
| Night local lights align with visuals | Bonfire socket/light align to the bonfire; Tavern lantern model `(9.549, 2.020, -12.170)` and local light `(9.549, 2.720, -12.170)` are synchronized | `WorldRuntimeSceneIntegrityTests`; user Unity acceptance 2026-12-13 |
| Decorative props do not obstruct gameplay | Both landmark Prefabs have disabled Colliders and no Light, Camera, Rigidbody, CharacterController or runtime scripts | `WorldRuntimeSceneIntegrityTests`; `LAYOUT_MAPPING.md` |
| Landmark installation is idempotent | Repeated installer validation keeps one instance per stable path and re-applies the approved transform/collider state | `WorldRuntimeSceneIntegrityTests`; `Logs/tavern-lantern-wall-placement-install.log` |

## `third-party-art-assets`

| Requirement / Scenario | Implementation | Final evidence |
| --- | --- | --- |
| Auditable provenance | OccaSoftware name, package ID, version, author, Unity baseline, Store URL, EULA and Extension Asset scope | `docs/THIRD_PARTY_ASSETS.md`; `RESOURCE_MIGRATION.md` |
| Package traceability | Formal scene references isolated `Assets/ThirdParty/OccaSoftware/LowPolyFantasyVillage/` | `REPLACEMENT_SOURCE_LAYOUT.tsv` |
| No fabricated embedded license | No license text invented; authoritative terms recorded | `docs/THIRD_PARTY_ASSETS.md` |
| Complete source retained | 244 files / 21,206,814 bytes / max 18,198,316 bytes | `RESOURCE_MANIFEST_AFTER.csv`; `GIT_AUDIT.md` |
| GUID and metadata preserved | 126 `.meta`; no duplicate GUID or orphan metadata | `RESOURCE_MIGRATION.md` |
| Formal integration is project-owned | Gameplay wrappers, Colliders, anchors and Runtime live under `Assets/_Project/` | scene structure and validation reports |
| Author scene remains pristine | Demo Scene and FBX ignored, untracked and hash-verified | `RESOURCE_GIT_AUDIT.md`; `GIT_AUDIT.md` |
| Free acquisition is not CC0 | Redistribution limits explicitly recorded | `docs/THIRD_PARTY_ASSETS.md` |
| Restricted source outside public Git | Exact package root ignored; 0 tracked files; no LFS; no staged paths | `GIT_AUDIT.md` |
| Local import reproducible | Package identity, target path, required GUIDs, dependencies and migration steps recorded | `docs/LOCAL_THIRD_PARTY_IMPORT.md`; `LOCAL_IMPORT_REHEARSAL.md` |
| Project reopens with references | User confirmed reopen with no blocking references or Console errors | `PROJECT_REOPEN.md` |

## `world-time-runtime`

| Requirement / Scenario | Implementation | Final evidence |
| --- | --- | --- |
| Supported scales are `1x/2x/4x/10x` | Enum, config and command validation use exactly the four approved values | full EditMode suite; user confirmed all four in Game View |
| Unsupported scale fails closed | Invalid values are rejected before time mutation | `WorldTimeRuntimeTests` |
| Scale continuity | Changing scale preserves time and pause state | full EditMode/PlayMode suites; user acceptance |
| Preview isolation | Preview changes presentation only | full Runtime tests; user exercised Preview/Exit Preview |
| Fixed main-light direction | Runtime does not rotate the main light | full Runtime tests; five-time evidence |
| Fog lifecycle | EditMode saves fog off; Runtime applies subtle `0.001` environment-color fog and restores full baseline on Shutdown | full EditMode/PlayMode suites |

## `runtime-debug-ui`

| Requirement / Scenario | Implementation | Final evidence |
| --- | --- | --- |
| Controls include `1x/2x/4x/10x` | `Speed10xButton` and `speedTenButton` are installed and validated | full Runtime tests; user acceptance |
| Actual interaction works | Pause/Resume, four scales, four Preview states and Exit Preview use actual `onClick` path | user direct Game View acceptance |
| UI state remains authoritative | Status derives from runtime snapshot and preview state | full PlayMode tests; screenshots |
| Lifecycle leak-free | Listener add/remove paths cover all controls | full PlayMode lifecycle test |

## Final Gate

All 44 tracked Apply tasks are complete. Archive and push were explicitly authorized by the user on 2026-12-13; no unrelated dirty files are included.
