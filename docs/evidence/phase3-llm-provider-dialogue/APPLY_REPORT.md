# phase3-llm-provider-dialogue — Apply Report

## 基线、审批与范围

- 基线：`main @ 8c309f2 feat: complete phase 2 npc roster behavior`。
- 负责人已明确批准 Planning 并授权进入 Apply；补充要求已写入 `design.md` 与 `tasks.md`。
- 本轮仅实现已批准的离线 Mock LLM Provider、结构化对话校验/调度/内存历史与 NPC 面板四按钮对话；未接真实 API/网络/API Key，未加入自由文本、记忆/RAG、好感度、委托执行、存档、语音、NPC 间对话或 Behavior Tree。
- 未修改 `WorldClock`、`WorldRuntimeSession`、Player、Camera、NPC Needs/Utility/日程、导航位移、锚点或 NavMesh。
- 人工验收前未执行 `git add`、commit、push 或正式 Specs/Archive；验收后按批准完成正式 Specs 同步、归档与本 Change 收尾提交，不 push。

## 实现结果

### 1. 纯 C# `Hearthvale.LLM`

新增 `Assets/_Project/Scripts/LLM/Hearthvale.LLM.asmdef`，`noEngineReferences=true`，仅引用 `Hearthvale.Core`；Presentation、EditModeTests、PlayModeTests 以单向引用接入。

- `ILLMProvider`、`MockLLMProvider`：确定性离线 Mock，公开稳定 `ProviderId=MockLLMProvider` 与 `ProviderKind=Mock`；默认四选项模板只使用 NPC 名字/职业，Mock 自身不接网络、不读 API Key；可通过内部脚本步骤注入门控/延迟、异常、非法输出和合法输出，脚本耗尽返回可见不可用错误。
- `DialogueResponseValidator`：不依赖 Newtonsoft/System.Text.Json 的平面 JSON 校验；原始上限 4,096 字符、台词 1–200 个 Unicode 文本元素、单一角色名前缀清理、控制/换行拒绝、ASCII/中文括号与 `*` 拒绝、最近 3 条同 NPC 成功台词规范化完全重复拒绝。
- `DialogueConversationStore`：每稳定 `NpcId` 独立内存历史，默认最多 64 条；每条记录含说话者、文本、意图、来源/Provider、权威 `WorldTimeSnapshot`、请求/消息标识与失败原因；Provider 输入不包含历史、记忆、好感度、Needs 或位置。
- `LLMDialogueScheduler`：默认并发 2、排队 8、请求自接受起 5 秒总超时（含排队与修复）、最多 2 次 Provider 调用（仅非法输出允许一次修复）；FIFO、首个终态获胜、协作取消、异常分类、Dispose 幂等、后台只入完成队列、所有者线程排空；不协作取消的 Provider 在 Task 真正退出前保留并发槽。
- `DialogueRuntime`：组合 store/scheduler，提交前取消同 NPC 旧 pending 并追加可见取消记录；完成仅在会话 ID、NPC ID、修订号、请求 ID 匹配时提交；重复/过期/旧场景结果丢弃且不写错 NPC。

### 2. Presentation 与 NPC 面板

- `NpcRosterView` 移除对话按钮禁用、历史列表、硬编码空状态及对应序列化字段；保留名册/详情/观察对焦与只读身份解析。
- 新增 `NpcDialoguePanelController`，并挂载到 `Village/DebugCanvas/NpcRosterPanel`：
  - `OnEnable` 创建 `DialogueRuntime`、绑定四按钮监听，并由控制器负责初始 `historyText="暂无对话记录"` 与按钮 `interactable`；`NpcRosterView` 不再写历史或控制对话按钮。
  - 点击固定选项后在主线程提交请求并立即显示玩家固定行；Update 每帧最多排空 4 个完成结果，仅在 selected/revision/pending 变化时重建历史文本；稳定帧零 Provider 调用、零历史重算。
  - 来源显示 `MOCK · MockLLMProvider`（外部测试 Provider 显示 `PROVIDER · <id>`）及继续/离开意图；失败/超时/取消显示系统记录和“再次点击对话选项重试”，不伪造 NPC 台词。
  - 同 NPC 连点 latest-wins；切 NPC 不改变原请求 `NpcId`；场景卸载 Dispose 取消并丢弃迟到结果；历史 UI 显示最新 3 个位置并提示更早条数，完整 64 条留在内存。
