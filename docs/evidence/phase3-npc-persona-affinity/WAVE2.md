# 窗口 19 第二波验收记录（四米邀请修订）

2027-01-02，Unity 2022.3.62f3c1，正式 Village。负责人已确认第一波。第二波已完成本地 Mock 和回归，7.3 由负责人按[操作单](MANUAL.md)执行。Windows Development Player 已构建并完成 Mock 进程启动检查。DeepSeek、Ollama、auto 真实联调及 Player 界面仍待负责人验证。假 HTTP、离线意愿骰和规则分不能代替模型语气、负向评分或真实故障联调。

## 完整回归

独立 PowerShell 子进程内设置 HEARTHVALE_LLM_PROVIDER=mock，移除进程 DEEPSEEK_API_KEY。串行执行 `powershell -NoProfile -ExecutionPolicy Bypass -File scripts/ai/unity.ps1 test-editmode` 和相同入口的 `test-playmode`，没有过滤或新增跳过。PlayMode 子进程另设 W19_EVIDENCE=1 取图。日志及 XML 仅保存在本机忽略目录。

| 最终结果 | 总数 | 通过 | 失败 | 跳过 | 未定 | 本机 XML |
|---|---:|---:|---:|---:|---:|---|
| EditMode | 550 | 524 | 0 | 26 | 0 | `.ai-tools/test-results/w19-4m-editmode.xml` |
| PlayMode | 167 | 166 | 0 | 1 | 0 | `.ai-tools/test-results/w19-4m-playmode.xml` |

与第一波及修订前第二波按完整用例名比较，跳过集合相同。旧图 VillageArtToolingTests 7 项、VillageArtValidatorRuntimePolicyTests 19 项仍 Ignored，PlayerRuntimeEvidenceCaptureTests.CaptureAutomatedWalkRunAndStopFrames 仍 Explicit。

本次首次 EditMode 为 548/519/3/26。新增两例错误地预期超距拒绝触发活跃结束冷却，按原规则改验未开聊时双方空闲，并另加两例受邀者已有冷却。既有 CancelQueuedAndRunningRequestsSettleOnceAndHonorTokens 在第 149 行等待退出超时，未改调度器或用例，后两次全量均通过，仍有时序波动风险。前两次 PlayMode 均为 167/165/1/1，仅五人酒馆绕行未触发。专项恢复工作点出发前提并加强检查，见[迁移清单](MIGRATIONS.md)。三次全天测试均通过。

修订前第二波最终 EditMode 543/517/0/26、PlayMode 160/159/0/1。此前两轮 EditMode 分别为 541/515/0/26 和 541/514/1/26。后一次队列超时断言收到成功，测试的逐个超时信号允许并发槽提前释放。注入同一截止时钟并加强尝试次数检查，未更改线上队列。另补两项默认轮数和时限测试。首轮 PlayMode 158/157/0/1，后补重绑及 17 点跨界释放验证并复跑。详见[逐项迁移](MIGRATIONS.md)。

## 默认一天的实测频率

DefaultVillageFullDayCountsBothEntrances 保持原五人、工作点与真实导航，10x，未注入位置、骰或 Social。T 为权威游戏秒数除以 60。本次 T=480.180–1920.183，约首日 08:00 至次日 08:00。按 Director 的 Inviting 和进入 Active 分别计次，一段交谈只算一次。未按镜像条数或奖励笔数统计。

| 入口 | 发邀 | 接受开聊 | 开聊占比 |
|---|---:|---:|---:|
| 普通 | 35 | 35 | 92.11% |
| 摸鱼 | 3 | 3 | 7.89% |
| 合计 | 38 | 38 | 100% |

五次命中含一次原地休息和四次 talk。欧文 k=13 无合格对象，未出发。其余三次出发时 4 米内均无人，全村各有三个合格对象。三次均抵达并开聊，赶路失败 0。用时由日志中保留两位小数的发邀 T 减出发 T 得到，单位为模拟秒。

