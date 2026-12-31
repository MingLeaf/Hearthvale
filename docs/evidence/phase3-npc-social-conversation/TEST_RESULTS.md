# Phase 3 · NPC↔NPC Social Conversation — Test Results

- Date: 2026-12-30（2026-12-31 验收缺陷修复轮更新：Mock 台词避开最近自身台词 + NPC↔NPC 失败文案中性化）
- 所有测试数字取自 JUnit XML；分配实测取自 PlayMode 日志；未编造。
- 最新全量结果：EditMode **393 / 367 passed / 0 failed / 26 skipped**；PlayMode **137 / 136 passed / 0 failed / 1 skipped**。

## 1. 最新全量 XML（最终代码状态）

| 平台 | 总数 | 通过 | 失败 | 跳过 | XML 路径 |
|---|---:|---:|---:|---:|---|
| EditMode | 393 | 367 | 0 | 26 | `.ai-tools/test-results/editmode-results.xml` |
| PlayMode | 137 | 136 | 0 | 1 | `.ai-tools/test-results/playmode-rerun-full-defectfix2.xml` |

- EditMode 的 26 项跳过均为既有 `[Ignore]` legacy 断言；PlayMode 的 1 项跳过为既有 Explicit 用例（`PlayerRuntimeEvidenceCaptureTests.CaptureAutomatedWalkRunAndStopFrames`）。
- 生成时间：EditMode 2026-12-31 04:38:33Z–04:38:50Z；PlayMode 2026-12-31 04:56:35Z–05:11:51Z（`result=Passed`，duration 916.22s）。
- 本 Change 新增 EditMode 定向：`NpcSocialConversationDirectorTests`、`NpcConversationLineSourceTests`、`DialogueRuntimeNpcConversationTests`（缺陷修复轮后共 23 项，定向 23/23 通过：`.ai-tools/test-results/editmode-npc-conversation-defectfix.xml`）。
- 本 Change 新增 PlayMode：`NpcSocialConversationPlayModeTests`（7 项：观察模式无输入自动对话并镜像历史、玩家对对话中 NPC 提交被拒且保留草稿、接近到达二次校验被拒、hold 冻结 Needs 后释放补算、场景重载清空、稳定帧不 churn、**真实路径稳定帧零分配**）；缺陷修复轮类级定向 7/7 通过（`.ai-tools/test-results/playmode-npcsocial-defectfix.xml`），包含在 137 项全量中。

## 2. 稳定帧分配实测（真实每帧社交路径）

- 断言用例：`NpcSocialConversationPlayModeTests.StableFramesDoNotAllocatePerFrameInSocialPath`。
- 测量路径（已替换旧的 `AdvanceSocialWithCandidatesForTests` 合成候选写法，改为覆盖真实 `BuildCandidates`）：
  - 测试先等待协调器 `IsBound`，再以 `NpcSimulationCoordinator.AdvanceSocialFrameForTests(0.0001d)` 驱动；该入口直接执行 `AdvanceSocialConversations`，即非暂停真实帧 `ConsumeSimulationFrame(..., advanceSocial: true)` 每帧末尾调用的同一段代码：`EnsureDialogueRuntime/EnsureConversationDirector/EnsureRoutineDriverArray` → `BuildCandidates()`（遍历真实 `npcAgents`，按索引复用 `_candidatePool[index]`，仅更新字段，字符串取自 `_npcIdCache/_displayNameCache/_occupationCache`）→ `DetectArrivals()` → `_conversationDirector.Advance(...)` → `ApplySocialTick()`。
  - 配置 `SelectionIntervalSeconds=100000d`、`TurnIntervalSeconds=1000d`、`MaxConversationSeconds=1000000d`、`MaxTurns=100000`、`CooldownSeconds=100000d`、`SocialSeekThreshold=0f`，使测量窗口内不创建邀请/会话对象；warmup 200 次后测两段窗口，每段 200 次调用，用 `GC.GetAllocatedBytesForCurrentThread` 前后差值计量。
  - 断言：每段窗口分配 < 8192 字节，且第二段 ≤ 第一段 + 1024（允许固定噪声、不得随帧增长）。
  - 候选池复用断言（`AssertCandidatePoolReused`）：`_candidates` 列表实例不变（`Is.SameAs`）、`Count` 固定为 5、每个索引上的 `NpcSocialCandidate` 与窗口前保存的引用 `ReferenceEquals` 为同一对象 —— 证明 `BuildCandidates` 未创建任何新候选对象。
