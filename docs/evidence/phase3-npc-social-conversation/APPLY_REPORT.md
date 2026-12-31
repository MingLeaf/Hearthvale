# Phase 3 · NPC↔NPC Social Conversation — Apply Report

- Date: 2026-12-30
- Change: `phase3-npc-social-conversation`（Planning 已人工批准后进入 Apply）
- Baseline: `main @ cd29d10`；工作树干净；无其他活跃 change；strict validate 全绿。
- 状态：**已人工 Game View 验收通过（2026-12-31）**；已归档（`openspec/changes/archive/2026-12-31-phase3-npc-social-conversation/`）并提交（未 push）。

## 实现摘要（严格按 design）

1. 纯 C# `NpcSocialConversationDirector`（`Hearthvale.Presentation.Npc`，无 UnityEngine）：
   - 候选=双方 `Doing` 且非 `HomeRest`/`LeaveRest`、空闲（含玩家请求 pending 视为忙）、冷却过、XZ ≤ 4m、至少一方 `CurrentNeeds.Social ≤ SocialSeekThreshold(70)`；
   - 距离升序 + `NpcId` tie-break；发起者按 D2（单低由低者发起，双低取较小 `NpcId`）；
   - 低频评估（5 模拟秒 / 抵达 Doing 事件），不每帧；
   - 邀请 10 模拟秒超时、接受/拒绝；Active 1.5 模拟秒/句、4–6 句 / ≤20 模拟秒 / `leave` 结束；冷却 60 模拟秒；暂停冻结、倍率由模拟 delta 体现；不改 Needs/Utility/占用/Transform。
2. `Hearthvale.LLM`：
   - 同步 `INpcConversationLineSource` + `MockNpcConversationLineSource`（确定性中文模板、复用 `DialogueResponseValidator` 的 4,096/1–200/括号/控制/最近去重、意图确定性、不联网不读 Key）；
   - `DialogueSpeaker` 追加 `OtherNpc`、`DialogueSourceKind` 追加 `NpcConversation`、`DialogueMessage` 追加 `CounterpartNpcId/CounterpartDisplayName`；
   - `DialogueRuntime.AppendNpcConversationLine/Failure` 双向镜像写入双方历史（A 历史 A 句 `Npc`+对方 B、B 句 `OtherNpc`+对方 B；B 对称），128 上限/隔离/仅内存不变，失败可见不伪造。
3. `NpcRoutineDriver` 最小 hold：`BeginConversationHold` 仅 `IsBound && Doing` 且非休息生效；hold 时 `Update`/`HandleHourChanged` 提前返回；`EndConversationHold` 后由既有 `TryAdvanceTo` 补算 Needs 并重决策；`Unbind/RecordUnavailable/Shutdown/ForceRebind` 清 hold。
4. `NpcSimulationCoordinator`：`Awake` 创建单实例 `DialogueRuntime`；非暂停真实帧 `ConsumeSimulationFrame` 导航 tick 后驱动 director 并映射 hold/release/历史写入；`OnDisable/OnDestroy/ShutdownBoundRuntime` 单一所有者 Dispose 并清历史；`ReplaceDialogueRuntimeForTests` 供注入迁移。控制型测试（`ApplySimulationFrameForTests`）不驱动社交，避免干扰既有导航控制测试。
5. `NpcDialoguePanelController`：新增指向协调器的序列化引用，惰性解析共享运行时（无协调器回退自建、从不 Dispose 共享实例）；`ReplaceRuntimeForTests` 有协调器时转发、无协调器时替换自建（12 个既有调用点不改语义）；`SubmitPlayerUtterance` 在 `CanInitiateDialogue` 后、接近判定前检查目标 `Active/Inviting` 并可见拒绝；`OnApproachFinished(Arrived)` 在 `SubmitNow` 前二次校验，忙碌则保留草稿、不写历史、不提交、不打断对话、恢复控制；历史渲染 `OtherNpc` 对方名 + “NPC 对话” + 意图 + 时间；稳定帧不 churn。
6. 场景：仅经 Editor 在 `Village.unity` 的 `NpcDialoguePanelController` 增加 1 行指向 `NpcSimulationCoordinator` 的序列化引用；`RuntimeScenePolicy` 未改；GUID 保留。