- `RuntimeScenePolicy` 仅增加 `NpcDialoguePanelController -> Village/DebugCanvas/NpcRosterPanel` 精确路径。

### 3. 场景、资源与测试迁移

- 仅通过 Unity Editor/MCP 修改 `Assets/_Project/Scenes/Village.unity` 的现有 `NpcRosterPanel`：挂控制器、绑定 `NpcRosterView`/`WorldBootstrap`/历史 TMP/四个既有 Button，并把按钮交互状态设为 true；未新增/修改 Prefab、字体、头像或其他场景对象。
- `NpcRosterContractTests` 新增 `NpcDialoguePanelIsBoundWithEnabledFixedOptionsAndEmptyHistory`：验证控制器、绑定、初始空状态、四按钮标签顺序、`interactable=true` 与无 `TMP_InputField`；原 `RuntimeScenePolicy...` 测试扩展精确路径正负断言。未删除测试。
- `NpcRosterPlayModeTests.RosterPanelShowsFiveChineseEntriesWithPortraitsAndLiveDetail` 的旧禁用/固定空串断言改为控制器初始空状态与可交互按钮；原 `DialogueButtonsAndSelectionHaveNoSideEffects` 更名为 `DialogueButtonsProduceRepliesWithoutNpcBehaviorSideEffects`，断言点击产生玩家行 + Mock 回复且暂停态 NPC 状态不变；`FormalVillageHasFiveAgentsAndHiddenLegacyPanel` 同步检查控制器存在。未删除测试。
- 新增 EditMode：`LlmDialogueDomainTests`、`LlmDialogueSchedulerTests`、`DialogueRuntimeTests`。
- 新增 PlayMode：`NpcDialoguePlayModeTests`，覆盖非法输出/重试、超时、连点、切 NPC、重载、五 NPC 暂停态隔离与非阻塞/稳定帧。

## 验证摘要

- 最终全量 EditMode：`285 total / 259 passed / 0 failed / 26 skipped / 0 inconclusive`，SHA-256 `dd7cb44adf4560070beb1cb471a4d7bfce528e651e25335c82dccb44b36a7e1c`。
- 最终全量 PlayMode：`94 total / 93 passed / 0 failed / 1 skipped / 0 inconclusive`，SHA-256 `b9e4e3419d7a85889ed3c9904161b1bfbb471565ecbc0f6c3f11b10db58a4e1d`；唯一 skipped 为既有 `PlayerRuntimeEvidenceCaptureTests.CaptureAutomatedWalkRunAndStopFrames`（Explicit，非人工）。
- 首轮全量 PlayMode 曾出现 2 个既有非本 Change 失败（HeldKeysFocus 与 FormalVillage 的场景清理竞态）；两项均已单独复跑通过，详见 `TEST_RESULTS.md` 与 `.ai-tools/test-results/playmode-results-phase3-llm-provider-dialogue-attempt1.xml`。
- 定向 EditMode：41/41 通过；场景合同在恢复 `Body` 名称后复跑 8/8 通过；定向 PlayMode 13/13 通过。
- 最终 Navigation Validator：`errors=0; anchors=21; bridges=2`。
- 最终 Art Validator：`PASS; Errors: 0`。
- `check-repository.ps1`：PASS（全部 Assets `.meta` 完整；无敏感文件）。
- Windows Development Build：PASS，输出 `Builds/Windows/Hearthvale.exe`，总构建大小 `159,497,600 bytes`，exe SHA-256 `fa01ccdbaa5f74c777609235b99ba8988285b2bf0754445e85bba268b2e61eb7`，构建日志 `00:00:10.9602921`。
- 启动 smoke：PASS，12 秒存活，`CameraSystemController mode=Resident` 初始化，日志无 Exception/Error 行；日志 `.ai-tools/logs/smoke-player-phase3.log`。
- 自动截图（非人工验收）：`DIALOGUE_MOCK_SUCCESS_NON_MANUAL.png`、`DIALOGUE_FAILURE_RETRY_NON_MANUAL.png`，均为实际 Game View 1280×437 捕获；中文 Noto 字形正常、成功来源/意图与失败重试提示可见，历史区无明显严重裁切。