- 实测日志（三处一致）：
  - 最终全量 `playmode-rerun-full-final4.log`：`[NpcSocialAlloc] realPath window1=0 window2=0 perFrame1=0.00 perFrame2=0.00 candidates=5`
  - 定向单测 `playmode-alloc-realpath.log`（`.ai-tools/test-results/playmode-alloc-realpath.xml`，1/1 通过）与类级定向 `playmode-alloc-social-class.log`（7/7 通过）均为同一行。
  - 即 200 帧窗口分配 **0 字节**、逐帧 **0 字节**，两段一致、不随帧增长；5/5 候选对象实例在窗口前后完全相同。
- 范围说明：测量窗口覆盖协调器帧内的社交子路径（`AdvanceSocialConversations`）；同一帧内其它系统（导航 tick 等）不在该窗口内，本轮未改动它们。
- 消除措施：
  - `NpcSimulationCoordinator`：按 `npcAgents` 索引在 `EnsureRoutineDriverArray`（绑定/数组长度变化时）预分配 `NpcSocialCandidate[] _candidatePool`，并把固定引用放入 `_candidates`；稳定帧 `BuildCandidates` 只更新现有对象字段，不 `new`、不 `ToString()`；`_driversById` 只在重建/懒填充时写入，不再每帧 `Clear`。
  - `NpcSocialConversationDirector.Advance`：删除每帧 `new Dictionary`（改为对 ≤5 候选线性 `TryFind`）；`TryStartInvitation` 改为对候选列表直接双层遍历（无每帧 List/Sort 分配）。对话事件回合（邀请接受、逐句台词、结束、`ToArray`）仍会分配 `Conversation`/`NpcSocialLineAction`/`DialogueMessage` 等对象，属于事件节拍（非稳定帧），允许。
  - `MinTurns` 未使用字段已删除（配置与校验同步移除），design D5 已同步。

## 3. 全量 PlayMode 迭代记录（保留旧 XML 与隔离复跑）

| 运行 | 总数 | 通过 | 失败 | 跳过 | XML 路径 | 说明 |
|---|---:|---:|---:|---:|---|---|
| 首次全量 | 136 | 134 | 1 | 1 | `.ai-tools/test-results/playmode-results.xml` | 1 项玩家移动实时时序失败 `PlayerControllerPlayModeTests.ActualMovementFollowsCameraBasisAndDrivesAnimationFromDisplacement`（释放后速度 2.1） |
| 重跑全量 | 137 | 135 | 1 | 1 | `.ai-tools/test-results/playmode-rerun-full.xml` | 同一测试再次失败 |
| 隔离复跑（玩家移动） | 1 | 1 | 0 | 0 | `.ai-tools/test-results/playmode-isolate-player.xml` | 单测通过 |
| 重跑全量（加测试 teardown 后） | 137 | 135 | 1 | 1 | `.ai-tools/test-results/playmode-rerun-full-final.xml` | 玩家移动测试已通过；改由另一输入驱动用例 `DialogueApproachPlayModeTests.PausedManualInputCancelsApproachWithoutMoving` 失败 |
| 隔离复跑（暂停手动输入） | 1 | 1 | 0 | 0 | `.ai-tools/test-results/playmode-isolate-pausedmanual.xml` | 单测通过 |
| 全量（上一轮收尾） | 137 | 136 | 0 | 1 | `.ai-tools/test-results/playmode-rerun-full-final2.xml` | 0 failed |
| 补丁后全量 #1 | 137 | 135 | 1 | 1 | `.ai-tools/test-results/playmode-rerun-full-final3.xml` | 1 项失败 `NpcNeedsUtilityPlayModeTests.FormalVillageRunsNeedsUtilityDayLoop`（见 §3.1）；同轮 `FiveNpcTavernContentionInvariantsHold` 用时 78.86s（此前各轮约 60.3s） |
| 隔离复跑（需求效用日循环） | 1 | 1 | 0 | 0 | `.ai-tools/test-results/playmode-isolate-needsdayloop.xml` | 单测通过，duration 146.51s |
| 补丁后全量 #2（最终） | 137 | 136 | 0 | 1 | `.ai-tools/test-results/playmode-rerun-full-final4.xml` | **0 failed**；`FormalVillageRunsNeedsUtilityDayLoop` 146.22s 通过、`FiveNpcTavernContentionInvariantsHold` 60.40s 通过 |
| 验收缺陷修复全量 #1 | 137 | 135 | 1 | 1 | `.ai-tools/test-results/playmode-rerun-full-defectfix.xml` | 1 项失败 `DialogueApproachPlayModeTests.ManualInputCancelsApproachAndRestoresMovement`（见 §3.4） |
| 隔离复跑（手动输入取消接近） | 1 | 1 | 0 | 0 | `.ai-tools/test-results/playmode-isolate-manualcancel.xml` | 单测通过，duration 1.03s |
| 验收缺陷修复全量 #2（最终） | 137 | 136 | 0 | 1 | `.ai-tools/test-results/playmode-rerun-full-defectfix2.xml` | **0 failed**；`ManualInputCancelsApproachAndRestoresMovement` 0.54s 通过 |

