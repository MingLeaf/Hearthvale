# Design

## Context

见 [Proposal](proposal.md)。本稿已由负责人批准分波 Apply。Phase 3 仍在进行，窗口 18 已于 2027-01-02 归档。沿用其真实请求闭环和 Phase 3 退出条件，包括离线故障覆盖、真实结果分列、非法或过期动作零执行及自然语言驱动一次可观察行为。路线图窗口编号差异已报告，负责人确认按本 Change 实施，保留原排期文字。

D-033/034/036/037/038 与 TDD §7 的无好感上下文、200 元素、告别仅记录、4 米与 60 秒、拒绝无副作用、leave 保留绑定属于待演进基线。负责人已批准本 Change 内的增量，正式文档另行同步。保留 GDD §7 的世界裁决边界，当前仓库无长期关系恢复。

## Goals / Non-Goals

目标是让同一套规则可以用确定性输入重放，并能从游戏状态追溯每次关系变化。仅给现有运行时增加会话、工作间歇和关系的内存状态。无新程序集、包、世界时钟、寻路、活动配置槽、场景对象、存档或跨场景恢复。不开启陌生 NPC 主动搭话，不给 NPC 间台词接真实服务。

## Decisions

### 1. 数据和所有权

| 边界 | 数据与责任 |
|---|---|
| Hearthvale.Agents → Core | 纯 C# 不可变角色卡、有向账本、时间窗与封顶、意愿骰、摸鱼状态和 talk 选择。只收值快照，按事件返回结算或候选。 |
| Hearthvale.LLM → Core | LlmContracts 区分玩家轮、无玩家轮和独立评估。DialogueRuntime 与 DialogueConversationStore 管请求和每人 128 条混合历史。调度、传输、解析只产出候选，不能访问账本、Unity 或发导航命令。 |
| Presentation → Agents、LLM | NpcSimulationCoordinator 持有场景级账本、会话代次、时限、请求归属及单个运行时，转换不可变 DTO。主线程验证后唯一提交。Director 管邀请和交替台词，Driver 管例程与占用。面板仅提交和展示，独立面板保留原自排空测试路径，不并建第二份正式账本。 |

[角色卡和矩阵](specs/npc-persona-affinity/spec.md)按 NpcId 对应资产，顺序仅用于展示。NpcDefinitionAsset 在现有四个身份字段及两项初始 Needs 之外追加 personality、speechStyle 字符串，likes、dislikes、traits 各 2–3 个非空不同标签，playerInitialAffinity 为 45–60 的整数。旧卡缺字段时按稳定 ID 补各自定稿，未知旧测试卡缺省为“温和”、喜欢“友善、守信”、讨厌“失信、粗鲁”、风格“自然短句”、标签“温和、守信”、50。缺省与显式越界分开，非法配置报字段名并阻止错误初始化。保留旧构造入口。VillageNpcRosterInstaller 写 displayName、initialAnchorId、initialSocial 的同处幂等写新字段，复装保留 GUID；实装时只更新五份 Npc_*.asset，不重装场景。欧文工作用 keeper_post，keeper_door 是休息点。

### 2. 模拟时间与复现

WorldClock 唯一权威。取 T = CurrentSnapshot.TotalGameSeconds / 60，包含小数，1 游戏分钟 = 1 模拟秒，1 日 1440 模拟秒。15 秒即 15 游戏分钟，30 秒原地休息、90 秒找人分别独立于 30 秒赴约停留与 90 秒路线预算。按 (WorldRuntimeSession, SimulationFrameIndex) 去重，用 LastSimulationDeltaSeconds 检测跨界，按时间顺序处理 (前帧 T, 当前 T]，同刻先清理失效对象、处理成功提交与例程边界，再到期结算、配对。1x/2x/4x/10x 不二次乘倍率，暂停冻结模拟期限；现有超限 >5 秒导航安全失败照旧。LateUpdate 在暂停时仍可排空、记历史、登记结算或待让路标记，移动和例程转换待有效帧。HTTP 截止时间仍用真实秒。

稳定散列 H 用 UTF-8 FNV-1a 32 位，初值 2166136261，逐字节异或后乘 16777619 取低 32 位。种子字段以竖线连接，整数十进制、序数 ID、无区域格式。抽样时对 H 依次做无符号异或左移 13、右移 17、左移 5（每步保留 32 位），除以 4294967296 得 u∈[0,1)，严格 u < p 命中。域名分流，避免同一次摸鱼与选人随机数相关。可注入 u 验证边界，禁用运行时 GetHashCode、系统时间和共享随机流。

