# Phase 2 NPC Daily Routine — Test Results

- Change: `phase2-npc-daily-routine`
- Date: 2026-12-21 (Asia/Shanghai)
- Unity: 2022.3.62f3c1
- Result state: Apply automation and manual Game View acceptance complete. Owner confirmed acceptance on 2026-12-21.

## EditMode

- Command: `powershell -NoProfile -ExecutionPolicy Bypass -File scripts/ai/unity.ps1 test-editmode`
- Result XML: `D:\codes\Unity\Hearthvale\.ai-tools\test-results\editmode-results.xml`
- XML SHA-256: `54C220AC701EAE5DD0133F8EDD0230B2B1B301D091991C1E5DE2DFB93D230700`
- Duration: `14.442036 s`
- Total: `216`
- Passed: `190`
- Failed: `0`
- Inconclusive: `0`
- Skipped/ignored: `26` (pre-existing explicit ignores)

## PlayMode

- Command: `powershell -NoProfile -ExecutionPolicy Bypass -File scripts/ai/unity.ps1 test-playmode`
- Result XML: `D:\codes\Unity\Hearthvale\.ai-tools\test-results\playmode-results.xml`
- XML SHA-256: `B54AA8AC8D0EB31F569E523F703D09045DA2E214BC692FDC459BF6C2E26A8A92`
- Duration: `386.8370908 s`
- Total: `69`
- Passed: `68`
- Failed: `0`
- Inconclusive: `0`
- Skipped/ignored: `1` (pre-existing explicit evidence-capture ignore)

PlayMode no longer duplicates inherited navigation tests. `NpcRoutinePlayModeTests` now contains only its seven routine tests, and shared navigation test helpers live in `NpcNavigationPlayModeTestSupport`.

PlayMode includes the approved routine integration test:

- `NpcRoutinePlayModeTests.FormalVillageRunsRoutineToHouseEntranceAndNextDayWork`
- Starts from formal Village 08:00, uses authoritative 10x, waits with real time through 17:00, verifies automatic arrival at `anchor.farm.house_entrance`, then continues to Day 2 08:00 and verifies return to `anchor.farm.field_work`.

### Targeted routine runs

- EditMode targeted groups: `19 total / 19 passed / 0 failed / 0 skipped`
  - `NpcRoutineDomainTests`
  - `NpcAssetContractTests`
  - `RuntimeScenePolicyTests`
- PlayMode routine fixture: `7 total / 7 passed / 0 failed / 0 skipped`
  - includes the full day-cycle, context recovery, supplemental failure consumption, lifecycle, callback exception containment, pause/scale, and long-frame tests.
## OpenSpec strict validation

- `openspec validate phase2-npc-daily-routine --type change --strict`
  - `Change 'phase2-npc-daily-routine' is valid`
- `openspec validate --all --strict`
  - `11 passed, 0 failed (11 items)`

## Repository audit

- Command: `powershell -NoProfile -ExecutionPolicy Bypass -File scripts/ai/check-repository.ps1`
- Asset meta audit: `PASS: every Assets entry has a matching .meta file.`
- Sensitive-file audit: `PASS: no obvious credential, database, or local secret files outside ignored runtime paths.`
- Note: the script reports all working-tree changes. The four Phase 1 evidence/report files were dirty before Apply and remain untouched. Full PlayMode evidence-capture tests rewrote already-committed Phase 2 evidence PNG/TSV files; those paths were restored to HEAD after the final run and are not part of this Change. This evidence-capture overwrite behavior is a separate pre-existing issue to address in a future Change.

## Windows Development Build

- Command: `powershell -NoProfile -ExecutionPolicy Bypass -File scripts/ai/unity.ps1 build-windows`
- Build log: `D:\codes\Unity\Hearthvale\.ai-tools\logs\build-windows.log`
- Build result: `Build Finished, Result: Success.`
- Output path: `D:\codes\Unity\Hearthvale\Builds\Windows\Hearthvale.exe`
- Build size (build log): `147034821 bytes`
- Build duration (build log): `00:00:10.2828904`
- Graphical smoke log: `D:\codes\Unity\Hearthvale\.ai-tools\logs\windows-build-smoke-final.log`
- Smoke process state after 8 seconds: running (`ProcessHadExited=False`), then stopped by this automation.
- Smoke log confirms Direct3D 11.0 / NVIDIA GeForce RTX 4060 Ti initialization and `CameraSystemController` Resident initialization.
- Smoke log contains no `ERROR` or `Exception` entries.
- This build corresponds to the final routine driver/UI/test-refactor code. The launcher file timestamp reflects its unchanged wrapper timestamp; build payload files were updated at `2026-12-21 18:03:25-27`.

## Known limitations

- 10x long real frames (>0.5 s) can trigger `SimulationDeltaExceeded`; the routine intentionally does not auto-retry within the same intent. PlayMode treats this failure as a test failure.
- Default TMP font does not include CJK glyphs; routine text is ASCII only.
- The automated test run is not the owner's manual Game View acceptance.






