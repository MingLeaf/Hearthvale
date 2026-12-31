# Design

## Context

本设计基于 `main @ cd29d10`（`phase3-camera-occlusion-pass-through` 归档提交；工作树干净、`openspec list` 无活跃 change）。当前事实（见 proposal.md 与代码）：

- `NpcSimulationCoordinator`（`[DefaultExecutionOrder(110)]`，`Village/Npcs`）是 NPC 模拟中枢：每消费一个模拟帧，按 `WorldRuntimeSession.LastSimulationDeltaSeconds` 与 `IsPaused` 对 5 名 `NpcRuntimeAgent.NavigationRuntime` 调用 `TickSimulation`/`TickPaused`，并持有共享 `AnchorOccupancy`。暂停时 delta 为 0；`LastSimulationDeltaSeconds` 已是按倍率与日历压缩后的模拟秒。
- `NpcRoutineDriver`（`[DefaultExecutionOrder(120)]`，每名 NPC 各一）在 `Update` 调 `NpcActivityStateMachine.TryAdvanceTo(snapshot)`，`Phase==Doing` 时按当前活动速率积分 Needs，并在小时/活动结束/阈值决策点 `ProcessDecisions` 提交导航；`HandleHourChanged` 也推进决策点。它暴露 `CurrentActivity/CurrentPhase/CurrentTarget/CurrentNeeds/ActivityError`。
- `NpcNavigationRuntime` 暴露 `CurrentPosition/State/TargetAnchorId/Revision` 与 `TryMoveTo/TryCancel`；`NpcRuntimeAgent` 暴露 `NpcId/Definition/NavigationRuntime`。
- `Hearthvale.LLM`（`noEngineReferences`，仅依赖 Core）已有 `DialogueRuntime`（每 `NpcId` 隔离内存历史、`MaxHistoryEntriesPerNpc=128`）、`DialogueConversationStore`、`DialogueResponseValidator`（4,096 字符、1–200 文本元素、括号/动作/控制字符拒绝、最近自身台词去重）、`MockLLMProvider`、`LLMDialogueScheduler`（并发 2/排队 8/5s 超时/一次修复/失败分类）与 `DialogueMessage`（`Speaker=Player|Npc|System`、`SourceKind=FixedOption|MockProvider|ExternalProvider|System|FreeText`）。
- `NpcDialoguePanelController`（`Village/DebugCanvas/NpcRosterPanel`，`[DefaultExecutionOrder(130)]`）当前在 `OnEnable` 自建 `DialogueRuntime(new MockLLMProvider())`，`Update` 中 `DrainCompleted` 并渲染主/历史面板；`SubmitPlayerUtterance` 在 `CanInitiateDialogue` 之后、`ResolveSelectedNpcTransform` 与交谈距离判定之前计算 approach。`OnApproachFinished` 处理 `Arrived` 后调用 `SubmitNow`。
- `RuntimeScenePolicy` 已登记 `NpcSimulationCoordinator`@`Village/Npcs`、`NpcDialoguePanelController`@`Village/DebugCanvas/NpcRosterPanel`、5 名 `NpcRoutineDriver`@`Village/Npcs/<Name>`。

## Goals / Non-Goals

- 目标：交付离线、确定性、可 EditMode/PlayMode 验证的 NPC↔NPC 成对短对话闭环；无人参与（居民/观察/上帝）时照常发生；选择层与台词层作为可替换 seam；不新增场景对象/组件优先。
- 非目标（设计层面边界）：不引入新动机系统、新活动/锚点/寻路、Behavior Tree、真实 Provider、记忆/RAG/好感度/委托/存档/经济；不改 Needs/Utility 评分与占用语义；不改变“NPC 不主动向玩家发起对话、玩家不被邀请/加入”；不改相机、世界时钟或玩家移动权威。

## Decisions

### D1. 落点与所有权：纯 C# director + 既有 `NpcSimulationCoordinator` 宿主，不新增 MonoBehaviour

