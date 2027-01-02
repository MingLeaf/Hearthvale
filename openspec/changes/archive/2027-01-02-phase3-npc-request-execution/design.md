# Design

## Context

`NpcDialoguePanelController` 先校验输入和居民模式，必要时自动接近，实际提交前再检查距离与 NPC 社交占用。它在所有者线程调用 `DialogueRuntime.DrainCompleted`。现有 runtime 只有每 NPC 的单轮 pending，按会话实例、NPC、修订号及请求 ID 防止过期提交，`leave` 只是历史数据。Scheduler 负责后台 Provider、一次输出修复和总预算。

`NpcSimulationCoordinator` 先于 `NpcRoutineDriver` 消费 `WorldRuntimeSession.SimulationFrameIndex`，驱动导航及社交。社交用 Doing、休息和 `ExternallyBusy` 筛选。Routine 的社交 hold 跳过推进且保留原占用。赴约会移动 NPC，必须另有短期导航所有权与日常恢复，不能直接套用这个 hold。

## Goals / Non-Goals

- 让现有自由输入链在所有者线程产出一次可校验的游戏提议。通过纯 C# 状态机验证接受、释放、执行和终态。
- Scope 见 Proposal。此 Change 只以一个短期行为覆盖日常，不新增通用任务、会话或行为树框架。

## Decisions

### 1. 兼容双字段，限玩家自由文本

`text` 与 `intent` 始终必填。该轮具备赴约能力时允许省略 `request`，或附加恰有两个字符串字段的对象 `{"text":"我可以去井边等你。","intent":"continue","request":{"type":"go_to","place":"market_well"}}`。字段、类型与键值按大小写精确匹配。拒绝 null、数组、额外/重复字段、时长、目标 NPC、坐标、原始锚点 ID 或未知键。沿用首尾空白、上限、去重等原有校验。旧响应缺少 request 仍为普通对话。快捷短语和 NPC↔NPC 台词仍只接受原双字段格式，`continue` 与 `leave` 继续由 Provider 决定，均不直接关闭 UI 或控制行为。

`Hearthvale.LLM` 在 `LlmContracts` 增加可选候选和单轮只读能力上下文。Coordinator 从 Agents 的目录投影出公开键与中文称呼，借现有提交、修复、回退路径传给 Scheduler / Validator / Provider；候选未经过受理时不进入历史 DTO。关闭该能力的现有调用方默认沿用原契约。DeepSeek/Ollama 在 `ChatCompletionsClient` 仅为启用轮次追加字段说明、允许的公开键及对应称呼。说明普通发言省略 request，无法映射或多处歧义时应询问/拒绝，台词只可表达有条件意愿，不宣称已接受或已到达。请求外层、`DialogueProviderSettings`、网络、超时和回退策略沿用现有路径。提示不增加世界快照、其他 NPC、旧回复、历史或私人认知。

Mock 对修剪后的自由文本进行确定性规则匹配，要求句中包含「去酒馆」或「去井边」并另含「等我」「等一下」或「待一会儿」之一。两目的地同时命中或含「不要」「别去」「不用」时不产出候选；其他未实现的表达按普通对话处理。相同输入及 Mock 初始状态产生相同结果，重复请求用现有确定性变体与去重；Mock 表达有条件意愿，NPC↔NPC Mock 不产出请求。

### 2. 唯一公开地点目录

以正式 Village 中 `LocationRegistryScene` 的序列化声明与 `LocationRegistry` 的类别为依据。申请时校验键所绑定的 LocationId、AnchorId、类别与 AnchorKind 都与当前注册快照匹配。对玩家短语的语义映射由 Provider 执行，游戏只把规范键映射为锚点。目录以五个具体锚点为准，住宅、农舍入口、酒馆老板侧门、工作点、酒馆座位等均不自动纳入。

| 公开地点键 | 提示称呼 | LocationId · Category | AnchorId · Kind |
| --- | --- | --- | --- |
| `tavern` | 酒馆入口 | `location.tavern` · Tavern | `anchor.tavern.entrance` · Entrance |
| `market_well` | 集市水井 | `location.market` · Market | `anchor.market.well` · InteractionPoint |
| `market_bonfire` | 集市篝火 | `location.market` · Market | `anchor.market.bonfire` · InteractionPoint |
| `smithy` | 铁匠铺入口 | `location.smithy` · Smithy | `anchor.smithy.entrance` · Entrance |
| `farm_stable` | 农场马厩入口 | `location.farm` · Farm | `anchor.farm.stable_entrance` · Entrance |