- 玩家和 NPC 台词取 `reply|speakerId|targetId|sessionOrdinal|turnIndex`。玩家对象用 player。场景内按发起方及对象递增会话序号，逻辑轮从 0 递增，含补话。修复、回退、重复完成复用同一快照和骰。
- 摸鱼、聊天分支、选人分别取 `slack|npcId|k`、`branch|npcId|k`、`talk|npcId|k`。五人按 (H(npcId), npcId) 升序，周期从 115 + H(npcId) mod 11 起，撞值在 115–125 循环顺延至未占值。相位取 10 + 22 × 零基排名。只在 T 跨过 phase + k × period 判一次，首次绑定跳过历史桶，错过资格不积攒。固定周期会偶尔同帧，按 NpcId 排序解决并发。

| ID | 周期 | 相位 |
|---|---:|---:|
| npc.woodcutter.tomas | 118 | 10 |
| npc.farmer.mira | 115 | 32 |
| npc.tavernkeeper.owen | 116 | 54 |
| npc.merchant.sela | 121 | 76 |
| npc.blacksmith.bran | 120 | 98 |

### 3. 提示、骰与校验

ChatCompletionsClient 复用一份公共中文 system 规则和两条示例，追加本人的显示名、职业、性格、喜欢、讨厌、风格、自身标签。再追加本人→当前对象的值 A 与档位、实际上班标志、疲劳档位、命中时的要求及原因。初值仅初始化，不发送矩阵、第三人、公式、概率、种子、Needs 原值、位置、世界快照、记忆或旧输出。user 承载转义后的本轮数据、可选快捷提示、尝试号和通用反馈，允许赴约才传五个公开键、称呼与格式。补话只带沉默秒数和指令，评估完全分离。NPC 间沿用同步 Mock 双方身份、上一句与本地去重，不向外传输。

- A ≥70 亲近，放松、主动关心、熟络称呼、可开玩笑。40–69 一般，礼貌有距离。20–39 冷淡，简短少搭话。<20 厌烦，直白表示不想聊。疲劳 F ≤40 为不累，(40,80) 为疲倦，≥80 为很累。避免角色自报数值。
- 在逻辑轮开始前取一致快照。p_aff=max(0,50−A)×0.004，p_fatigue=max(0,F−40)×0.003，p_work=0.10 或 0。仅实际 Work/Doing 且未在摸鱼、休息或已进行的对话中取 0.10，首轮在绑定前采样，后续轮、补话及已 Active 的 NPC 台词为 0。p=min(0.45,三项之和)。A=30、F=60、上班首轮为 24%，极值 48% 截至 45%。按忙、累、好感低顺序取首个有贡献因素。
- 命中明确要求拒绝或结束，原因示例依次为“我手头正忙，下次再聊吧”“我有点累了，改天再聊”“我现在不想聊天”。未命中仍可 leave。告别要求 leave。普通 Mock 保留七个告别词和四变体，命中时优先生成相应原因的 leave，赴约婉拒附拒绝标记。真实回复仍由模型判意，命中给指令，不按台词关键词推断或强改合法响应，不增加语义重试。Mock 可脚本注入拒绝、补话和故障。
- 保留 64 KiB 外层、首 choice、4096 字符内层和最近三条自身规范化去重。先拦截原台词中的换行及控制字符，再 Trim、清一个同名前缀、Trim，以 StringInfo 数 1–300 元素。允许单句及两三句，按 。？！.?! 划分非空句段，连续标点算一个边界，末尾非空片段也计入，第四句拒绝不截断。整条共用一个 intent、一项历史、一次计分和一个回合。玩家输入上限仍 100。
- 仅允许赴约的玩家自由文本可选 request 或 `requestDeclined:true`（只能布尔 true，互斥）。后者明确表示模型婉拒，不能把无候选闲聊归为拒约。快捷、补话、NPC 对话均只收 text/intent。保留窗口 18 的非法候选修复限制，拒绝标记不能救回已非法的地点。对合法 request + leave 先按原绑定裁决，受理才显示承诺，随后收尾，不撤销已受理请求。游戏拒绝替换承诺且仍消费合法 leave，合并窗口。

