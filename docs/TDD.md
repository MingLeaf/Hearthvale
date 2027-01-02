# Hearthvale 技术设计文档 V1.0

- 文档状态：长期技术设计基线；当前实施进度与阶段顺序见 `docs/ROADMAP.md`
- 最后更新：2027-01-02
- 技术基线：Windows + Unity 2022.3.62f3c1 LTS + URP 14.0.12 + Input System 1.14.2
- 说明：本文定义整体设计原则和稳定边界；具体接口签名、数据表和算法在同功能 OpenSpec Change 中定稿，本文不承载具体 Change 的实现细节。

## 1. 技术目标

1. 以纯 C# 业务核心支撑可测试、可推演的 NPC 社会模拟。
2. 将 Unity 表现层与权威世界规则解耦。
3. 让 LLM 提供语言理解和推理能力，但始终受确定性游戏规则约束。
4. 在模型不可用、网络缓慢或数据库异常时保持基础游戏可运行。
5. 支持 NPC 私有认知隔离、长期记忆、证据追踪和存档恢复。
6. 通过模块化程序集、强类型事件和可视化调试控制复杂度。

非目标包括后端微服务、Python 业务后端、LangChain、独立向量数据库、联机同步、模型微调和学术实验框架。

## 2. 当前工程事实

- Unity Editor 版本文件记录为 `2022.3.62f3c1`，修订号 `1623fc0bbb97`。
- Packages 已解析 URP `14.0.12` 和 Input System `1.14.2`，并保留 UGUI `1.0.0`、TextMeshPro `3.0.7`、Test Framework `1.1.33`。
- AI Navigation `1.1.7` 已由 `phase2-npc-runtime-navigation` 安装并验证；锁文件中 Newtonsoft.Json 3.2.1 为间接依赖，LLM 不引用。SQLite 尚未接入。
- Graphics 与全部 Quality Level 引用同一 URP Asset；使用单一 Forward Universal Renderer，无自定义 Renderer Feature。
- Player Settings 使用 Input System only；玩家控制使用项目自有 `Gameplay` Action Map（Move/Sprint），没有旧 Input Manager API。
- Force Text 和 Visible Meta Files 已启用；第三方模型、纹理、自研 Prefab、材质、渲染设置与测试资源的 `.meta` 审计完整。
- `Assets/_Project/Scenes/Village.unity` 是 Build Settings 首个场景；`Assets/Scenes/SampleScene.unity` 保留但不加入 Build Settings。
- Village 保留 GUID `48d50c9e36743b5478872439d8aacf31` 与 Build Settings 首位；正式场景的视觉布局来自单次实例化的 OccaSoftware 作者完整场景，并已建立 Market、Farm、Smithy、Tavern、Residences、Woodland、PlayerSpawn 与 17 个普通 Transform 锚点。旧 `80 × 80 m`、道路、建筑坐标和对象数量不再是正式约束。
- 当前村庄第三方美术来源是 OccaSoftware `Low Poly Fantasy Village Environment` `0.1.0`，适用 Standard Unity Asset Store EULA，并保持本地导入与 Git ignored。玩家角色使用 Quaternius CC0 `Ultimate Animated Character Pack` 的单一 `Worker_Male` FBX，采用 Generic Avatar 与项目自有 URP Lit 材质；未启用 Git LFS。
- 正式场景使用 `Village/AuthorLayout/Visual/FullScene` 作为共享只读视觉源，`Landmarks/<Area>` 与 `Environment/Woodland` 提供项目自有语义路径。十七个锚点只有普通 `Transform`；项目 Collider 代理和四段安全边界位于项目自有层级，作者 FBX 自动 Collider 在实例层全部禁用。
- 任务 3.2–3.6 已通过 Unity Editor API、文档检查和人工空间检查；第 4 组静态碰撞、Spawn 与 17 锚点验证已通过。固定光向、暖橙黄白天、深蓝午夜、编辑态无全屏雾、Runtime 低密度环境色雾、`1x/2x/4x/10x` 与 Shutdown 恢复均已由定向 EditMode/PlayMode 验证覆盖。此前完整 EditMode 的 `96 passed / 0 failed / 26 ignored` 仅作为历史结果，最终全量回归仍须复跑。
- 正式区域的视觉依据、坐标范围、Spawn 与锚点静态测量见 `docs/evidence/phase1-village-scene-replacement/LAYOUT_MAPPING.md` 与 `COLLISION_ANCHOR_MEASUREMENTS.tsv`；静态 Collider 验收不覆盖实际角色移动、CharacterController 或 NPC 寻路。
- Draw Call、FPS 与 GPU Frame Time 未测量。玩家 CharacterController 已通过自动化出生、输入、代表障碍、时间倍率联动与重载验证；两桥双向、全区域、17 锚点、水域/悬崖/边界和实际动画观感已由用户 Play Mode 人工验收 PASS。NavMesh、NPC 寻路与 Resident/Observer 双模式相机碰撞响应已在 Phase 2 两个已归档 Change 中完成自动化、Validator、构建与人工验收。
- `phase2-npc-runtime-navigation` Apply（2026-12-16 实测）：正式 Village 增加唯一 `NpcSimulationCoordinator`（`Village/Npcs`）、唯一 `NpcRuntimeAgent`（`npc.farmer.mira`，农夫米拉，初始锚点 `anchor.farm.field_work`）、`LocationRegistryScene` + `VillageNavMeshLoader` + `NavMeshSurface`（`Village/Navigation`，场景 `navMeshData = null`）及 `NpcNavigationDebugView`（`Village/DebugCanvas/NpcNavigationPanel`）。原 17 锚点保留并新增 `FarmFieldWork`、`WoodlandEdgeWork`（共 19，全部 Transform-only）；`SmithyAnvilWork` 局部修正为 `(6.875, 0.029, -9.724)`（约 0.784 m）成为合法室外 NavMesh 站立点。本地生成的 `VillageNavMesh.asset` 与 manifest 位于 `Assets/_Project/Navigation/Generated/`（Git ignored，运行时由 `VillageNavMeshLoader` 从 Resources 加载）。Agent Type 0 为 `radius 0.40 / height 1.80 / slope 45 / climb 0.30 / cell 0.125 / tile 128 / minRegion 2 / buildHeightMesh true`，walkable mask = `1`；Validator 实测 `errors=0; anchors=19; bridges=2`，19 锚点全部 Complete，`bridge`/`bridge2` 各自 W→E/E→W `PathComplete` 且 `crossesOwnBridge=True`。PlayMode 实际通过 19 锚点全路线与两桥、桥边/河岸/建筑负向、Player 阻挡有界失败、Pause/倍率/超限、禁用重启用/session 重建/NavMesh 失效重绑定；EditMode 185（159 passed / 0 failed / 26 ignored）、PlayMode 45（44 passed / 0 failed / 1 Explicit skipped）、Windows Development Build 构建并实际启动成功，等待人工 Play Mode 验收。2026-12-18 桥边 HeightMesh 修订（`buildHeightMesh=true`）：故障点 `(-2.401, 0.058, 0.081)` 的 `SamplePosition.y` 由 0.2127 修正为 0.0502；新增桥边站立 EditMode 回归与 `FarmFieldWork -> MarketStall01` PlayMode 回归；最新回归 EditMode 186（160 passed / 0 failed / 26 ignored）、PlayMode 53（52 passed / 0 failed / 1 Explicit skipped），Windows Build 成功。NPC 运行时与导航的长期边界见 10.4。
- 后续具体输入映射、玩法系统、Needs/Utility AI/Behavior Tree、对话、回家/睡眠抽象室内状态和持久化由独立 Change 配置；本 Change 不实现。

