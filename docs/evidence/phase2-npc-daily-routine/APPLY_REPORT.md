# Phase 2 NPC Daily Routine — Apply Report

- Change: `phase2-npc-daily-routine`
- Date: 2026-12-21 (Asia/Shanghai)
- Status: implementation, automated verification, manual Game View acceptance, formal Specs synchronization, and Archive complete. Owner confirmed acceptance on 2026-12-21. Archive location: `openspec/changes/archive/2026-12-21-phase2-npc-daily-routine/`. Git commit is handled in the approved closing workflow; no push is performed.

## Implemented scope

- Added an engine-independent routine schedule in `Hearthvale.Agents`:
  - `NpcRoutineIntentKind`: `StayAtAnchor`, `MoveToAnchor`, `StayInPlace`
  - `NpcRoutineIntent`, `NpcRoutinePeriod`, `NpcRoutineDefinition`
  - `NpcRoutineSchedule` validation and Mira schedule creation
  - The schedule wraps midnight: 08:00 work, 17:00 home, 00:00–07:59 home.
- Added `NpcRoutineConfigAsset` and `NpcRoutine_Farmer_Mira.asset` with the approved two-period schedule.
- Added `NpcRoutineDriver` on `Village/Npcs/FarmerMira`:
  - `DefaultExecutionOrder(120)`, after `NpcSimulationCoordinator(110)`
  - binds in `Start` / first `Update`, not before the NPC runtime
  - subscribes to `GameHourChanged`
  - callback exceptions are contained in the driver and surface as ROUTINE failure
  - context-unavailable submissions are supplemented once on the first recovered Update
  - path/blocking failures wait for the next intent boundary
  - disable/re-enable, scene reload, and session rebuild release subscriptions and stale intent state
- Extended `NpcNavigationDebugView` with a read-only ROUTINE line and bounded text caching.
- Registered `NpcRoutineDriver` in `RuntimeScenePolicy` at the exact approved path.
- Added `Routine` TMP text under `Village/DebugCanvas/NpcNavigationPanel`.
- Added EditMode and PlayMode coverage for routine domain, assets, scene policy, runtime, lifecycle, failure, context recovery, callback exception containment, and real 10x day cycle.

No changes were made to `WorldClock`, `WorldRuntimeSession`, `PlayerController`, Camera, or the navigation core contracts.

## Modified and added files

### Added

- `Assets/_Project/Scripts/Agents/NpcRoutineSchedule.cs`
- `Assets/_Project/Scripts/Agents/NpcRoutineSchedule.cs.meta`
- `Assets/_Project/Scripts/Presentation/Navigation/NpcRoutineConfigAsset.cs`
- `Assets/_Project/Scripts/Presentation/Navigation/NpcRoutineConfigAsset.cs.meta`
- `Assets/_Project/Scripts/Presentation/Navigation/NpcRoutineDriver.cs`
- `Assets/_Project/Scripts/Presentation/Navigation/NpcRoutineDriver.cs.meta`
- `Assets/_Project/Configs/Npcs/NpcRoutine_Farmer_Mira.asset`
- `Assets/_Project/Configs/Npcs/NpcRoutine_Farmer_Mira.asset.meta`
- `Assets/_Project/Tests/EditMode/NpcRoutineDomainTests.cs`
- `Assets/_Project/Tests/EditMode/NpcRoutineDomainTests.cs.meta`
- `Assets/_Project/Tests/PlayMode/NpcNavigationPlayModeTestSupport.cs`
- `Assets/_Project/Tests/PlayMode/NpcNavigationPlayModeTestSupport.cs.meta`
- `Assets/_Project/Tests/PlayMode/NpcRoutinePlayModeTests.cs`
- `Assets/_Project/Tests/PlayMode/NpcRoutinePlayModeTests.cs.meta`
- `docs/evidence/phase2-npc-daily-routine/TEST_RESULTS.md`
- `docs/evidence/phase2-npc-daily-routine/APPLY_REPORT.md`

### Modified

- `Assets/_Project/Scenes/Village.unity`
- `Assets/_Project/Scripts/Presentation/Navigation/NpcNavigationDebugView.cs`
- `Assets/_Project/Scripts/Presentation/RuntimeScenePolicy.cs`
- `Assets/_Project/Tests/EditMode/NpcAssetContractTests.cs`
- `Assets/_Project/Tests/EditMode/RuntimeScenePolicyTests.cs`
- `Assets/_Project/Tests/PlayMode/NpcNavigationPlayModeTests.cs`
- `openspec/changes/phase2-npc-daily-routine/design.md`
- `openspec/changes/phase2-npc-daily-routine/specs/npc-daily-routine/spec.md`
- `openspec/changes/phase2-npc-daily-routine/tasks.md`

