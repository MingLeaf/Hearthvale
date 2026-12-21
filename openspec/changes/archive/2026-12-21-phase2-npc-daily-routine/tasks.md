# Tasks

## 1. Pure routine domain and configuration

- [x] 1.1 Implement the engine-independent routine definition, intent contract, schedule evaluator, and configuration validation in `Hearthvale.Agents`; verify with EditMode tests covering work/evening/next-day intents, cross-day cycling, `StayInPlace`, and invalid configuration matrices.
- [x] 1.2 Add the Presentation routine configuration asset adapter and create Mira's routine asset under `Assets/_Project/Configs/Npcs/`; verify with EditMode asset-contract tests that the approved 08:00/17:00 schedule validates and invalid assets fail visibly.
- [x] 1.3 Verify startup validation rejects missing or unknown target anchors through the existing Location Registry boundary; cover this with an EditMode test that reports the exact anchor/configuration error and does not issue a navigation command.

## 2. Presentation driver, scene ownership, and debug UI

- [x] 2.1 Implement `NpcRoutineDriver` and attach it to `Village/Npcs/FarmerMira`; verify with EditMode/PlayMode tests that it binds after the NPC coordinator, uses the authoritative session, and issues navigation only when the routine intent changes.
- [x] 2.2 Register `NpcRoutineDriver` in `RuntimeScenePolicy` at the exact approved path; verify with scene-policy tests that the approved component is accepted and duplicate/misplaced/unapproved routine components are rejected.
- [x] 2.3 Extend `NpcNavigationDebugView` and the NpcNavigationPanel with the read-only ROUTINE line; verify with tests that period/intent/target/failure changes refresh the text and stable frames do not allocate or rewrite the same string.
- [x] 2.4 Verify invalid routine configuration or an unavailable navigation context leaves the ROUTINE line in a visible failure/unavailable state and does not display a fabricated work or home intent.
- [x] 2.5 Verify routine-driver lifecycle across scene unload/reload, component disable/re-enable, and `WorldRuntimeSession` rebuild; confirm old subscriptions and stale intent/failure state are released, the driver rebinds the new session, and no duplicate command is issued.
- [x] 2.6 Verify `GameHourChanged` callback exception containment; confirm the exception becomes a visible ROUTINE failure and is not rethrown into the time publication chain.

## 3. Formal Village runtime behavior

- [x] 3.1 Add a formal Village PlayMode test that starts at the default 08:00, sets the existing authoritative scale to 10x, and waits with real time until 17:00; verify without clicking debug buttons that Mira walks from `anchor.farm.field_work` to `anchor.farm.house_entrance`, arrives, and enters Idle.
- [x] 3.2 Extend the formal Village PlayMode coverage to continue from 17:00 to the next 08:00; verify Mira automatically returns to `anchor.farm.field_work`, the routine state sequence is correct, and no teleport, bridge stall, or oscillation occurs.
- [x] 3.3 Add a PlayMode path/blocking failure test; verify the command fails readably, Mira stays in place, the driver does not retry during the same intent, and the next intent boundary retries after the failure condition is cleared.
- [x] 3.4 Add a PlayMode context-recovery test by making the navigation context unavailable before 17:00 and restoring it afterward; verify the same home intent is automatically submitted once on the first recovered Update, Mira arrives at `anchor.farm.house_entrance`, and no repeated submission occurs afterward.
- [x] 3.5 Verify Pause and 1x/2x/4x/10x preserve the existing authoritative time contract: routine movement freezes without error while paused and changes only progression speed while running; a >0.5 s real frame at 10x must surface `SimulationDeltaExceeded` and fail the test rather than being swallowed or auto-retried.

## 4. Regression, evidence, and manual acceptance

- [x] 4.1 Run the targeted new EditMode and PlayMode routine tests; record the actual command, total/passed/failed/skipped counts, result XML path, and any ignored cases in the evidence report.
- [x] 4.2 Run the relevant full EditMode and PlayMode suites after scene/UI integration; record actual totals and ensure no new compile errors, test failures, or unexplained Console errors are introduced.
- [x] 4.3 Run `openspec validate phase2-npc-daily-routine --type change --strict` and `openspec validate --all --strict`; record the raw outputs and fix any planning/spec validation errors before reporting completion.
- [x] 4.4 Perform the approved Game View acceptance script: run at 10x to about 16:50, switch to 1x or 2x to observe the 17:00 boundary and walking home, then run at 10x to about 07:50 and switch to 1x or 2x to observe the next 08:00 return to work; capture actual screenshots or running-state evidence under `docs/evidence/phase2-npc-daily-routine/`. Manual acceptance passed on 2026-12-21 by the owner in Game View: 08:00 and 17:00 automatically switched the target location between work point and house entrance.
- [x] 4.5 Write `docs/evidence/phase2-npc-daily-routine/APPLY_REPORT.md` with modified files, actual verification commands/results, unverified items, risks, and rollback notes; ensure the report does not claim manual acceptance or archive before the user confirms them.
