# 窗口 19 第一波检查点

本次按负责人批准的 phase3-npc-persona-affinity 实施 1.1–4.4。第二波、联合验收和正式文档同步均未执行。窗口编号仍待路线图协调。下文仅记录本地可复核结果。

## 回归

Unity 2022.3.62f3c1。每次在独立 PowerShell 子进程设置 HEARTHVALE_LLM_PROVIDER=mock 并移除进程内 DEEPSEEK_API_KEY。两种外部适配器的协议验证使用进程内假 HTTP。未访问真实服务。批测相互串行，使用 scripts/ai/unity.ps1 test-editmode 和 test-playmode，无过滤。截图由 W19_EVIDENCE=1 控制，仅影响取图。

| 2027-01-02 运行 | 总数 | 通过 | 失败 | 跳过 | 未定 | 本机 XML 快照 |
|---|---:|---:|---:|---:|---:|---|
| EditMode | 532 | 506 | 0 | 26 | 0 | `.ai-tools/test-results/w19-wave1-editmode.xml` |
| PlayMode | 154 | 153 | 0 | 1 | 0 | `.ai-tools/test-results/w19-wave1-playmode.xml` |

XML 和日志只保留在本机忽略目录。对照本轮前 XML，EditMode 505/479/0/26，PlayMode 150/149/0/1。按完整用例名比对跳过集合，未新增跳过。旧地图的 VillageArtToolingTests 7 项、VillageArtValidatorRuntimePolicyTests 19 项沿用原 Ignored，PlayerRuntimeEvidenceCaptureTests.CaptureAutomatedWalkRunAndStopFrames 仍为原 Explicit。

中间一次 EditMode 失败源于请求公开字段白名单仍为六项。新增 Context 后精确核对七项和嵌套公开只读字段。首轮 PlayMode 152/149/2/1，冷却等待期间冻结角色的遗留导航从 Moving 变为 Failed，模拟到达入口又缺失目标快照。修正为冻结后、取状态基线前停掉遗留路径，测试到达与真实接近同样记录目标和会话序号。仍检查原导航状态、修订、忙碌提示和草稿。详见[逐项断言迁移](MIGRATIONS.md)。

## 已验证的行为与边界

- 五份资产各追加 14 行，原字段、GUID、初始需求与工作锚点未变。Editor 通过序列化字段写卡，未重装 Village。EditMode 按五个原 GUID 加载，克隆后重复写两次并比较完整序列化内容。全部新增字段均空的旧卡按 ID 兼容，显式错误值及重复或过量标签拒绝。按反向名册顺序逐格核对 25 项。布兰→米拉保留通式 62 和定稿 50 的差异。
- 单轮只发当前角色、对当前对象的好感和语气、工作、疲劳档、适用意愿要求及本次内容。修复和回退复用同一快照。工作项只用于确实在工作且未交谈的首轮。验证 0%、24%、45% 和严格小于、语气与疲劳切点、三种真实理由、五种职业 Mock、七个告别词和快捷提示不改判。真实模型如何遵循指令仍须人测。
- D-034 的旧长度和告别规则在本 Change 内更新。NPC 台词 1–300 文本元素，一至三句共用一个意图和历史条目。玩家输入仍为 100，原始载荷 4096，最近三条判重。保留动作和控制字符拒绝、一次修复、auto 单向回退及队列上限。仅启用赴约的自由文本可以互斥提交 request 或 requestDeclined:true。非法候选不能用婉拒挽救。
- D-038 的已受理行动继续独立执行。先裁决候选再结束，合法 leave 追加唯一系统记录并解绑。冷却 [E,E+15)，结束再找窗 [E+15,E+75)，单独拒绝窗 [R,R+60)。同轮拒绝并结束只取结束窗。每次成功提交最多 −2，每覆盖窗最多两笔，满额即不扣，窗口独立到期。
- 按权威游戏秒除 60 计时。成功 NPC 台词后计 15 模拟秒，最长两次补话，第二次继续再给 15 秒。第 45 秒系统收尾，或第二次直接告别，连续无人回应 −1。首次补话就告别不扣。按时回应同会话只奖一次。超时、队满、失效或被替代均不产生迟到台词。补话没有玩家行和赴约能力。
- 赴约真实完成 +2 归原会话及入账日，重复完成不重记。会话净变化 ±6、每日 ±15、最终值 0–100。隐藏调试区保留原导航、需求和活动行，按名册选中显示该方向并缓存，Editor Inspector 展开可查看只读来源审计。玩家历史不含账本或评估。
- 唯一额外外发是存在已发布外部回复的真实会话结束时，向最后成功的实际服务提交一次独立评估。按轮接收当次成功回复和对应发言，最近至多 12 条，玩家 100、NPC 300 元素，出站敏感检查。补话只计 NPC。无系统消息、镜像、失败轮或历史会话。评估不占玩家 pending，无重试或回退。令牌按运行实例、原对象、NPC、会话序号与请求身份校验。只收 −2 至 2 的整数和 1–40 元素原因，审计只保留本地分类。Mock 不评估，失败不回滚规则分。