## 3. 设计原则

- **确定性权威世界**：世界状态只能由受控游戏命令和规则修改。
- **窄接口、明确依赖**：上层依赖抽象；基础设施实现边界接口。
- **纯 C# 核心**：领域规则、AI 评分、记忆排序和校验尽量不依赖 Unity API。
- **事件驱动**：模块通过强类型事件通信，避免直接跨层引用和隐式全局状态。
- **分频调度**：不同系统按模拟时间或事件触发，不把所有逻辑放进 `Update()`。
- **渐进式复杂度**：只实现当前纵向闭环所需能力。
- **失败可见**：取消、超时、解析失败和规则拒绝需要结构化诊断，不得静默吞掉。

## 4. 分层与模块

### 4.1 分层

| 层 | 职责 | 允许依赖 |
|---|---|---|
| Presentation | 玩家控制、摄像机、UI、动画、调试器 | Gameplay/Agent/Cognition 的查询与命令接口、Unity API |
| Gameplay | 世界状态、时间、经济、委托、事件与规则 | 领域契约、Core；不依赖 Unity 表现 |
| Agent Runtime | 感知、需求、目标选择、行为树、动作校验 | Gameplay 契约、Cognition 查询接口、Core |
| Cognition | 人格、知识、会话、记忆、RAG、反思、信念、关系 | Core、存储/模型抽象；不依赖 Presentation |
| Infrastructure | LLM/Embedding 通信、异步调度、SQLite、持久化 | Core 与各层定义的基础设施接口 |

依赖方向必须指向抽象。Gameplay 和 Cognition 不得反向依赖 UI、场景、Prefab 或具体网络客户端。

### 4.2 计划模块

- `Core`：通用结果类型、时间接口、ID、事件契约、错误分类。
- `World`：权威世界状态、时间、地点、资源、环境事件。
- `Player`：玩家命令、交互和模式状态。
- `Agents`：需求、感知、Utility AI、目标、计划、Behavior Tree、动作执行。
- `Cognition`：知识、记忆、检索、反思、信念、关系、上下文构建。
- `LLM`（已落地为 `Hearthvale.LLM`）：Provider 抽象、确定性 Mock、可选 DeepSeek/Ollama、请求调度、结构化输出校验/修复、每 NPC 内存历史与降级；`noEngineReferences`，仅依赖 Core。
- `Economy`：库存、生产、交易和价格规则。
- `Quests`：委托状态机、条件、承诺和结果。
- `Persistence`：世界/NPC 认知快照、SQLite 仓库、迁移与恢复。
- `UI`：HUD、对话、交易、委托、观察模式面板。
- `Debugging`：决策、记忆、事件与错误可视化。

模块和 Assembly Definition 随实际实现建立，不为未知需求预生成空程序集。

## 5. 权威世界与动作管线

### 5.1 决策分层

- Utility AI 评估需求、环境、关系和计划收益，选择目标。
- Behavior Tree 将目标展开为可执行行为，并处理中断、恢复和失败。
- LLM 处理自然语言理解、复杂推理、反思和高层规划。
- 最终世界变更由 Gameplay 规则和 `IActionExecutor` 决定。

### 5.2 动作处理流程

`输入/计划 -> 结构化 ActionProposal -> 解析与模式校验 -> 游戏规则及前置条件校验 -> 命令入队 -> IActionExecutor -> 权威世界更新 -> 强类型事件 -> NPC 记忆与 UI 更新`

要求：

- LLM 返回值不能直接写入世界对象、数据库或 Unity 组件。
- 解析失败、非法动作和前置条件不满足必须返回结构化失败原因。
- 执行器需要防止重复执行、过期计划和跨 NPC 冒用。
- 动作执行结果必须可追踪，供调试器和记忆系统引用。
- 异步模型结果返回后，如果世界条件或请求版本已过期，必须丢弃或重新规划。

### 5.3 接口职责

| 接口 | 职责 |
|---|---|
| `ILLMProvider` | 发送对话/推理请求，返回结构化文本或错误 |
| `IEmbeddingProvider` | 将文本转为带模型标识和维度的向量 |
| `IMemoryRepository` | 按 NPC/存档约束持久化和读取认知记录 |
| `IMemoryRetriever` | 执行过滤、评分、Top-K 和预算裁剪 |
| `IAgentPlanner` | 将目标、上下文和观察转换为候选计划 |
| `IActionExecutor` | 校验并执行结构化动作，返回权威结果 |

具体异步签名、DTO 和错误契约在首个涉及该接口的 Change 中确定。

## 6. 时间、调度与事件

- 权威模拟时间是唯一游戏时间源；帧级消费者从该时间取得暂停/倍率，不建立第二份可变时钟。
- 时间控制器支持暂停、正常速度和加速；加速按离散模拟步推进。
- 系统按频率分层：帧级表现、固定间隔模拟、低频认知、事件触发任务。
- 禁止每帧请求 LLM 或执行 SQLite 查询。
- 强类型 EventBus 只承载明确事件契约；事件发布者不得依赖订阅者实现。
- 事件需要可诊断的类别、来源和时间戳；高风险事件可记录非敏感摘要。
- NPC 离屏时仍按模拟层级推进；表现层对象可按需启用/禁用。

调度器需要支持：

- 优先级；
- 并发上限；
- 超时；
- CancellationToken；
- 请求过期和版本检测；
- 异常分类与降级；
- 主线程回调的安全封送。

## 7. LLM 与 Embedding 集成

### 7.1 Provider

玩家对话逐项按非空进程环境变量、`Application.persistentDataPath/llm.local.json`、默认值解析。文件字段见 README。主线程只取得目录，线程池读取最多 64 KiB 的 UTF-8 JSON 对象，缺文件使用默认层，损坏仅提示配置名，显式环境 mock 跳过文件。文件明文依赖用户目录权限。场景所有者仅在首次装配时取快照。Windows 可用 `setx HEARTHVALE_LLM_PROVIDER deepseek`，在本机用户环境中安全设置 `DEEPSEEK_API_KEY`，完全重启 Hub/Editor 或从新终端启动 Player。恢复默认可用 `setx HEARTHVALE_LLM_PROVIDER mock`。

