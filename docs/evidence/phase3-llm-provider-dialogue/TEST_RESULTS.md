# phase3-llm-provider-dialogue — TEST_RESULTS

## 环境

- Unity Editor：`2022.3.62f3c1`；正式场景：`Assets/_Project/Scenes/Village.unity`。
- 最终验证在恢复 `NpcRosterPanel/Body` 原始名称后的工作树上执行；测试完成后已把测试重写的字体图集、ProjectSettings、URP 和历史证据恢复为 HEAD 基线。

## 最终全量 EditMode（CLI batchmode）

- Result：`Skipped:Ignored`（exit code 0；仅既有 ignored 项）
- Total：285；Passed：259；Failed：0；Skipped：26；Inconclusive：0
- Duration：16.134097s
- XML：`.ai-tools/test-results/editmode-results-phase3-llm-provider-dialogue.xml`
- SHA-256：`dd7cb44adf4560070beb1cb471a4d7bfce528e651e25335c82dccb44b36a7e1c`

## 最终全量 PlayMode（CLI batchmode）

- Result：`Passed`
- Total：94；Passed：93；Failed：0；Skipped：1；Inconclusive：0
- Duration：888.5458156s
- XML：`.ai-tools/test-results/playmode-results-phase3-llm-provider-dialogue.xml`
- SHA-256：`b9e4e3419d7a85889ed3c9904161b1bfbb471565ecbc0f6c3f11b10db58a4e1d`
- 唯一 skipped：`Hearthvale.Tests.PlayMode.PlayerRuntimeEvidenceCaptureTests.CaptureAutomatedWalkRunAndStopFrames`（既有 `[Explicit]`，原因：`Run without -nographics to capture automated Player runtime evidence frames`）。

## 定向与回归证据

- `LlmDialogueDomainTests` + `LlmDialogueSchedulerTests` + `DialogueRuntimeTests` + `NpcRosterContractTests` 定向 EditMode：41 total / 41 passed / 0 failed。
- 恢复场景 `Body` 名称后，`NpcRosterContractTests` 复跑：8/8 passed，覆盖控制器绑定、按钮 `interactable=true`、中文顺序和初始空状态。
- `NpcDialoguePlayModeTests` + `NpcRosterPlayModeTests` 定向 PlayMode：13 total / 13 passed / 0 failed。
- 既有占位测试已迁移而非删除：`NpcRosterPlayModeTests.DialogueButtonsProduceRepliesWithoutNpcBehaviorSideEffects` 验证四按钮产生玩家行 + Mock 回复且 paused NPC 状态不变；`DialogueDoesNotMutatePausedFiveNpcSimulation` 验证五名 NPC 的位置/Needs/Activity/导航状态/锚点占用/提交修订和时钟快照不变；超时、非法输出两次、provider failure、快进连点、切 NPC 和场景重载均有独立覆盖。

## 首轮 PlayMode 既有 flaky 记录与隔离复跑

首轮全量 PlayMode 结果：

- XML：`.ai-tools/test-results/playmode-results-phase3-llm-provider-dialogue-attempt1.xml`
- SHA-256：`3079096a0049df11cd66d41ef1791ae142e7f4d26f8d22a9462f6b918181c362`
- Total 94 / Passed 91 / Failed 2 / Skipped 1。
- 失败 1：`CameraSystemInputHandoffPlayModeTests.HeldKeysFocusTextAndMouseInputTransferWithoutDuplicateControl`（`TMP text focus suppresses observer input Expected True But was False`）。该测试文件与 Camera/Input 源码未被本 Change 修改。
- 失败 2：`NpcNavigationPlayModeTests.FormalVillageInitializesOneFarmerAtFarmFieldWork`（WorldBootstrap 报 active scene count=2）。该测试文件、WorldBootstrap 与导航源码未被本 Change 修改。

隔离复跑（MCP `run_tests`，单独启动 PlayMode job）：

- `HeldKeysFocusTextAndMouseInputTransferWithoutDuplicateControl`：1/1 passed，duration 4.6791912s（job `0ff61fd3d9f740f0a708d5bb862d5a1e`）。
- `FormalVillageInitializesOneFarmerAtFarmFieldWork`：1/1 passed，duration 0.4598576s（job `e37d515fbbc34ff5bc55bfcb1eedd200`）。

