# phase2-npc-roster-behavior — Test Results（酒馆先到先得 / 共享入口 / 分钟班次 / 有界 NPC 绕行）

## EditMode（CLI batchmode，最终全量）

- File: `.ai-tools/test-results/editmode-results-final.xml`（2026-12-28 收尾清理后最终代码重跑）
- SHA-256: `22a15bbc21c10f58153e6335beaf3006d2aef77029101e434be13386f37b86c0`
- total=251 passed=225 failed=0 skipped=26 inconclusive=0
- Exit code: 0

## PlayMode（CLI batchmode，最终全量）

- File: `.ai-tools/test-results/playmode-results-final.xml`（2026-12-28 收尾清理后最终代码重跑）
- SHA-256: `26bd7354c275920de2b734188e42ca773961acc5557b3642b88682f772f3e1bf`
- total=87 passed=86 failed=0 skipped=1 inconclusive=0
- Exit code: 0
- Skipped: `PlayerRuntimeEvidenceCaptureTests.CaptureAutomatedWalkRunAndStopFrames`（既有自动化视觉采集跳过项）
- 本 Change 引起失败：0；本轮无 HeldKeysFocus 既有偶发。

## 定向 MCP 复验

- EditMode 定向组 `NpcNeedsUtilityDomainTests` + `NpcAgentsDomainTests` + `NpcAssetContractTests`：44 total / 44 passed / 0 failed。
- PlayMode 定向组 `NpcNeedsUtilityPlayModeTests`：10 tests；首轮 9 passed、1 failed（`LongFrameAtNeedsUtilityMovementFailsSafely`：`SimulationDeltaExceeded` 后 TavernSocial 自动路由恢复导致 Revision 变化，违反长帧安全失败不重试契约）。
- 修正：`NpcRoutineDriver` 仅对路线类失败启用 TavernSocial 即时换目标，安全失败 `SimulationDeltaExceeded`/`InvalidSimulationDelta`/上下文失败仍保持 Blocked 且不重发命令。复跑 `LongFrameAtNeedsUtilityMovementFailsSafely` + `FiveNpcTavernContentionInvariantsHold`：2/2 passed，耗时 115.0 秒。

## 行为证据（自动化采集，非人工验收）

- `FiveNpcTavernContentionInvariantsHold` 真实运行全部 5 名 agent 至 17:00 后全部 Doing：
  - 两座 `seating_01`/`seating_02` 各有唯一且不同的 owner；恰好 2 人占座。
  - 剩余 2 人 `CurrentTarget = anchor.tavern.entrance` 且保持 TavernSocial/Doing；入口无独占 owner。
  - 无 HomeRest 兜底、无重复 owner、无队列。
  - 至少一次真实 NPC 绕行：实际日志包含 `npc.merchant.sela detours around npc.tavernkeeper.owen at (5.260, 0.110, 4.500) via (4.404, 0.000, 5.536)/(4.224, 0.091, 3.644)`，以及绕行已到座位附近的 `npc.woodcutter.tomas`。
  - 稳定目标后跨到下一个整点边界，4 名客人的 `SubmittedRevision` 与导航 `Revision` 均保持不变，未出现 18:00 统一重发移动。
- `BranCompletesWorkTavernFallbackAndHomeCycle`：08:00 Work → 17:00 两座被合成占用时仍进入共享 `tavern.entrance` → 22:00 HomeRest/`residence.east_a.entrance` → 次日 08:00 Work/`smithy.anvil_work`，包含真实到达。
- `OwenWorksSixteenToTwoThirtyAndRestsOtherwise`：08:00 HomeRest → 16:00 Work/`tavern.keeper_post` → 次日 02:30 精确 HomeRest/`tavern.keeper_door`。
- 米拉日循环、请假、满座回退、暂停、外部覆盖、长帧与上下文恢复契约均在全量 PlayMode 中通过。

## Validator / 构建

- Village Navigation Validator（MCP 原始输出）：`errors=0; anchors=21; bridges=2`
  - 21 锚点全部 `COMPLETE`；`bridge` 与 `bridge2` 的 W->E / E->W 均为 `PathComplete` 且 `crossesOwnBridge=True`。
- Village Art Validator（MCP 菜单执行）：弹窗 `Village passed static scene validation`；生成报告结果 `PASS`、`Errors: 0`（临时重写的历史报告随后恢复，避免混入本 Change 工作树）。
- Windows Development Build：PASS，`Builds/Windows/Hearthvale.exe`。
- 启动 smoke：PASS；`-logFile .ai-tools/logs/smoke-player-tavern-revision.log`，运行 12 秒存活并初始化 `CameraSystemController mode=Resident`，无 Exception/Error 匹配。
- check-repository：PASS（Asset meta audit；Sensitive-file audit）。

## OpenSpec（归档后最终状态）

```text
openspec validate --all --strict
✓ spec/camera-system
✓ spec/engineering-verification
✓ spec/npc-daily-routine
✓ spec/npc-needs-utility
✓ spec/npc-runtime-navigation
✓ spec/player-controller
✓ spec/runtime-debug-ui
✓ spec/third-party-art-assets
✓ spec/unity-project-foundation
✓ spec/village-greybox
✓ spec/village-npc-roster-ui
✓ spec/village-presentation
✓ spec/world-time-runtime
Totals: 13 passed, 0 failed (13 items)
```

- `openspec list`：`No active changes found.`
- `phase2-npc-roster-behavior` 已于 2026-12-28 同步正式 Specs 并归档到 `openspec/changes/archive/2026-12-28-phase2-npc-roster-behavior/`。

## 清理

- 全量测试后被重写的 `Hearthvale-URP.asset`、`EditorSettings.asset` 与历史证据（`docs/evidence/phase1-*`、`phase2-*` 既有帧）已 `git restore`；`InitTestScene` 不存在；工作树仅保留本 Change 相关源码、配置、测试、场景既有修订与证据。2026-12-28 收尾清理（删除 `AnchorGroundDiag.cs`/`.meta`、恢复 `CommandLineBuild.cs`、恢复字体动态图集）后在最终代码上重跑 EditMode/PlayMode 全量并通过；随后更新最终 XML 路径与哈希。
