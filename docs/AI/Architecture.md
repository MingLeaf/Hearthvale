# Hearthvale AI 开发架构

- 状态：当前实现与后续约束
- 最后更新：2026-12-14

## 1. 当前运行架构

当前 Unity 工程已经形成以下可运行层：

| 层 | Assembly Definition | 当前职责 |
|---|---|---|
| Core | Hearthvale.Core | 权威世界时钟、时间快照、强类型事件总线、订阅生命周期 |
| World | Hearthvale.World | WorldBootstrap、WorldRuntimeSession、DayNightCycle、WorldTimeConfig |
| Presentation | Hearthvale.Presentation | 玩家输入、CharacterController 移动、动画、临时相机跟随、运行时 Debug UI、场景运行策略 |
| Editor | Hearthvale.ProjectFoundation.Editor | 美术导入、场景搭建、空间诊断、证据捕获、构建命令、AI 环境自启动 |
| Tests | EditModeTests、PlayModeTests | 纯规则、场景合同、Prefab/Asset 合同、运行集成和证据捕获测试 |

依赖方向当前为：

    Core <- World <- Presentation
    Core, World, Presentation <- Editor
    Core, World, Presentation, Editor <- Tests

Core 不依赖 UnityEngine。World 只引用 Core 与 Unity 核心模块。Presentation 负责消费权威时间与事件，不拥有第二份可变世界时钟。

## 2. 当前场景和运行所有权

正式场景为 Assets/_Project/Scenes/Village.unity，Build Settings 索引 0。

Village 根下当前关键子树：

- Lighting：批准的主光与局部灯基线。
- Camera/VillageCamera：唯一主摄像机与 AudioListener。
- WorldRuntime：唯一 WorldBootstrap 与 DayNightCycle。
- DebugCanvas：唯一 RuntimeDebugUI。
- EventSystem：Input System UI 输入模块。
- AuthorLayout、Landmarks、Environment、Spawn：作者布局和锚点。
- Player：唯一玩家实例，包含 CharacterController、PlayerInputReader、PlayerMotor、PlayerAnimationDriver、PlayerController 和视觉子层。

World Runtime 提供暂停、恢复和 1x/2x/4x/10x 时间。玩家行为消费 WorldRuntimeSession 提供的权威模拟步长，不使用全局 Time.timeScale 建立第二时钟。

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

- 正式 Camera System：替换 Phase 1 临时跟随适配器。
- Agent Runtime：需求、Utility 评分、Behavior Tree 和动作执行。
- LLM Provider：Mock 优先，再集成真实 Provider。
- Cognition：私人认知、记忆检索和证据链。
- Persistence：SQLite、SaveId、NpcId 和重载一致性。
- Debugging：需求、目标、动作、请求、记忆和拒绝原因可视化。