### 3.1 补丁后全量 #1 中 `FormalVillageRunsNeedsUtilityDayLoop` 失败的记录

- 观察到的失败（`playmode-rerun-full-final3.xml`）：`NpcNeedsUtilityPlayModeTests.cs:59` 断言失败 —— `Expected: "anchor.tavern.seating_01" But was: "anchor.farm.house_entrance"`。即第 56–58 行 `WaitUntil(...Arrived && TargetAnchorId == anchor.tavern.seating_01, 60f)` 在 60 秒真实时间后超时，超时时 `context.Runtime.TargetAnchorId` 为 `anchor.farm.house_entrance`。该用例 duration 114.65s（在 final2 及此前各次全量中为 146.0–146.3s 通过）。
- 同一次全量中：前一用例 `FiveNpcTavernContentionInvariantsHold` 通过但用时 78.86s（final2 60.42s；此前 12 次全量记录为 56.25–60.42s）。
- 隔离复跑：仅运行 `Hearthvale.Tests.PlayMode.NpcNeedsUtilityPlayModeTests.FormalVillageRunsNeedsUtilityDayLoop` → 1/1 通过，duration 146.51s（`.ai-tools/test-results/playmode-isolate-needsdayloop.xml`）。
- 重跑全量：`playmode-rerun-full-final4.xml` → 137 / 136 passed / 0 failed / 1 skipped，`FormalVillageRunsNeedsUtilityDayLoop` 146.22s 通过、`FiveNpcTavernContentionInvariantsHold` 60.40s 通过。
- 本轮补丁只改 `NpcSimulationCoordinator` 的候选缓冲复用（稳定帧写入的字段集合与此前 `new NpcSocialCandidate{...}` 相同）与 PlayMode 分配测试；未改导航、需求/效用、占用或 Routine 逻辑。该失败的成因未在本次调查中证实（未做基线 worktree 复现或逐帧取证），以上仅记录观察事实与复跑结果。

### 3.2 对 `ActualMovementFollowsCameraBasisAndDrivesAnimationFromDisplacement` 两次失败的记录

- 观察到的失败时状态（临时诊断日志，已移除）：`Release(W)` + 0.25s 后 `CurrentHorizontalVelocity=2.1`（行走速度）；失败时 `controlEnabled=True`、`timeScale=1`、`SimulationDelta≈0.001`、`InputSystem.settings.updateMode=ProcessEventsInDynamicUpdate`、`devices=1`、`Keyboard.current == 测试键盘`，且 `wDown=True`（即等待窗口结束时 W 仍为按下状态）。
- 临时实验中观察到的现象（改动均已还原；样本有限，仅记录现象，不据此下因果结论）：
  - 仅保留逐帧 director 计算/候选构建、不应用 hold/历史 → 该次通过。
  - 仅应用历史写入、不应用 hold → 该次通过。
  - 仅应用 hold、跳过历史 → 该次失败。
  - hold 标志位设置但 `NpcRoutineDriver.Update/HandleHourChanged` 不跳过 → 该次通过。
  - hold 启用时也曾通过一次。
