# Tasks

## 1. 基线、人工批准与规划校验

- [x] 1.1 复核基线：`git log` 最新含 `cd29d10`、`git status --short` 干净、`openspec list` 无其他活跃 change、`docs/ROADMAP.md` 无冲突；记录命令输出。验证：三命令输出符合预期，否则停止并报告负责人。
- [x] 1.2 确认负责人已人工批准本 Change（`phase3-npc-social-conversation`）的 Proposal/Design/Specs/Tasks 且范围未变化；批准前不得进入后续任务、不改实现/场景/资产/正式 Specs/历史归档。验证：负责人书面批准记录。
- [x] 1.3 运行 `npx openspec validate phase3-npc-social-conversation --type change --strict` 与 `npx openspec validate --all --strict`，确认全绿。验证：两条命令 `0 failed`。

## 2. 纯 C# NPC↔NPC 选择/邀请/会话 director（Hearthvale.Presentation，纯 C#）

- [x] 2.1 新增无 UnityEngine 引用的 `NpcSocialConversationDirector` 与纯数据快照/事件类型（位置 X/Z、驻留阶段纯枚举、活动类别、`CurrentNeeds.Social`、忙碌、冷却、模拟时间）。验证：EditMode 断言类型不引用 UnityEngine，且相同快照两次运行结果一致。
- [x] 2.2 实现候选过滤：双方 `Doing`、**排除 `LeaveRest` 与 `HomeRest`（休息/睡眠不发起对话）**、都不在对话/邀请、冷却已过、`≤4m`、**至少一方 `Social ≤ SocialSeekThreshold`（默认 70）**；确定性排序（距离升序、`NpcId` tie-break）与发起者（仅一方达标由其发起，否则较小 `NpcId`）。验证：EditMode 覆盖排除 `HomeRest`/`LeaveRest`、社交门槛（双高不发起/单低发起）、最近优先、tie-break、忙碌/冷却/超距被排除、同快照恒定。
- [x] 2.3 实现低频/事件驱动评估（`SelectionIntervalSimSeconds` 默认 5 模拟秒，抵达 Doing 后触发一次）而非每帧轮询，稳定帧不分配。验证：EditMode 断言同一模拟时长跨不同帧分布得到相同评估次数与结果。
- [x] 2.4 实现 `Inviting → Active → Cooldown` 状态机：邀请等待、接受/拒绝规则（离开/回家/进入 HomeRest/忙碌/导航/超距拒绝）、`10` 模拟秒超时取消、拒绝/超时无副作用、冷却 `60` 模拟秒。验证：EditMode 覆盖接受、拒绝、超时、无副作用、冷却阻止立即再配。
- [x] 2.5 实现 `Active` 节拍与结束条件（`1.5` 模拟秒/句、`4–6` 句、`≤20` 模拟秒、`leave` 结束；暂停冻结、倍率缩放由传入模拟 delta 决定）。验证：EditMode 覆盖句数/时长/leave 结束、暂停不推进、`1x/2x/4x/10x` 同比例。
- [x] 2.6 声明并测试社交门槛**不修改** Needs/Utility 评分、衰减或占用（不新增“对话”活动或对话需求速率）。验证：EditMode 断言对话前后 Needs 仅按既有集成规则变化，Utility/占用规则不变。

## 3. 台词层（Hearthvale.LLM）：同步 Mock seam + 复用校验 + 失败可见

- [x] 3.1 在 `Hearthvale.LLM`（`noEngineReferences`）新增**同步** `INpcConversationLineSource.Generate(...)` 与 `NpcConversationLineRequest`/`NpcConversationLineResult` 纯 C# 契约（双方显示名/职业、上一句可选、回合序号、最近自身台词、尝试/反馈）。验证：EditMode 断言契约仅含最小上下文，无历史/记忆/好感度/世界快照；程序集仍 `noEngineReferences`。
- [x] 3.2 实现默认 `MockNpcConversationLineSource`：确定性中文模板轮换 + `continue/leave` 确定性意图规则，**复用 `DialogueResponseValidator`**（4,096/1–200/括号/动作/控制字符/最近自身台词去重）。验证：EditMode 断言相同输入相同输出、合法句通过校验、非法句被拒、不创建网络客户端、不读 API Key。
- [x] 3.3 失败/非法/超时/取消路径：返回可见失败分类，由会话以系统记录结算并结束，不发布伪造台词。验证：EditMode 注入失败/超长/括号/重复台词源，断言对话结束且无伪造成功台词。
- [x] 3.4 诚实记录 seam 边界：本 Change 为同步 Mock seam；真实 LLM 需异步请求/完成，未来 LLM Change 必须扩展 seam 为异步（或包装 `LLMDialogueScheduler`），director 节拍/世界规则不变。验证：Design/Specs 一致，无“即插即用、无需改 seam”表述。