## 测试生成物清理

- 全量测试后已恢复被重写的既有 `docs/evidence/` 历史帧、`Assets/_Project/Fonts/NotoSansSC-Regular SDF.asset` 动态图集、`ProjectSettings/` 与 `Assets/_Project/Settings/Rendering/Hearthvale-URP.asset` 到 HEAD 基线。
- 自动化测试生成的 `Assets/InitTestScene639340891112677911.unity(.meta)` 已移出 Assets（归档到 ignored `.ai-tools/`），Assets 下无 `InitTestScene*`。
- 测试后工作树仅包含本 Change 实现、测试、审批文档与证据；正式 Specs 同步与归档结果见下一节。

## 人工验收（最终状态）

- 2026-12-28 负责人人工 Game View 验收通过，观察项：四个对话按钮可点击；Mock 回复显示来源与意图；对话历史按 NPC 隔离；连点采用最新优先；对话不干扰 NPC 行为；中文 Noto 字体显示正常；旧 `NpcNavigationPanel` 仍隐藏。
- 无人工截图，验收为人工 Game View 观察；`DIALOGUE_MOCK_SUCCESS_NON_MANUAL.png` 与 `DIALOGUE_FAILURE_RETRY_NON_MANUAL.png` 是自动化 Game View 截图，仍明确标注为非人工验收，不替代负责人观察。
- 本 Change 的实现、自动化验证与人工验收均已通过；已同步正式 Specs 并归档，最终状态以正式 Specs 与归档目录为准。

## 归档与正式 Specs（最终状态）

- 任务 `5.7` 已勾选；`tasks.md` 35/35 全部完成（含负责人 2026-12-28 人工 Game View 验收记录）。
- 新建正式规格 `openspec/specs/llm-dialogue-provider/spec.md`，合入 change ADDED 要求。
- 更新 `openspec/specs/village-npc-roster-ui/spec.md`：合入 MODIFIED/REMOVED/ADDED delta，并更新 Purpose 移除“对话占位/只读空历史”旧表述。
- 同步后、归档前 `openspec validate --all --strict`：`15 passed, 0 failed (15 items)`（14 specs + active change）。
- 已归档：`openspec/changes/archive/2026-12-28-phase3-llm-provider-dialogue/`；归档后 `openspec list --json` 无 active Change，`openspec validate --all --strict`：`14 passed, 0 failed (14 items)`。
- 收尾提交仅包含本 Change 的代码、测试、证据、正式 Specs、归档与长期文档；不 push。当前轮次未提交 Builds/、.ai-tools/、本地 NavMesh、Hearthvale-Handoff.md 或 .workbuddy/。

## 已知限制与遗留风险

- 无真实 DeepSeek/Ollama/网络 Provider、API Key、自由文本输入、记忆/RAG、好感度、委托执行、存档或 NPC 间对话。
- 请求总超时为固定默认 5 秒；未来真实 Provider 需要独立 Change 调整。不协作取消的 Provider 会占用并发槽直至退出；重复检测仅规范化完全相等，不做语义重复。

