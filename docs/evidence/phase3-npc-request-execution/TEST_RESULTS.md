# 窗口 18 自动化验证

基线 `fde0006`，Windows、Unity 2022.3.62f3c1、URP 14.0.12。命令从仓库根目录执行。设置项只传给当前测试进程及其子进程。

```powershell
$env:HEARTHVALE_LLM_PROVIDER = 'mock'
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/ai/unity.ps1 test-editmode
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/ai/unity.ps1 test-playmode
```

| 全量套件 | 总数 | 通过 | 失败 | 跳过 | 不确定 | XML 耗时 | 本地 XML |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | --- |
| EditMode | 505 | 479 | 0 | 26 | 0 | 19.402 s | `.ai-tools/test-results/phase3-npc-request-execution/editmode-results.xml` |
| PlayMode | 150 | 149 | 0 | 1 | 0 | 939.485 s | `.ai-tools/test-results/phase3-npc-request-execution/playmode-results.xml` |

- EditMode 退出码 0。跳过 26 项沿用原套件设置。新增用例覆盖非法请求字段、双字段兼容、确定性 Mock、一次修复、游戏拒绝前不发布承诺、DeepSeek/Ollama 假 HTTP 提示、五个正式锚点、配对排除，以及例程中断释放座位和 Needs 积分。
- EditMode 的 `LocalNavMeshValidatesTwentyOneAnchorsAndBothBridgeDirections` 通过，断言包含 0 错误、21 锚点、两座桥双向连通。
- 首轮 EditMode 共 483 项，455 通过、2 失败、26 跳过。两处失败分别是旧 Mock 文案预期和契约属性清单。恢复 Mock 文案的来源标记，契约清单加入 `RequestPlaces`，保留原精确清单断言。
- 首轮 PlayMode 启动后发现测试子进程继承了本机 DeepSeek 配置，已主动终止本轮，无有效本轮 XML。随后固定测试子进程为 Mock，从头运行无筛选的完整套件。首轮日志保留在 `.ai-tools/tmp/phase3-npc-request-aborted-playmode/`，不计入结果表。
- PlayMode 退出码 0。唯一跳过项为既有的 `PlayerRuntimeEvidenceCaptureTests.CaptureAutomatedWalkRunAndStopFrames`。赴约夹具 7/7，玩家对话 7/7，自动接近 17/17，输入与历史 11/11，外部 Provider 假传输 4/4，例程需求 10/10，NPC 社交 9/9，世界时间集成 6/6。
- 正式 Village 的自动化运行验证了暂停受理、保持面板打开、第二次赴约拒绝、`leave` 后仍可出发、真实导航抵达与回归、暂停停留、新对话取消和外部导航 revision 不被撤销。另验证休息拒绝抑制模型承诺、场景中共享 runtime 的隐藏与切换观察处理，以及独立面板仍能自己排空。整点休息选择和座位释放由 EditMode 验证，整点时正式场景中的视觉验收由负责人操作。
- 编译日志 `.ai-tools/logs/editmode.log` 和 `.ai-tools/logs/playmode.log`。既有 C# 警告包括 `CS0414`（`NpcNavigationRuntime._stuckSimulationSeconds`）和 `CS0618`（`TextureImporter.normalmap`）。首轮重新编译还记录既有 `CS0219`（`VillageNpcRosterInstaller.newlyCreated`）。最终两套未见新增 C# 警告或错误。PlayMode 的导航/世界不可用诊断和 ILPP 提示在基线日志也出现，本机 Licensing 首次握手失败后成功连接。
- 最终 XML 和 Unity 日志已复制到 `.ai-tools/test-results/phase3-npc-request-execution/`，避免标准命令后续覆盖。对应 PlayMode 各夹具与案例结果以此 XML 为准。

## 仓库检查与清理

- `powershell -NoProfile -ExecutionPolicy Bypass -File scripts/ai/check-repository.ps1` 和 `powershell -NoProfile -ExecutionPolicy Bypass -File scripts/ai/check-navigation-dependencies.ps1` 均通过。新增 3 个脚本均有唯一 GUID 和配对 .meta。
- `openspec validate phase3-npc-request-execution --strict` 通过。已通过 `git restore --worktree` 恢复完成轮的 101 个已跟踪 Unity 写回文件，包含 NotoSansSC SDF 及旧 Phase 1/2/3 PNG 和 manifest。Hearthvale-URP 检查无差异。中止轮临时场景和锁已移到 Git 忽略的缓存，最终无 Unity 进程或旧项目锁。详见 [恢复清单](RESTORED_FILES.md)。

## 修改文件

- Agents 修改 `NpcActivityStateMachine.cs`，新增 `NpcPublicRequest.cs` 及 .meta。
- LLM 修改 `ChatCompletionsClient.cs`、`DialogueConversationStore.cs`、`DialogueResponseValidator.cs`、`DialogueRuntime.cs`、`LLMDialogueScheduler.cs`、`LlmContracts.cs`、`MockLLMProvider.cs`。
- Presentation.Navigation 修改 `NpcNavigationRuntime.cs`、`NpcRoutineDriver.cs`、`NpcSimulationCoordinator.cs`。Presentation.Npc 修改 `NpcDialoguePanelController.cs`、`NpcSocialConversationDirector.cs`。
- EditMode 修改 `ChatCompletionsTests.cs`、`LlmDialogueDomainTests.cs`、`NpcNeedsUtilityDomainTests.cs`、`NpcSocialConversationDirectorTests.cs`、`VillageNavigationTests.cs`，新增 `NpcPublicRequestTests.cs` 及 .meta。PlayMode 修改 `NpcDialoguePlayModeTests.cs`，新增 `NpcPublicRequestPlayModeTests.cs` 及 .meta。
- OpenSpec 文件集中于 [归档目录](../../../openspec/changes/archive/2027-01-02-phase3-npc-request-execution/)。本轮更新 `design.md`、`tasks.md` 和 `npc-request-execution`、`llm-dialogue-provider` 两份规格增量。证据目录新增 `MANUAL_VERIFICATION.md`、`RESTORED_FILES.md`、`TEST_RESULTS.md`。

## 负责人验收

实际视觉布局、最远路线的 1x 用时及真实 Provider 中文识别待负责人操作。当前行走上限为批准的 90 模拟秒。步骤和结果占位见 [验收脚本](MANUAL_VERIFICATION.md)。