- 选择/邀请/会话状态机落为**纯 C# 类** `NpcSocialConversationDirector`（无 UnityEngine 引用，可 EditMode 直接测），输入为每帧构造的纯数据快照（`NpcId`、X/Z 浮点位置、`Doing/GoTo/...` 纯枚举、活动类别、`CurrentNeeds.Social`、忙碌、冷却、模拟时间），输出为事件（`StartConversation`/`Turn`/`EndConversation`/`Hold`/`Release`/`Cooldown`）。
- 宿主为**既有** `NpcSimulationCoordinator`（`Village/Npcs`）：非暂停 `ConsumeSimulationFrame` 在导航 tick 之后调用 `director.Advance(delta)`，再把事件映射到 `NpcRoutineDriver` 的 hold 与共享 `DialogueRuntime` 的写入。**不新增 MonoBehaviour、不新增场景对象**，`RuntimeScenePolicy` 无需新增登记。
- **共享 `DialogueRuntime` 所有权迁移（写实）**：
  - **创建**：`NpcSimulationCoordinator` 在 `Awake`（执行序 110，早于面板 130）创建单实例 `DialogueRuntime`；面板不创建共享实例。
  - **解析**：`NpcDialoguePanelController` 新增序列化引用指向该 `NpcSimulationCoordinator`，在首次 `Update`/`OnEnable` **惰性解析**共享运行时；若协调器尚未就绪则本帧跳过、下帧重试，不报致命错误。若无协调器引用（隔离测试），面板回退自建运行时。
  - **销毁**：**单一所有者 Dispose**——协调器负责 Dispose 共享运行时（`OnDisable`/`OnDestroy`/`ShutdownBoundRuntime`），面板只读使用、**从不 Dispose 共享实例**；面板自建回退则由面板自行 Dispose。二者不双重释放。
  - **重载**：协调器 Shutdown 释放共享运行时并清空内存历史；新场景重建全新实例，旧会话/请求/历史不残留。
- 备选：①新增 `NpcConversationRuntime` MonoBehaviour → 需 `RuntimeScenePolicy` 精确登记 + MCP 改场景，违反“不新增场景对象优先”，否决。②协调器直接写面板私有运行时 → 仿真耦合 UI 生命周期，否决。③把 director 放进 `Hearthvale.Agents` → Agents 不得依赖 LLM 台词 seam，且 `NpcRoutineDriver`/`Transform` 属 Presentation，跨层更差，否决。

### D2. 选择层：候选过滤、休息/社交门槛、确定性排序与发起者、低频/事件驱动

- 候选对必须**同时**满足：双方 `Phase==Doing`（静止驻留）、活动属于非离开且非休息（**排除 `HomeRest` 与 `LeaveRest`**，仅如 Work、TavernSocial 可参与）、都不在对话/邀请中、双方冷却已过、水平 XZ 距离 ≤ `4.0m`（可配置）、且**至少一方 `CurrentNeeds.Social ≤ SocialSeekThreshold`**（默认 `70`，范围 0–100，越大越接近满足）。
- 发起者：仅一方 `Social ≤ 阈值` 时由该方发起；双方都达标或都不达标时不因该门槛改变，仍取 `NpcId` 字典序较小者为发起者（但都不达标则不发起）。这避免相邻工位/酒馆在社交已满足时每 60 秒机械重复。
- 确定性：把合格无序对按 `(距离升序, min(NpcId) 升序, max(NpcId) 升序)` 排序取最前，发起者确定，避免双向同时发起。
- 频率：由累计模拟时间驱动，最多每 `SelectionIntervalSimSeconds`（默认 `5` 模拟秒）评估一次，另可在“抵达并进入 Doing”事件后触发一次；绝不每帧轮询，稳定帧不分配。
- **不修改 Needs/Utility 评分、衰减或占用规则**；本 Change 不为对话增加社交收益（门槛只读 `CurrentNeeds.Social`）。复用现有社交需求/酒馆（两座先到先得 + 共享大厅）/集市场景让 NPC 自然聚集产生近距离，**不新造动机系统、不新增寻路**。