- 测试卫生（未改断言/未删测试）：在 `NpcSocialConversationPlayModeTests` 增加 `[UnityTearDown] CleanupAfterSocialTest()`：重置会话导演（`ConversationDirector.Reset()`）、释放全部 NPC 驱动 hold、并 `UnloadVillageIfLoaded()` 卸载 Village。加入后“NpcSocialConversation 类 + PlayerController 类”配对 16/16 通过；随后全量 `playmode-rerun-full-final2.xml` 与 `playmode-rerun-full-final4.xml` 中该用例均通过。
- 说明：`PlayerControllerPlayModeTests` 已恢复为仓库原样（临时诊断日志已 `git restore` 清除）。失败成因未在本次调查中证实；本 Change 未修改玩家输入/控制逻辑。

### 3.3 对 `PausedManualInputCancelsApproachWithoutMoving` 失败的记录与基线证据

- 观察到的失败（`playmode-rerun-full-final.xml`）：暂停下手动输入未在等待窗口内取消接近（`[UnityTest]` + `InputTestFixture` 输入用例）。
- 隔离复跑：`playmode-isolate-pausedmanual.xml` → **1/1 通过**。
- 基线事实（仓库既有历史 XML，均早于本 Change）：
  - `CameraSystemInputHandoffPlayModeTests.HeldKeysFocusTextAndMouseInputTransferWithoutDuplicateControl` 在 12-21、12-25、12-28、12-29 多次失败并复跑通过；
  - `DialogueInputAndHistoryPlayModeTests.DialogueInputFocusSuppressesWasdAndArmsOnlyAfterUnsuppressedZeroIntentFrame` 在 12-29/12-30 多次失败并复跑通过；
  - 本用例 `DialogueApproachPlayModeTests.PausedManualInputCancelsApproachWithoutMoving` 亦在 12-29 `playmode-dialogue-approach-all-1.xml` 失败过，并在之后基线通过。
- 随后全量 `playmode-rerun-full-final2.xml`、`playmode-rerun-full-final4.xml` 中该用例通过、全量 0 failed。本 Change 未改输入系统/玩家控制/接近逻辑；失败成因未在本次调查中证实。

### 3.4 验收缺陷修复全量 #1 中 `ManualInputCancelsApproachAndRestoresMovement` 失败的记录与基线证据

- 观察到的失败（`playmode-rerun-full-defectfix.xml`）：`DialogueApproachPlayModeTests.cs:228` 断言失败 —— `manual input cancels the approach` `Expected: False But was: True`。即 `Press(_keyboard.wKey)` 后经过 2 帧，`approach.IsActive` 仍为 `True`（接近未被手动输入取消）；该用例 duration 0.32s（正常通过时约 0.5–1.0s）。
- 基线事实（仓库既有历史 XML，早于本 Change）：同一用例在 `playmode-dialogue-approach-all-1.xml`（12-29）即失败过，并在其后的基线运行及本 Change 此前 4 次全量（`playmode-rerun-full.xml`、`playmode-rerun-full-final.xml`、`playmode-rerun-full-final2.xml`、`playmode-rerun-full-final4.xml`）中均通过。
- 隔离复跑：仅运行 `Hearthvale.Tests.PlayMode.DialogueApproachPlayModeTests.ManualInputCancelsApproachAndRestoresMovement` → 1/1 通过，duration 1.03s（`.ai-tools/test-results/playmode-isolate-manualcancel.xml`）。
- 重跑全量：`playmode-rerun-full-defectfix2.xml` → 137 / 136 passed / 0 failed / 1 skipped（`result=Passed`，916.22s），该用例 0.54s 通过；同轮 `PausedManualInputCancelsApproachWithoutMoving` 0.29s 通过、`ActualMovementFollowsCameraBasisAndDrivesAnimationFromDisplacement` 1.05s 通过。
- 本轮缺陷修复只改 `MockNpcConversationLineSource`、`DialogueFailureText`（新增 NPC 对话中性文案）与 `DialogueConversationStore` 的 NPC 失败文本调用点，以及对应测试与 spec/design；未改输入系统、玩家控制或接近逻辑。该失败的成因未在本次调查中证实，以上仅记录观察事实与复跑结果。

## 4. 场景 / 资产 Validator

- `VillageNavigationValidator`：`errors=0; anchors=21; bridges=2`（ok=True）。
- `VillageArtVillageValidator`：`PASS; Errors: 0`（ValidateFormalScene）。
- `RuntimeScenePolicy`：未新增组件类型；场景仅新增 1 行 `NpcDialoguePanelController.simulationCoordinator` 引用；既有场景合同测试随全量 EditMode 通过。
- `check-repository`：PASS（Assets 均有 .meta；无敏感文件）。
- 说明：以上 Validator 在 Apply 轮执行；本轮补丁只改 C# 代码与测试，未改场景/资产/策略，故未重跑。

