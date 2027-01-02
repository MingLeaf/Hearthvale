# 既有断言迁移

下表按 Design §9 和回归中额外识别的受影响用例列出。未变更的断言仍运行。第二波另列原规则仍有效的部分和新增边界。

| 用例 | 旧判断的适用边界 | 本波保留或加强的检查 |
|---|---|---|
| LlmDialogueDomainTests.ValidatorEnforcesTwoHundredTextElementsAndPayloadLimit | 201 失败来自旧 200 上限。 | 改名为 ValidatorEnforcesThreeHundredTextElementsAndPayloadLimit，保留 200，改验 201 成功，补 300 成功和 301 失败。组合字符、4096/4097、动作、控制符、句数和最近三条分别验证。 |
| 同类 MockIntentIsContinueWhenTextHasNoApprovedFarewellWord 等 | 固定词表只在未命中意愿时决定 Mock 意图。 | 原七词、普通文本和反向快捷提示不变。新增位置固定的概率样例及忙、累、低好感三种命中，验证 Mock 的拒绝依据和五种职业风格。 |
| 同类 ProviderRequestContainsOnlyMinimalContext | 原六个公开属性不能表达参与者的单人输入。 | 公开字段精确加 Context，仍做完整集合比较。LLMNpcProfile 的三项不变。另检 Context 的只读属性、线上请求的允许内容与禁传哨兵。 |
| ChatCompletionsTests.ExactMinimalWireContractAndValidResponse | “其他时候只能继续”与自愿结束冲突。 | 明确告别必须 leave，其他时允许 continue 或 leave，且上限 300。保留两例、头部、模型、温度、顺序、无工具与凭据检查。 |
| 同类 FreeTextRequestAddsOnlyPublicPlaceKeysAndUsesGameAdmission、BadInnerOutputSwitchesForRepairOnlyAndNeverTransmitsHistory | 五键授权、游戏裁决与旧输出隔离仍成立。 | 保留原断言和次数，再用两种假 HTTP 与 auto 核对修复上下文相同、重复补话修复没有旧输入、无权轮无地点、非法地点不能靠婉拒修复、评估独立且不回退。 |
| DialogueInputAndHistoryPlayModeTests.IntentFollowsParsedTextAndLeaveOnlyRecordsIntent | 旧会话可在告别后立即连发，五轮固定十条。现在两次告别各多一条 System。 | 改名为 IntentFollowsParsedTextAndLeaveClosesOnceAndAllowsReopeningAfterCooldown，五轮均保留，逐次检查 3/5/8/10/12 的历史进度及对应意图、来源、两条结束通知、冷却拒绝、切人及重开。两次冷却等待前先取消冻结角色的遗留路线，再采集基线。原快照逐人比较仍覆盖位置、导航状态及修订、需求、活动、阶段、已提交修订和占用。 |
| 同类 FreeTextSubmitsViaEnterAndSendButtonWithMockIntentAndAuthoritativeTime、NpcsNeverInitiateDialogueWhileSimulationRuns | 两轮含一次告别，四条不足以表示系统结束。仅选中时仍不应主动发起。 | 前四项及权威时间、输入清理、来源、寻路次数保持，另验第 5 项 System、解绑和禁发。保留无会话零请求，补已绑定沉默测试。 |
| DialogueApproachPlayModeTests.ApproachDialogueAndLeaveDoNotMutateNpcStatePausedAndRunning | 暂停不能跳过告别冷却，原六条少了结束记录。 | 保留运行与暂停时的物理状态对照，增加远距禁寻路、解绑和冻结。满 15 秒后重新暂停发送，精确七条。第二波另以居民提交和赴约测试验证实际让路。 |
| NpcRosterPlayModeTests.DialogueButtonsProduceRepliesWithoutNpcBehaviorSideEffects | 最后一轮告别后原八条之外必须有系统结束。 | 核对恰九条、恰四个 NPC 回复、第九条来源和固定文案，保留身份、需求、活动、时钟及导航不变。 |
| NpcPublicRequestPlayModeTests.PausedProposalWaitsThenTravelsAndDwellsWithPanelOpen | 告别保留绑定已失效，已受理赴约仍必须履行。 | 保留第二次状态拒绝、面板可见、暂停、真实导航、到达、停留和恢复，核对结束解绑，审计仅再找 −2、原单完成 +2。原有 5/90/30 规则边界另由请求套件覆盖。 |
| ExternalDialoguePlayModeTests 的回退、暂停重启及重载 | 以全部 HTTP 次数代表回复次数会把额外的独立评估算成重试。 | 分计回复与评估，保留原 2/4、1 次回复限制，另验每次有效结束只评估一次、实际服务与负分、失败不追加和卸载零评估。冷却后再发失败轮。 |