| 模式 | 端点、模型与故障处理 |
|---|---|
| mock（默认） | 不读 Key，不创建网络客户端，固定离线模板 |
| deepseek | `DEEPSEEK_BASE_URL` 默认 `https://api.deepseek.com`，追加 `/chat/completions`。`DEEPSEEK_MODEL` 默认 `deepseek-flash`。仅允许 HTTPS 或字面 127.0.0.1/localhost HTTP，拒绝用户信息、查询、片段。仅本请求携带 Bearer，缺 Key 可见失败 |
| ollama | `OLLAMA_HOST` 默认 `http://127.0.0.1:11434`，追加 `/v1/chat/completions`。`OLLAMA_MODEL` 默认 `qwen2.5:3b`。无鉴权，按需 `ollama serve` 和 `ollama pull qwen2.5:3b`，404 只提示人工操作 |
| auto | 缺 Key 直达 Ollama。有 Key 优先 DeepSeek，网络、子超时、非成功状态或非法响应可单向回退。失败不切 Mock |

共用可注入 handler 的异步 HttpClient，每个运行时持有一个客户端。框架 DataContractJsonSerializer 写 UTF-8 请求，JSON reader 校验外层类型，最多读取 64 KiB，只交付首个 `choices[0].message.content` 非空字符串。中文 system 复用一份公共规则和两条示例，再按当前轮追加角色卡（性格、喜欢、讨厌、说话风格、自身标签）、本人→当前对象的好感 A 与语气档、实际工作与疲劳档，以及命中时的拒绝或结束要求与原因；不发送定稿矩阵、第三人、公式、概率、种子、Needs 原值、位置、世界快照或旧输出。`stream=false`、`temperature=0.3`，不发送 stop 或工具，禁重定向和 Cookie。模型仍自行判意；补话只带沉默信息，评估是完全分离的调用。未通过业务校验前不得展示。

后续范围包括

- 后续独立设计的推理服务；
- Ollama Embedding；
- 独立于玩家对话的 NPC 异步台词来源；
- 后续可增加完全本地 LLM/Embedding 实现。

自动化回归注入假环境、假文件和假传输，PlayMode 通过 `OfflineDialogueTestRun` 隔离本机配置。负责人于 2027-01-01 在 Windows Development Build 完成[真实对话与回退验收](evidence/phase3-real-llm-provider/MANUAL_VERIFICATION.md)。

### 7.2 提示上下文

发送给模型的上下文必须经过筛选：

- 只包含当前 NPC 有权访问的信息；
- 区分事实、观察、转述和信念；
- 包含结构化任务和输出模式；
- 受 Top-K 和 Token 预算约束；
- 不包含其他 NPC 的私人记忆或开发者调试全知状态。

### 7.3 失败降级

- 对话/推理失败时，基础 Utility AI 和 Behavior Tree 继续运行。
- 超时、取消和限流不得导致主线程卡死。
- 非法模型输出不得被执行。
- 降级行为必须可在调试器或日志中识别，不得伪装为正常 LLM 结果。

### 7.4 当前 LLM 层实现边界

