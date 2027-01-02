# Hearthvale AI 开发架构

- 状态：当前实现与后续约束
- 最后更新：2027-01-02

## 1. 当前运行架构

当前 Unity 工程已经形成以下可运行层：

| 层 | Assembly Definition | 当前职责 |
|---|---|---|
| Core | Hearthvale.Core | 权威世界时钟、时间快照、强类型事件总线、订阅生命周期 |
| World | Hearthvale.World | WorldBootstrap、WorldRuntimeSession、DayNightCycle、WorldTimeConfig |
| Agents | Hearthvale.Agents | 纯 C# NPC 身份/StableId、LocationId-AnchorId 注册表、导航状态/失败契约、NpcSimulationPolicy、疲劳/社交需求、Utility 活动选择、`NpcActivityStateMachine`、`AnchorOccupancy`、五角色卡 `NpcPersona`、有向账本 `NpcAffinityLedger`、会话与意愿骰 `PlayerConversation`/`ConversationWillingness`、`NpcSlackSchedule` 的错相摸鱼/加权 `talk()` 选择（`noEngineReferences`，仅依赖 Core） |
| LLM | Hearthvale.LLM | 纯 C# `ILLMProvider`/确定性 `MockLLMProvider`、有界异步调度、提示上下文与角色/好感适配、结构化回复解析及一至三句多句校验（1–300 元素）、一次修复重试、`DialoguePlayerInputValidator`（Trim/非空/≤100 文本元素/拒绝 C0·DEL·C1）、每 NPC 混合内存历史与过期隔离、封存的 `EvaluationTranscript` 及独立 ±2 评估契约、`MockLLMProvider` 按输入与当次意愿快照确定性判 continue/leave 且模板只按解析后意图选择（`noEngineReferences`，项目程序集仅依赖 Core，可选真实 DeepSeek/Ollama Provider） |
| Presentation | Hearthvale.Presentation | 玩家输入、CharacterController 移动、动画、Camera System、NPC 运行时/导航与需求/活动驱动（`NpcRuntimeAgent`/`NpcMotor`/`NpcAnimationDriver`/`NpcNavigationRuntime`/`NpcSimulationCoordinator`/`NpcRoutineDriver`/`NpcNavigationDebugView`/`NpcRosterView`/`NpcDialoguePanelController`/`PlayerApproachController`/`DialogueApproachStateMachine`/`ApproachDockingMath`/`ApproachDockingPlanner`）、World Runtime Debug UI、场景运行策略 |
| Editor | Hearthvale.ProjectFoundation.Editor | 美术导入、场景搭建、空间诊断、NavMesh 本地烘焙/Validator、NPC 安装与证据捕获、构建命令、AI 环境自启动 |
| Tests | EditModeTests、PlayModeTests | 纯规则、场景合同、Prefab/Asset 合同、运行集成和证据捕获测试 |

依赖方向当前为：

    Core <- World
    Core <- Agents
    Core <- LLM
    Core, World, Agents, LLM <- Presentation
    Core, World, Agents, Presentation <- Editor
    Core, World, Agents, LLM, Presentation, Editor <- Tests

Core 不依赖 UnityEngine。World 只引用 Core 与 Unity 核心模块。Presentation 负责消费权威时间与事件，不拥有第二份可变世界时钟。`Hearthvale.Agents` 与 `Hearthvale.LLM` 不引用 UnityEngine。Agents 只承载 NPC 身份、地点注册、导航/模拟契约、日常作息决策及赴约状态机；LLM 只承载 Provider 抽象、Mock、DeepSeek/Ollama 兼容客户端、异步调度、响应契约与内存对话历史，不承载 MonoBehaviour。

## 2. 当前场景和运行所有权

正式场景为 Assets/_Project/Scenes/Village.unity，Build Settings 索引 0。

Village 根下当前关键子树：