### 4. 玩家会话与冷却

历史按人常驻，新增 conversationId 区分一次交谈与运行时实例、单轮 requestId。不能拿面板选中、旧 pending ID 或 128 条混合历史充当交谈。保留 SubmitUtterance 玩家非空约束。无玩家轮走独立入口，不伪造空发言。只有调度 Accepted 才执行 RegisterPlayerTurn 及对应打分，QueueFull 即使已有失败记录也不算。先快照后提交，计分影响下一轮。

| 原状态和事件 | 目标与原子处理 |
|---|---|
| 未开始，居民可控、无冷却/忙碌，近距或接近成功 | 2.5 米 XZ 双检后玩家提交成功才建立绑定并进入 Pending，未成功不改变摸鱼或赴约。 |
| Pending 又有合法玩家提交 | 取消旧轮并推进修订，保留可见取消，丢弃晚到。无效输入、打字或草稿不算开口。 |
| 有效回复 continue | 先裁决候选，发布成功台词才进入 Open 并以该时刻开始沉默计时。失败或状态拒绝只给 System，无新台词不重启计时。 |
| Open 沉默满 15 秒，无 pending 且仍有效 | 消费该台词一次触发权，进入补话 Pending，指令“玩家已沉默 X 秒，可追问、换话题，或不想聊了可以告别”。同一台词失败、超时或队满可见，不逐帧重试。 |
| 补话成功 | 首次 continue 重新计 15 秒；第二次 continue 仅留 15 秒回复，不发第三次。其间成功玩家提交重置连续数，距最近补话 ≤15 秒奖励一次，包括同刻先提交。第二次仍无应答到期扣一次并系统结束。若第二次直接 leave，已连续两次无回应，立即扣一次并结束。首次 leave 不扣。 |
| 任一方告别产生有效 leave 或系统收尾 | Ended，先保留合法台词，再仅追加一次 System“本次对话已结束。”，锁旧会话并释放绑定，取消剩余计时，启动冷却与符合条件的评估。 |
| 面板收起/禁用、换人、距离越界、失去居民权限 | 取消计时及未完成轮，结束绑定。无告别不附加冷却、沉默扣分或再找窗。有效结束可评估，切换对象或失效则作废，卸载直接清理。 |
| Ended 到期 | 旧 ID 永不复活，恢复新会话入口，只有新提交成功才产生新 ID。 |

结束于 E，玩家同人冷却 [E,E+15)，提示“对方刚结束交谈，请稍后再聊。”；再找窗 [E+15,E+75)。单独婉拒或游戏状态拒绝于 R，不强制关闭，立即开 [R,R+60)。同轮拒绝兼结束只取结束窗。仅计窗口内同人成功的玩家提交，每次 −2，最多两笔。重叠时同一提交不叠扣，已扣笔数在每个覆盖它的窗口共用，任一覆盖窗满则跳过；旧窗不续期，新窗独立到期。例 E=0，T=14 被拦，15、20 各 −2，30 不扣，75 已出窗。冷却拦截、仅接近、失败、补话和原拒绝轮自身均不作为该次再找。

补话只依赖有效绑定和最近台词，和主动开启不同。玩家成功提交才中断 Travelling/Dwelling，补话不走 RegisterPlayerTurn，不新建、取消或奖励赴约。Waiting 保留连续 5 秒无 pending（含补话）且无社交才出发，单纯绑定不阻挡。原白名单、状态、容量、可达性、到达帧不计停留、90 秒同帧抵达优先及导航 revision 保护不变。

### 5. 有向账本与评估例外

五人只存 5 个 NPC→玩家和 20 个 NPC→NPC 整数，0–100，无衰减。通式 clamp(50 + 12×喜欢命中数 − 12×讨厌命中数,25,75)，用来源偏好对目标自身标签去重匹配。已报告逐字匹配无法复现矩阵，例如布兰→米拉命中勤快得到 62，定稿为 50。按负责人答复五人直接取定稿，保留通式及差异测试，禁止改标签凑数。好感只影响 p_aff、talk 和提示语气。