- 程序集与依赖：`Hearthvale.LLM` 为纯 C# 程序集，`noEngineReferences=true` 且仅引用 `Hearthvale.Core`；不引用 Unity、Presentation、Agents、网络 SDK、Newtonsoft.Json 或 SQLite。依赖方向为 `Core <- LLM`、`Core, World, Agents, LLM <- Presentation`，测试程序集单向引用；不因本轮对话预建 `Cognition` 程序集。
- Provider 与 Mock 请求：普通玩家回复的 `ILLMProviderRequest` 含 NPC 显示名、职业、本次玩家文本（自由输入、快捷短语或为空的无玩家补话）、可空 `QuickOptionHint`、尝试号、通用修复反馈、可选公开赴约地点，以及只读 `DialogueContext`。`DialogueContext` 仅带当前对象角色卡、本人→当前对象的 A/语气档、实际上班、疲劳档和命中时的受控原因；不含混合历史、记忆、矩阵、第三人、Needs 原值或位置。真实原文、原始异常与完整提示不进入历史或日志。`intent`（continue/leave）由模型响应决定；Mock 离线确定性，支持当次意愿拒绝、离开、四变体、补话及测试注入故障、延迟和脚本耗尽，来源类型为 Mock。
- 调度参数与终态：默认并发上限 2、排队上限 8、自接受起算真实时间，Mock 默认 5 秒，真实模式 `HEARTHVALE_LLM_TIMEOUT_SECONDS` 默认 30 秒（整数 1–300）。排队、传输、读取、回退及最多一次修复共用截止点。auto 有双候选时 DeepSeek 子时限为出队余量一半，只有外层或传输失败时保留修复机会，内层非法则由 Ollama 执行唯一修复。最多两轮、三次 HTTP，总超时和外部取消禁止继续；FIFO，超时/取消/Provider 完成竞争时首个终态获胜。Provider 在线程池执行，后台只写线程安全完成队列；所有者线程每帧最多排空 4 条，稳定帧不调用 Provider、不格式化。Dispose 幂等并丢弃迟到结果；不协作取消的 Provider 在 Task 真正退出前保留并发槽。
- 响应校验与修复：普通对话为严格平面 JSON `{text,intent("continue"|"leave")}`，仅启用赴约的玩家自由文本可额外带 `request` 或互斥的布尔 `requestDeclined:true`，赴约候选仍受限（见 §7.5）。原始上限 4,096 字符；先拒绝原台词控制/换行，再清理一个匹配当前 NPC 名的 ASCII/全角冒号前缀并以 `StringInfo` 校验 1–300 元素、一至三句（第四句拒绝不截断，连续标点算一个边界）。整条共用一个意图、一项历史、一次计分和一个回合。保留拒绝括号、星号动作与同 NPC 最近 3 条成功台词的规范化完全重复；仅解析/校验失败触发一次修复，最终失败显示可见系统失败，不发布非法台词、不伪装正常回复、不使用固定兜底。评估使用独立契约，见下文。
- 历史与过期隔离：每 NPC 独立混合内存历史最多 128 条，记录说话者、文本、意图、来源（快捷短语/自由输入/游戏外回复）、权威世界时间快照与失败原因；主面板保留最近 3 个显示位置 + “… 更早 N 条”，独立历史面板显示完整内存历史，不持久化、不参与 Needs/Utility/日程/导航。普通回复、补话、修复和回退都不读取其他历史；唯一例外是真实会话结束后的独立评估，只读取本会话封存并按规则筛选裁剪的最近至多 12 条，详见下文。请求携带运行实例、会话 ID、NpcId、修订号、请求 ID 与评估令牌；完成只在所有者线程匹配当前 pending 或评估终态时提交，切 NPC、新会话、过期、重绑、卸载与重复完成不串写、不重记。
- Unity 主线程接线：`NpcDialoguePanelController` 是提交与展示适配器，`OnEnable` 负责初始“暂无对话记录”与按钮 `interactable`，`NpcRosterView` 不写历史或控制按钮；`RuntimeScenePolicy` 仅批准 `Village/DebugCanvas/NpcRosterPanel` 精确路径并窄豁免 TMP 运行时 `DontSave` 辅助对象。`DialoguePlayerInputValidator` 做 Trim/非空/≤100 文本元素/拒绝控制字符；观察/过渡/控制不可用原因经输入框 placeholder 显示，禁用暂存、恢复还原。`leave` 结束当前会话并释放绑定，生产场景由 `NpcSimulationCoordinator` 唯一拥有账本、会话代次、评估令牌与共享运行时；面板无 Coordinator 时才为测试自持独立运行时，不建第二份正式账本。LLM 调度、HTTP、解析与评估只产候选或诊断，世界、导航、Needs 与账本写入由游戏规则在所有者线程提交。
- NPC↔NPC 社交对话（`phase3-npc-social-conversation`，2026-12-31 归档；窗口 19 完成后续修订）：`NpcSimulationCoordinator` 拥有单一共享 `DialogueRuntime` 与纯 C# `NpcSocialConversationDirector`，非暂停权威帧在导航 tick 后推进。普通配对低频（5 模拟秒/抵达事件）且至少一方 `CurrentNeeds.Social ≤70`，在当前 XZ ≤4 米的 Doing 非休息 NPC 中按最近距离与 `NpcId` 平局选择；邀请原地等 10 模拟秒，接受后双方 hold，1.5 模拟秒/轮交替。每轮先按说话者→对象好感与当前疲劳掷意愿骰，可提前 `leave`，同时保留第 5 轮默认告别、可注入提前告别、上限 6 轮与 20 模拟秒硬截止。任何 Active 结束含失败立即释放双方 hold 并冷却 5 模拟秒；只有双方均成功发言且正常轮数/时长上限或有效 `leave` 的正常完成，才按无序对双向各 +1，同对 60 秒限奖且换向不绕过。明确拒绝含复检冷却仅发起者→受邀者 −1，超时零分。历史契约保留 `OtherNpc`/`NpcConversation`/双向镜像与最近三条去重，128 上限、NPC 间隔离、仅内存；NPC 台词始终离线同步 Mock，不向真实 Provider 外发。
- 摸鱼与加权找人（窗口 19 修订）：`Hearthvale.Agents.NpcSlackSchedule` 按稳定散列错相，五人的机会周期 115–125、相位 10/32/54/76/98，唯一在真实 `Work/Doing` 且持本工作锚点、无冲突时按 `clamp(F/200,5%,50%)` 消费，暂停冻结、跨界去重、不积攒。独立 `Slacking` 子状态（35% 分支）原地休息 30 模拟秒，保持 Work/Doing 与占用、沿用工作期需求速率、不额外加减疲劳。聊天分支（`u<0.65`）只调用一次纯 C# `talk()`：候选不限距离，排除自己、休息/离岗、睡眠、忙碌、冷却、赴约、玩家绑定/pending 与不合资格者，以 `ln(max(1,A))` 权重取唯一对象，全零等概率、空集 null，可注入随机数，Coordinator 不能二次改选。近距 ≤4 米立即邀请，否则复用窗口 18 的导航所有权、revision、中断/释放/恢复机制走向目标当前驻留点，上限 90 模拟秒，抵达按当前 XZ ≤4 米再发邀，不预留目标、不逐帧寻路、不传送、不伪造抵达。赶路失败、目标变忙/休息/被占用/冷却/消失或卸载则放弃回岗，玩家成功提交或赴约受理立即让路。边界/休息/下班先于既有社交与玩家对话，其后按窗口 18 裁决赴约，最后才是摸鱼。
- 有向账本与独立评估（`phase3-npc-persona-affinity`）：纯 C# 账本位于 `Hearthvale.Agents`，保存五名 NPC 的 25 个有向整数（NPC→玩家及 NPC→NPC）、初值定稿矩阵、按事件去重的规则变化、会话 ±6/每权威日 ±15/值域 0–100 裁剪、意愿骰与审计；无 UnityEngine、无持久化，重载恢复定稿。真实玩家会话结束且存在有效外部回复时，Coordinator 用封存令牌提交一次独立评估；它不占玩家 pending、不重试、不回退、不调用 Mock、不影响已结算规则。输入仅本会话最近至多 12 条裁剪成功的玩家/NPC 文本（分别 ≤100/≤300 元素），排除 System、NPC 间镜像、失败/取消、其他 NPC 与旧会话；模型只回 `delta` 整数 −2..+2 和 `reason` 1–40 元素，游戏校验后再受 ±2 与净额边界约束。原始评估文本、请求与原因不进入日志、玩家历史、提示或 UI；非法/超时/取消只记安全分类，规则分保留。审计按 `from/to/source(Rule|LLM)/实际 delta/reason/权威时间/event ID` 留存，仅开发调试只读可见，玩家通过语气感知。

### 7.5 玩家赴约请求的执行边界

- 普通对话及 NPC↔NPC 仍用双字段；多句为一至三句的单个 `text`。仅启用赴约的玩家自由文本可额外返回互斥的 `request` 或 `requestDeclined:true`，提示只增加候选格式与允许的公开地点键、称呼及婉拒说明。独立评估只接受 `{"delta":整数−2..2,"reason":1–40元素}`，不含台词或动作。LLM 不决定时长，不下发 NPC 导航或世界命令，也不能直接写账本。
- 两阶段受理：`Hearthvale.LLM` 后台校验结构与允许键，非法候选整条进入至多一次修复；`DialogueRuntime` 在所有者线程核对完成项，发布台词前由场景 Coordinator 校验原绑定、例程状态、单条容量和路径。只有受理才发布候选台词；游戏拒绝只记录中性 System 原因。
- `Hearthvale.Agents` 拥有纯 C# 地点目录、赴约状态机、人设卡、有向好感账本、意愿骰、摸鱼时间表与 `talk()`；LLM 只处理语言与评估候选。Presentation 的 `NpcSimulationCoordinator` 持有并排空共享对话运行时（暂停或面板禁用也排空），桥接状态机、现有导航、例程与账本；无 Coordinator 的独立面板仅保留测试用自持运行时与排空，不拥有正式第二份账本。Waiting 连续 5 模拟秒无玩家轮次 pending（含补话）且无 NPC↔NPC 邀请或活跃才出发，单纯面板绑定不影响计时。Travelling 最多 90 模拟秒，同命令确认抵达后进入 Dwelling 停留 30 模拟秒后恢复当前例程。三段均消费权威模拟帧，不走墙钟；Provider 调度截止点仍是独立真实时间预算。玩家成功提交在下一导航步前取消已受理赴约，补话与评估不新建、取消或奖励赴约。
- 接受、拒绝、完成、取消、失败用现有隔离的每 NPC 内存历史 System 记录呈现，不新增控件或持久化。导航清理只处理请求拥有的 revision。详见[正式规格](../openspec/specs/npc-request-execution/spec.md)。

## 8. 认知系统

### 8.1 数据模型概念

认知记录至少包含：

- 唯一 ID；
- SaveId 与 NpcId；
- 类型：知识、情景记忆、语义记忆、会话、反思、信念等；
- 文本或结构化内容；
- 来源与证据引用；
- 世界时间戳和记录时间；
- 重要性；
- 可见性/访问范围；
- 可选 Embedding、模型标识和维度。

### 8.2 隔离