- Lighting：批准的主光与局部灯基线。
- Camera/VillageCamera：唯一主摄像机与 AudioListener。
- WorldRuntime：唯一 WorldBootstrap 与 DayNightCycle。
- DebugCanvas：唯一 RuntimeDebugUI。
- EventSystem：Input System UI 输入模块。
- AuthorLayout、Landmarks、Environment、Spawn：作者布局和锚点。
- Player：唯一玩家实例，包含 CharacterController、PlayerInputReader、PlayerMotor、PlayerAnimationDriver、PlayerController、`PlayerApproachController`（只绑 `PlayerController` + `NpcNavigationConfig`，validator 内部 new）和视觉子层。
- Camera：唯一 `CameraSystemController`/`CameraInputReader`/`RuntimeModeUI` 与 `CameraRigController`/`CameraOcclusionFade`；`phase3-camera-occlusion-pass-through` 后，相机（居民弹簧臂、观察移动/旋转/缩放、观察对焦）不再与 Trees/Buildings/Props/LargeObstacles/Bridges 碰撞、可直接穿过，仅 Ground/Cliffs/地图边界与观察枢轴/高度约束做几何限制，观察不再越顶抬升（`observerCollisionLift*` 校验保留但钝化，`CurrentObserverLift` 恒 0）；`CameraOcclusionFade` 在 Resident/Observer/过渡所有模式每帧对玩家与 5 名 NPC 多目标遮挡淡出（经 `NpcSimulationCoordinator.Agents` 取 Transform），共享遮挡取并集、角色自身渲染器不淡、材质恢复无泄漏。
- Navigation：唯一 `LocationRegistryScene`、`NavMeshSurface`（`agentTypeID=0`，`buildHeightMesh=true`，场景 `navMeshData=null`）与 `VillageNavMeshLoader`；运行时从 `Resources/Navigation/VillageNavMesh` 加载本地生成 NavMeshData（`Assets/_Project/Navigation/` 在 Git ignored，重建见 `docs/evidence/phase2-npc-runtime-navigation/LOCAL_NAVIGATION_REBUILD.md`）。
- Npcs：唯一 `NpcSimulationCoordinator` 与 5 名完整 `NpcRuntimeAgent`（顺序：`FarmerMira` = `npc.farmer.mira`、`BlacksmithBran`、`MerchantSela`、`TavernKeeperOwen`、`WoodcutterTomas`），每人 `CharacterController` + `NpcMotor` + `NpcAnimationDriver` + `NpcNavigationRuntime` + `NpcRoutineDriver` 与独立 `NpcRoutineConfigAsset`，各自 Idle/Walk/Run Locomotion；`NpcSimulationCoordinator` 拥有共享 `AnchorOccupancy`。`NpcStaticResident` 已删除。`Village/DebugCanvas/NpcRosterPanel` 的 `NpcRosterView` 为玩家可见中文名册（Noto Sans SC，默认可见、"村民"切换），5 条目统一读真实 `NpcRoutineDriver` NEEDS/ACTIVITY；同路径的 `NpcDialoguePanelController` 独占初始空历史、四个固定选项按钮的可交互性与按 NPC 隔离的内存历史读取（共享完成队列由 Coordinator 排空），并新增中文 `TMP_InputField` 自由输入（回车/发送按钮）、四个快捷短语按钮、独立历史面板（`ScrollRect`+`TMP`+关闭按钮，默认隐藏、上限 128 条、主面板保留最近 3 条 + `… 更早 N 条`）与状态行；居民稳定态才可发起对话，超 2.5m（仅 XZ）时经 `PlayerApproachController` 自动接近后提交；`PlayerInputReader` 在文本聚焦/失焦时抑制玩家移动输入，默认使用离线 `MockLLMProvider` 并明确标注 `MOCK`/Provider 来源，可显式配置 DeepSeek、Ollama 或 `auto`；名册把独立 `Slacking` 显示为休息/摸鱼，历史显示 `PROVIDER · 服务名` 或 Mock，结束/冷却时锁定旧会话并提示“对方刚结束交谈，请稍后再聊。”，冷却后同人可重开，玩家界面不显示好感数值；旧 `NpcNavigationPanel` 以 CanvasGroup 隐藏。
- DebugCanvas/NpcNavigationPanel：`NpcNavigationDebugView`（DEBUG COMMAND ONLY 的锚点移动/取消/测试路线、NPC 状态与只读 NEEDS/ACTIVITY 行，含 VIA approach 锚点）；CanvasGroup 默认隐藏，开发者打开后按当前名册选中 NPC 只读显示该村民的 5 个有向好感及选中方向审计（Rule/LLM、实际 delta、受控原因、权威时间、事件 ID），不覆盖既有调试行，玩家常规 UI 不显示好感数值。