| 走近方向 | 出发 T | 发邀 T | 赶路秒数 | 解除 T |
|---|---:|---:|---:|---:|
| 布兰 → 米拉 | 578.00 | 618.97 | 40.97 | 626.51 |
| 塞拉 → 托马斯 | 802.01 | 831.87 | 29.86 | 839.41 |
| 塞拉 → 米拉 | 923.01 | 974.77 | 51.76 | 982.31 |

三次四米全量运行均为普通 35/35、摸鱼 3/3，均无赶路失败。上表取最终一轮。相同初始条件下重复同一天不能代表长期频率，未调参。

| 村民 | 合格机会 | 命中 | 实际节拍 k，T 为聊天分支，R 为原地休息 |
|---|---:|---:|---|
| 米拉 | 5 | 1 | 4、5、6、7R、8 |
| 布兰 | 4 | 1 | 4T、5、6、7 |
| 塞拉 | 4 | 2 | 4、5、6T、7T |
| 欧文 | 4 | 1 | 8、11、12、13T |
| 托马斯 | 4 | 0 | 4、5、6、8 |
| 合计 | 21 | 5 | 4 次聊天分支、1 次直接休息 |

OwenWorksSixteenToTwoThirtyAndRestsOtherwise 单独启用欧文例程，实际跨夜工作 16:00 至次日 02:30，6 次机会为 8、9、10、11、12、13T，1 次命中。工作点和回家均实际抵达。与五人环境相比多两次合格机会，两个样本分别统计。

SevenDaySlackMatchesUninterruptedWorkAndLeave 用纯规则、即时抵达和相同一分钟步长对照米拉，逐步核对疲劳、社交和当前活动。星号为命中，按每天 08:00 分组。

| 日 | 桶号 | 机会 / 命中 |
|---|---|---|
| 1 | `4,5,6,7*,8` | 5 / 1 |
| 2 | `17,18*,20,21` | 4 / 1 |
| 3 | `29,30,31,32*,33*` | 5 / 2 |
| 4 | `42,43,45,46` | 4 / 0 |
| 5 | `54,55,56,57,58*` | 5 / 1 |
| 6 | `67,68*,70,71*` | 4 / 2 |
| 7 | `80,81*,82,83` | 4 / 1 |

合计 31 次机会、8 次命中，3 次请假。原精确离休、复工时刻与工作 57/63 小时断言继续通过。“每天约一次”是期望值，无每日保底。

## 行为、界面和限制

- D-036 在本 Change 内保留普通最近优先、ID 平局和至少一方 Social ≤70。仅在岗摸鱼主动分支绕过需求门槛，按 ln(max(1,A)) 定向选人。全村选人不限距离，普通初筛和两入口发邀、复检与走近抵达共用 XZ ≤4 米。活跃结束含失败均冷却 5 秒，60 秒只限无序对奖励。双方均开口且正常结束才双向 +1。复检拒绝只扣发起者 1，预筛、撤回和超时不扣。
- 正式 Village 居民面板五人实际均返回 Mock continue，逐个匹配职业开场。复跑第一波告别、15 秒重开、沉默补话、真实赴约、暂停与重载。既有导航测试覆盖 1x/2x/4x/10x 和超限 5.01 秒安全失败，重复时间桶与零步长不重复推进。没有把四档倍率逐一当作真实服务联调。
- ObserverSlackWalksToPeerInvitesThenReturnsToWork 在观察模式仅控制判定骰和普通入口门槛，使用真实位置和导航。米拉出发后不锁定布兰。暂停位置与截止固定，四档倍率下不重复发令。进入 4 米后停步，双侧各 5 条镜像，结束后进入 GoTo，实际返回原工作点并重获占用。受控样本与全天分列。稳定帧两段分配均 0 字节。
- 单独验证途中目标被占用、有效玩家提交与真实赴约接管、外部 revision、重绑、重复帧和 5.01 秒超限安全失败。无完整路线用可达性注入 false，超时用实际出发行走及注入 89.999/90.001 秒检查，未改地图或伪称默认全天自然触发。纯规则测试另验跨整点且超过 30 秒时工作积分与重复时刻去重。
- [赶路截图](walking.png)、[米拉和布兰近景（到达停步、首句前）](slack.png) 与[系统结束截图](silence-end.png) 为 Editor PlayMode 临时相机取图，画布与临时纹理由 finally 恢复或释放。停步时 Cancelled 是主动停止走向目标的导航命令，Interrupted 是工作例程让路。活动文本可读，状态行与历史未重叠。左上角旧时间面板仍从名册标题后透出，未修改场景或扩展 UI 范围。
- 负责人需核实真实服务拒绝语气、约定负向样例的独立评估、补话、故障降级、auto 实际来源及 Player 布局。没有留存输入、原始评估或凭据。