## 修改文件

修改：
- `Assets/_Project/Scenes/Village.unity`
- `Assets/_Project/Scripts/LLM/LlmContracts.cs`
- `Assets/_Project/Scripts/LLM/DialogueConversationStore.cs`
- `Assets/_Project/Scripts/LLM/DialogueRuntime.cs`
- `Assets/_Project/Scripts/Presentation/Navigation/NpcRoutineDriver.cs`
- `Assets/_Project/Scripts/Presentation/Navigation/NpcSimulationCoordinator.cs`
- `Assets/_Project/Scripts/Presentation/Npc/NpcDialoguePanelController.cs`

新增（含 .meta）：
- `Assets/_Project/Scripts/LLM/NpcConversationLineSource.cs`
- `Assets/_Project/Scripts/LLM/MockNpcConversationLineSource.cs`
- `Assets/_Project/Scripts/Presentation/Npc/NpcSocialConversationDirector.cs`
- `Assets/_Project/Tests/EditMode/NpcSocialConversationDirectorTests.cs`
- `Assets/_Project/Tests/EditMode/NpcConversationLineSourceTests.cs`
- `Assets/_Project/Tests/EditMode/DialogueRuntimeNpcConversationTests.cs`
- `Assets/_Project/Tests/PlayMode/NpcSocialConversationPlayModeTests.cs`

## 已知限制 / 风险

- 台词为同步确定性 Mock，观感有限；真实 LLM 需异步扩展 seam（未来 Change）。
- 社交门槛 + 冷却降低但未完全消除低社交相邻工位的重复感。
- 对话不产生社交收益（本 Change 不新增需求速率）。
- 未做人工 Game View 验收；无人工截图（PlayMode 断言为证据）。

## 下一步

负责人 Game View 人工验收：观察模式无输入自动 NPC↔NPC 对话、双方历史、结束后恢复 Routine、玩家对对话中 NPC 提交被拒（含接近到达二次校验）。验收通过后再进入 Archive 与正式 Specs / DECISIONS 同步；本 Change 不提交。

## Apply 收尾補证（2026-12-30 第二轮）

- **消除逐帧分配**：
  - `NpcSimulationCoordinator` 绑定/数组变化时缓存每名 NPC 的 `NpcId`/`DisplayName`/`Occupation` 字符串，`_driversById` 不再每帧清空重建。（注：第二轮时 `BuildCandidates` 仍每帧 `_candidates.Add(new NpcSocialCandidate{...})`，已被 2026-12-31 第三轮改为按索引池化复用，见文末。）
  - `NpcSocialConversationDirector.Advance` 删除每帧 `new Dictionary`，改为 ≤5 候选线性查找；选择阶段改为对候选列表直接双层遍历（无每帧 List/Sort 分配）。
  - 新增 PlayMode 断言 `StableFramesDoNotAllocatePerFrameInSocialPath`（第二轮版本走 `AdvanceSocialWithCandidatesForTests` 合成候选，未覆盖 `BuildCandidates`；已被 2026-12-31 第三轮改写为真实每帧社交路径，见文末）。
- **MinTurns 清理**：删除未使用的 `NpcSocialConversationConfig.MinTurns` 及其校验（spec 以 `MaxTurns` 表达 4–6 句上限），design D5 同步；测试同步去掉 `MinTurns` 赋值。
- **缩进修正**：`NpcDialoguePanelController` 的 `if (!TryGetWorldSnapshot(out var snapshot))` 缩进对齐。
- **测试卫生与全量回归**：为 `NpcSocialConversationPlayModeTests` 增加 `[UnityTearDown]`（重置对话导演、释放 hold、卸载 Village）；加入后在配对与全量复跑中相关输入用例通过。对输入驱动用例的失败按“隔离复跑 + 基线证据”记录（仅记录观察事实，成因未证实；详见 `TEST_RESULTS.md` §3）。
- **自动截图**：`docs/evidence/phase3-npc-social-conversation/npc-npc-history-panel-auto.png`（自动截图、非人工验收；历史面板显示对方名/“NPC 对话”/意图/时间），详见 `SCREENSHOTS.md`。
- **最终验证**：EditMode `388/362/0/26`（`.ai-tools/test-results/editmode-results.xml`）；PlayMode `137/136/0/1`（`.ai-tools/test-results/playmode-rerun-full-final2.xml`）；Validator NAV `errors=0; anchors=21; bridges=2`、ART `PASS/0`；`check-repository` PASS；Windows Development Build `Builds/Windows/Hearthvale.exe` + smoke（Player.log 45 行、异常匹配 0）。
- 仍**未 Archive、未改正式 Specs、未 commit/push**；人工 Game View 验收待负责人执行。