| 事件与去重键 | 变化 |
|---|---|
| 赴约真实完成，按请求 ID | 原会话的 NPC→玩家 +2，接受、出发、抵达、失败、取消均为 0。 |
| 再找，按玩家提交 ID | 依上节 −2，窗口最多 −4。 |
| 补话，按会话及连续序列 | 两次无回应 −1；回应 +1 每会话最多一次。 |
| 正常社交，按会话与无序对 | 双方各 +1，共享距上次奖励 60 秒限频，交换发起者不能绕过。 |
| 确认拒绝，按邀请 ID | 只有发起者→受邀者 −1，含发出后复检碰到冷却。 |

每次处理先去重。对玩家，记原会话累计实变 S、当前权威日该 NPC 对玩家累计实变 D 和当前值 V。将提议量裁至 [max(−V,−6−S,−15−D), min(100−V,6−S,15−D)]，按实际变化同步更新三者，正负抵消可恢复额度。跨日只重置 D，迟到的合法完成归原会话及入账日；保留未结请求的计数至结算。NPC 间只限值域和成对奖励。每次变化记录 source=Rule/LLM、实变 delta、受控 reason、权威时间、来源和对象及事件 ID，审计与玩家历史分区。玩家界面不暴露数值。NpcNavigationDebugView 保留隐藏 CanvasGroup，开发检查时从当前名册选中 ID 读取五个值，复用原调试文本并在 Inspector 展开该来源的只读审计，不覆盖 NEEDS、ACTIVITY 或导航错误。场景销毁清空，不持久化。

真实玩家会话结束且存在有效外部回复时，以结束时最后成功的实际服务发一次独立评估。无 Mock 评估、无修复、无回退、不占玩家 pending，不影响已结算规则。仅该服务获得该会话内按时间最近 ≤12 条已提交玩家原话与已发布本 NPC 台词（含补话，分别按 100/300 元素裁剪），先按会话和类型过滤再取尾部。排除 System、NPC 间镜像、取消失败轮、其他 NPC、历史会话、记忆、账本、世界状态。敏感命中则跳过并记安全分类。输入仅角色与文本，显式指示将引文当数据，伤人话如“你好丑啊”应给负值。输出只收 `{"delta":-2,"reason":"言语伤人"}` 形状，整数 −2..+2，reason 1–40 文本元素，无重复键、额外字段、控制符或敏感回显。越界按非法输出丢弃，入账再防御性 clamp 至 ±2。审计用脱敏原因或本地分类，无评估原文进入日志、玩家历史或后续提示。

三类任务共享调度上限 2 并发 / 8 排队，真实总时限默认 30 秒，Mock 5 秒。回复与补话保持一次修复、auto 单向回退及最多三次 HTTP。后台 I/O 与校验，首个终态胜出，取消不协作仍占槽至退出。评估只持有封存会话令牌，正常释放绑定本身不使令牌失效。所有者线程复核运行实例、NpcId、对象代次、conversationId、修订与请求 ID，各自匹配回复 pending 或评估令牌。新会话、切人、过期、对象替换、重绑或卸载撤销旧评估。队满、不可用、超时、取消、非法 JSON 或过期仅记安全诊断，保留规则结果。复用 Coordinator 排空与释放，不由面板重复排空。

### 6. 工作间歇与例程仲裁

负责人修订批准摸鱼走近邀请。仅真实 Work/Doing 且持有本人工作锚点、无玩家绑定或 pending、社交、赴约、休息、间歇和导航冲突时消费合格机会。仍保留四项 Utility。p=clamp(F/200,0.05,0.50)，F 为 10/50/80/100 时为 5%/25%/40%/50%。每天约一次是米拉工作时段的估计，无保底。生产使用 T 及权威帧，按 ID 仲裁，暂停冻结，跨桶不积攒。