## 5. Windows Development Build + Smoke（最终代码重跑）

- `scripts/ai/unity.ps1 -Action build-windows` 成功（`build-windows.log`：`Build Finished, Result: Success.`、`Windows development build succeeded: D:\codes\Unity\Hearthvale\Builds\Windows\Hearthvale.exe (159600692 bytes, 00:00:08.4438137)`）→ `Builds/Windows/Hearthvale.exe`；`Hearthvale_Data/Managed/Hearthvale.LLM.dll` 与 `Hearthvale.Presentation.dll` 时间戳 2026-12-31 13:14:14（已含候选池化与验收缺陷修复）。
- Smoke（缺陷修复轮重跑）：隐藏启动 `Builds/Windows/Hearthvale.exe` 约 9s 后关闭；`Player.log` 45 行 / 2892 bytes，异常关键字匹配 **0**。

## 6. 截图

- 自动截图 1 张：`docs/evidence/phase3-npc-social-conversation/npc-npc-history-panel-auto.png`（详见 `SCREENSHOTS.md`）。
- **明确标注：自动截图、非人工验收；人工 Game View 验收仍待负责人执行。**

## 7. 验收缺陷修复（2026-12-31，负责人 Game View 验收发现：Mock 台词重复失败 + 失败文案）

### 根因确认

- 现象（Game View 验收）：历史出现系统失败记录 `[D1 18:29] 系统（MOCK · MockNpcConversationLineSource · 失败: InvalidOutput）> 回复校验失败（Dialogue repeats a recent reply.）；可再次点击快捷短语或发送消息重试。`。
- 根因：`MockNpcConversationLineSource.DeterministicIndex(request, templates.Length)` 仅按 `(speakerNpcId, listenerNpcId, turnIndex)` 哈希取模选模板，同一对 NPC 每次对话的第 0 句（以及各固定回合）总是同一句；第二次对话时该句落入 `request.RecentSpeakerReplies`（导演保留的最近 3 条自身台词）去重窗口 → `DialogueResponseValidator` 返回 `DialogueValidationError.DuplicateOwnReply` / `Dialogue repeats a recent reply.` → `InvalidOutput` → 对话立即结束。同时 NPC↔NPC 系统失败记录复用了玩家对话的 `DialogueFailureText.ForMessage`，带出“可再次点击快捷短语或发送消息重试”的玩家操作提示。

### 修复

- `MockNpcConversationLineSource.Generate`：从 `DeterministicIndex` 起点按顺序尝试该意图的模板（`continue` 8 条 / `leave` 5 条），逐条渲染并交 `DialogueResponseValidator` 校验，取第一条通过者；仅当失败为 `DuplicateOwnReply` 时尝试下一模板；其它校验错误如实返回失败（不掩盖）；当全部模板都与最近自身台词重复时如实返回 `InvalidOutput` 失败、不伪造台词；相同输入（含最近自身台词列表）同输出，无随机/时钟/网络。
- `DialogueFailureText.ForNpcConversationMessage`（`LlmContracts.cs`）：NPC↔NPC 失败记录专用中性文案 —— `InvalidOutput` → `NPC 对话中断：台词校验失败（原因）`；其它失败分类为 `NPC 对话中断：…` 中性说明（无玩家重试提示）。`DialogueConversationStore.AppendNpcConversationSystemFailure` 改用该函数；玩家对话的 `ForMessage` 文案不变。
- 同步 delta specs：`llm-dialogue-provider`（Mock 台词确定性避开最近自身台词 + NPC 失败中性文案）、`npc-social-conversation`（连续多轮不因首句重复失败 + 失败记录中性文案）与 `design.md` D4/D7/D10/Risks、`tasks.md` §11。

### 新增/修改测试（EditMode）

