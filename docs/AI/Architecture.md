# Hearthvale AI 开发架构

- 状态：当前实现与后续约束
- 最后更新：2027-01-02

## 1. 当前运行架构

当前 Unity 工程已经形成以下可运行层：

| 层 | Assembly Definition | 当前职责 |
|---|---|---|
| Core | Hearthvale.Core | 权威世界时钟、时间快照、强类型事件总线、订阅生命周期 |
| World | Hearthvale.World | WorldBootstrap、WorldRuntimeSession、DayNightCycle、WorldTimeConfig |
| Agents | Hearthvale.Agents | 纯 C# NPC 身份/StableId、LocationId-AnchorId 注册表、导航状态/失败契约、NpcSimulationPolicy、疲劳/社交需求、Utility 活动选择、`NpcActivityStateMachine` 与 `AnchorOccupancy`（`noEngineReferences`，仅依赖 Core） |
| LLM | Hearthvale.LLM | 纯 C# `ILLMProvider`/确定性 `MockLLMProvider`、有界异步调度、结构化对话响应解析/校验、一次修复重试、每 NPC 内存对话历史与过期结果隔离、`DialoguePlayerInputValidator`（Trim/非空/≤100 文本元素/拒绝 C0·DEL·C1）与 `SubmitUtterance` 自由输入契约、`MockLLMProvider` 按输入文本（告别词集合，`OrdinalIgnoreCase`）确定性判定 continue/leave 且模板只按解析后意图选择（`noEngineReferences`，项目程序集仅依赖 Core，可选真实玩家对话 Provider） |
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
- Npcs：唯一 `NpcSimulationCoordinator` 与 5 名完整 `NpcRuntimeAgent`（顺序：`FarmerMira` = `npc.farmer.mira`、`BlacksmithBran`、`MerchantSela`、`TavernKeeperOwen`、`WoodcutterTomas`），每人 `CharacterController` + `NpcMotor` + `NpcAnimationDriver` + `NpcNavigationRuntime` + `NpcRoutineDriver` 与独立 `NpcRoutineConfigAsset`，各自 Idle/Walk/Run Locomotion；`NpcSimulationCoordinator` 拥有共享 `AnchorOccupancy`。`NpcStaticResident` 已删除。`Village/DebugCanvas/NpcRosterPanel` 的 `NpcRosterView` 为玩家可见中文名册（Noto Sans SC，默认可见、"村民"切换），5 条目统一读真实 `NpcRoutineDriver` NEEDS/ACTIVITY；同路径的 `NpcDialoguePanelController` 独占初始空历史、四个固定选项按钮的可交互性与按 NPC 隔离的内存历史读取（共享完成队列由 Coordinator 排空），并新增中文 `TMP_InputField` 自由输入（回车/发送按钮）、四个快捷短语按钮、独立历史面板（`ScrollRect`+`TMP`+关闭按钮，默认隐藏、上限 128 条、主面板保留最近 3 条 + `… 更早 N 条`）与状态行；居民稳定态才可发起对话，超 2.5m（仅 XZ）时经 `PlayerApproachController` 自动接近后提交；`PlayerInputReader` 在文本聚焦/失焦时抑制玩家移动输入，默认仅使用离线 `MockLLMProvider` 并明确标注 `MOCK`/Provider 来源；旧 `NpcNavigationPanel` 以 CanvasGroup 隐藏。
- DebugCanvas/NpcNavigationPanel：`NpcNavigationDebugView`（DEBUG COMMAND ONLY 的锚点移动/取消/测试路线、NPC 状态与只读 NEEDS/ACTIVITY 行，含 VIA approach 锚点）。