- 所有私人认知查询必须显式携带 SaveId 与 NpcId。
- 公共知识、NPC 私人知识、玩家交互记录和调试信息使用不同访问策略。
- 同一来源的重复转述保留传播链，但不得按独立证据重复加权。
- UI 调试器可读取内部状态，但该访问不能污染 NPC 可见知识。

### 8.3 检索

检索评分综合：

- 时近性；
- 重要性；
- 与当前情境的语义相关性；
- 可选类型/对象/关系过滤。

结果通过 Top-K 和 Token 预算裁剪。完整历史可持久化，但上下文构建只发送必要内容。

### 8.4 反思与关系

- 反思由事件或低频周期触发，并作为有来源的新记忆保存，不能覆盖原始证据。
- 主观信念与权威世界事实分离。
- 关系变化需要来源、时间和可审计原因。
- 对外来信息保留来源链，支持重复传闻识别。
- 当前已落地的场景内关系是 `Hearthvale.Agents` 的只读/有界有向账本，与长期反思、语义记忆和持久化分开；每次变化有 Rule/LLM 来源、时间、双方、实变与受控 reason。没有 SQLite、跨场景恢复或长期认知写入，不把内存好感说成已完成长期关系系统。

## 9. 持久化

### 9.1 存储策略

- 计划使用统一 SQLite 数据库，通过 SaveId、NpcId 和访问权限逻辑隔离。
- 运行时数据库与存档放在 `Application.persistentDataPath` 下的受控目录，不放入 `Assets/`。
- Git 必须忽略运行时数据库、WAL/SHM 文件和存档。
- 核心持久化接口保持纯 C#，具体 SQLite 实现属于 Infrastructure。

### 9.2 数据范围

计划持久化：

- 世界时间、地点和资源状态；
- NPC 位置、需求、目标、计划和关系；
- 玩家状态、交易和委托；
- 历史会话、知识、记忆、反思和信念；
- 事件与证据引用；
- Schema 版本和迁移信息。

### 9.3 一致性

- 保存应在一致快照或事务边界内完成。
- 加载必须校验 Schema 版本、必要引用和数据完整性。
- 数据库异常不得静默替换为空存档。
- 保存/加载需要异步执行并支持取消与进度/错误反馈。
- 首个纵向里程碑只实现证明“交互 -> 行为 -> 记忆 -> 重载恢复”所需的最小持久化切片；完整迁移、压缩和全系统存档属于 Phase 7。

## 10. Unity 集成

- `MonoBehaviour` 作为输入、生命周期、场景对象和 UI 的适配器，不承载核心模拟规则。
- Presentation 通过命令和查询接口调用游戏核心。
- ScriptableObject 用于静态配置和编辑器资产，不保存可变权威运行时状态。
- URP 与 Input System 已由工程基础 Change 配置；玩家 Gameplay Input Map 已由 player-controller Change 接入。AI Navigation、NavMesh、后续 NPC 输入、UGUI 与 TextMeshPro 的其他功能仍在对应 Change 中逐项完成。
- Village 美术与布局保留作者完整场景，项目自有区域、Spawn、17 个锚点、静态碰撞代理与安全边界通过 Unity Editor API 在正式场景中维护。旧 `Build Art Village` 在检测到 `Village/AuthorLayout/Visual/FullScene` 后、执行任何写入前失败关闭，并有场景签名、磁盘 SHA-256、Runtime 引用和灯光实例保持不变测试；不得通过旧生成器重建或覆盖 replacement scene。
- 所有 Unity `.meta` 文件和 GUID 必须保留；资源移动通过 Unity Editor 或可验证流程完成。
- 运行时禁止在后台线程访问 Unity 对象、UI 组件或不可线程安全的引擎 API。

### 10.1 World Runtime 长期边界

- `WorldClock` 是唯一权威游戏时间来源，使用单一 `double` 总游戏秒与 Kahan 补偿累计；Day、Hour、Minute、Second 和分数秒均由该总秒数派生，不得建立第二份可变时间。
- 正常 Village 场景仅由一个 `WorldBootstrap` 推进时间，且只使用 Unity unscaled real time。普通消费者和 UI 只能读取不可变快照，或通过受控命令修改暂停与允许倍率。
- 时间边界由单调分钟索引检测，不使用浮点 epsilon；Minute、Hour、Day 事件各自携带边界时刻的不可变快照，共享边界顺序固定为 Minute -> Hour -> Day。
- 时间推进先提交一次最终权威状态，再逐事件发布。发布失败不回滚、不重放；所有生成边界各尝试一次后聚合报告错误。
- EventBus 为实例所有、主线程、同步、强类型、depth-first 重入分发；发布使用不可变订阅快照，订阅和所有者均有确定释放时机，监听器异常必须可见且不得阻断其余监听器。
- 运行时程序集依赖固定为 `Presentation -> World -> Core`：Core 不引用 Unity，World 不引用 Presentation，运行时不反向引用 Editor。Debug UI 通过显式生命周期握手绑定 World Runtime，不依赖不确定的 Unity 消息顺序。
- 当前受支持范围是单个独立 Village 场景及其卸载/重载；不把该限制扩展为通用多场景框架。昼夜表现只能采样权威快照或隔离的预览时间，不得维护独立时钟或创建额外全局面光源。
- 主方向光的方向由场景基线固定，`WorldTimeConfig` 的全部样本必须共享该方向；运行与 Preview 只可调整主光颜色、强度、Trilight 环境色与批准局部灯。白天环境天空色呈暖橙黄，午夜呈深蓝并保留最低可见度。调试倍率固定为 `1x/2x/4x/10x`。编辑态保存关闭全屏雾；Runtime 开始表现后使用 `0.001` 密度的环境色雾，并在 Shutdown 恢复 Fog Mode、Color、Density 与其余 RenderSettings 基线。NightFill 始终启用且不投影，Bonfire/Lantern 仅通过正式 NightSockets 定位。
### 10.2 Player Controller 长期边界