## Windows Development Player

使用统一 `scripts/ai/unity.ps1 build-windows`，唯一启用场景为 Assets/_Project/Scenes/Village.unity，StandaloneWindows64、BuildOptions.Development。子进程固定 Mock 并移除云端凭据变量。

- 默认 `Builds/Windows/Hearthvale.exe` 用时 7.033 秒，独立 `Builds/Windows-W19-Walk/Hearthvale.exe` 用时 2.510 秒，Unity 各报 159715044 字节。增量构建沿用两处启动器，默认目录仍有 2026-12-27 的启动器和旧 Dev_Data。未清除旧产物。两处新版 Presentation DLL 本机时间分别为 2027-01-02 21:02:28、21:04:16。
- 两处 Hearthvale_Data/Managed 下 118 份 DLL 相对路径和 SHA-256 全部一致。Agents 为 `961EF80D21AEB7CD71212237C10DC2785B25CBA324CCBF6BEF9890695FFFFEFA`，Presentation 为 `97000FB11B111913B35344D99B6FC612350FE055B7E5A54203F2FD29D820318F`。
- 默认目录 482 个文件、独立目录 253 个文件。两个目录均递归检查文件名和二进制常见凭据模式，包含本地配置、密钥文件、数据库、私钥头、常见服务令牌及赋值格式，命中均为 0。未读取或输出本地凭据。静态扫描覆盖可识别格式。
- 新目录 Player 以 Mock、1280×720 隐藏窗口运行，8 秒后进程响应，初始化引擎、图形设备和输入系统，关闭该窗口后进程退出并记录 Input System Shutdown。未见异常。隐藏窗口未取图，退出码 0。无法据此确认 Player 画面和实际输入，留负责人按操作单验收。截图均来自 Editor PlayMode。

## 警告与清理

本轮默认构建复现既有 CS0414，EditMode 中间编译复现测试 CS0618。此前完整编译共 6 处既有 C# 警告。CS0414 为 NpcNavigationRuntime._stuckSimulationSeconds，CS0219 为 VillageNpcRosterInstaller.newlyCreated，CS0618 为 VillageArtAssetImporter 三处及 VillageArtImportContractTests 一处 TextureImporter.normalmap。与原文件和基线编译日志比对，未新增。Unity 授权客户端验证及令牌更新消息、ILPP 两条重复引用路径提示与代码警告分列。相机 farClipPlane 的错误由既有负例用 LogAssert.Expect 主动验证。

四米修订三次全量 PlayMode 后各 git restore 下表同一批 101 个已跟踪文件，逐次复查 diff 为空。额外生成的 frame-11.png 核实创建时间后移至 .ai-tools/w19/walk4m1-frame-11.png、walk4m2-frame-11.png、walk4m3-frame-11.png。两次构建后各恢复 Assets/_Project/Settings/Rendering/Hearthvale-URP.asset 和下表字体，复查均无差异。合计去重 102 个路径。