## 4. 历史记录契约（Hearthvale.LLM）：speaker/counterpart/source + 双向镜像 + 128

- [x] 4.1 扩展 `DialogueSpeaker`（末尾 `OtherNpc`）、`DialogueSourceKind`（末尾 `NpcConversation`）与 `DialogueMessage`（可选 `CounterpartNpcId`/`CounterpartDisplayName`，玩家对话默认空），不改变既有枚举值。验证：EditMode 断言既有值不变、新值追加末尾、默认构造兼容。
- [x] 4.2 `DialogueRuntime` 新增受控追加 API：校验后向双方各镜像写一条带 `NpcConversation`/说话者/对方/意图/权威时间的记录；非法/失败向双方写系统失败记录。验证：EditMode 断言 A 的历史中 A 句为 `Npc`+对方 B、B 句为 `OtherNpc`+对方 B，B 历史对称。
- [x] 4.3 保证隔离与上限不变：每 `NpcId` 单列、`128` 上限移除最旧、仅内存、场景重载清空，不进入 Needs/Utility。验证：EditMode 断言混合玩家+NPC 记录超 128 仅删最旧且不串 NPC；重载后为空。

## 5. 最小 hold API（NpcRoutineDriver）+ Needs 补算

- [x] 5.1 在 `NpcRoutineDriver` 增 `BeginConversationHold()`/`EndConversationHold()`：仅 `IsBound && Phase==Doing` 生效；hold 时 `Update`/`HandleHourChanged` 提前返回（不 `TryAdvanceTo`/不 `ProcessDecisions`/不 `ObserveNavigationRuntime`）。验证：EditMode 断言 hold 期间无决策/导航/Transform/占用变化。
- [x] 5.2 释放语义：清标志后下一次 `Update` 用当前快照 `TryAdvanceTo` 补算 Needs 并重决策，不强制回原锚点；跨小时边界决策延迟到释放后恰好处理一次。验证：EditMode 覆盖补算数值、单次延迟决策、无 A→B→A 振荡。
- [x] 5.3 生命周期清理：`Unbind/RecordUnavailable/Shutdown/ForceRebind` 清除 hold，重绑不继承旧 hold/待补算。验证：EditMode 覆盖禁用再启用与重绑后无残留。
- [x] 5.4 仅静止 `Doing` 且非休息可 hold、导航中/离开/`HomeRest` 不可 hold。验证：EditMode 断言非 `Doing`/休息态调用不改变状态。

## 6. Presentation 接线：协调器宿主 + 共享 DialogueRuntime 所有权 + MCP 引用

- [x] 6.1 让 `NpcSimulationCoordinator` **在 `Awake`（执行序 110，早于面板 130）创建单实例 `DialogueRuntime`**，并在非暂停 `ConsumeSimulationFrame` 中于导航 tick 之后按 `LastSimulationDeltaSeconds` 驱动 `NpcSocialConversationDirector`，把事件映射为 hold/释放与历史写入。验证：EditMode/PlayMode 断言暂停不推进、倍率缩放、稳定帧不 churn。
- [x] 6.2 `NpcDialoguePanelController` 改为**惰性解析**协调器共享 `DialogueRuntime`（无协调器时回退自建；面板从不 Dispose 共享实例；协调器单一所有者 Dispose）。验证：既有对话 EditMode/PlayMode 全过、无双重释放、无双重历史。
- [x] 6.3 经 MCP 在 `Village.unity` 的 `NpcDialoguePanelController` 上新增**一行**指向 `NpcSimulationCoordinator` 的序列化引用；`RuntimeScenePolicy` 不变；刷新编译并读取 Console。验证：`RuntimeScenePolicy` 合同测试 `errors=0`、场景三角形合同通过、场景仅新增该引用、无 Missing Script/空引用。
- [x] 6.4 迁移既有测试注入：面板 `ReplaceRuntimeForTests(provider[,delay,options])` 在有协调器时转发 `NpcSimulationCoordinator.ReplaceDialogueRuntimeForTests(...)`（Dispose 旧共享、注入 provider/delay/options、面板下帧重解析），无协调器时替换自建实例；design 的“既有测试迁移表”12 个调用点全部保持调用不变。验证：相关 PlayMode 全过、**不删测试/断言、不跳过**。
- [x] 6.5 单一所有者生命周期与重载：协调器 `OnDisable/OnDestroy/ShutdownBoundRuntime` Dispose 共享运行时并清历史；重载重建全新实例，无残留/无迟到回调。验证：PlayMode 重载测试断言历史清空、无重复 Dispose 异常。