- 正式玩家为 `Village/Player` 单一 Prefab 实例，`CharacterController` 是水平位移与碰撞权威；不得用 Transform 直接推进玩家或添加 Rigidbody 竞争位移。
- WorldRuntimeSession 统一将日历增量除以日历压缩率，提供实体模拟秒，玩家只消费该步长。Player 根保持单位缩放；模型缩放、朝向和脚底偏移只在 `Visual` 子层维护。当前源模型原始高度约 `3.39 m`，Visual 使用 `0.53` 缩放，Prefab 实测高度 `1.797187 m`、Bounds 最小 Y `0.000034 m`。
- 玩家采用 Generic Avatar；Idle/Walk/Run 使用项目自有循环 clip 和 1D Speed Blend Tree。Animator Apply Root Motion 关闭，动画 Speed 来自 CharacterController 实际水平位移而非输入意图。
- `PlayerInputReader` 独占 Gameplay Map（Move/Sprint），`CameraInputReader` 独占 ObserverCamera 与 ModeControl Map；两者使用各自运行时实例化的 Input Action Asset。控制启用、禁用、按住键恢复、失焦、文本焦点和场景卸载必须通过 Reader/Controller 生命周期对称处理，不保留旧方向、sprint、旋转、缩放或重复回调用。
- 玩家帧级 movement、gravity、turning、collision advancement 与 Animator playback 从 WorldClock 的暂停状态和 `1x/2x/4x/10x` 倍率派生。暂停冻结玩家，倍率同步缩放玩家和动画；全局 `Time.timeScale` 不被改写。Motor 对放大 delta 使用有上限子步以避免穿透。
- 自动接近模式：`PlayerController` 在 `Input | Approach` 内部模式间切换，接近仍由 `PlayerController`/`PlayerMotor` 唯一驱动 `CharacterController`，不写 Transform、不传送；目标速度为 `PlayerMovementConfig.SprintSpeed`（4.8 m/s），状态机 `DialogueApproachStateMachine` 纯 C#、`ApproachDockingMath`/`ApproachDockingPlanner` 负责停靠点与折线前瞻；越过拐角平面即推进、约 1.2 m 前瞻转向、停滞按窗口内剩余折线净进展判定 `Blocked`，目标移动最多重算一次；手动输入/切观察/切选中/新请求取消并恢复输入权威，暂停中手动输入取消且不移动；接近开始需先观察一帧未抑制零意图帧才武装（输入框聚焦抑制不武装）。`PlayerInputReader` 在文本焦点时抑制 Gameplay 输入并对外暴露 `IsSuppressed`。
- 正式相机由 `phase1-camera-system` 接管 `Village/Camera/VillageCamera`，仅使用 Unity 原生 Camera 与项目自有轻量逻辑，不引入 Cinemachine。`CameraSystemController` 统一协调 Resident/Observer 模式、Player `SetControlEnabled` 与输入权限；`CameraRigController` 在 LateUpdate 使用 `Time.unscaledDeltaTime` 驱动跟随、观察和过渡。
### 10.3 Camera System 长期边界

- 正式 Village 只保留一个实际渲染 Camera、一个 AudioListener、一个 EventSystem、一个 WorldBootstrap 和一个 Player。`TemporaryPlayerFollowCamera` 已退役，不得恢复为第二 Camera 驱动者。
- Resident 使用固定 yaw/pitch、平滑跟随和目标高度；玩家移动继续使用 Camera 水平基。球体投射优先选择最近批准障碍，安全距离优先于配置的最小跟随距离，缓冲饱和或初始重叠时回到最后安全位姿。
- Observer 使用独立 Pivot，支持 WASD 平面移动、Shift 加速、右键鼠标旋转、滚轮缩放及正式地图边界/俯仰/距离限制。总览距离必须覆盖整个当前 Village。
- Observer 碰撞响应（2026-12-30，`phase3-camera-occlusion-pass-through`）：建筑、树、道具、大障碍与桥对相机可穿透、不再越顶抬升；仅 Ground/Cliffs/地图边界约束，切向滑动后无安全解则保持最后安全位姿。`observerCollisionLiftMaxHeight`/`observerCollisionLiftSmoothTime` 保留校验但钝化（`CurrentObserverLift` 恒 0）。对焦仅按地图边界 clamp + 地面高度生成位姿，不因建筑抬升或失败。
- 模式切换由单一 `RequestToggle()` 入口接收 V/UI 按钮请求，过渡中不排队重复请求。过渡逐帧做路径碰撞检查，受阻挡时在 hard limit 内安全中止，不允许无限卡住或为满足时长强制穿模。
- 相机模式切换不得主动暂停、恢复、重置或修改 WorldClock。切换保留下暂停与倍率状态；运行中的权威日历继续推进，暂停时保持不变。Camera 操作和过渡只消费客户端 unscaled frame time，不修改全局 `Time.timeScale`。
- 遮挡虚化（`phase3-camera-occlusion-pass-through`）：所有相机模式（Resident/Observer/过渡）每帧对玩家与全部 5 名 NPC 从头部/躯干向相机探射线，命中建筑、树、道具、大障碍、桥代理则淡出可视 Renderer；多角色共享遮挡取并集只淡一次、角色自身 Renderer 不淡、离屏/相机后方不触发；所有 shared materials、RenderQueue、ShadowCastingMode、alpha/keywords 必须在遮挡解除、禁用和场景卸载时恢复，第三方源材质不得修改。
- RuntimeScenePolicy 只允许 CameraSystemController、CameraInputReader 位于 `Village/Camera`，CameraRigController、CameraOcclusionFade 位于 `Village/Camera/VillageCamera`，RuntimeModeUI 位于 `Village/DebugCanvas/ModePanel`；额外 Camera 驱动、临时跟随或任意 MonoBehaviour 不得整体豁免。

- RuntimeScenePolicy 只按精确路径允许 World Runtime、Debug UI、Player 角色职责和临时相机适配；Player 子树、任意 Animator、额外玩家或相机输入/缩放/模式逻辑均不得整体豁免。
### 10.4 NPC Runtime & Navigation 长期边界