### 3. 两阶段校验与发布顺序

1. Worker 做结构及允许键校验。非法 request 整条视为非法输出，使用现有一次修复及同一总时限，反馈只传通用错误码。因候选非法触发的修复轮必须返回合法候选才可成功；仅删字段的双字段修复不能把原承诺绕过受理后发布。两轮无合法结果时显示既有 `InvalidOutput` 或 `Timeout`。传输不可用、取消、旧结果、队列满继续走原逻辑。
2. `DialogueRuntime` 先核对原有 completion 身份和 pending，随后在发布成功台词前调用注入的同步受理入口。该入口由 Coordinator 提供；同时核对本人当前原始对话绑定、世代、已绑定 routine/nav、非休息、单条容量和当前路径预检。通过才登记 Waiting，发布原台词及系统「已接受，交谈结束后出发」。拒绝时以 NPC 原历史内的中性系统消息代替含候选的整条台词，并清结 pending。实现时将匹配和单次结算统一在现有 owner-thread 提交路径，避免重入、仅凭选中对象反查或翻阅历史触发执行。
3. 预检复用现有站立验证与完整 NavMesh 路径判断，使用独立的临时路径结果，不能影响当前导航 revision、缓存、占用或运动。只在受理时预检，出发时由现有 `TryMoveTo` 和寻路流程重新验证，环境变化导致的失败显示为受理后的执行失败。

正式场景把共享 runtime 的有界排空移交给 Coordinator，在当帧面板更新之后进行，暂停与面板禁用也照常排空。面板自行拥有的独立 runtime 沿用现有所有者排空。受理时检查绑定世代和当前距离/模式/面板可见性，确保同帧切换也不会提交候选。迟到完成、失败和排队拒绝均须解除相应轮次的 pending 或按原规则丢弃。

### 4. 对话释放、状态机和时间

Agents 中新增纯 C# 公开地点目录及每 NPC 一条请求的状态机，与 LLM 程序集互不引用，两者均只依赖 Core。状态机输入为帧索引、模拟增量、对话/休息/导航观测和已验证的目标。测试直接注入这些输入。Coordinator 通过现有 Presentation → Agents / LLM / World 引用组装与持有每个 session 的实例；只有 Presentation 桥接场景、路径、例程和历史。后台线程只提供候选及调度完成项。

| 状态 | 推进 |
| --- | --- |
| Waiting | 受理后立即标记 busy，保留当前日常和对话。连续 5 模拟秒无玩家轮次 pending 且无 NPC↔NPC 邀请/活跃后出发。 |
| Travelling | 释放后且前置条件仍成立时，在下一合法模拟帧接管 routine 的导航权，取当前目标发送一次导航命令并记录 revision。 |
| Dwelling | 只在同 revision、同目标的 Arrived 被观察到后进入。首次抵达帧不计停留，后续有 30 模拟秒才完成。 |
| 终态 | 完成、失败或取消时每请求结算一次，释放 busy；仅撤销仍归该请求所有的导航，并将执行权交还 routine。 |

只要连续 5 模拟秒无该 NPC 的玩家轮次 pending 且无 NPC↔NPC 邀请/活跃，Waiting 即出发。进入 Waiting 后从零累计，任一忙碌条件出现即归零。面板绑定是否仍有效不影响出发。玩家离开交谈距离、切换 NPC、隐藏/禁用面板、失去居民模式或控制权限导致绑定失效时，只取消尚未结算的玩家轮次；取消结算后按同一规则累计 5 模拟秒，不额外缩短或延长。玩家可原地观看赴约，`leave` 不释放绑定。

暂停仍允许 Provider 完成和登记 Waiting，模拟宽限、移动、停留均被冻结。每个 session/frame 只消费一次 `LastSimulationDeltaSeconds`，该值由 WorldClock 日历差换算为 NPC 模拟秒；不使用日历原始秒、墙钟或 unscaled 作行为计时。先消费导航并观察已有请求的结果，必要时当帧结算，再在社交配对前推进 Waiting 的出发仲裁；新命令从下一导航步开始。有效帧不足一个精确阈值时，取首个达到阈值的帧；零增量、重复帧、暂停及非法帧不累计。原导航超限错误按既有规则终止归属命令，不做积压补步。Travelling 最多 90 模拟秒，自出发帧后累计；同帧若已确认 Arrived，以抵达为准。固定停留不等玩家到场；全程没有逐帧 Provider 生成或寻路，沿用导航内置有界绕行/重算。