## UI 与限制

[Village 补话结束截图](silence-end.png)使用合成 Mock，暂停在第二次补话后的回应期结束。为隔离对话计时，测试冻结了例程，故需求和活动显示不可用。默认批处理未生成叠加层截图，取图时临时将运行中 Canvas 交给 Village 相机渲染到 1920×1080，随后在 finally 恢复相机、画布和渲染目标。未保存场景。截图仅含主区最近三条，未显示玩家原话。布局断言在临时切换前执行。

对话状态与历史分开，主区顶部对齐，状态行省略，独立历史保留 300 元素完整回复。截图左上角有旧 RuntimePanel 时间文字从名册标题下透出。场景中两个既有面板均从左上 (24, −24) 开始，未改动这两个面板的锚点。Player 各分辨率实际表现、Inspector 手动展开及真实 DeepSeek、Ollama、auto 联调均未验证。详见[负责人操作单](MANUAL.md)。

## 警告与清理

完整编译有 6 处既有 C# 警告。CS0414 为 NpcNavigationRuntime._stuckSimulationSeconds，CS0219 为 VillageNpcRosterInstaller.newlyCreated，CS0618 为 VillageArtAssetImporter 三处及 VillageArtImportContractTests 一处 TextureImporter.normalmap。与原文件和基线编译日志比对，未新增。Unity 授权客户端验证及令牌更新消息、ILPP 两条重复引用路径提示与代码警告分列。相机 farClipPlane 的错误由既有负例用 LogAssert.Expect 主动验证。

两次全量 PlayMode 退出后均按具体路径执行 git restore，核验以下 101 个已跟踪文件无差异。URP 未出现差异，未执行无关还原。第二轮额外生成的未跟踪 observer-building-pass-through/frame-11.png 经时间及测试来源核对后移至本机忽略目录。Editor 打开或重跑测试可能再次写脏。

| 路径 | 已恢复内容 |
|---|---|
| Assets/_Project/Fonts/ | NotoSansSC-Regular SDF.asset |
| docs/evidence/phase1-camera-system/occlusion-fade/ | formal-tree-faded.png、formal-tree-unfaded.png |
| docs/evidence/phase2-npc-runtime-navigation/defect-fix/camera-player-and-npc-moving/ | frame-01 至 24.png、manifest.tsv |
| docs/evidence/phase2-npc-runtime-navigation/defect-fix/camera-player-static-npc-nearby/ | frame-01 至 24.png、manifest.tsv |
| docs/evidence/phase2-npc-runtime-navigation/defect-fix/npc-walk-turn-arrive/ | frame-01 至 36.png、manifest.tsv |
| docs/evidence/phase3-camera-occlusion-pass-through/observer-building-pass-through/ | frame-01 至 10.png、manifest.tsv |

## 文件

本次 Apply 更新本 Change 内的 proposal.md、design.md 审核状态及 tasks.md 第一波勾选。规划阶段已有 .openspec.yaml 和八份增量规格，未同步正式 Specs。证据为本目录 WAVE1.md、MIGRATIONS.md、MANUAL.md 和 silence-end.png。项目文件清单按 git status --short -uall 列示。