- `openspec/specs/npc-daily-routine/spec.md` (new formal capability)
- `openspec/specs/runtime-debug-ui/spec.md`
- `openspec/specs/village-greybox/spec.md`
- `docs/ROADMAP.md`
- `README.md`
- `docs/TDD.md`
- `docs/AI/Architecture.md`
- `docs/DECISIONS.md`

### Archived

- `openspec/changes/archive/2026-12-21-phase2-npc-daily-routine/`
### Pre-existing dirty files not touched as intended Change work

The working tree contained four Phase 1 evidence/report files before Apply and they remain untouched. Full PlayMode evidence-capture tests rewrote already-committed Phase 2 evidence PNG/TSV files; those generated outputs were restored to HEAD after the final run. The evidence-capture overwrite behavior is a separate pre-existing issue for a future Change.

## Post-review repairs

- Removed PlayMode test inheritance duplication:
  - `NpcNavigationPlayModeTests` is sealed again and contains its original navigation tests only.
  - Shared helpers moved to `NpcNavigationPlayModeTestSupport`.
  - `NpcRoutinePlayModeTests` is sealed and contains only its 7 routine tests.
- Fixed supplemental submission consumption:
  - an actual supplemental context failure consumes the one-shot submission and retains the failure reason;
  - later frames do not resubmit the same intent;
  - the next intent boundary submits the new intent.
- Added long-frame coverage:
  - injects `5.01` simulation seconds through the existing test boundary;
  - asserts `SimulationDeltaExceeded`, unchanged position, no instant retry, and next-boundary resubmission.
- Added current routine period to the ROUTINE line:
  - `NpcRoutineDriver.CurrentPeriodStartHour`
  - UI format `ROUTINE | PERIOD HH:00 | ...`
  - period is included in stable-frame cache comparison.
- Cached the routine driver lookup in `NpcNavigationDebugView`.
- `RecordUnavailable` now disposes the hour subscription symmetrically.
- Restored already-committed Phase 2 evidence outputs overwritten by full PlayMode evidence-capture tests; the four pre-existing Phase 1 dirty files remain untouched.
- Startup behavior change: the routine driver performs an idempotent `TryMoveTo` for the current work intent, so the formal NPC can start in `Arrived` rather than `Idle`. Existing navigation tests that previously required exactly `Idle` now accept the valid `Arrived` startup state where appropriate.

## Verification summary

See `TEST_RESULTS.md` for exact commands, counts, XML paths, hashes, duration, and build details.

- EditMode: `216 total / 190 passed / 0 failed / 26 ignored`
- PlayMode: `69 total / 68 passed / 0 failed / 1 explicit skipped`
- Targeted routine runs: EditMode `19/19`; PlayMode routine fixture `7/7`
- OpenSpec change strict: valid
- OpenSpec all strict: `11 passed / 0 failed`
- Repository audit: `.meta` and sensitive-file checks PASS
- Windows Development Build: Success and graphical smoke started successfully (`147034821 bytes`, `00:00:10.2828904`; final-code build)

## Manual Game View acceptance

- Date: 2026-12-21
- Acceptance owner: 老大
- Method: manual Game View observation
- Observed behavior:
  - 08:00 automatically selected the work-point target location.
  - 17:00 automatically switched the target location to the house entrance.
  - The routine switched between the work point and house entrance as expected.
- Conclusion: **passed**
- Evidence note: no manual screenshot or video was supplied. This acceptance is recorded from the owner's direct Game View observation and is not represented by automated capture images.
## Known limitations

- 10x real frames longer than about 0.5 s can trigger `SimulationDeltaExceeded`; the routine intentionally waits for the next intent boundary and does not instant-retry. Automated tests fail on this condition.
- Default TMP font has no CJK glyphs; routine UI uses ASCII.
- Manual Game View acceptance passed on 2026-12-21; no manual screenshot/video was supplied.
- Automated build smoke verifies startup but does not replace the approved manual 10x → 1x/2x routine observation.

## Rollback

- Remove `NpcRoutineDriver` from `Village/Npcs/FarmerMira`.
- Remove the `Routine` text object from `Village/DebugCanvas/NpcNavigationPanel`.
- Remove the new routine scripts, tests, and Mira routine asset with their `.meta` files.
- Revert the scoped changes to `NpcNavigationDebugView`, `RuntimeScenePolicy`, and the affected tests.
- The navigation, time, player, and camera systems remain usable without the routine driver.

## Next action

- Owner performs the approved Game View acceptance script:
  1. run at 10x to about 16:50
  2. switch to 1x or 2x and observe 17:00 walking home
  3. run at 10x to about 07:50
  4. switch to 1x or 2x and observe 08:00 return to work
- After acceptance and review, proceed with formal Specs synchronization and Archive in a separately approved workflow step.







