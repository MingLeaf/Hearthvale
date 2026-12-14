# AI Development Environment Verification

- Date: 2026-12-14
- Unity: 2022.3.62f3c1
- unityMCP server: 10.3.0
- MCP protocol handshake: verified
- Connected instance: Hearthvale@9ded2a54216aa3e2

## Capability Results

| Capability | Result | Evidence |
|---|---|---|
| Discover project Skills | PASS | 14 Skills passed quick_validate |
| Connect Unity Editor | PASS | unityMCP instance and editor-state resources |
| Read active scene and hierarchy | PASS | Village, 10 top-level runtime children |
| Read Console and compile state | PASS | 4 existing CS0618 warnings, 0 errors |
| Create and clean temporary GameObject | PASS | AI_Infra_Probe created, found, deleted, undo restored clean state |
| Detect compile errors in isolation | PASS | validate_script reported unbalanced delimiter and valid script passed |
| Run EditMode tests | PASS | 145 total, 119 passed, 0 failed, 26 explicitly ignored |
| Run PlayMode tests | PASS | 16 total, 15 passed, 0 failed, 1 explicitly skipped |
| Enter and exit Play Mode | PASS | Player initialized, grounded, WorldRuntime delta present |
| Capture game screenshot | PASS | village-playmode-smoke.png |
| Build Windows Development Player | PASS | 30.148 seconds, Unity reports 145,503,576 bytes |
| Launch built player | PASS | Hearthvale.exe responsive, Village rendered, no exception in Player log |

## Screenshot

![Village Play Mode](village-playmode-smoke.png)

## Test Archives

- editmode-results.xml
- playmode-results.xml

EditMode ignored tests are legacy old-map safety and validator assertions that are explicitly superseded by the replacement-scene validation path. PlayMode skips only PlayerRuntimeEvidenceCaptureTests.CaptureAutomatedWalkRunAndStopFrames with label Explicit.

## Build

- Executable: Builds/Windows/Hearthvale.exe
- Executable size: 666,624 bytes
- Executable SHA-256: FA01CCDBAA5F74C777609235B99BA8988285B2BF0754445E85BBA268B2E61EB7
- Build report size: 145,503,576 bytes
- Build duration: 00:00:30.1482909
- Player log: hearthvale-player.log
- Build log: build-windows.log

## Notes

- The MCP server continues to run on 127.0.0.1:8080 after setup.
- The Unity Editor must be open for scene and Play Mode tools.
- The Codex application must be restarted once after adding the MCP server so its tool list is reloaded.