- `NpcConversationLineSourceTests`：`MockLineSourceSkipsRecentRepliesDeterministically`、`MockLineSourceFailsHonestlyWhenEveryTemplateIsRecent`、`MockLineSourceSurfacesNonDuplicateValidationErrorsAsIs`。
- `NpcSocialConversationDirectorTests`：`SamePairCompletesThreeConsecutiveConversationsWithMockLineSource`（同一对 NPC 经冷却后连续 3 轮对话；每轮 4–6 句全部成功、无失败记录；同一说话者首句不与最近自身台词重复）。
- `DialogueRuntimeNpcConversationTests`：`NpcConversationFailureTextIsNeutralAndKeepsStructuredFields`（文本 `NPC 对话中断：台词校验失败（Dialogue repeats a recent reply.）`，不含“快捷短语/重试”，保留失败分类、原因、来源 Provider、对方与权威时间）；`AppendFailureIsVisibleOnBothHistories` 增补“不含玩家重试提示”断言。
- 既有断言未删、未跳过。

### 回归结果（缺陷修复轮）

- 定向 EditMode（3 个类）：**23 / 23 passed / 0 failed / 0 skipped** → `.ai-tools/test-results/editmode-npc-conversation-defectfix.xml`
- 全量 EditMode：**393 / 367 passed / 0 failed / 26 skipped** → `.ai-tools/test-results/editmode-results.xml`
- PlayMode `NpcSocialConversationPlayModeTests` 类：**7 / 7 passed** → `.ai-tools/test-results/playmode-npcsocial-defectfix.xml`
- 全量 PlayMode #1（`playmode-rerun-full-defectfix.xml`）：137 / 135 passed / 1 failed / 1 skipped（输入驱动用例 `ManualInputCancelsApproachAndRestoresMovement` 失败，见 §3.4）
- 隔离复跑：1/1 通过 → `.ai-tools/test-results/playmode-isolate-manualcancel.xml`
- 全量 PlayMode #2（最终，`playmode-rerun-full-defectfix2.xml`）：**137 / 136 passed / 0 failed / 1 skipped**（result=Passed，916.22s）
- 分配实测仍为：`[NpcSocialAlloc] realPath window1=0 window2=0 perFrame1=0.00 perFrame2=0.00 candidates=5`（`playmode-rerun-full-defectfix2.log`）
- Build + Smoke：见 §5（最终代码重跑）。


## 8. 验收 UI 小修（2026-12-31：DialogueStatus 与 History 文本重叠）

- 来源：负责人 UI 文本验收不通过 —— `NpcRosterPanel/Body/DialogueStatus`（输入行下方单行状态）与 `History` 文字重叠（状态 rect 底 -372 与 History 顶 -372 零间距，且 TMP 12pt 行高溢出 18px 矩形）。
- 场景修复（仅经 Unity Editor/MCP 改 RectTransform/TMP 属性，保留 GUID，不新增对象/组件，RuntimeScenePolicy 不变）：
  - `DialogueStatus`：`m_SizeDelta` 18 → 22（anchoredPosition 保持 (380,-354)），TMP `m_overflowMode` 0(Overflow) → 1(Ellipsis)，`enableWordWrapping` 保持 false。
  - `History`：`m_AnchoredPosition` -372 → -382，`m_SizeDelta` 92 → 86。
  - 复核：InputRow 底 -350 → 状态顶 -354（4px）；状态底 -376 → History 顶 -382（6px ≥ 4px）；History 底 -468 → FocusNote 顶 -532（64px）；FocusNote 底 -552，面板高 560（8px 余量）。
  - `git diff` 场景改动：5 insertions / 4 deletions（仅上列 4 个属性行 + 前一轮 `simulationCoordinator` 引用行）。
- 新增断言：
  - EditMode `NpcRosterContractTests.DialogueStatusRowClearsHistoryAndEllipsizesSingleLine`：状态 rect 底在 History 顶之上（间距 ≥2px）、状态在输入行之下、History 不与 FocusNote/面板冲突、状态 `overflowMode=Ellipsis` 且单行、字号 12、宽 360。
  - PlayMode `NpcSocialConversationPlayModeTests.StatusLineNeverOverlapsHistoryText`：真实 busy 拒绝显示“正在和…交谈，稍后再试”+ 直接渲染“正在接近 米拉…”与最长状态“托马斯正在和欧文交谈，稍后再试”，断言状态 rect 底 ≥ History rect 顶且间距 ≥2px、状态单行、`preferredHeight ≤ rect 高度`、`preferredWidth ≤ rect 宽度`、状态渲染文本底高于 History 首行渲染顶。