### D3. 邀请/接受/超时状态机（世界规则，确定性）

- 状态：`Idle → Inviting(initiator,target,deadline) → Active → Cooldown`。邀请后发起者标为“预留/忙碌”并原地等待（仍 `Doing`）。
- 受邀者在同一/下一个评估节拍按简单规则**接受**（仍满足距离/驻留/非休息/社交门槛/空闲/冷却）或**拒绝**（正在离开/回家、进入 `HomeRest`、已忙碌、已开始导航、或超出距离）。
- 邀请超过 `InviteTimeoutSimSeconds`（默认 `10` 模拟秒）无应答 → 取消，双方无副作用，发起者清预留并进入短暂重试冷却。接受 → 双方进入 `Active` 并同时 hold。

### D4. 台词层：同步 Mock seam（本 Change）与未来异步扩展

- 在 `Hearthvale.LLM` 定义纯 C# 台词 seam：`INpcConversationLineSource.Generate(NpcConversationLineRequest)`，本 Change 为**同步**实现，请求含双方显示名/职业、上一句可选、回合序号、最近自身台词、尝试序号与通用反馈，返回 `NpcConversationLineResult`（成功为 `DialogueResponse`，失败为 `DialogueFailureKind/DialogueValidationError`）。
- 默认 `MockNpcConversationLineSource`（`noEngineReferences`，确定性）：以 `(speaker,listener,turn)` 确定性哈希为起点，按顺序尝试 `continue`（8 条）/`leave`（5 条）中文模板，逐条渲染并**复用 `DialogueResponseValidator`**（4,096/1–200/括号/动作/控制字符/最近自身台词去重）校验，取第一条通过校验的台词；仅当失败为“重复最近自身台词”（`DuplicateOwnReply`）时才尝试下一模板，其它校验错误如实失败；当该意图全部模板都与最近自身台词重复时如实返回失败（不伪造）。相同输入（含最近自身台词列表）必须得到相同输出，不使用随机/时钟/网络，绝不联网、不读 API Key；意图 `continue`/`leave` 由确定性规则决定。
- **诚实边界**：真实 LLM 需异步请求/完成（可能耗时、可能失败/超时/取消）。**未来 LLM Change 必须把该同步 seam 扩展为异步**（`Task`/完成回调，或包装既有 `LLMDialogueScheduler`），并让 director 在每回合的模拟时间预算内处理“待完成/超时/失败”。**不得声称本 Change 的同步 seam 可被直接照用**；但 director 的节拍/时长/结束/恢复/世界规则在该扩展后保持不变。失败/非法/超时/取消 MUST 以可见系统记录结算并结束对话，不发布伪造台词。

### D5. 会话时长/句数/意图结束与模拟时间节拍

- `Active` 阶段累计模拟时间 `AccumSeconds`，每满 `TurnIntervalSimSeconds`（默认 `1.5`）产生一句；发起者先句、交替。结束条件（先到者）：句数达 `MaxTurns`（默认 `6`，覆盖 4–6 句上限范围）、或累计达 `MaxConversationSimSeconds`（默认 `20`）、或某句 `intent==leave`。
- 由权威模拟时间驱动：`NpcSimulationCoordinator` 只在未暂停帧用 `LastSimulationDeltaSeconds` 推进（暂停 delta=0 自然冻结；倍率已含在 delta 内），不建立第二时钟、不改 `Time.timeScale`。

### D6. 最小 hold API 与 Routine/Needs 交互