## 7. 玩家拒绝与历史显示（面板/名册）

- [x] 7.1 面板 `SubmitPlayerUtterance` 在 `CanInitiateDialogue` 之后、距离/接近判定之前检查目标是否处于 NPC↔NPC `Active`/`Inviting`；是则可见原因拒绝，不接近、不提交、不写历史、不改会话。验证：PlayMode 覆盖近距与远距提交均被拒且未启动接近。
- [x] 7.2 `OnApproachFinished(Arrived)` 在 `SubmitNow` 之前**二次校验**目标是否已进入 NPC↔NPC 对话；已忙碌则可见原因拒绝、**保留草稿**、不写历史、不提交、不打断该对话并恢复控制。验证：PlayMode 覆盖“提交时空闲→接近途中目标转忙→到达被拒”。
- [x] 7.3 `AppendMessage`/历史面板渲染 `OtherNpc`（对方名）与 `NpcConversation`（“NPC 对话”）标签、意图与时间；主面板最近 3 条 + “… 更早 N 条”、完整历史面板只读。V1 **不新增名册详情“交谈中”标签**（最小 UI）。验证：PlayMode/EditMode 断言渲染文本含对方/来源/意图/时间且只读。
- [x] 7.4 稳定帧不重复格式化/布局、不产生台词或 Provider 调用。验证：PlayMode 断言稳定帧格式化计数不增长。

## 8. PlayMode 行为验收（正式 Village）

- [x] 8.1 观察模式无玩家输入自动发生：确定性布置让两名 NPC 在 `≤4m`、`Doing` 非休息且社交达标，断言自动开始并完成对话、双方历史出现镜像记录、全程无玩家操作。验证：PlayMode 用例通过。
- [x] 8.2 结束后恢复 Routine：断言双方退出 hold、按当前时间/需求重决策、不强制回原锚点、进入冷却。验证：PlayMode 用例通过。
- [x] 8.3 玩家拒绝（提交前 + 到达时）：断言提交前对忙碌 NPC 被拒（无接近/无历史）；以及提交时空闲、接近途中目标进入对话时到达回调重校验被拒（保留草稿、不写历史、不打断对话、恢复控制）。验证：PlayMode 用例通过。
- [x] 8.4 对话期间不扰动其它状态：断言对话期间双方 Needs、`AnchorOccupancy` 与其余 3 名 NPC 的 Routine/导航/位置均不受影响；结束后按既有 `TryAdvanceTo` 规则补算。验证：PlayMode 断言数值/状态前后符合预期。
- [x] 8.5 重载清空与稳定帧不 churn：场景卸载重载后所有历史为空；稳定帧无重复格式化或台词生成。验证：PlayMode 用例通过。

## 9. 全量验证、构建与工作树还原