- 导航权威：`NpcNavigationRuntime` 使用 `NavMesh.CalculatePath` + `NpcMotor` 内的 `CharacterController.Move` 作为唯一位置/碰撞写入者；禁止直接用 Transform 跑路径、传送、Warp 或吸附到 NavMesh；不引入 `NavMeshAgent`，不做自研 A*、ORCA/RVO、复杂 steering 或动态 NavMesh。
- 地点与锚点：`LocationId` 表示业务地点（family/tavern/smithy/market/residences/woodland），`AnchorId` 表示实际室外导航目标 Transform；21 锚点仅为 Transform-only（含 `anchor.tavern.keeper_post`、`anchor.tavern.keeper_door`），建筑内部/屋顶/水域/悬崖/地图外不得成为导航目标；建筑 Collider 保留，不新增 NavMeshLink/室内/门/场景传送。后续回家/睡眠采用抽象室内状态（先真实抵达住宅入口，再隐藏表现并停止导航/实体碰撞，保留身份/运行时状态/模拟生命周期；离开时从安全入口恢复）——该状态**不在本 Change 实现**。
- 路径安全（本地校验 + 有界恢复）：`TryEvaluateStanding` 做 `NavMesh.SamplePosition`（0.30 m，Walkable Mask 1；水平 ≤0.15 m，高度 ≤0.20 m）+ 对 `Village/Environment/Collision/{Ground,Paths,Bridges}` 的真实向下承载探针（坡度 ≤45.5°，与 NavMesh 高差 ≤0.20 m）；石桥 3 cm 台阶等允许在 0.08 m 环向探针找到坡度合法且高差 ≤ stepOffset(0.30 m) 的承载面时按可攀爬台阶接受，否则失败。逐角点跟随：角点容差 0.05 m、单子步 ≤0.05 s（≤0.105 m）且不越过当前角点；整段用 0.20 m 间隔采样 + 水平 ≤0.15 m 防止切角；`CharacterController.Move` 后复核真实位置与“沿路径剩余距离有效减少”的进展（阈值 max(0.005 m, requested*0.1)，停滞窗 1.0 s，碰撞滑动不计进展）。异常即停止；当前位置仍合法时最多自动重算一次，否则 `Failed` 并给出 `OriginOffNavMesh/TargetOffNavMesh/InvalidStandingSurface/PathDeviation/NavMeshBlocked/BlockedByPlayer/BlockedByObstacle/Stuck` 等明确原因；不无限重试。
- 模拟时间：`NpcSimulationCoordinator`（ExecutionOrder 110，位于 `WorldBootstrap` 之后）每实体每帧最多消费一次 `(WorldRuntimeSession, SimulationFrameIndex)`；`WorldBootstrap.Update` 以 `Time.unscaledDeltaTime` 驱动 `WorldRuntimeSession.Advance`，`LastSimulationDeltaSeconds = 日历增量 / 60`；NPC 单帧上限 5.0 模拟秒、最大子步 0.05 s、速度 2.1 m/s；超限/非法 delta 在第一个导航子步前 fail-fast（不积压/不补偿/不传送）；Paused 冻结且非错误；1x/2x/4x/10x 只按权威模拟时间推进；组件禁用重启用、session 重建/失效、NavMesh 失效/恢复时停止消费旧状态并重新绑定。不得改动 `WorldClock`/`WorldRuntimeSession`/`PlayerController`/Camera 核心契约。
- 需求与 Utility 活动：米拉的日常行为由疲劳/社交双需求、Utility 评分与轻量活动状态机驱动（决策位于 `Hearthvale.Agents` 纯 C# 层，`noEngineReferences`）。四类活动 Work/TavernSocial/HomeRest/LeaveRest 使用配置时段、锚点候选与 `Utility = base + fatigue·w_f + social·w_s` 评分；固定 tie-break 顺序 Work→TavernSocial→HomeRest→LeaveRest；决策点仅限整点边界、活动自然结束或阈值/中断触发。`NpcActivityStateMachine`（Arrived/GoTo/Doing/Blocked/Interrupted）管理执行；`AnchorOccupancy` 为纯内存互斥占用（重复 claim 失败、非 owner 释放失败、释放/取消/失败/切换路径均释放）；TavernSocial 声明 `approachAnchorId=anchor.tavern.entrance` 两腿导航（座位在实际抵达时先到先得，不预占；`anchor.tavern.entrance` 为共享大厅不登记 owner，满座回退单腿直达入口；详见下文 phase2-npc-roster-behavior 条目）。`NpcRoutineDriver` 升级为需求/活动驱动，`NpcSimulationCoordinator` 拥有并重置共享占用实例；Blocked 每个决策点最多一次重提；调试 override 通过导航 `Revision`/目标失配检测。暂停冻结需求/移动，10x 长帧 `SimulationDeltaExceeded` 不吞掉不重试。NEEDS/ACTIVITY 调试行只读显示（含 VIA approach 锚点），不提供需求/活动命令按钮。
- 导航鲁棒性（D11/D12）：停滞判定帧率无关——1.0 模拟秒窗口累计 `effectiveProgress / requestedDistance`，ratio < 0.1 才判 Stuck，转向帧与零请求帧不计入窗口；窗口在新命令/重算/取消/重试/Shutdown/失败时清零（每命令保留一次自动重算预算）。段预检从 NPC 实际 NavMesh 位置在当前路径段（`c_{i-1}→c_i`，`_cornerIndex>0`）上的正交投影起算（clamp t∈[0,1]），保持 0.20 m 采样、2.0 m `NavMesh.SamplePosition`、0.15 m 水平容差与 `TryEvaluateStanding(transform.position)` 不变；`_cornerIndex==0` 保持原行为。修复高帧率 1x Stuck 误报与 `seating_01→house_entrance` 7 拐角 `NavMeshBlocked` 误报，其余导航安全契约（19 锚点、双桥、玩家阻挡、10x 长帧）不变。- 动画：Animator `updateMode=Normal`、`cullingMode=AlwaysAnimate`、`applyRootMotion=false`；Moving 的 `Speed` 来自实际水平位移/已消费模拟秒，playback 由 `consumedSimulationSeconds / unscaledFrameSeconds` 得出；Idle/Arrived/Blocked/Cancelled 等停止移动状态 Speed 归零并正常播放 Idle（不冻结行走姿态）；世界暂停冻结 playback 保持姿态、恢复不补播；超限/初始化失败清移动动画。
- 本地 NavMesh：项目自有碰撞代理烘焙（Walkable: Ground/Paths/Bridges；Blockers: Trees/LargeObstacles/Cliffs/Water/SafetyBoundary/5 个 Landmark Collision；ModifierBox: Buildings + water/water-bed → Not Walkable）；生成数据在 `Assets/_Project/Navigation/`（Git ignored），场景不序列化 navMeshData，运行时经 Resources 加载；Editor 烘焙命令 + 来源/几何指纹 + Validator（21 锚点 Complete、双桥各自双向、禁止区/作者 Collider 状态）+ 构建前缺失/过期检查；重建流程见 `docs/evidence/phase2-npc-runtime-navigation/LOCAL_NAVIGATION_REBUILD.md`。
- 五名 NPC 名册（phase2-village-npc-roster，历史）：该 Change 曾将四名新 NPC 作为 `NpcStaticResident` 静态居民；此实现已被 `phase2-npc-roster-behavior` 取代（五人升级为完整 agent，`NpcStaticResident` 删除）。仍保留的长期约定：21 锚点（含 `anchor.tavern.keeper_post`/`anchor.tavern.keeper_door`）、中文 `NpcRosterView`（Noto Sans SC、5 张 512×512 头像、旧 `NpcNavigationPanel` CanvasGroup 隐藏；当时保留的禁用对话占位/空历史已由 D-033 的 `Hearthvale.LLM` Mock 对话取代）、`RuntimeScenePolicy` 精确路径集合，以及观察模式一次性对焦（`CameraSystemController.TryRequestObserverFocus`，只对焦一次不跟随，Resident 点击仅展开详情，过渡期间忽略）。
- 五名完整 NPC 行为（phase2-npc-roster-behavior，2026-12-28 已归档）：正式 Village 恰有 5 名完整 agent（`Village/Npcs` 顺序：米拉、布兰、塞拉、欧文、托马斯），每人独立 `NpcRoutineConfigAsset`，共享 `NpcSimulationCoordinator` 与 `AnchorOccupancy`；`NpcStaticResident` 及其引用已删除。欧文 Work `16:00–02:30`/`anchor.tavern.keeper_post`、HomeRest `02:30–16:00`/`anchor.tavern.keeper_door`、`TavernSocial.enabled=false`；其余 4 人按 D2 表（家锚点 `farm.house_entrance`/`residence.east_a`/`east_b`/`east_c`/`tavern.keeper_door` 互不重复）。酒馆两座（`seating_01`/`seating_02`）在实际抵达时 `TryAcquire`，出发不预占；`anchor.tavern.entrance` 为共享大厅不登记 owner；目标在座位被占/释放/路线类失败时实时刷新，安全类失败（`SimulationDeltaExceeded` 等）保持 Blocked 不重发；无队列/预约/容量配置。导航运行时对正式 Routine 命令启用共享到达圈（`SharedArrivalRadiusMeters = 2.50 m`）与有界 NPC 绕行（每命令最多 3 次、同一 blocker 不连续重复；候选点须通过 `TryEvaluateStanding` 与三段 `TryCheckSegment`；只绕其他活跃 `NpcRuntimeAgent`，不绕过 Player/建筑/水域，不关 Collider、不写 Transform、不传送、不改锚点/NavMesh）；调试与 21 锚点路线不启用。锚点净空统一为 1 m 站立净空（Entrance/InteractionPoint 不要求 2 m，WorkPoint 保留 2 m 障碍净空），建筑使用人工复核 BoxCollider 代理（AuthorLayout 1173 Collider 保持禁用）；4 名新 NPC 各自 Idle/Walk/Run Locomotion Blend Tree。`NpcRosterView` 5 条目统一读真实 `NpcRoutineDriver` NEEDS/ACTIVITY，保留头像/中文/观察对焦，旧面板隐藏；当时对话占位/空历史随后由 D-033 取代；`NpcDefinitionAsset.InitialFatigue/InitialSocial` 保留但不再驱动面板。
- 该 phase2 Change 的明确非范围：Behavior Tree、LLM、通用动态避障、对话、经济、记忆、持久化、回家/睡眠/抽象室内状态、室内场景/美术/门/传送、好感度、委托；其中离线 Mock 对话已由后续 D-033 Change 单独实现。Needs 已实现疲劳/社交双需求（不持久化）。
- NPC 人设、意愿、好感与摸鱼社交（`phase3-npc-persona-affinity`，2027-01-02 验收归档）：五角色卡为旧卡兼容的不可变数据，定稿矩阵覆盖公式差异，所有关系、意愿、补话/再找额度、规则结算、评估审计、Slacking 时间表与 `talk()` 位于 `Hearthvale.Agents` 纯 C# 层；LLM 的提示适配与封存评估只在独立调用中读取当前对象/本会话尾部，不接触账本或世界。Presentation 的 Coordinator 是唯一正式场景所有者，协调普通 4 米最近优先与摸鱼加权找人后走近至 4 米邀请，复用导航 revision 与例程恢复。最终离线回归 EditMode 550/524/0/26、PlayMode 167/166/0/1；Editor MCP 真实 DeepSeek 必测通过，Ollama 3b 冷启动超时、重复校验/评估输出限制作为已知本地模型能力边界记录，`auto` 真实未跑由假 HTTP 覆盖。全部内存状态不持久化，下一窗口的最小记忆与存档仍待独立 Change。