- 给 `NpcRoutineDriver` 增最小 API：`BeginConversationHold()`（仅 `IsBound && Phase==Doing` 时生效，置 `_conversationHold=true`）、`EndConversationHold()`（清标志，令下一次 `Update` 正常 `TryAdvanceTo` 补算并重决策）。`Update` 与 `HandleHourChanged` 在 hold 时提前返回，**不推进 `TryAdvanceTo`、不 `ProcessDecisions`、不 `ObserveNavigationRuntime`**。
- 保留 Needs 语义：hold 期间不积分需求；释放后由既有 `TryAdvanceTo(snapshot)` 从上次时间补算到当前时间（按当前活动速率），并因跨过的小时/活动结束/阈值产生决策——即“自然补算 + 重新决策”，不强制回原锚点。**不修改 Needs/Utility 评分与衰减、不新增“对话”活动、不改 `AnchorOccupancy`、不直接写 Transform**（除既有导航外）。
- 生命周期：`Unbind/RecordUnavailable/Shutdown/ForceRebind` 清除 hold，避免重载后卡死。候选过滤保证只有静止 `Doing` 且非休息的 NPC 被 hold；导航中/离开/休息态不 hold。

### D7. 历史记录契约：双向镜像 + speaker/counterpart/source，128 上限不变

- 扩展 `DialogueMessage`：`DialogueSpeaker` 末尾追加 `OtherNpc=3`（对话另一方 NPC 说了这句）；`DialogueSourceKind` 末尾追加 `NpcConversation=5`；新增可选 `CounterpartNpcId`/`CounterpartDisplayName`（玩家对话默认空）。
- 每句镜像写入双方历史：对 A 的历史，A 说话 → `Speaker=Npc`、`Counterpart=B`；B 说话 → `Speaker=OtherNpc`、`Counterpart=B`。B 的历史对称。每 NPC 仍单列隔离、上限 `128`（超出移除最旧）、仅内存、场景重载 `Dispose` 清空、不持久化、不进入 Needs/Utility/认知。
- `DialogueRuntime` 新增受控追加 API：接收已校验的 `DialogueResponse` 或原文 + 双方身份，复用 `DialogueResponseValidator`（含对说话者最近自身台词去重），成功则向双方各追加一条带 `NpcConversation` 来源的记录；非法/失败追加双方系统失败记录。NPC↔NPC 系统失败记录的文本为中性说明（`DialogueFailureText.ForNpcConversationMessage`，如“NPC 对话中断：台词校验失败（原因）”），与玩家对话的失败文案（含“可再次点击快捷短语或发送消息重试”）**分开**，并保留失败分类、原因、来源 Provider、对方与权威时间。渲染层 `AppendMessage` 对 `OtherNpc` 显示对方名与 `NPC对话` 标签。

### D8. 玩家接入限制：提交前与到达时双重校验

- 面板 `SubmitPlayerUtterance` 在 `CanInitiateDialogue` 之后、`ResolveSelectedNpcTransform`/距离判定（即**启动自动接近前**）检查目标 `NpcId` 是否处于 `Active`/`Inviting`。若是 → `SetStatus("…正在和…交谈，稍后再试")`，直接返回，不接近、不提交、不写历史，且不改会话。
- **到达时二次校验**：`OnApproachFinished(ApproachOutcomeKind.Arrived)` 在调用 `SubmitNow` 之前再次校验目标是否已进入 NPC↔NPC 对话；若已忙碌 → 显示可见原因、**保留玩家草稿**（不清空输入框）、不写历史、不提交、不打断该 NPC↔NPC 对话，恢复玩家控制。若仍空闲 → 正常 `SubmitNow`。
- 历史面板只读渲染 NPC↔NPC 记录（D7）；NPC 仍不主动向玩家发起、玩家不自动被邀请/加入；观察模式仍禁用玩家对话入口（既有规则不变）。
- **已定（V1 最小 UI）**：不在名册详情新增“交谈中”标签；NPC↔NPC 状态只通过历史面板与系统记录体现。后续如需状态标签，另开 Change。

### D9. 与 ai-town 的取舍