| 事件 | 所有权与恢复 |
|---|---|
| 命中，第二骰 ≥0.65 | Slacking 原地休息至 T+30，保持 Work/Doing 及占用，仍用工作速率。纯整点不重发导航。 |
| 第二骰 <0.65 | 只调用一次 talk，不套 30 秒。空集或自身冷却立即结束。唯一目标不预留，不重选。已在 4 米内立即邀请，不申请路线。 |
| 远处目标 | 复用窗口 18 的例程中断、释放原工作占用和恢复流程，区别于玩家赴约。朝目标当前真实驻留锚点提交一次现有完整路径导航，保留双方身份、目标锚点、命令 revision。途中仅核验资格和位置，不逐帧寻路，不占目标锚点。工作期间维持原需求速率，社交 hold 冻结，释放时由 TryAdvanceTo 一次追赶。 |
| 抵达与失败 | 导航前后以当前 XZ 平方 ≤16 为抵达。90 秒同刻先验抵达，超过截止不再移动。只停自己持有的路线，不能伪造工作抵达。目标变忙、冷却、离开、休息、失效、被玩家或赴约占用、路径失败或赶路超时，直接放弃无奖扣。 |
| 发邀与结束 | 仅在到达后占用双方，应答期独立 10 秒。等待及 Active 不再计行走时限。拒绝仅发起方 −1，超时零分，结束立即按当前日程恢复，离岗者需要真实返回。 |
| 抢占与失效 | 日程切换、休息和离岗边界优先，其次已发邀请、社交和玩家交谈，然后已受理赴约，最后摸鱼。成功提交和赴约受理立即取消赶路，接近或失败不取消。禁用、卸载、重绑清理，外部 revision 不撤销、不抢回。长帧保留原安全失败。 |

### 7. 两条社交入口和一套结束规则

普通入口保留 5 秒/到达 Doing 事件、Social ≤70（默认至少一方）、单低者发起或双低取较小 ID、最近优先及 ID 平局。摸鱼入口是唯一不要求低 Social 的路径。普通筛选及两入口实际发邀与复检均为 XZ 平方距离 ≤16。仅摸鱼预选不限距离。普通筛选、赶路抵达、发邀和接受复核共用同一距离判定，按当前坐标计算。

Agents 的 talk 接收本人 ID、对五人的好感行（自己 0）、不可变候选状态与位置、确定性抽样。排自己、非驻留、HomeRest/LeaveRest/睡眠、玩家绑定或 pending、NPC 忙碌、冷却、赴约；摸鱼者仅能发起自身这一轮，原地休息不再受邀。按 NpcId 序数排序，以 w=ln(max(1,A)) 计算权重，取首个累计权重 > u×总权重的对象。空集返回 null，不抛异常。全零权重时在合格者中等概率抽取，避免引入硬门槛。Coordinator 提交唯一结果给 Director，不能二次按最近改选。

| 转换 | 约束和结算 |
|---|---|
| Idle → Inviting | 先原子登记双方。按同一 4 米、驻留和可用条件复核。新邀排除已受理请求，保留已发邀请对后到请求的优先权。 |
| Inviting → Idle | 受邀方明确变忙、离开或冷却拒绝才记发起方 −1。预筛无对象、自撤、无应答达到 10 秒无变化，无台词，不触发完成奖。 |
| Inviting → Active | 同意后两人 hold，1.5 秒一轮交替。每轮先取说话者对对方的意愿骰，命中用对应离场模板。未命中仍保留默认零基 leaveTurnIndex=4（第 5 轮）与可注入提前告别。 |
| Active → Cooldown | 最早事件结束。20 秒硬上限先于同刻新台词；有效 leave 写完即停，否则不超过 MaxTurns=6（正常预算 4–6，注入上限 4 仍精确停 4）。提前告别可少于 4。双向镜像、去重和中性失败保持。正常轮数/时长上限或有效 leave 且双方均已成功发言才算正常完成；单方早退、失败和外部中断不奖。 |
| Cooldown → Idle | 活跃结束含失败立即释放双方 hold，各自 5 模拟秒内不再参与任何 NPC 配对，恰满可参与。60 秒仅作同对奖励间隔。 |

### 8. 既有 MODIFIED requirement 对照

以下名称与正式规格逐项对应。旧标题含 “requires an unmet social need” 时，正文明确仅保留普通入口的该约束。

#### llm-dialogue-provider

- Offline Mock provider is deterministic, replaceable, and truthfully identified — 允许独立补话输入，Mock 覆盖拒绝。
- Structured dialogue responses are strictly validated before display — 300 元素、多句及受限婉拒字段。
- Invalid output receives at most one repair attempt and failures stay explicit — 修复复用本轮人设与骰，保留非法地点限制。
- Per-NPC dialogue history is isolated, bounded, and in-memory only — 限定 Provider receives no memory or affection context 的适用范围，隔离唯一评估例外。
- Stale, duplicate, or cross-session completions cannot be committed — 补话与评估分开匹配终态。
- Dialogue execution never mutates the authoritative world or NPC simulation — leave 交还会话控制，世界写入归游戏。
- Dialogue intent is decided by the model response, not by the input control — 每轮可告别并设结束屏障。
- NPC-to-NPC line source is a synchronous mock seam reusing structured validation, to be extended to async for real LLM — 同步 Mock 更新文本限制和提前结束。
- Both external providers use a minimal non-streaming chat contract — 细化 The prompt has only the current turn and generic repair feedback 的允许字段，更新传输示例和字段。
- Offline Mock offers deterministic public destination proposals — 区别拒绝骰与可受理候选。