### 5. 中断、日常恢复及可见结果

- 玩家对话优先。活动请求期间只有对同一 NPC 真正成功提交的新一轮对话才取消赴约，取消须在下一次该 NPC 导航步之前生效。自动接近、失败的提交及切换选中本身不取消运行中请求。等待期间同 NPC 的第二个候选按容量拒绝，已经受理的目标不会被覆盖。
- NPC↔NPC 社交优先保留既有 Inviting/Active 与 hold。若出现同帧边界，禁止以赴约抢占已建立的邀请/会话，隔离新配对的 eligibility 与既有会话的继续条件。在 Waiting、Travelling、Dwelling 期间排除该 NPC 加入新配对，复用低频评估；终态后按普通规则恢复候选。原有玩家提交对社交忙碌的双重拒绝继续可用。
- HomeRest（含睡眠/回家阶段）与 LeaveRest 在受理前拒绝；等待、行走或停留时遇到例程选择任何休息活动则取消并先交还 routine。例程在外部占用时继续沿现有 `TryAdvanceTo` 处理权威边界与 Needs/Utility；开始覆盖时释放原日常锚点占用，进入明确中断状态，暂存或折叠新的例程意图，禁止提交例程导航、误读请求抵达或把赴约时间算成例程 Doing。整点回调仍推进纯决策并记录休息转换，Coordinator 在导航步进/发令前以当前快照补齐包括非整点阈值在内的决策。遇到休息立即释放，使用当下权威决策，避免继续执行旧命令。恢复时按同一决策时刻重新解析可用目标并提交真实例程导航；不可重放过期日程或补两次 Needs，不因 request 伪造原活动抵达、不把请求 revision 报成调试 override。
- 导航沿现有 standing、路径、Collider、面向和受控共享抵达规则。目录中酒馆入口沿用现有 shared-arrival 差异，其余用现有严格抵达。失败、目标不可用、路径不完整、超时、绑定/上下文失效或外部导航取代均一次结算，恢复当前应执行的日常。外部命令换了 revision 时不用请求清理覆盖该命令。
- 场景卸载、Coordinator 禁用、session 替换时清空请求、持有权和原对话绑定，Dispose 旧对话实例，拒绝后台迟到结果。重复清理安全，卸载期间不向已销毁 UI 写入消息。重新绑定从当前例程状态开始。
- 仅使用现有每 NPC 内存历史的 System 记录表达接受、拒绝、完成、取消或失败。保留 NPC 隔离和 128 条上限，使用固定中文文案、批准的公开地点名和枚举原因；开发诊断只用必要稳定 ID、阶段及原因码。错误原文、输入、模型 payload、凭证、私人信息不进入请求诊断或状态。原对话正常台词仍按原历史规则展示。沿用现有 Top + Ellipsis 布局与独立历史面板，不新增 UI 对象。

## Risks / Trade-offs

- 接受时探测可达性无法锁定之后的世界。出发与行走继续走现有真实校验，受阻时显示后续执行失败，保留现有物理约束。
- 社交与 routine 在相邻执行顺序中更新。用同帧的休息/占用观测和 revision 防止跨状态误判，重点验收同帧转换、长帧和恢复后的抢占。
- 5 模拟秒宽限在 10x 下约为 0.5 秒实时，30/90 模拟秒分别约为 3/9 秒实时。以上为正常推进时的换算。按既有默认模拟速度 2.1 m/模拟秒，90 秒无阻直线路程约 189 m，实际转向和绕行会降低可达距离，需用正式 Village 最远代表路线验证。模型的总超时另计，继续使用既有调度策略。
- Apply 估计为 3–5 个开发日，含契约/状态机与接线约 2–3 日、自动化回归和人工验收约 1–2 日。正式场景长路线、驱动器交接以及小模型请求语义表现是主要不确定项。

## Migration Plan

人工批准后按 Tasks 应用并验证。旧 Provider 的双字段回复自动兼容，场景和存档无需迁移。Provider 配置可用现有方式切回 Mock。若要撤回整个功能，随 Change 移除受理连接、候选字段及请求执行状态，回到双字段契约。

## Approval

负责人批准五个公开目标（含农场马厩入口）、5/30/90 模拟秒参数、执行中新对话成功提交取消赴约，以及复用现有历史的 System 记录。最远路线用 1x 实测；如需调整行走上限，记录依据。真实 Provider 中文识别质量由负责人验收。