- 测试（定向 XML）：
  - EditMode `NpcRosterContractTests`：**9 / 9 passed / 0 failed / 0 skipped** → `.ai-tools/test-results/editmode-status-layout.xml`
  - PlayMode `NpcSocialConversationPlayModeTests` + `NpcDialoguePlayModeTests` + `DialogueInputAndHistoryPlayModeTests`（+ 临时截图用例）：**27 / 27 passed / 0 failed / 0 skipped** → `.ai-tools/test-results/playmode-status-layout.xml`
  - 说明：本轮只跑需求指定的定向用例（场景合同 + 3 个相关 PlayMode 类），未重跑全量；§1 全量数字仍为上一轮（缺陷修复轮）结果，本 UI 小修未改 C#/资产行为，仅改场景 UI 属性与新增测试。
- 截图：`docs/evidence/phase3-npc-social-conversation/npc-status-above-history-auto.png`（1280×720，272,358 bytes；自动截图，非人工验收；状态行“正在接近 米拉…”位于历史首行上方、不重叠）。


## 9. 验收 UI 补丁 2（2026-12-31：History 垂直居中向上溢出压状态行）

- 负责人复验截图仍重叠：状态行“接近失败：被阻挡，无法继续前进。”压在第一行历史上。
- 根因（已核对 + 实测）：`History` TMP 原为 `m_VerticalAlignment=512`（Middle）+ `overflowMode=0`（Overflow）。3 条各两行的 NPC 对话历史在 360 宽、fontSize 13 下实测 `preferredHeight = 113.0`（font 12 为 86.9），超过原 86 高矩形；Middle 垂直居中使超出部分同时向上下溢出，向上即压到状态行。`DialogueStatus` 同为 Middle。
- 场景修复（仅经 Unity Editor/MCP 改 RectTransform/TMP 属性，保留 GUID/对象/组件类型，RuntimeScenePolicy 不变）：
  - `History` TMP：`m_VerticalAlignment` 512→256（Top）、`m_overflowMode` 0→1（Ellipsis）；`History` RectTransform `m_SizeDelta` 86→116（anchoredPosition 保持 (380,-382)，底边 -498）；fontSize 保持 13。
  - `DialogueStatus` TMP：`m_VerticalAlignment` 512→256（Top）；保持单行/Ellipsis/高 22/y=-354。
  - 复核：状态底 -376 → History 顶 -382（6px ≥4px）；History 底 -498 → FocusNote 顶 -532（34px ≥8px）；FocusNote 底 -552 在面板高 560 内（8px）。
  - 场景 diff（vs HEAD）：8 insertions / 7 deletions —— UI 部分为 4 个属性行（History 高度、History 对齐/溢出、状态对齐）+ 前几轮既有改动（状态尺寸/溢出、History 位置）。
- 断言加强：
  - EditMode `NpcRosterContractTests.DialogueStatusRowClearsHistoryAndEllipsizesSingleLine`：状态 rect 底在 History 顶之上且间距 ≥4px；History 与 FocusNote 间距 ≥8px；History/状态 TMP `verticalAlignment=Top`、History `overflowMode != Overflow`；History 高度 ≥100；均在面板内。
  - PlayMode 新增 `NpcSocialConversationPlayModeTests.StatusLineNeverCoveredByTallHistoryText`：构造与截图相同的 3 条各两行历史 + 状态“接近失败：被阻挡，无法继续前进。”，断言 History 渲染行数 ≥3、顶对齐、**渲染内容顶不高于 History 框顶（不向上溢出）**、状态渲染底 < 历史渲染顶、`preferredHeight ≤ 框高或溢出模式裁切`；保留既有 `StatusLineNeverOverlapsHistoryText`。
- 测试（定向 XML）：
  - EditMode `NpcRosterContractTests`：**9 / 9 passed / 0 failed** → `.ai-tools/test-results/editmode-status-layout2.xml`
  - PlayMode `NpcSocialConversation` + `NpcDialogue` + `DialogueInputAndHistory`（+ 临时截图用例）：**28 / 28 passed / 0 failed** → `.ai-tools/test-results/playmode-status-layout2.xml`
- 截图：`docs/evidence/phase3-npc-social-conversation/npc-status-above-tall-history-auto.png`（1280×720，279,160 bytes；自动截图、非人工验收）：状态“接近失败：被阻挡，无法继续前进。”单行显示，3 条双行历史从其下方开始，不再重叠。