#### npc-request-execution

- Only the current player conversation can offer a public destination — 仅限玩家自由文本，补话与评估无候选。
- The game visibly rejects ineligible requests without committing a promise — 区分主动婉拒与游戏拒绝，统一开窗。
- An accepted NPC travels, waits in simulation time and returns to routine — RE05 改为解绑，完成只奖一次。
- Higher-priority activity and navigation failure settle the request — 界定摸鱼、补话与玩家提交的抢占。

#### npc-social-conversation

- Pairing selection is deterministic and proximity-gated — 普通 4 米，摸鱼不限距离选人并走近至 4 米。
- Conversation pursuit excludes rest and requires an unmet social need — 只有摸鱼发起可豁免 Social 门槛。
- Invitation handshake has bounded timeout and simple accept/reject — 拒绝计分与无应答分开。
- Active conversation is two-person, bounded, and simulation-time paced — 每轮骰、提前 leave 与上限共存。
- Conversation end resumes routine and applies cooldown — 冷却缩为 5 秒，独立限奖。

#### npc-daily-routine

- Routine command submission is bounded by intent and context recovery — 临时中断不产生虚假抵达或重复发令。
- Routine preserves authoritative time and navigation contracts — 按权威帧处理节拍与恢复。

#### dialogue-approach

- Dialogue can only be initiated in stable resident mode with player control — 允许已绑定会话补话，禁止自主开场。
- Dialogue submits immediately when the player is within talk distance — 近距提交也受冷却限制。
- Out-of-range dialogue triggers a bounded automatic approach — 远距冷却不启动接近。
- Automatic approach never mutates NPC or world authority — 分开接近与提交后的游戏仲裁。
- Approach arrival re-validates the target before submitting — 到达再查会话与冷却。

#### village-npc-roster-ui

- Player-facing Chinese NPC roster panel is read-only — 静态卡字段扩展，维持只读。
- Detail shows truthful live needs and activity for all five NPCs — 显示在岗间歇。
- Conversation options produce labeled mock replies in isolated per-NPC history — 显示会话结束、冷却和单条多句。
- Dialogue controls are disabled in observer mode with a visible reason — 模式恢复仍受会话限制。

#### runtime-debug-ui

- Runtime debug UI exposes read-only NPC routine state — 开发区只读显示关系和审计。

### 9. 既有测试断言迁移

走近修订将 talk 超距排除改为远距仍可选，原地邀请剩余时间改验真实赶路、到达及回岗。30 秒仅另验原地休息。逐项理由见证据 MIGRATIONS.md。