## Apply 收尾补证（2026-12-31 第三轮：候选池化 + 真实路径分配断言）

- **候选池化（消除评审指出的残余每帧 `new`）**：
  - `NpcSimulationCoordinator`：新增 `NpcSocialCandidate[] _candidatePool`。在 `EnsureRoutineDriverArray()`（绑定/数组长度变化时）按 `npcAgents` 索引各 `new NpcSocialCandidate()` 一次，并把固定引用加入 `_candidates`；已解析定义的 agent 同时写入 `_npcIdCache/_displayNameCache/_occupationCache`。
  - `BuildCandidates()` 不再 `Clear`/`Add(new ...)`：逐索引取 `_candidatePool[index]` 只更新 `NpcId/DisplayName/Occupation`（取自字符串缓存）、`X/Z/IsDoing/IsResting/Social/ExternallyBusy`；未解析定义的 agent 解析后一次性懒加入 `_candidates`（`Contains` 仅此路径调用）。`ResetSocialState()` 同步清空池。
  - 测试钩子：`internal IReadOnlyList<NpcSocialCandidate> CandidateBufferForTests => _candidates;`、`internal void AdvanceSocialFrameForTests(double simulationDeltaSeconds) => AdvanceSocialConversations(simulationDeltaSeconds);`。
- **分配测试改写为真实每帧路径**：`NpcSocialConversationPlayModeTests.StableFramesDoNotAllocatePerFrameInSocialPath` 不再使用 `AdvanceSocialWithCandidatesForTests` 合成候选。等待协调器 `IsBound` 后，以 `AdvanceSocialFrameForTests(0.0001d)` 驱动 `AdvanceSocialConversations`（即非暂停真实帧 `ConsumeSimulationFrame(..., advanceSocial: true)` 的同一路径：`BuildCandidates` → `DetectArrivals` → `director.Advance` → `ApplySocialTick`）。配置使窗口内不产生邀请/会话对象；warmup 200 次，两段各 200 次用 `GC.GetAllocatedBytesForCurrentThread` 采样；新增 `AssertCandidatePoolReused` 断言 `_candidates` 列表实例不变、`Count` 固定为 5、每个索引对象与窗口前保存的引用 `ReferenceEquals` 相同（即 `BuildCandidates` 未 new 任何对象）。
  - 实测（最终全量 `playmode-rerun-full-final4.log`、定向 `playmode-alloc-realpath.log`、类级定向 `playmode-alloc-social-class.log` 三处一致）：`[NpcSocialAlloc] realPath window1=0 window2=0 perFrame1=0.00 perFrame2=0.00 candidates=5` → 两段 200 帧窗口均 **0 字节**、逐帧 0 字节；5/5 候选对象引用复用。
  - 说明：测量窗口只覆盖协调器帧内的社交子路径（`AdvanceSocialConversations`）；导航 tick 等其它系统不在窗口内，本轮未改。