World Runtime 提供暂停、恢复和 1x/2x/4x/10x 时间。玩家、相机与 NPC 行为消费 `WorldRuntimeSession` 提供的权威时间和模拟步长，不使用全局 `Time.timeScale` 建立第二时钟。`phase2-npc-runtime-navigation` 已落地 Npc Runtime 与室外导航；`phase2-npc-daily-routine` 已于 2026-12-21 落地确定性日常作息；`phase2-npc-needs-utility` 已于 2026-12-25 将米拉日常行为升级为疲劳/社交双需求 + Utility 活动选择（Work/TavernSocial/HomeRest/LeaveRest，`anchor.tavern.entrance` approach 两腿，`AnchorOccupancy` 满座回退），决策在 `Hearthvale.Agents`（`noEngineReferences`），`NpcRoutineDriver` 调用现有导航命令并管理活动状态机；`phase2-village-npc-roster` 已于 2026-12-26 接入五名 NPC 名册、21 锚点与中文 NPC 面板（旧调试面板已隐藏）；`phase2-npc-roster-behavior` 已于 2026-12-28 将四名新 NPC 升级为完整 agent，5 人共享 `AnchorOccupancy`：酒馆两座先到先得（实际抵达时抢占、不预占）、`anchor.tavern.entrance` 为共享大厅不登记 owner、目标实时刷新；正式 Routine 命令有界绕行其他活跃 NPC（每命令最多 3 次，保持真实碰撞）；欧文 Work `16:00–02:30`/`TavernSocial` 禁用；1m 净空统一与人工复核 BoxCollider 建筑代理；4 名新 NPC 各自 Locomotion 动画。`phase3-llm-provider-dialogue` 实现离线 Mock LLM、确定性异步调度、结构化响应校验、失败/超时/取消可见和每 NPC 内存历史；`phase3-dialogue-input-approach` 已于 2026-12-30 经负责人人工复验通过并归档，提供中文自由输入（`TMP_InputField` + 回车/发送，Intent 由模型按文本判定）、四个快捷短语、独立历史面板（上限 128 条）与 `PlayerApproachController` 自动接近后提交（接近用 `PlayerMovementConfig.SprintSpeed`=4.8 m/s、仅按 XZ 2.5m 判定、居民模式限定、观察模式锁定并显示原因、停滞/超时/不可达可见失败且最多一次重算）。NPC↔NPC 社交对话已由 `phase3-npc-social-conversation`（2026-12-31 人工验收通过并归档）落地：`NpcSimulationCoordinator` 拥有共享 `DialogueRuntime` 并在非暂停真实帧驱动纯 C# `NpcSocialConversationDirector`，`NpcRoutineDriver` 新增最小 `Begin/EndConversationHold`（释放后由既有 `TryAdvanceTo` 补算 Needs），历史契约扩展 `OtherNpc`/`NpcConversation`/`Counterpart`；玩家对话可显式选择真实 Provider，`phase3-real-llm-provider` 已于 2027-01-01 通过人工联调并归档。玩家公开地点赴约已验收归档。多人会话模型、记忆/RAG、通用委托系统、Behavior Tree、经济、好感度与持久化仍未实现。（最后更新：2027-01-02）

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

- Phase 2 后续（独立 Change，须人工批准）：Behavior Tree、多 NPC 计划、回家/睡眠抽象室内状态、对话、好感度、经济/委托、存档。当前已实现 5 名完整 agent 的地点注册/室外导航/模拟时间接入、确定性日常作息/Needs/Utility（含酒馆先到先得、共享大厅与有界 NPC 绕行）与五名 NPC 名册；作息是本地规则驱动，不代表 Behavior Tree 或 LLM 已实现。
- 玩家对话默认离线。`HEARTHVALE_LLM_PROVIDER` 显式选择 `deepseek`（默认 `deepseek-flash`）、`ollama` 或 `auto`。Ollama 默认 `qwen2.5:3b`。逐项按非空环境变量、用户目录 `llm.local.json`、默认值取值，只有 deepseek / auto 取用 Key。DeepSeek 仅允许 HTTPS 或明确的 localhost/127.0.0.1 HTTP 代理。配置与重启步骤见 README。
- `NpcSimulationCoordinator` 在 Awake 传入 Application.persistentDataPath，后台解析 `DialogueProviderSettings`，主线程在完成后取快照，创建并拥有共享 `DialogueRuntime`，禁用释放，重新启用复用配置创建新实例。面板无 Coordinator 时才持有独立运行时。切换服务不创建第二份历史，社交导演继续用同步 `MockNpcConversationLineSource`。
- `LLMDialogueScheduler` 后台执行 HTTP、回退与校验，主线程排空并核对会话、NPC、修订及请求。真实模式默认 30 秒，Mock 5 秒。只向面板交付合法台词或安全错误，日志不得记录鉴权、原始请求或响应。
- 玩家赴约：LLM 只提议结构化公开地点候选；后台先校验结构和允许键，主线程由 Coordinator 在发布候选台词前检查归属、状态和可达性。不受理时只显示中性 System 记录。纯 C# Agents 状态机 `Waiting → Travelling → Dwelling` 消费权威模拟帧（连续空闲 5 秒、行走上限 90 秒、停留 30 秒）；完成或中断后交还例程，结果复用每 NPC 内存历史。共享 runtime 由 Coordinator 排空，暂停及面板禁用时也能结算；独立面板仍自行排空。
- Unity 测试运行回调 `OfflineDialogueTestRun` 在加载 Village 前固定离线工厂。赴约规则可注入模拟帧、Mock 候选及失败样本，正式 Village 的执行链由离线 PlayMode 验证；外部协议走假 handler，不读取本机文件或 Key，退出恢复原工厂。DeepSeek 人工联调单独启动，证据与自动化分开记录。
- Cognition：私人认知、记忆检索和证据链。
- Persistence：SQLite、SaveId、NpcId 和重载一致性。
- Debugging：需求、目标、动作、请求、记忆和拒绝原因可视化。