## 11. 依赖与程序集策略

- 所有依赖必须兼容 Unity 2022.3。
- `Packages/manifest.json` 和 `Packages/packages-lock.json` 纳入 Git。
- 新增依赖前需要说明用途、版本、许可证、原生库、平台兼容性和回滚方案。
- URP `14.0.12` 与 Input System `1.14.2` 已由 Phase 1 工程基础 Change 锁定并验证；AI Navigation `1.1.7` 由 `phase2-npc-runtime-navigation` 锁定并验证（Unity Companion License，依赖 `com.unity.modules.ai 1.0.0`，registry 包）；`Packages/packages-lock.json` 中 Newtonsoft.Json 3.2.1 由工具链间接解析，未增设运行时直接依赖。SQLite 留待对应 Change。
- Assembly Definition 按真实模块边界逐步引入，避免循环依赖和空程序集。
- 当前新增 `Hearthvale.LLM` 为 `noEngineReferences` 程序集并仅引用 `Hearthvale.Core`；`Hearthvale.Presentation` 单向引用它承载主线程对话适配，网络与 JSON 使用框架 API，无新增第三方包或持久化依赖。
- 禁止修改 `Assets/ThirdParty/` 中第三方源码；需要补丁时优先隔离适配层并记录原因。

## 12. 安全与隐私

- 本次对话 Key 只在 deepseek / auto 从环境或仓库外本地文件取用。不得记录原始异常、提示、响应、配置值或请求头。错误使用本地分类、状态码和不超过 80 字符的安全摘要，发现凭据回显时拒绝发布。
- 禁止写入源码、ScriptableObject 资产、日志、异常消息或发布包。
- 日志默认记录请求 ID、状态、耗时和错误类别，不记录完整敏感请求头或私人记忆原文。
- 本地配置需提供不含秘密的示例文件时才允许提交示例。
- 发布构建必须具备关闭开发调试或限制敏感信息展示的能力。

## 13. 测试策略

### 13.1 EditMode

优先覆盖纯 C#：

- Utility 评分与目标选择；
- 行为树状态与中断；
- 动作解析、合法性和前置条件；
- 时间推进与事件顺序；
- 记忆评分、过滤、Top-K 和预算；
- 委托状态机和经济规则；
- 存档 DTO、迁移与数据隔离。

### 13.2 PlayMode

- 玩家输入生命周期、摄像机相对方向、walk/sprint 速度、CharacterController 实际位移、代表障碍、动画 actual-speed、WorldClock 暂停/倍率联动和场景重载由 EditMode/PlayMode 分层覆盖。

覆盖引擎集成：

- 场景启动与模块装配；
- 输入、摄像机、UI 和导航；
- 异步结果安全回到主线程；
- 保存、退出、重新加载恢复；
- 场景/Prefab GUID 引用完整性。

### 13.3 契约与故障测试

- LLM/Embedding Provider 使用 Mock 验证成功、超时、取消、限流、非法 JSON 和过期结果。
- SQLite 使用测试目录或内存数据库验证隔离、事务、异常和关闭。
- 不允许以 Mock 成功替代真实集成的验收报告；真实集成未验证时必须明确标注。

## 14. 性能与可观测性

- 不提前虚构帧率、延迟或内存指标。
- 在正式 Village 和代表性 NPC 数量稳定后建立性能基准，再由性能 Change 定义预算；当前没有可引用的 FPS、Draw Call 或 GPU Frame Time 基线。
- Unity Profiler 重点检查 `Update()` 热点、主线程 I/O、GC 分配、导航、UI 重建和异步回调。
- 调试器需展示请求状态、队列长度、超时、目标评分、行为状态、记忆命中和拒绝原因。
- 日志与调试数据需要按 SaveId/NPC ID 关联，但避免泄露私人内容。

## 15. 待决技术问题

- SQLite 在 Unity Windows/编辑器环境的兼容实现与线程模型；
- 多 NPC 规模下的 NavMesh 数据版本/重建流程、存档与迁移策略（本 Change 已确定单 NPC 本地烘焙与运行时 Resources 加载；未涉及存档）；
- LLM/Embedding Provider 的实际端点、模型、维度和上下文预算；
- 强类型 EventBus 的最小实现边界；
- 模拟时间缩放下的行为树与多 NPC 调度一致性（单 NPC 导航模拟时间消费已由本 Change 验证）；
- 存档 Schema、迁移和数据库加密/完整性需求；
- 最低性能基准对应的地图规模、NPC 数量与测试硬件。