- **全量验证（最终代码）**：
  - EditMode `388 / 362 passed / 0 failed / 26 skipped` → `.ai-tools/test-results/editmode-results.xml`。
  - PlayMode 最终全量 `137 / 136 passed / 0 failed / 1 skipped`（`result=Passed`，928.79s）→ `.ai-tools/test-results/playmode-rerun-full-final4.xml`。
  - 补丁后首次全量 `playmode-rerun-full-final3.xml` 出现 1 项失败：`NpcNeedsUtilityPlayModeTests.FormalVillageRunsNeedsUtilityDayLoop`（等待到达 `anchor.tavern.seating_01` 60s 超时，断言时 `TargetAnchorId=anchor.farm.house_entrance`；同轮 `FiveNpcTavernContentionInvariantsHold` 78.86s，偏慢）。按“隔离复跑 + 重跑全量”处理：隔离 `playmode-isolate-needsdayloop.xml` 1/1 通过（146.51s）；重跑全量 `playmode-rerun-full-final4.xml` 该用例 146.22s 通过、全量 0 failed。失败成因未证实，只记录观察事实，不改断言、不跳过（详见 `TEST_RESULTS.md` §3.1）。
  - 定向一致性：`playmode-alloc-realpath.xml` 1/1 通过、`playmode-alloc-social-class.xml` 7/7 通过。
- **Build + Smoke（最终代码重跑）**：`scripts/ai/unity.ps1 -Action build-windows` → `Build Finished, Result: Success.`、`Windows development build succeeded ... (162760412 bytes, 00:00:19.1917543)`；`Hearthvale_Data/Managed/Hearthvale.Presentation.dll` 时间戳 2026-12-31 11:20:03。Smoke：隐藏启动 `Builds/Windows/Hearthvale.exe` 约 9s 后关闭，`Player.log` 45 行 / 2892 bytes、异常关键字 0。
- **文档**：`TEST_RESULTS.md` 更新最新数字/路径/分配实测；§3.2 对输入失败调查的措辞按事实改写（只写观察到的状态与 teardown 后通过，不写未证实的因果）。
- **测试脏文件恢复**：全量 PlayMode/Build 后 `git restore` 了 `Assets/_Project/Fonts/NotoSansSC-Regular SDF.asset`、`Assets/_Project/Settings/Rendering/Hearthvale-URP.asset` 与 `docs/evidence/phase1-camera-system`、`docs/evidence/phase2-npc-runtime-navigation`、`docs/evidence/phase3-camera-occlusion-pass-through`（旧证据）；无 `InitTestScene*` 残留。
- 仍**未 Archive、未改正式 Specs、未 commit/push**；等待负责人人工 Game View 验收。

## 验收缺陷修复（2026-12-31，负责人 Game View 验收发现：Mock 台词重复失败 + 失败文案）

- **现象**（负责人 Game View 验收）：历史出现 `[D1 18:29] 系统（MOCK · MockNpcConversationLineSource · 失败: InvalidOutput）> 回复校验失败（Dialogue repeats a recent reply.）；可再次点击快捷短语或发送消息重试。`，对话随即结束。
- **根因确认**：`MockNpcConversationLineSource.DeterministicIndex` 只按 `(speakerId, listenerId, turnIndex)` 哈希取模选模板 → 同一对 NPC 每次对话第 0 句（及各固定回合）总是同一句 → 第二次对话时该句命中 `request.RecentSpeakerReplies`（最近 3 条自身台词）去重 → `DuplicateOwnReply` / `Dialogue repeats a recent reply.` → `InvalidOutput` → 对话立即结束。同时 NPC↔NPC 失败记录复用玩家 `DialogueFailureText.ForMessage`，带出“可再次点击快捷短语或发送消息重试”。
- **修复**：
  - `MockNpcConversationLineSource.Generate`：从 `DeterministicIndex` 起点按顺序尝试该意图模板（`continue` 8 / `leave` 5），逐条渲染并交 `DialogueResponseValidator` 校验，取第一条通过者；仅 `DuplicateOwnReply` 时试下一模板；其它校验错误如实失败；全部模板与最近台词重复时如实返回失败、不伪造；同输入同输出，无随机/时钟/网络。
  - `DialogueFailureText.ForNpcConversationMessage`（`LlmContracts.cs`）新增 NPC↔NPC 专用中性文案（`InvalidOutput` → `NPC 对话中断：台词校验失败（原因）`；其它分类为 `NPC 对话中断：…`，不含玩家重试提示）；`DialogueConversationStore.AppendNpcConversationSystemFailure` 改用之；玩家对话 `ForMessage` 文案不变。
  - 同步 delta specs（`llm-dialogue-provider`、`npc-social-conversation`）、`design.md`（D4/D7/D10/Risks）与 `tasks.md` §11。