World Runtime 提供暂停、恢复和 1x/2x/4x/10x 时间。玩家、相机与 NPC 行为消费 `WorldRuntimeSession` 提供的权威时间和模拟步长，不使用全局 `Time.timeScale` 建立第二时钟。`phase2-npc-runtime-navigation` 已落地 Npc Runtime 与室外导航；`phase2-npc-daily-routine` 已于 2026-12-21 落地确定性日常作息；`phase2-npc-needs-utility` 已于 2026-12-25 将米拉日常行为升级为疲劳/社交双需求 + Utility 活动选择（Work/TavernSocial/HomeRest/LeaveRest，`anchor.tavern.entrance` approach 两腿，`AnchorOccupancy` 满座回退），决策在 `Hearthvale.Agents`（`noEngineReferences`），`NpcRoutineDriver` 调用现有导航命令并管理活动状态机；`phase2-village-npc-roster` 已于 2026-12-26 接入五名 NPC 名册、21 锚点与中文 NPC 面板（旧调试面板已隐藏）；`phase2-npc-roster-behavior` 已于 2026-12-28 将四名新 NPC 升级为完整 agent，5 人共享 `AnchorOccupancy`：酒馆两座先到先得（实际抵达时抢占、不预占）、`anchor.tavern.entrance` 为共享大厅不登记 owner、目标实时刷新；正式 Routine 命令有界绕行其他活跃 NPC（每命令最多 3 次，保持真实碰撞）；欧文 Work `16:00–02:30`/`TavernSocial` 禁用；1m 净空统一与人工复核 BoxCollider 建筑代理；4 名新 NPC 各自 Locomotion 动画。`phase3-llm-provider-dialogue` 实现离线 Mock LLM、确定性异步调度、结构化响应校验、失败/超时/取消可见和每 NPC 内存历史；`phase3-dialogue-input-approach` 已于 2026-12-30 经负责人人工复验通过并归档，提供中文自由输入（`TMP_InputField` + 回车/发送，Intent 由模型按文本判定）、四个快捷短语、独立历史面板（上限 128 条）与 `PlayerApproachController` 自动接近后提交（接近用 `PlayerMovementConfig.SprintSpeed`=4.8 m/s、仅按 XZ 2.5m 判定、居民模式限定、观察模式锁定并显示原因、停滞/超时/不可达可见失败且最多一次重算）。NPC↔NPC 社交对话已由 `phase3-npc-social-conversation`（2026-12-31 人工验收通过并归档）落地：`NpcSimulationCoordinator` 拥有共享 `DialogueRuntime` 并在非暂停真实帧驱动纯 C# `NpcSocialConversationDirector`，`NpcRoutineDriver` 新增最小 `Begin/EndConversationHold`（释放后由既有 `TryAdvanceTo` 补算 Needs），历史契约扩展 `OtherNpc`/`NpcConversation`/`Counterpart`；玩家对话可显式选择真实 Provider，`phase3-real-llm-provider` 已于 2027-01-01 通过人工联调并归档。玩家公开地点赴约已验收归档。`phase3-npc-persona-affinity` 于 2027-01-02 验收通过并归档：五人角色卡与定稿有向账本（`Hearthvale.Agents`）、当前轮角色/好感语气提示、逐轮意愿骰、主动 `leave` 结束并冷却 15 模拟秒、两次 15 秒补话与 15 秒回应期、再找窗 15+60 秒及最多 −4、独立真实评估 ±2 与净额 ±6/±15、只读审计、错相摸鱼 30 秒休息/65% 聊天分支、`ln(max(1,A))` 全村加权找人并沿用导航走近至 4 米邀请、普通 4 米最近优先、NPC 间冷却 5 秒与对奖 60 秒已落地；全部仅场景内存。DeepSeek 真实必测通过，Ollama 3b 冷启动超时、重复同句与评估输出限制作为已知限制，`auto` 真实未跑由假 HTTP 覆盖，独立 Player 未跑真实服务。多人会话模型、长期记忆/RAG、通用委托系统、Behavior Tree、经济与持久化仍未实现。（最后更新：2027-01-02）

## 3. 目标模块架构

后续功能按以下长期边界演进，但只在对应 Change 获批后创建实际程序集和目录：

