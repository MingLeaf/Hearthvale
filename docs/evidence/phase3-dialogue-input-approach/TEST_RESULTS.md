# TEST_RESULTS — phase3-dialogue-input-approach

- 性质：**自动采集，非人工验收。** 所有数字取自 Unity Test Runner XML 原始文件与 Unity MCP / 构建日志；路径相对仓库根目录。
- Change：`phase3-dialogue-input-approach`（Apply 阶段）
- 采集时间：2026-12-30（本地 UTC+8）

## 1. 全量测试（任务 8.1）

| 平台 | 结果 | Total | Passed | Failed | Skipped | Duration(s) | XML 路径 |
| --- | --- | ---: | ---: | ---: | ---: | ---: | --- |
| EditMode | Skipped:Ignored | 365 | 339 | 0 | 26 | 18.3960118 | `.ai-tools/test-results/editmode-final-8.1.xml` |
| PlayMode | Passed | 121 | 120 | 0 | 1 | 912.1618611 | `.ai-tools/test-results/playmode-results-final2.xml` |

- EditMode 时间窗：start `2026-12-29 16:37:36Z` → end `2026-12-29 16:37:55Z`。
- PlayMode 时间窗：start `2026-12-29 16:20:23Z` → end `2026-12-29 16:35:35Z`。
- PlayMode 唯一 Skip：`PlayerRuntimeEvidenceCaptureTests.CaptureAutomatedWalkRunAndStopFrames` — `-nographics` 下按设计跳过自动截图用例（非失败）。
- 说明：`.ai-tools/test-results/playmode-results.xml`（旧失败）与 `playmode-results-final.xml`（更早 87 项旧 XML）均非最终结果，不作为证据。

## 2. 定向测试（任务 7.x / 4.4）

| 套件 | 结果 | XML 路径 |
| --- | --- | --- |
| DialogueInputAndHistoryPlayModeTests（7.2–7.6） | 10/10 Passed | `.ai-tools/test-results/playmode-dialogue-input-history-edge-final.xml` |
| DialogueApproachPlayModeTests（7.7–7.10） | 16/16 Passed | `.ai-tools/test-results/playmode-approach-edge-final.xml` |
| 对话输入聚焦边界（武装/抑制） | 1/1 Passed | `.ai-tools/test-results/playmode-dialogue-focus-edge4.xml` |
| PlayerControllerPlayModeTests | 9/9 Passed | `.ai-tools/test-results/playmode-player-controller-final.xml` |
| CameraSystemInputHandoffPlayModeTests（连续 3 次） | 每次 2/2 Passed | `.ai-tools/test-results/playmode-dialogue-input-final-run1.xml` / `run2.xml` / `run3.xml` |
| VillageSmokeTests | 1/1 Passed | `.ai-tools/test-results/playmode-village-smoke-postfix.xml` |

### 2.1 PlayMode 新增用例与任务映射（取自 playmode-results-final2.xml）

- 7.2 自由输入：`FreeTextSubmitsViaEnterAndSendButtonWithMockIntentAndAuthoritativeTime`、`QuickPhraseSendsFixedUtteranceWithHintAndKeepsEditingText`、`InvalidInputShowsVisibleReasonAndLeavesHistoryPendingAndRevisionUntouched`
- 7.3 意图：`IntentFollowsParsedTextAndLeaveOnlyRecordsIntent`
- 7.4 历史面板：`HistoryPanelShowsFullHistoryScrollsRefreshesFollowsSelectionAndKeepsMainPanelToThree`
- 7.5 滚轮屏蔽/输入聚焦：`ObserverHistoryPanelWheelAndRightDragDoNotDriveObserverCamera`、`DialogueInputFocusSuppressesWasdAndArmsOnlyAfterUnsuppressedZeroIntentFrame`、`FocusChangesUpdateGameplayMapWhilePausedOrControlDisabledAndExternalSuppressionClears`
- 7.6 观察模式禁用：`ObserverModeAndTransitionsDisableDialogueControlsWithVisibleReason`、`NpcsNeverInitiateDialogueWhileSimulationRuns`
- 7.7 自动接近：`OutOfRangeSubmitWalksPlayerWithCharacterControllerThenSubmitsMockReplyOnceOnArrival`、`InRangeSubmitIsImmediateWithoutMovementAndIgnoresHeightDifference`
- 7.8 取消/中断：`ManualInputCancelsApproachAndRestoresMovement`、`ObserverModeSwitchCancelsApproachWithModeSwitchReason`、`SelectingAnotherNpcCancelsApproachWithSelectionChangedReason`、`NewRequestCancelsOldApproachAndReevaluatesLatestRequest`、`PausedManualInputCancelsApproachWithoutMoving`、`HeldMovementKeyAtSubmitDoesNotCancelUntilUnsuppressedZeroIntentFrame`
- 7.9 失败/重算/暂停倍率：`UnreachablePlansFailVisiblyRestoreControlAndAllowRetry`、`BlockedApproachFailsAfterStuckWindowAndRestoresControl`、`TimeoutFailsVisiblyAndRestoresControl`、`TargetMovedReplansOnceThenFailsVisibly`、`PausedFreezesApproachAndTimeScaleScalesMovementAndTimeout`
- 7.10 NPC 不变/重载/稳定帧：`ApproachDialogueAndLeaveDoNotMutateNpcStatePausedAndRunning`、`SceneReloadClearsHistoryAndApproachStateAndDropsLateCallbacks`、`StableFramesDoNotGrowProviderCallsPathfindingOrFormatting`