- [x] 9.1 运行 EditMode 全量测试并记录 `total/passed/failed/skipped` 与结果 XML 路径。验证：0 failed，未删/未跳过既有断言。
- [x] 9.2 运行 PlayMode 全量测试并记录结果 XML 路径。验证：0 failed。
- [x] 9.3 运行 `VillageNavigationValidator`（期望 `errors=0; anchors=21; bridges=2`）与 `VillageArtVillageValidator`（期望 PASS/0）、`check-repository`（PASS）。验证：命令输出符合预期。
- [x] 9.4 运行 `npx openspec validate phase3-npc-social-conversation --type change --strict` 与 `npx openspec validate --all --strict`。验证：全绿 `0 failed`。
- [x] 9.5 生成 Windows Development Build 并启动 smoke。验证：构建成功且启动无异常（记录产物与日志路径）。
- [x] 9.6 全量 PlayMode 后还原被测试写脏的已提交文件（**先核对路径再 `git restore`**，仅限已提交且非本 Change 产物）：`Assets/_Project/Fonts/NotoSansSC-Regular SDF.asset`、`ProjectSettings/EditorSettings.asset`、`Assets/_Project/Settings/Rendering/Hearthvale-URP.asset`、`Assets/_Project/Settings/Rendering/Hearthvale-URP-Renderer.asset`、`Assets/_Project/Settings/Rendering/UniversalRenderPipelineGlobalSettings.asset`，以及被写脏的 phase1/phase2 旧证据文件。验证：`git status` 只剩本 Change 目录与新增 `docs/evidence/phase3-npc-social-conversation/`。

## 10. 文档与证据

- [x] 10.1 在 `docs/evidence/phase3-npc-social-conversation/` 写 `APPLY_REPORT.md` 与 `TEST_RESULTS.md`：测试数字**取 JUnit XML**（总/通过/失败/跳过 + 结果路径），Validator/构建/check-repository 输出原样；截图明确标注“自动截图，非人工验收”。验证：证据文件存在且与命令/XML 一致。
- [x] 10.2 按 AGENTS.md 报告修改文件、实际验证、未验证项/风险与下一步建议；未人工验收前不归档、不改正式 Specs。验证：最终回复含四要素。

## 11. 验收缺陷修复（2026-12-31，负责人 Game View 验收发现：Mock 台词重复失败 + 失败文案）

- [x] 11.1 `MockNpcConversationLineSource`：从 `(speaker, listener, turn)` 确定性哈希起点顺序尝试模板，逐条渲染并复用 `DialogueResponseValidator` 校验，取第一条通过者；仅当失败为 `DuplicateOwnReply`（重复最近自身台词）时试下一模板，其它校验错误如实失败；该意图全部模板都与最近自身台词重复时如实失败、不伪造；同输入同输出，无随机/时钟/网络。验证：EditMode 定向通过（`editmode-npc-conversation-defectfix.xml`）。
- [x] 11.2 NPC↔NPC 系统失败记录与玩家失败文案分开：`DialogueFailureText.ForNpcConversationMessage` 输出中性说明（如“NPC 对话中断：台词校验失败（原因）”），不含“可再次点击快捷短语或发送消息重试”；保留来源 Provider、失败分类、原因、对方与权威时间；玩家对话失败文案不变。同步 delta specs（`llm-dialogue-provider`、`npc-social-conversation`）与 design D4/D7/D10/Risks。验证：EditMode 断言中性文案与保留字段。
- [x] 11.3 测试：EditMode 复现同一对 NPC 连续 ≥3 轮对话均成功、首句不重复失败（`SamePairCompletesThreeConsecutiveConversationsWithMockLineSource`）；全部模板与最近台词重复时如实失败（`MockLineSourceFailsHonestlyWhenEveryTemplateIsRecent`）；非重复校验错误如实上报（`MockLineSourceSurfacesNonDuplicateValidationErrorsAsIs`）；NPC↔NPC 失败记录不含玩家重试提示（`NpcConversationFailureTextIsNeutralAndKeepsStructuredFields` 等）；既有断言不删。验证：EditMode 全量 + PlayMode `NpcSocialConversationPlayModeTests` 定向 + 全量 PlayMode 0 failed。
- [x] 11.4 回归与证据：全量 EditMode、PlayMode `NpcSocialConversationPlayModeTests` 类、全量 PlayMode（新 XML 文件名，保留旧 XML）；更新 `TEST_RESULTS.md` / `APPLY_REPORT.md`；全量后 `git restore` 写脏文件；`openspec validate --all --strict`。验证：见最终汇报。

## Workflow follow-up

- 本 Change（`phase3-npc-social-conversation`）仅为 Planning：完成 Proposal/Design/Specs/Tasks 与 strict 校验后停下等人工批准，不进入 Apply。
- 归档前须负责人 Game View 人工验收 NPC↔NPC 自动对话、历史、恢复、玩家拒绝（含到达时二次校验）；归档时再同步正式 Specs 与 `docs/DECISIONS.md`。