| 模块 | 职责 | 允许依赖 |
|---|---|---|
| Presentation | UI、表现、输入适配 | Core、Gameplay 查询接口 |
| Gameplay | 权威世界规则、玩家命令、事件执行 | Core |
| Agent Runtime | 感知、需求、Utility AI、Behavior Tree、动作执行编排 | Core、Gameplay、Cognition 接口 |
| Cognition | 私人知识、情景/语义记忆、RAG、反思、信念、关系 | Core、基础设施抽象 |
| Infrastructure | LLM/Embedding Provider、异步调度、SQLite、持久化 | Core 和各层定义的接口 |

LLM 只产生候选意图或计划。所有动作必须经过结构化解析、NPC 身份校验、模式与前置条件校验，再由权威执行器修改世界。

## 4. AI Native 自动化架构

三层工具链：

1. 项目知识层
   - AGENTS.md：强制行为规范。
   - docs/AI/：真实环境、架构、流程、工具链和故障处理。
   - .agents/skills/：按任务渐进加载的 Unity 专用流程。

2. Editor 操作层
   - Codex HTTP MCP 客户端连接到本地 unityMCP 服务。
   - MCP for Unity Editor 包通过 WebSocket 连接 Hearthvale 实例。
   - 支持 Editor 状态、Hierarchy、GameObject、Component、Scene、Prefab、Asset、Console、Play Mode、截图、脚本验证和构建。
   - AiEnvironmentBootstrap.cs 将 HTTP 模式与自动连接写入 EditorPrefs，并在 Editor 加载后启动 Bridge。

3. 命令与证据层
   - scripts/ai/mcp-server.ps1：管理本地 MCP 服务。
   - scripts/ai/unity.ps1：Editor 启动、EditMode/PlayMode 测试和 Windows 构建。
   - scripts/ai/check-repository.ps1：检查缺失 .meta 和敏感文件。
   - scripts/ai/verify-environment.ps1：检查工具链前置条件。
   - docs/evidence/ai-development-environment/：保存验收截图与测试摘要。

本地工具缓存、下载源码、日志和测试结果位于 .ai-tools/，由 Git 忽略。可复现脚本、Skills 和文档进入版本控制。

## 5. 安全与权威边界

- MCP 和 Editor 工具可以修改工程，但必须服从当前用户指令与已批准 OpenSpec Change。
- 场景和 Prefab 变更优先通过 Unity Editor，避免直接编辑 YAML。
- LLM、MCP 或自动化脚本都不得绕过权威游戏规则直接写世界状态。
- API Key、令牌、SQLite 运行时库、存档和私人记忆不得进入 Git、日志或截图证据。
- 异步任务必须支持取消、超时、异常分类和过期结果拒绝。
- 网络和数据库操作不得阻塞 Unity 主线程。

## 6. 当前扩展点