## 第二波逐项复核

| 用例 | 原断言适用范围或失效原因 | 保留与增补 |
|---|---|---|
| NpcSocialConversationDirectorTests.NearestPairIsChosenDeterministically | 普通入口最近优先仍有效。摸鱼主动选人不适用该规则。 | 原最近断言不变。WeightedTalkUsesStableCumulativeBoundsAndZeroFallback 验 4.1、12、12.001 米和非最近加权。BothEntrancesRecheckRangeWithoutReselection 验普通距离和摸鱼唯一目标、同帧占用、复检超距。 |
| SociallySatisfiedPairDoesNotConverseButUnmetNeedInitiates | 普通低 Social 门槛不变，不能外推到摸鱼。 | 保留双高不配对、单低者发起。摸鱼单独以双方 100 发邀。 |
| SameSnapshotProducesSamePairing | 普通平局仍由 ID 决定。 | 原重复快照保留。另按反向名册重绑、交换 talk 行顺序验证同一抽样结果。 |
| RequestBusyBlocksNewPairButDoesNotInvalidateExistingInvitation | 后到请求不抢已发邀请，原优先级有效。 | 两个方向的原断言不变。另测新邀排除请求中对象。 |
| InviteRejectsWhenInviteeBecomesBusyWithoutSideEffects | 复检拒绝现在有定向关系变化。 | 改名为 InviteRejectsWhenInviteeBecomesBusyWithoutHoldOrLine，保留零会话、零开始 hold、零台词，额外验 50→49 和反向仍 50。独立测试复检冷却、预筛与自撤。 |
| InviteTimesOutWhenInviteeUnavailable | 未回应没有拒绝事件。 | 保留超时前等待、超时后取消，增验调用和审计均为零。 |
| ActiveConversationCadenceEndsOnLeaveAndAppliesCooldown | 旧 60 秒不能再作为配对闸门。 | 保留首轮 1.5、交替、leave 立即结束和 +1 秒阻挡。4.999 与 5 秒主动触发评估，前者无会话、后者已邀，核对两笔审计。 |
| SamePairCompletesThreeConsecutiveConversationsWithMockLineSource | 等 61 秒会掩盖冷却仍为 60 的错误。 | 每次结束 +5 秒主动评估，原三轮各 4–6、合计 ≥12、无失败、发起方与去重全部保留，固定未命中每次恰 5 条。换向奖励另验 59.999/60 秒及首轮独白无奖。 |
| TurnLimitEndsConversationWhenNoLeave | 注入 4 轮仍有效。 | 精确 4 轮与解除 hold 保留，另验默认 6 轮。 |
| DurationCapEndsConversation | 原测试注入 5 秒，不能单独证明默认硬截止。 | 保留原 5 秒测试，另验默认 20 秒与第四次发言同刻时止于三轮，双方均已开口才奖励。 |
| PausedDeltaDoesNotAdvanceTurns | 暂停仍冻结。 | 原五次零步长断言不变，另在观察模式暂停并核查原截止。 |
| LineFailureEndsConversationAsVisibleFailure | 失败显示仍有效，不能因会话结束就计奖。 | 原失败条目、类别、结束保留，增验 hold 结束、零审计及失败后 4.999/5 秒资格。 |
| NpcConversationLineSourceTests.MockLineSourceLeavesOnClosingTurn | 第五轮适用于意愿未提前结束的情形。 | 保留原默认和注入 100 时的去重耗尽。单独控制逐轮骰，验证第一轮和第二轮疲劳告别、会话序号和发言方向。 |
| NpcSocialConversationPlayModeTests.AutonomousConversationMirrorsHistoryAndReleases | 未命中仍需镜像至少 4 条。 | 原历史、释放断言保留。观察模式另核对 5 条双向记录。走近修订后的位置和恢复断言见下表。保留冻结追赶、稳定帧分配、布局和忙碌双拒。 |
| NpcPublicRequestPlayModeTests.PausedProposalWaitsThenTravelsAndDwellsWithPanelOpen | 在岗间歇不能阻止合格提交。 | 在原流程前加入真实在岗状态下的间歇，发送成功立即退出，继续核验真实赴约、原导航和奖励断言。 |
| LlmDialogueSchedulerTests.QueuedRequestTimeoutDoesNotWaitForAConcurrencySlot | 原注释要求三个请求同时到期，ManualDelay.FireAll 实际逐个通知。全量曾观察到第三个请求成功，前两者释放槽位和第三个通知有竞态。 | 用现有 now 注入同一时间源，先断言正好 1 个排队，再一次性推进至 5 秒并触发原通知。保留全部终态、次数和分类断言，增强为第三项尝试次数为 0、Provider 仅启动 2 次。没有改变生产超时或扩展容差。 |