```text
 M Assets/_Project/Configs/Npcs/Npc_Blacksmith_BlacksmithBran.asset
 M Assets/_Project/Configs/Npcs/Npc_Farmer_Mira.asset
 M Assets/_Project/Configs/Npcs/Npc_Merchant_MerchantSela.asset
 M Assets/_Project/Configs/Npcs/Npc_TavernKeeper_TavernKeeperOwen.asset
 M Assets/_Project/Configs/Npcs/Npc_Woodcutter_WoodcutterTomas.asset
 M Assets/_Project/Editor/Navigation/VillageNpcRosterInstaller.cs
 M Assets/_Project/Scripts/Agents/NpcIdentity.cs
 M Assets/_Project/Scripts/LLM/ChatCompletionsClient.cs
 M Assets/_Project/Scripts/LLM/DialogueConversationStore.cs
 M Assets/_Project/Scripts/LLM/DialogueResponseValidator.cs
 M Assets/_Project/Scripts/LLM/DialogueRuntime.cs
 M Assets/_Project/Scripts/LLM/LLMDialogueOptions.cs
 M Assets/_Project/Scripts/LLM/LLMDialogueScheduler.cs
 M Assets/_Project/Scripts/LLM/LlmContracts.cs
 M Assets/_Project/Scripts/LLM/MockLLMProvider.cs
 M Assets/_Project/Scripts/LLM/MockNpcConversationLineSource.cs
 M Assets/_Project/Scripts/Presentation/Navigation/NpcNavigationDebugView.cs
 M Assets/_Project/Scripts/Presentation/Navigation/NpcSimulationCoordinator.cs
 M Assets/_Project/Scripts/Presentation/Npc/NpcDefinitionAsset.cs
 M Assets/_Project/Scripts/Presentation/Npc/NpcDialoguePanelController.cs
 M Assets/_Project/Tests/EditMode/ChatCompletionsTests.cs
 M Assets/_Project/Tests/EditMode/DialogueFailoverTests.cs
 M Assets/_Project/Tests/EditMode/LlmDialogueDomainTests.cs
 M Assets/_Project/Tests/PlayMode/DialogueApproachPlayModeTests.cs
 M Assets/_Project/Tests/PlayMode/DialogueInputAndHistoryPlayModeTests.cs
 M Assets/_Project/Tests/PlayMode/ExternalDialoguePlayModeTests.cs
 M Assets/_Project/Tests/PlayMode/NpcPublicRequestPlayModeTests.cs
 M Assets/_Project/Tests/PlayMode/NpcRosterPlayModeTests.cs
?? Assets/_Project/Scripts/Agents/NpcAffinityLedger.cs
?? Assets/_Project/Scripts/Agents/NpcAffinityLedger.cs.meta
?? Assets/_Project/Scripts/Agents/NpcPersona.cs
?? Assets/_Project/Scripts/Agents/NpcPersona.cs.meta
?? Assets/_Project/Scripts/Agents/PlayerConversation.cs
?? Assets/_Project/Scripts/Agents/PlayerConversation.cs.meta
?? Assets/_Project/Scripts/LLM/EvaluationTranscript.cs
?? Assets/_Project/Scripts/LLM/EvaluationTranscript.cs.meta
?? Assets/_Project/Scripts/Presentation/Navigation/NpcSimulationCoordinator.Dialogue.cs
?? Assets/_Project/Scripts/Presentation/Navigation/NpcSimulationCoordinator.Dialogue.cs.meta
?? Assets/_Project/Tests/EditMode/NpcPersonaAffinityTests.cs
?? Assets/_Project/Tests/EditMode/NpcPersonaAffinityTests.cs.meta
```

OpenSpec strict 通过，任务进度 18/31。已核对场景、Prefab、ProjectSettings、Routine、第三方、正式规格、ROADMAP 未变。未归档、提交或推送。