- 后续独立 Change（须人工批准）：Behavior Tree、多 NPC 计划、回家/睡眠抽象室内状态、最小长期记忆与存档/读档、经济/委托、完整长期认知。已实现 5 名完整 agent 的地点注册/室外导航、确定性日常作息、Needs/Utility、名册、人设卡、场景内好感账本、意愿/补话、摸鱼与两条 NPC 社交入口；这些本地规则不代表 Behavior Tree、长期记忆或 SQLite 已实现。
- 玩家对话默认离线。`HEARTHVALE_LLM_PROVIDER` 显式选择 `deepseek`（默认 `deepseek-flash`）、`ollama` 或 `auto`。Ollama 默认 `qwen2.5:3b`。逐项按非空环境变量、用户目录 `llm.local.json`、默认值取值，只有 deepseek / auto 取用 Key。DeepSeek 仅允许 HTTPS 或明确的 localhost/127.0.0.1 HTTP 代理。配置与重启步骤见 README。Ollama 首次加载可能超过默认 30 秒，建议先 `ollama run qwen2.5:3b` 预热或设置 `HEARTHVALE_LLM_TIMEOUT_SECONDS=60`；3b 可能重复同句触发重复校验或做不好结构化评估，完整体验用 DeepSeek 或 `auto`。
- `NpcSimulationCoordinator` 在 Awake 传入 Application.persistentDataPath，后台解析 `DialogueProviderSettings`，主线程在完成后取快照，创建并拥有共享 `DialogueRuntime`、单一账本、会话代次与评估令牌；禁用释放，重新启用复用配置创建新实例。面板无 Coordinator 时才保留测试用独立运行时；正式场景不创建第二份账本或历史。每次玩家成功提交、拒绝、真实赴约完成、补话与正常 NPC 社交均由 Coordinator 把不可变事件交给 `Hearthvale.Agents` 账本结算并写只读审计。
- `LLMDialogueScheduler` 后台执行 HTTP、回退与结构校验，主线程排空并核对运行实例、会话、NPC、修订、请求或评估令牌。真实模式默认 30 秒，Mock 5 秒。普通回复与补话保持最多一次修复、auto 单向回退与三次 HTTP 上限；独立评估不占玩家 pending、不重试、不回退、不调用 Mock、不改变已结算规则，输入仅封存的本会话最近至多 12 条裁剪玩家/NPC 文本（≤100/≤300 元素），只交付受控整数 delta 与本地审计分类。真实评估原文、受控原因和请求不进入玩家历史、后续提示、日志、截图或证据；失败保留规则分。
- 玩家赴约：LLM 只提议结构化公开地点候选；后台先校验结构和允许键，主线程由 Coordinator 在发布候选台词前检查归属、状态和可达性。不受理时只显示中性 System 记录。纯 C# Agents 状态机 `Waiting → Travelling → Dwelling` 消费权威模拟帧（连续空闲 5 秒、行走上限 90 秒、停留 30 秒）；完成或中断后交还例程，结果复用每 NPC 内存历史。共享 runtime 由 Coordinator 排空，暂停及面板禁用时也能结算；独立面板仍自行排空。
- 人设与关系：不可变角色卡与定稿 25 项有向值归 Agents；提示只带当前角色卡与本人→当前对象好感档/工作/疲劳和命中原因，不带矩阵、第三人、公式、随机种子或历史。规则先结算，真实玩家会话结束后才另行封存评估；会话净额 ±6、每 NPC 每权威日对玩家 ±15、独立评估只收整数 −2..+2 的提议并再受实际净额约束，全部按实变审计。玩家通过语气与继续意愿感知关系，数值和审计仅开发区只读可见，全部重载清空。
- 摸鱼与社交：仅实际 Work/Doing 且持有本工作锚点、无冲突的村民按错相周期与 `clamp(F/200,5%,50%)` 获得机会；35% 分支原地 Slacking 30 模拟秒，保持 Work/Doing/占用与工作需求速率；65% 分支经 Coordinator 只调用一次 Agents `talk()`，按 `ln(max(1,A))` 全村不限距离选一目标，再复用既有导航与 revision 走向当前驻留点，上限 90 模拟秒，抵达当前 XZ ≤4 米才邀请。普通入口保持低频、至少一方 Social≤70、当前 XZ ≤4 米最近优先。两入口发邀/复核均4米，NPC 间同步离线 Mock 每轮骰、提前 `leave`、冷却 5 秒、双方正常完成按对 60 秒限奖，单方拒绝只扣发起者。日程/休息/下班优先于既有社交与玩家对话，再按窗口 18 裁决赴约，最后摸鱼；赶路不预留目标、不逐帧寻路、不传送、不伪造抵达，玩家成功提交或赴约受理立即让路并恢复日常。
- Unity 测试运行回调 `OfflineDialogueTestRun` 在加载 Village 前固定离线工厂。赴约、人设/意愿/补话/账本/摸鱼、正式 Village 执行链由离线 EditMode/PlayMode 验证；外部协议走假 handler，不读取本机文件或 Key，退出恢复原工厂。真实服务结果单列于 `docs/evidence/phase3-npc-persona-affinity/7.3.md`：Editor MCP 下 DeepSeek 必测全过；Ollama 3b 冷启动超时、固定告别重复校验和评估 `InvalidOutput` 为已知模型限制；`auto` 真实联调未执行，由既有假 HTTP 回退覆盖；独立 Windows Player 未跑真实服务。
- Cognition：私人认知、记忆检索和证据链。
- Persistence：SQLite、SaveId、NpcId 和重载一致性。
- Debugging：需求、目标、动作、请求、记忆和拒绝原因可视化。