- **测试**：EditMode 新增/扩充 `MockLineSourceSkipsRecentRepliesDeterministically`、`MockLineSourceFailsHonestlyWhenEveryTemplateIsRecent`、`MockLineSourceSurfacesNonDuplicateValidationErrorsAsIs`、`SamePairCompletesThreeConsecutiveConversationsWithMockLineSource`、`NpcConversationFailureTextIsNeutralAndKeepsStructuredFields`，并在 `AppendFailureIsVisibleOnBothHistories` 增补“不含玩家重试提示”断言；既有断言未删、未跳过。
- **回归（缺陷修复轮）**：
  - 定向 EditMode（3 类）`23 / 23 passed` → `.ai-tools/test-results/editmode-npc-conversation-defectfix.xml`。
  - 全量 EditMode `393 / 367 passed / 0 failed / 26 skipped` → `.ai-tools/test-results/editmode-results.xml`。
  - PlayMode `NpcSocialConversationPlayModeTests` 类 `7 / 7 passed` → `.ai-tools/test-results/playmode-npcsocial-defectfix.xml`。
  - 全量 PlayMode #1 `137 / 135 passed / 1 failed / 1 skipped` → `.ai-tools/test-results/playmode-rerun-full-defectfix.xml`：输入驱动用例 `DialogueApproachPlayModeTests.ManualInputCancelsApproachAndRestoresMovement` 失败（`approach.IsActive` 仍为 True；该用例 12-29 `playmode-dialogue-approach-all-1.xml` 亦失败过）。
  - 隔离复跑 `1 / 1 passed`（1.03s）→ `.ai-tools/test-results/playmode-isolate-manualcancel.xml`。
  - 全量 PlayMode #2（最终）`137 / 136 passed / 0 failed / 1 skipped`（`result=Passed`，916.22s）→ `.ai-tools/test-results/playmode-rerun-full-defectfix2.xml`；分配实测仍为 `[NpcSocialAlloc] realPath window1=0 window2=0 perFrame1=0.00 perFrame2=0.00 candidates=5`。
- **Build + Smoke（最终代码重跑）**：`scripts/ai/unity.ps1 -Action build-windows` → `Build Finished, Result: Success.`、`Windows development build succeeded ... (159600692 bytes, 00:00:08.4438137)`；`Hearthvale.LLM.dll` / `Hearthvale.Presentation.dll` 2026-12-31 13:14:14。Smoke：隐藏启动约 9s 后关闭，`Player.log` 45 行 / 2892 bytes、异常关键字 0。
- **测试脏文件恢复**：全量 PlayMode/Build 后 `git restore` 了 `Assets/_Project/Fonts/NotoSansSC-Regular SDF.asset`、`Assets/_Project/Settings/Rendering/Hearthvale-URP.asset` 与 `docs/evidence/phase1-camera-system`、`docs/evidence/phase2-npc-runtime-navigation`、`docs/evidence/phase3-camera-occlusion-pass-through`；并删除测试产生的未跟踪 `docs/evidence/phase3-camera-occlusion-pass-through/observer-building-pass-through/frame-11.png`；无 `InitTestScene*` 残留。
- 仍**未 Archive、未改正式 Specs、未 commit/push**；等待负责人复验。


## 验收 UI 小修（2026-12-31：DialogueStatus 与 History 重叠）

- 负责人 UI 文本验收不通过：`NpcRosterPanel/Body/DialogueStatus` 与 `History` 文字重叠（差 0 间距 + 18px 矩形容纳不下 12pt 行高）。
- 场景（仅经 Unity Editor/MCP 改 RectTransform/TMP 属性，保留 GUID，不新增对象/组件，RuntimeScenePolicy 不变）：
  - `DialogueStatus` sizeDelta y 18→22（anchoredPosition 保持 (380,-354)）、TMP overflowMode 0→1（Ellipsis），wordWrapping 保持 false；
  - `History` anchoredPosition y -372→-382、sizeDelta y 92→86；
  - 复核 InputRow 底 -350→状态顶 -354（4px）、状态底 -376→History 顶 -382（6px）、History 底 -468→FocusNote 顶 -532、FocusNote 底 -552 在面板高 560 内。场景 diff：5 insertions / 4 deletions。