修订前第二波两次全量 PlayMode 均执行 git restore，每次 101 个已跟踪文件，两个路径集合相同，复查 diff 均为空。每次多出的未跟踪 observer-building-pass-through/frame-11.png 按时间及来源核对，移至忽略目录 .ai-tools/w19，分别为 w2a-frame-11.png 与 w2b-frame-11.png。URP 未脏。Editor 开着或再次运行可能重写这些资源。

| 路径 | 已恢复内容 |
|---|---|
| Assets/_Project/Fonts/ | NotoSansSC-Regular SDF.asset |
| docs/evidence/phase1-camera-system/occlusion-fade/ | formal-tree-faded.png、formal-tree-unfaded.png |
| docs/evidence/phase2-npc-runtime-navigation/defect-fix/camera-player-and-npc-moving/ | frame-01 至 24.png、manifest.tsv |
| docs/evidence/phase2-npc-runtime-navigation/defect-fix/camera-player-static-npc-nearby/ | frame-01 至 24.png、manifest.tsv |
| docs/evidence/phase2-npc-runtime-navigation/defect-fix/npc-walk-turn-arrive/ | frame-01 至 36.png、manifest.tsv |
| docs/evidence/phase3-camera-occlusion-pass-through/observer-building-pass-through/ | frame-01 至 10.png、manifest.tsv |

## 工作区文件

四米修订修改 proposal.md、design.md、tasks.md 和 npc-social-conversation、npc-daily-routine、npc-persona-affinity 增量规格。源码为 NpcSlackSchedule、NpcSimulationCoordinator.Slack、NpcSocialConversationDirector，测试为 NpcNeedsUtilityDomainTests、NpcSocialConversationDirectorTests、NpcNeedsUtilityPlayModeTests、NpcSocialConversationPlayModeTests。更新 WAVE2.md、MIGRATIONS.md、MANUAL.md、slack.png、walking.png。保留 WAVE1.md、silence-end.png 及 manual/ 内四张已有人工截图。下列为两波累计项目文件，含 38 个已跟踪修改和 16 个新增文件。第二波新脚本为 NpcSlackSchedule、NpcSimulationCoordinator.Slack 及对应 meta。