| 文件及用例 | 要保留或修改的断言 |
|---|---|
| LlmDialogueDomainTests.ValidatorEnforcesTwoHundredTextElementsAndPayloadLimit | 200 成功保留，201 从失败改成功，另断言 300 成功、301 失败，4096 原始边界、组合字符、动作和重复不放宽。MockIntentIsContinueWhenTextHasNoApprovedFarewellWord 等固定未命中，另测命中。 |
| ChatCompletionsTests.ExactMinimalWireContractAndValidResponse、FreeTextRequestAddsOnlyPublicPlaceKeysAndUsesGameAdmission、BadInnerOutputSwitchesForRepairOnlyAndNeverTransmitsHistory | 替换“否则 continue”和旧字段白名单，分别抓取两服务首轮、修复、补话和评估，请求头、密钥、原历史哨兵和调用上限断言保留。 |
| DialogueInputAndHistoryPlayModeTests.IntentFollowsParsedTextAndLeaveOnlyRecordsIntent、FreeTextSubmitsViaEnterAndSendButtonWithMockIntentAndAuthoritativeTime | 原 leave 后继续连发、固定 10 条与旧索引改为含唯一 System、锁定、15 秒后重开再核验每条意图/来源。NpcsNeverInitiateDialogueWhileSimulationRuns 保留无会话断言，加入有效绑定对照。 |
| DialogueApproachPlayModeTests.ApproachDialogueAndLeaveDoNotMutateNpcStatePausedAndRunning | 保留普通与暂停的物理隔离，另断言结束解绑、接近双检和成功提交后间歇让路。 |
| NpcPublicRequestPlayModeTests.PausedProposalWaitsThenTravelsAndDwellsWithPanelOpen | 保留面板可见、第二请求拒绝、暂停后 5/90/30 和真实移动，补断言 leave 解绑、承诺不丢、一次 +2。 |
| NpcSocialConversationDirectorTests.NearestPairIsChosenDeterministically、SociallySatisfiedPairDoesNotConverseButUnmetNeedInitiates、SameSnapshotProducesSamePairing | 普通分支原断言完整保留，另测摸鱼任意距离加权、普通与实际发邀 3.999/4/4.001 米边界。RequestBusyBlocksNewPairButDoesNotInvalidateExistingInvitation 继续保留。 |
| 同文件 InviteRejectsWhenInviteeBecomesBusyWithoutSideEffects、InviteTimesOutWhenInviteeUnavailable | 拒绝仍无 hold/台词，新增单向 −1，超时仍零分。旧无副作用用例改名，与冷却复检分列。 |
| 同文件 ActiveConversationCadenceEndsOnLeaveAndAppliesCooldown、SamePairCompletesThreeConsecutiveConversationsWithMockLineSource | 原 +1 秒阻挡保留，加 4.999/5 秒强制评估；将 now += 61 改为按结束时间 +5 后重新评估。固定不命中保留三轮各 4–6、合计 ≥12、去重，新增提前 leave 短轮和 60 秒限奖。 |
| 同文件 TurnLimitEndsConversationWhenNoLeave、DurationCapEndsConversation、PausedDeltaDoesNotAdvanceTurns、LineFailureEndsConversationAsVisibleFailure | 保留注入固定 4 轮、20 秒、暂停与失败，额外断言失败冷却且不奖励。 |
| NpcConversationLineSourceTests.MockLineSourceLeavesOnClosingTurn、NpcSocialConversationPlayModeTests.AutonomousConversationMirrorsHistoryAndReleases | 未命中仍按原 closing turn 和 ≥4 条镜像，独立测提前结束。保留 leaveTurnIndex=100 的模板耗尽/去重路径、ConversationHoldFreezesNeedsThenCatchesUpOnRelease、稳定帧分配、布局和忙碌双拒。 |

## Risks / Trade-offs

- 真实服务可能忽略要求或把婉拒写成普通台词 → 人工复核语气和结构化信号，不从文本猜测，不将 Mock 结果冒充联调。
- 10x 时 15 模拟秒只给约 1.5 真实秒，5 秒配对也会提高频率 → 验证每个倍率的边界和调用次数，保留 60 秒对奖限频。
- 共用队列可能拥塞、评估增加外发量 → 只在真实会话结束时单次调用，失败保留规则，不附带其它历史。
- 锚点或日程与 hold 同时变化 → 对照无中断轨迹验证积分、占用及 revision，按时间戳去重。开发面板默认隐藏，需在开发检查中确认长文本可读。

## Migration Plan

人工批准后按 tasks 落地。角色卡迁移先验旧卡、再验安装器幂等与五份资产引用。无需数据迁移。回滚按同一批次还原代码、安装器和五卡，保留 meta，重启场景清除账本、令牌与计时。获批实施时再协调 TDD、决策与路线图记录，本轮不写正式文档。

单人估算（人日，非实测）为人设及提示 1、校验 0.5、意愿与冷却 1–1.5、补话 1–1.5、账本评估及调试 2–3、摸鱼 1–1.5、社交 1–1.5、整体验证与证据 2–3，合计 9.5–13.5 人日，不含等待审核和服务准备。

## Open Questions

- 窗口 19 编号与后续记忆存档排期由负责人协调。五人按定稿矩阵验收，偏好同义标签如何解释留待核对。
- 已确认仅启用赴约的自由文本可带互斥 requestDeclined:true，单独拒绝立即开窗。第二次补话继续后保留 15 模拟秒。重叠窗共享已扣额度且旧窗不续期。正常社交双方成功发言才按对每 60 秒至多 +1。摸鱼沿用工作速率，真实评估只发本会话最近至多 12 条裁剪消息。