## 窗口 19 走近邀请修订

| 用例 | 原判断何处失效 | 等强或增强检查 |
|---|---|---|
| NpcNeedsUtilityDomainTests.WeightedTalkUsesStableCumulativeBoundsAndZeroFallback | 原来只有 12.001 米对象时返回 null。现在离得远仍可选。 | 验 12.001 米者单独及混合时均能选中，410 米与 4.1 米用同一权重抽样点结果一致。只余自身与忙碌者仍须 null。保留顺序无关、全零均匀、累计边界。 |
| NpcSocialConversationDirectorTests.BothEntrancesRecheckRangeWithoutReselection | 12 米限制仍用于普通配对和两入口实际发邀。不能据此限制远距预选。 | 4.1、12、12.001 三组原判断及复检离开、拒绝单扣、竞争不改选均保留。 |
| NpcSocialConversationPlayModeTests.ObserverSlackInviteKeepsRealAnchorsAndReturnsToWork | 人为压到 12 米后双方全程不动、导航 revision 始终不变及结束等满 30 秒的假设均已失效。 | 改为 ObserverSlackWalksToPeerInvitesThenReturnsToWork。移除位置覆写，真实离岗前后核验占用，赶路时不锁受邀人。暂停、四档倍率、单条路线 revision、XZ ≤144 平方米、受邀者未移动、停步后 hold、双侧各五条、返程 GoTo 和实际回到原工作点逐项检查。30 秒独立保留给原地休息。 |
| DefaultVillageFullDayCountsBothEntrances | 附加诊断的 12 米内可选人数不能代表全村候选。 | 保留半径内人数及两入口全部计数断言，另记全村合格数、实际出发、到达发邀及放弃事件。全天不注入骰、位置、门槛或可达性。 |
| SlackPreservesWorkAcrossHourAndReleasesOnChangeOrOverride、SevenDaySlackMatchesUninterruptedWorkAndLeave | 原地休息的 30 秒和工作积分仍有效。 | 原断言保留。另加离岗超过 30 秒且跨整点、同一时间重复推进、拒绝伪造抵达、恢复仅提交一次及工作速率对照。 |

## 四米邀请修订（取代上表的距离数值）

负责人确认远距离开聊影响观感，恢复窗口 15 的四米门槛。原走近修订保留作历史记录。

| 用例 | 旧判断为何失效 | 当前等强或更强的判断 |
|---|---|---|
| WeightedTalkUsesStableCumulativeBoundsAndZeroFallback | 4.1、12、12.001 米已无法覆盖新门槛两侧。 | 换为 3.999、4、4.001 米。4.001 米单独和混合均能选中，同一抽样点在 3.999 与 410 米选人相同。忙碌、空集、顺序、零权重和累计边界不变。 |
| BothEntrancesRecheckRangeWithoutReselection | 原 4.1 与 12 米可发邀、12.001 米拒绝，会允许过远开聊。 | 3.999 和 4 米成功，4.001 米失败。三点分别核验走近抵达判定、普通筛选与真实离岗停步的发邀资格。仍断言竞争不改选、复核超距单向扣分和预筛不扣。 |
| AcceptanceChecksCurrentPositionAndExistingCooldown（新增） | 只验离开范围不能证明移动后恰好在边界仍可接受。 | 两入口分别从 3.999 移至 4 或 4.001 米，以及移至 4 米但受邀者进入冷却。逐人核对状态、双向好感和审计笔数。超距拒绝不产生新的活跃结束冷却。 |
| ObserverSlackWalksToPeerInvitesThenReturnsToWork | XZ² ≤144 放过过远停步。 | 实际停步 XZ² ≤16，实际位移下限从大于 12 提高至大于 20 米。目标位置不变、导航版本、暂停、倍率、双侧五条和回岗占用照旧。 |
| DefaultVillageFullDayCountsBothEntrances | 旧诊断 near 的 12 米人数不再对应发邀距离。 | 改为 XZ² ≤16，保留全村候选数、两入口发邀与开聊、出发与失败统计及原计数断言。 |
| FiveNpcTavernContentionInvariantsHold | 两轮默认样本中塞拉到 16:22 左右才从米拉处释放。四人不再保证从各自岗位出发，酒馆两座两站均成立却未触发原路线的绕行。 | 仅在专项用例注入 .99 使摸鱼未命中，增加 16:55 四人均在工作点且未摸鱼的前置断言。无位置或导航覆写。原五人真实运行、占用、必须触发绕行、预算非负、整点目标与两套 revision 断言全部保留。全天样本仍使用默认骰，专项不代表任意出发位置都应绕行。 |