```text
 M Assets/_Project/Configs/Npcs/Npc_Blacksmith_BlacksmithBran.asset
 M Assets/_Project/Configs/Npcs/Npc_Farmer_Mira.asset
 M Assets/_Project/Configs/Npcs/Npc_Merchant_MerchantSela.asset
 M Assets/_Project/Configs/Npcs/Npc_TavernKeeper_TavernKeeperOwen.asset
 M Assets/_Project/Configs/Npcs/Npc_Woodcutter_WoodcutterTomas.asset
 M Assets/_Project/Editor/Navigation/VillageNpcRosterInstaller.cs
 M Assets/_Project/Scripts/Agents/NpcActivityStateMachine.cs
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
 M Assets/_Project/Scripts/LLM/NpcConversationLineSource.cs
 M Assets/_Project/Scripts/Presentation/Navigation/NpcNavigationDebugView.cs
 M Assets/_Project/Scripts/Presentation/Navigation/NpcRoutineDriver.cs
 M Assets/_Project/Scripts/Presentation/Navigation/NpcSimulationCoordinator.cs
 M Assets/_Project/Scripts/Presentation/Npc/NpcDefinitionAsset.cs
 M Assets/_Project/Scripts/Presentation/Npc/NpcDialoguePanelController.cs
 M Assets/_Project/Scripts/Presentation/Npc/NpcRosterView.cs
 M Assets/_Project/Scripts/Presentation/Npc/NpcSocialConversationDirector.cs
 M Assets/_Project/Tests/EditMode/ChatCompletionsTests.cs
 M Assets/_Project/Tests/EditMode/DialogueFailoverTests.cs
 M Assets/_Project/Tests/EditMode/LlmDialogueDomainTests.cs
 M Assets/_Project/Tests/EditMode/LlmDialogueSchedulerTests.cs
 M Assets/_Project/Tests/EditMode/NpcNeedsUtilityDomainTests.cs
 M Assets/_Project/Tests/EditMode/NpcSocialConversationDirectorTests.cs
 M Assets/_Project/Tests/PlayMode/DialogueApproachPlayModeTests.cs
 M Assets/_Project/Tests/PlayMode/DialogueInputAndHistoryPlayModeTests.cs
 M Assets/_Project/Tests/PlayMode/ExternalDialoguePlayModeTests.cs
 M Assets/_Project/Tests/PlayMode/NpcNeedsUtilityPlayModeTests.cs
 M Assets/_Project/Tests/PlayMode/NpcPublicRequestPlayModeTests.cs
 M Assets/_Project/Tests/PlayMode/NpcRosterPlayModeTests.cs
 M Assets/_Project/Tests/PlayMode/NpcSocialConversationPlayModeTests.cs
?? Assets/_Project/Scripts/Agents/NpcAffinityLedger.cs
?? Assets/_Project/Scripts/Agents/NpcAffinityLedger.cs.meta
?? Assets/_Project/Scripts/Agents/NpcPersona.cs
?? Assets/_Project/Scripts/Agents/NpcPersona.cs.meta
?? Assets/_Project/Scripts/Agents/NpcSlackSchedule.cs
?? Assets/_Project/Scripts/Agents/NpcSlackSchedule.cs.meta
?? Assets/_Project/Scripts/Agents/PlayerConversation.cs
?? Assets/_Project/Scripts/Agents/PlayerConversation.cs.meta
?? Assets/_Project/Scripts/LLM/EvaluationTranscript.cs
?? Assets/_Project/Scripts/LLM/EvaluationTranscript.cs.meta
?? Assets/_Project/Scripts/Presentation/Navigation/NpcSimulationCoordinator.Dialogue.cs
?? Assets/_Project/Scripts/Presentation/Navigation/NpcSimulationCoordinator.Dialogue.cs.meta
?? Assets/_Project/Scripts/Presentation/Navigation/NpcSimulationCoordinator.Slack.cs
?? Assets/_Project/Scripts/Presentation/Navigation/NpcSimulationCoordinator.Slack.cs.meta
?? Assets/_Project/Tests/EditMode/NpcPersonaAffinityTests.cs
?? Assets/_Project/Tests/EditMode/NpcPersonaAffinityTests.cs.meta
```

本轮不归档、不提交、不推送。正式 Specs、ROADMAP、场景、Prefab、ProjectSettings、Routine 配置和第三方未改。

仓库检查 scripts/ai/check-repository.ps1 的 meta 与敏感文件审计通过。git diff --check、OpenSpec strict 均通过。按 git status --short -uall 核对 77 个路径，项目 54、当前 Change 12、证据 11。Apply 37/38，唯一未勾选为 7.3。

## 7.3 Editor MCP 真实服务联调（待负责人查看）

负责人批准以 Editor MCP 的 Automation Driven Smoke 替代人工点击执行真实 Provider 检查，详细环境、逐条断言、实际台词、审计数字、失败与清理见 [7.3.md](7.3.md)。

摘要：DeepSeek 的普通问候、伤人话负向实变（米拉→玩家 `source=LLM delta=-1`，规则分 0）、普通轮无赴约以及告别冷却重开均通过；Ollama `qwen2.5:3b` 首次冷启动实录 Timeout，预热后两条问候成功，但固定告别校验失败、自由文本结束后评估 `InvalidOutput`，没有产生 LLM 负实变，负向断言记为失败。d 信息项未执行；`auto` 真实联调本轮未执行，由既有假 HTTP 回退测试覆盖。独立 Windows Development Player 仅验证过启动与 Mock 冒烟，未在其内跑真实服务。7.3 仍保持未勾选，等待负责人查看。本轮未改场景、Prefab、ProjectSettings、正式 Specs 或 ROADMAP，未归档、提交、推送。