## 3. 场景 / 资产 / 构建 / 冒烟（任务 8.2）

### 3.1 Unity MCP 校验器（Editor 会话，2026-12-30 00:58，场景 `Assets/_Project/Scenes/Village.unity` dirty=False）

```
active scene=Assets/_Project/Scenes/Village.unity dirty=False
RuntimeScenePolicy ok=True errors=0
VillageNavigationValidator ok=True summary=Village Navigation Validator: errors=0; anchors=21; bridges=2
```

- 21 个锚点 path_status 全为 `COMPLETE`；两条桥 `bridge` / `bridge2` 双向均 `status=PathComplete`、`crossesOwnBridge=True`。
- `VillageArtVillageValidator`（recorded 2026-12-30 00:58:22）：

```
Result: PASS
Errors: 0
Transforms: 2399
Renderers: 1181
Distinct Materials: 46
Distinct Textures: 2
Distinct Meshes: 1175
Distinct Mesh Triangles: 481905
Prefab instances: 2
Generated primitives: 0
Spatial anchors: 21
Trees: 110
Colliders: 808
Safety boundary Colliders: 4
```

### 3.2 仓库检查（scripts/ai/check-repository.ps1）

```
--- Asset meta audit ---
PASS: every Assets entry has a matching .meta file.
--- Sensitive-file audit ---
PASS: no obvious credential, database, or local secret files outside ignored runtime paths.
```

### 3.3 Windows Development Build + 启动 smoke

- 命令：`scripts/ai/unity.ps1 -Action build-windows`（统一命令，未手工拼 Unity CLI）
- 构建日志：`.ai-tools/logs/build-windows.log`
- 关键行：`Build Finished, Result: Success.` / `Windows development build succeeded: D:\codes\Unity\Hearthvale\Builds\Windows\Hearthvale.exe (160604789 bytes, 00:00:08.6546985).`
- 编译告警：仅既有 `NpcNavigationRuntime.cs(32,24): warning CS0414`（本 Change 未修改该文件）；`error CS` 0 条。
- 启动 smoke：启动 `Builds/Windows/Hearthvale.exe`，`%USERPROFILE%\AppData\LocalLow\DefaultCompany\Hearthvale\Player.log` 扫描 `Exception|NullReference|MissingReference` 命中 **0**。

## 4. Console（Editor）

- `read_console`（types=error+warning）：`Retrieved 0 log entries.` — 截图会话期间无 error/warning。

## 5. 已知测试基础设施说明

- Unity 测试偶发“XML 已写出但进程不退出”或“旧 XML 未更新”；本轮一律使用唯一文件名并在运行前删除目标 XML，只认本次新生成的 XML，必要时用 CIM terminate 残留进程。
- 旧 `VillageSmokeTests` 首次（补 `TMP_SelectionCaret` 豁免前）失败记录被同名通过结果覆盖；失败原文保留在 `CHECKPOINT_6_5.md` 第 1.3 节，本文件不掩盖。

## 6. 人工验收后修订复测（2026-12-30）

| 平台 | 结果 | Total | Passed | Failed | Skipped | Duration(s) | XML 路径 |
| --- | --- | ---: | ---: | ---: | ---: | ---: | --- |
| EditMode | Skipped:Ignored | 371 | 345 | 0 | 26 | 17.3719155 | `.ai-tools/test-results/editmode-revision.xml` |
| PlayMode | Passed | 123 | 122 | 0 | 1 | 915.7429732 | `.ai-tools/test-results/playmode-revision.xml` |

- 时间窗：EditMode `2026-12-30 02:03:15Z → 02:03:32Z`；PlayMode `2026-12-30 02:04:09Z → 02:19:25Z`。
- 相对修订前：EditMode 365→**371**（+6：`DialogueApproachStateMachineTests` 3 + `ApproachDockingMathTests` 3）；PlayMode 121→**123**（+2：`ObserverModePlaceholderStashesDraftRestoresItAndControlUnavailableReason`、`DetourApproachAroundObstacleTerminatesWithinBoundedTime`）。
- 定向：`DialogueApproachStateMachineTests` + `ApproachDockingMathTests`（EditMode）**37/37**；`DialogueInputAndHistoryPlayModeTests` + `DialogueApproachPlayModeTests`（PlayMode）**28/28**。
- PlayMode 唯一 skip 仍为 `PlayerRuntimeEvidenceCaptureTests.CaptureAutomatedWalkRunAndStopFrames`（`-nographics` 按设计跳过）。