- ai-town 用 LLM 的 `BehaviorDecision`（`invite(targetPlayerId)`，见 `behaviorDecision.ts`）在**候选列表**里选目标，游戏侧校验 `candidateIds`/可用性并做 `CONVERSATION_COOLDOWN`/`lastInviteAttempt` 冷却（见 `agentOperations.ts`）；会话为多人 `Conversation`/`ConversationMembership`，有 `TYPING_TIMEOUT`、`CONVERSATION_DISTANCE=1.3`、`MAX_CONVERSATION_MESSAGES=8`、`MAX_CONVERSATION_DURATION`（见 `constants.ts`），并在结束后 `rememberConversation` 写记忆。
- 本 Change **借鉴其分层思想**：把“选谁/发起”当作候选约束下的选择层、把“说什么”当作台词层、游戏侧始终权威校验候选/忙碌/距离/冷却。**不照搬**：本轮选择层与台词层均为确定性 Mock（离线、无网络/API Key），2 人短会话（非多人成员模型），无记忆/反思/好感度写入，节拍用**权威模拟时间**（不采用真实时钟 `TYPING_TIMEOUT`），距离阈值取 `~4m`，并新增“排除休息/睡眠 + 社交门槛”。因此实现更小、更可测，但不具备 ai-town 的多人会话、记忆与真实 LLM 行为。

### D10. 确定性与测试策略

- 选择/接受/超时/冷却/句数/时长/结束/暂停/倍率全部为纯函数式确定性：相同快照与序列 → 相同结果；`director` 与台词来源均可注入测试替身。
- EditMode：候选过滤（含排除 `HomeRest`/`LeaveRest`）、社交门槛、排序 tie-break、发起者、接受/拒绝、超时、一次一会话、冷却、句数/时长/`leave` 结束、暂停/倍率、`TryAdvanceTo` 补算与重决策、hold 生命周期、记录镜像/上限/去重/失败可见；**同一对 NPC 连续 ≥3 轮对话均成功（Mock 台词按确定性起点避开说话者最近自身台词、首句不重复失败）、全部模板与最近台词重复时如实失败不伪造、NPC↔NPC 失败记录为中性文案且不含玩家重试提示**。
- PlayMode：正式 Village 观察模式无输入自动发生（用确定性布置让两人靠近）、双方历史正确、结束后恢复 Routine、**玩家对对话中 NPC 提交被拒（含接近到达时二次校验）且不启动/继续提交**、重载清空、稳定帧不 churn；**对话期间 Needs/占用/其他 NPC 不受影响，释放后按既有规则补算**。

## Risks / Trade-offs

- [台词机械/重复] → 多模板确定性轮换 + 从哈希起点顺序跳过与“最近 3 条自身台词”重复的模板（同一对 NPC 连续多轮对话不再因首句重复而校验失败）+ 社交门槛 + 冷却共同降低重复；仍承认 V1 观感有限（模板池有限，最近窗口外的旧句可能再次出现），且对话本身不增加社交，长期仍可能在持续低社交的相邻工位重复，待真实 LLM 台词层/关系系统替换。
- [NPC 平时不常靠近导致触发稀少] → 复用酒馆先到先得/共享大厅与集市聚集提高相遇；阈值 `4m`、低频扫描与社交门槛共同调参，不加动机系统。
- [hold 与 Routine/Needs 交互复杂] → 只 hold 静止非休息 `Doing`；释放靠既有 `TryAdvanceTo` 补算；边界与重绑清理用 EditMode/PlayMode 覆盖；不新增需求速率。
- [历史上限与 UI 拥挤] → 沿用 128 + 最近 3 条 + “… 更早 N 条” + 独立历史面板；稳定帧不 churn。
- [共享 `DialogueRuntime` 所有权迁移风险] → 协调器单一创建/Awake 先于面板、面板惰性与无协调器回退、单一所有者 Dispose、重载重建；以既有测试迁移表与场景合同复核玩家对话不回归。
- [台词 seam 仅同步] → 本 Change seam 为同步 Mock；真实 LLM 需异步，未来 LLM Change 必须扩展 seam 为异步（或包装 `LLMDialogueScheduler`），director 节拍/世界规则不变，**不是即插即用替换**。
- [协调器职责增多] → 通过纯 C# `director` 与单一 seam 控制复杂度；若后续膨胀，可由独立 Change 再拆分程序集/组件。

## Migration Plan

