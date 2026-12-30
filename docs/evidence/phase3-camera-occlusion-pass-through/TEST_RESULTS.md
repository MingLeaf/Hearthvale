# TEST_RESULTS — phase3-camera-occlusion-pass-through（Apply）

- 日期：2026-12-30
- 基线：`main @ 3ff400b`（含 phase3-dialogue-input-approach 归档）
- 本报告数字取自 Unity 原始 XML 结果文件，非人工估算。

## EditMode（全量）
- 结果文件：`.ai-tools/test-results/editmode-results.xml`
- 结果：**370 total / 344 passed / 0 failed / 26 skipped / 0 inconclusive**（result=Skipped:Ignored，26 项为既有 Explicit/Ignore）
- 失败：无

## PlayMode（全量）

### 首次全量 — `.ai-tools/test-results/playmode-results-final.xml`
- 结果：**130 total / 128 passed / 1 failed / 1 skipped / 0 inconclusive**（result=Failed(Child)）
- 失败 1 项：`NpcDefectVisualCaptureTests.CaptureResidentCameraWithPlayerAndNpcMovingTogether` —— 失败消息 “Simulated S input did not move the formal Player. Expected >0.35, was 0.0”。属全量批量运行下输入模拟时序抖动（与相机改动无关）。

### 隔离复跑 — `.ai-tools/test-results/npcdefect-only.xml`
- `-testFilter CaptureResidentCameraWithPlayerAndNpcMovingTogether` → **1 total / 1 passed / 0 failed**。

### 重跑全量（干净） — `.ai-tools/test-results/playmode-results-rerun.xml`
- 结果：**130 total / 129 passed / 0 failed / 1 skipped / 0 inconclusive**（result=Passed）
- 1 项 skipped：`PlayerRuntimeEvidenceCaptureTests.CaptureAutomatedWalkRunAndStopFrames`（既有 Explicit）。

### 其他定向复跑
- 相机虚化定向 `-testFilter CameraOcclusionFadePlayModeTests` → **8 total / 8 passed / 0 failed**（`.ai-tools/test-results/playmode-fade-only.xml`）。
- `PlayerControllerPlayModeTests.WorldClockPauseAndScaleDrivePlayerMovementAndAnimation` 隔离 → **1/1 通过**（`.ai-tools/test-results/playmode-player-only.xml`）；早前全量中曾出现同类输入模拟抖动（was 0.0），最终两次全量均通过。

**结论**：首次全量 1 项输入模拟抖动失败（`NpcDefectVisualCaptureTests.CaptureResidentCameraWithPlayerAndNpcMovingTogether`，was 0.0）+ 隔离 1/1 通过 + 重跑全量干净（0 failed）。

## 5.6 合同 / 策略 / Validator / 仓库审计
- `RuntimeScenePolicy` 与场景合同：随 EditMode `PlayerSceneIntegrityTests` / `RuntimeScenePolicyTests` 通过（0 failed）。
- VillageNavigationValidator：`[VillageNavigationValidator] Village Navigation Validator: errors=0; anchors=21; bridges=2`（exit 0）。
- VillageArtVillageValidator：`VILLAGE_VALIDATION_OK;errors=0`（exit 0）。
- check-repository：Asset meta 审计 PASS；敏感文件审计 PASS。

## 6.3 Windows 构建 + 启动 smoke
- 构建：`Builds/Windows/Hearthvale.exe`（unity.ps1 build-windows 成功；日志 `.ai-tools/logs/build-windows.log`）。
- 启动 smoke：运行 exe 约 25s 后关闭；`Player.log`（`%USERPROFILE%/AppData/LocalLow/DefaultCompany/Hearthvale/Player.log`）异常扫描 **EXCEPTION_MATCHES=0**。

## 7.3 OpenSpec
- `openspec validate phase3-camera-occlusion-pass-through --type change --strict` → valid
- `openspec validate --all --strict` → 16 passed, 0 failed