- 测试：EditMode `NpcRosterContractTests.DialogueStatusRowClearsHistoryAndEllipsizesSingleLine`（9/9，`editmode-status-layout.xml`）；PlayMode `NpcSocialConversationPlayModeTests.StatusLineNeverOverlapsHistoryText` + 相关类（27/27，`playmode-status-layout.xml`），断言状态 rect 底 ≥ History rect 顶且间距 ≥2px、状态 TMP 单行/Ellipsis/渲染高度不超矩形、渲染状态文本不与 History 首行重叠。
- 截图：`docs/evidence/phase3-npc-social-conversation/npc-status-above-history-auto.png`（自动截图、非人工验收）。
- 仍**未 Archive、未改正式 Specs、未 commit/push**；等待负责人复验状态行与历史不再重叠。


## 验收 UI 补丁 2（2026-12-31：History 垂直居中向上溢出压状态行）

- 根因：`History` TMP `VerticalAlignment=Middle` + `overflowMode=Overflow`；3 条双行历史在 360px/font13 实测 `preferredHeight=113.0`（font12=86.9）> 原 86 高矩形，居中后向上溢出压到状态行；`DialogueStatus` 亦为 Middle。
- 修复（Unity Editor/MCP，仅 RectTransform/TMP 属性，保留 GUID/对象/组件类型，RuntimeScenePolicy 不变）：History `VerticalAlignment` Middle→Top、`overflowMode` Overflow→Ellipsis、高度 86→116（底边 -498）；DialogueStatus `VerticalAlignment` Middle→Top，保持单行/Ellipsis/高 22/y=-354。复核状态底 -376→History 顶 -382（6px）、History 底 -498→FocusNote 顶 -532（34px）、FocusNote 底 -552 在面板 560 内。场景 diff vs HEAD：8 insertions / 7 deletions（UI 部分 4 属性行 + 前几轮既有改动）。
- 测试：EditMode `NpcRosterContractTests` 9/9（`editmode-status-layout2.xml`）；PlayMode `StatusLineNeverCoveredByTallHistoryText`（3 条双行历史 + “接近失败…”状态，断言历史渲染顶不高于框顶、状态渲染底 < 历史渲染顶、preferredHeight 或溢出裁切）+ 既有 `StatusLineNeverOverlapsHistoryText` 与相关类，共 28/28（`playmode-status-layout2.xml`）。
- 截图：`docs/evidence/phase3-npc-social-conversation/npc-status-above-tall-history-auto.png`（自动截图、非人工验收）。
- 仍**未 Archive、未改正式 Specs、未 commit/push**；等待负责人复验。


## 人工 Game View 验收（2026-12-31）

- 结论：**已人工 Game View 验收通过（2026-12-31）**。
- 验收范围与结果：
  - 观察 / 居民模式下无玩家输入时，NPC↔NPC 自动开始并完成成对短对话；
  - 双方历史均出现镜像记录，含对方名、来源“NPC 对话”、意图与权威时间；
  - 对话结束后双方立即恢复 Routine（按当前时间/需求重决策，不强制回原锚点）；
  - 玩家对正在对话中的 NPC 提交被拒（含接近到达时二次校验，保留草稿、不写历史、不打断对话）；
  - 同一对 NPC 冷却后连续多轮对话均成功，Mock 台词不再因首句重复而失败；
  - NPC↔NPC 失败记录为中性文案（不含玩家“可再次点击快捷短语或发送消息重试”提示）；
  - 状态行 `DialogueStatus` 与 `History` 不再重叠（UI 补丁 1 + 补丁 2 复验通过）。
- 归档：`openspec/changes/archive/2026-12-31-phase3-npc-social-conversation/`；正式 Specs 已同步（新增 `npc-social-conversation`，并合并 `llm-dialogue-provider`/`village-npc-roster-ui`/`dialogue-approach`/`npc-needs-utility` 的 MODIFIED/ADDED）；决策 `D-036`。