随后在最终工作状态上完整重跑 PlayMode：94/93/0/1，`failed=0`，见上方最终 XML。首轮失败 XML 保留作为可追溯 flaky 记录；无任何本 Change 引起的失败。

## Navigation / Art / Repository

- `VillageNavigationValidator.TryValidateLoadedVillage`（Editor MCP，最终场景）：`navigationOk=True; errors=0; summary=Village Navigation Validator: errors=0; anchors=21; bridges=2; artPassed=True; artErrors=0`。
- `VillageArtVillageValidator.ValidateFormalScene`（Editor MCP，最终场景）：`PASS; Errors: 0`。
- `scripts/ai/check-repository.ps1`：`PASS: every Assets entry has a matching .meta file.`；`PASS: no obvious credential, database, or local secret files outside ignored runtime paths.`

## Windows Build 与 smoke

- 命令：`powershell -NoProfile -ExecutionPolicy Bypass -File scripts/ai/unity.ps1 build-windows`
- 构建：PASS；日志：`.ai-tools/logs/build-windows.log`
- 日志原句：`Windows development build succeeded: D:\codes\Unity\Hearthvale\Builds\Windows\Hearthvale.exe (159497600 bytes, 00:00:10.9602921).`
- exe：`Builds/Windows/Hearthvale.exe`，666,624 bytes，SHA-256 `fa01ccdbaa5f74c777609235b99ba8988285b2bf0754445e85bba268b2e61eb7`。
- 启动 smoke（hidden window，12s）：AliveAfter12s=True；Memory≈312.1 MB；`CameraSystemController mode=Resident` 初始化=true；Exception/Error 行=0；日志 `.ai-tools/logs/smoke-player-phase3.log`。

## 自动 Game View 截图（非人工验收）

- `DIALOGUE_MOCK_SUCCESS_NON_MANUAL.png`：1280×437，303,011 bytes，SHA-256 `3d8cde6b76c4d08cf2295e1ef81506b5f7d6530a14666dbce718d6b5796f12f2`。画面含四按钮、玩家固定行、`米拉（MOCK · MockLLMProvider · 意图：继续）` 与中文回复。
- `DIALOGUE_FAILURE_RETRY_NON_MANUAL.png`：1280×437，306,067 bytes，SHA-256 `8b80de31f26fcff1105772fe15fd3980f81a85d253eb2bbfeca0d0f7f5c5d053`。画面含玩家固定行、`系统（MOCK · MockLLMProvider · 失败：InvalidOutput）` 和重试提示。
- 两张均为 MCP 在正式 Village Play Mode 通过真实按钮调用路径自动捕获，明确标为 `NON_MANUAL`，不代替人工验收；截图中中文 Noto 字形正常，历史区无明显严重裁切。

## OpenSpec / 边界确认（归档收尾）

归档前（正式 Specs 已同步、Change 仍 active）原始输出：

```text
> openspec validate --all --strict
✓ spec/camera-system
✓ spec/engineering-verification
✓ spec/llm-dialogue-provider
✓ spec/npc-daily-routine
✓ spec/npc-needs-utility
✓ spec/npc-runtime-navigation
✓ change/phase3-llm-provider-dialogue
✓ spec/player-controller
✓ spec/runtime-debug-ui
✓ spec/third-party-art-assets
✓ spec/unity-project-foundation
✓ spec/village-greybox
✓ spec/village-npc-roster-ui
✓ spec/village-presentation
✓ spec/world-time-runtime
Totals: 15 passed, 0 failed (15 items)
```

归档后：

```text
> openspec list --json
{
  "changes": [],
  "root": {
    "path": "D:\\codes\\Unity\\Hearthvale",
    "source": "nearest"
  }
}
```

```text
> openspec validate --all --strict
✓ spec/camera-system
✓ spec/engineering-verification
✓ spec/llm-dialogue-provider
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
Totals: 14 passed, 0 failed (14 items)
```

- 正式新增 `openspec/specs/llm-dialogue-provider/spec.md`；`village-npc-roster-ui` 已合并 MODIFIED/REMOVED/ADDED 并更新 Purpose。
- 归档目录：`openspec/changes/archive/2026-12-28-phase3-llm-provider-dialogue/`。
- `openspec list` 无 active Change；无历史归档被改写（原归档仅随本 Change 新增目录）。
- 收尾执行范围只包含本 Change 的代码、测试、证据、正式 Specs、归档与长期文档；不 push。