- 纯新增能力，默认无玩家可见破坏：玩家对话、相机、时钟、Needs/Utility/Routine/导航行为保持不变。
- **Change/命令改名**：change 目录与 validate 命令为 `phase3-npc-social-conversation`；新 capability 仍为 `npc-social-conversation`。证据目录为 `docs/evidence/phase3-npc-social-conversation/`。
- **场景接线（仅 1 行引用）**：经 MCP 在 `Village.unity` 的 `NpcDialoguePanelController` 上新增一个指向 `NpcSimulationCoordinator` 的序列化引用（复用已登记组件与路径，`RuntimeScenePolicy` 不变），并跑场景合同测试确认引用有效。
- **既有测试迁移（不得删测试/断言）**：所有调用 `controller.ReplaceRuntimeForTests(provider[,delay,options])` 的 PlayMode 测试保持调用不变；面板将该方法转发到共享运行时所有者——有协调器时转 `NpcSimulationCoordinator.ReplaceDialogueRuntimeForTests(...)`（Dispose 旧共享实例、注入 provider/delay/options、面板下帧重新解析），无协调器时替换面板自建实例。涉及测试见下表。
- 回滚：移除 `NpcSimulationCoordinator` 的对话驱动与共享运行时注入、恢复面板自建运行时、移除 `DialogueMessage` 新字段/枚举值与 NPC↔NPC 渲染分支；无场景/资产/存档迁移，历史仅在内存，回滚无数据残留。
- 若最终确需新增组件（当前设计不需要）：先登记 `RuntimeScenePolicy` 精确路径、经 MCP 改场景并补策略/合同测试，再实现。

### 既有测试迁移表（`ReplaceRuntimeForTests` 调用点，保持调用不变、注入能力保留）

| 测试文件 | 测试方法 | 迁移方式 |
|---|---|---|
| `DialogueApproachPlayModeTests.cs` | `OutOfRangeSubmitWalksPlayerWithCharacterControllerThenSubmitsMockReplyOnceOnArrival` | 转发协调器注入（有协调器）/面板回退（无） |
| `DialogueApproachPlayModeTests.cs` | `UnreachablePlansFailVisiblyRestoreControlAndAllowRetry` | 同上 |
| `DialogueApproachPlayModeTests.cs` | `StableFramesDoNotGrowProviderCallsPathfindingOrFormatting` | 同上 |
| `DialogueInputAndHistoryPlayModeTests.cs` | `QuickPhraseSendsFixedUtteranceWithHintAndKeepsEditingText` | 同上 |
| `DialogueInputAndHistoryPlayModeTests.cs` | `InvalidInputShowsVisibleReasonAndLeavesHistoryPendingAndRevisionUntouched` | 同上 |
| `DialogueInputAndHistoryPlayModeTests.cs` | `NpcsNeverInitiateDialogueWhileSimulationRuns` | 同上 |
| `NpcDialoguePlayModeTests.cs` | `InvalidOutputAndRetryAreVisibleWithSourceAndIntent` | 同上 |
| `NpcDialoguePlayModeTests.cs` | `TimeoutIsVisibleAndClickingAgainRetries` | 同上 |
| `NpcDialoguePlayModeTests.cs` | `RapidClicksKeepOnlyNewestReply` | 同上 |
| `NpcDialoguePlayModeTests.cs` | `SwitchingNpcRoutesPendingReplyToOriginalNpcOnly` | 同上 |
| `NpcDialoguePlayModeTests.cs` | `SceneReloadDropsPendingDialogueAndKeepsNewHistoryEmpty`（`oldController.ReplaceRuntimeForTests`） | 同上 |
| `NpcDialoguePlayModeTests.cs` | `DialogueIsNonBlockingAndStableFramesDoNotChurn` | 同上 |

## Open Questions

- `4m` 距离、`1.5s/句`、`4–6` 句、`≤20s`、`60s` 冷却、`10s` 邀请超时、`SocialSeekThreshold=70` 等初始参数是否需按试玩回调（当前取建议值，全部配置化）。