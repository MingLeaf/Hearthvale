# 炉火纪事 / Hearthvale

一款面向 Windows PC 的 Unity 单机 AI 沙盒社会模拟游戏。玩家可以作为村庄居民参与生活，也可以切到观察模式查看 NPC 的需求、记忆、关系、计划和行为，并向世界投放事件。

> 当前状态：**`phase1-village-scene-replacement` Apply 已完成（40/40），等待 Archive 授权**。正式 `Village.unity` 已保留路径与 GUID，并接入 OccaSoftware Low Poly Fantasy Village 作者完整场景；六类功能区域、PlayerSpawn、17 个普通 Transform 锚点、项目 Collider 代理、四段安全边界和固定方向光色昼夜配置已完成。昼夜由暖橙黄白天、深蓝午夜、强度与 Trilight 环境光表达，Runtime Debug UI 支持 `1x/2x/4x/10x`；编辑态不使用全屏雾，Runtime 启动后采用低密度环境色雾并恢复基线。完整 EditMode 为 98 通过 / 0 失败 / 26 忽略，PlayMode 为 7 通过 / 0 失败；Validator、Game View、Scene View、工程重开和人工视觉验收均通过。工程继续使用 Unity `2022.3.62f3c1`、URP `14.0.12` 与 Input System `1.14.2`；玩家控制、摄像机控制、NPC、NavMesh 和地点注册尚未实现。

## 项目目标

- 一张小型中世纪村庄地图和五名初始职业 NPC。
- 居民模式与观察模式共享同一个持续运行的权威世界。
- NPC 具备需求、目标、行为、长期记忆、反思、主观信念和社会关系。
- 自然语言交互能够触发经过校验的真实游戏行为，而不只是生成对白。
- 模型不可用时，NPC 仍可依靠本地规则继续基础日常行为。
- 保存并重新加载后恢复世界状态、NPC 认知和关键交互记忆。

首个纵向目标是一个最小闭环：

`玩家与自主 NPC 交谈 -> 提出委托 -> NPC 理解并校验 -> 实际执行 -> 玩家观察 -> 保存退出 -> 重新加载 -> NPC 记得交互`

项目理论参考：[Generative Agents: Interactive Simulacra of Human Behavior](https://arxiv.org/abs/2304.03442)。本项目不是科研复现、消融实验或论文项目。

## 技术栈

### 当前工程基线

- Windows
- Unity `2022.3.62f3c1 LTS`
- C#
- Universal Render Pipeline `14.0.12`（单一 Forward Universal Renderer）
- Input System `1.14.2`（Input System only）
- UGUI `1.0.0`
- TextMeshPro `3.0.7`
- Unity Test Framework `1.1.33`（由 Development 功能包引入）
- Git
- OpenSpec CLI `2.3.0`

`Assets/_Project/Scenes/Village.unity` 是当前 Build Settings 的首个场景，并保留 GUID `48d50c9e36743b5478872439d8aacf31`。当前正式美术来源是 OccaSoftware `Low Poly Fantasy Village Environment` `0.1.0`（Standard Unity Asset Store EULA，Extension Asset）；作者完整场景实例来自隔离目录中的 `Samples/Demo/Scene/Village.fbx`。源资源保持本地导入并按精确忽略规则不提交，恢复步骤见 [docs/LOCAL_THIRD_PARTY_IMPORT.md](docs/LOCAL_THIRD_PARTY_IMPORT.md)。Quaternius CC0 资源仅保留为前序 Change 的历史记录，不再是当前正式村庄美术来源。AI Navigation、Newtonsoft.Json 和 SQLite 尚未安装。

当前正式场景使用单次 `Village/AuthorLayout/Visual/FullScene` 实例，并已建立 Market、Farm、Smithy、Tavern、Residences、Woodland、PlayerSpawn 及 17 个稳定锚点。区域范围、锚点坐标和静态净空见 [LAYOUT_MAPPING.md](docs/evidence/phase1-village-scene-replacement/LAYOUT_MAPPING.md) 与 [COLLISION_ANCHOR_MEASUREMENTS.tsv](docs/evidence/phase1-village-scene-replacement/COLLISION_ANCHOR_MEASUREMENTS.tsv)。项目自有 Collider 代理与安全边界已通过静态检查，但实际角色移动、NPC 寻路与运行时通行尚未验收；Draw Call、FPS 与 GPU Frame Time 尚未测量。

### 计划采用

- AI Navigation、NavMesh、Animator
- 纯 C# 业务架构与 Assembly Definition
- 自研 Utility AI、Behavior Tree、强类型 EventBus
- UnityWebRequest、async/await、CancellationToken
- Newtonsoft.Json
- SQLite、自研轻量 RAG、余弦相似度检索
- ScriptableObject 静态配置
- Unity Test Framework 与 Unity Profiler

具体依赖版本必须在对应 OpenSpec Change 中完成 Unity 2022.3 兼容性验证后确定。

## 核心架构

- **Presentation**：玩家控制、摄像机、UI、动画、调试器。
- **Gameplay**：世界状态、时间、经济、委托、事件。
- **Agent Runtime**：感知、需求、目标选择、行为树、动作校验。
- **Cognition**：人格、知识、会话、记忆、RAG、反思、信念、关系。
- **Infrastructure**：模型通信、异步调度、SQLite 和持久化。

NPC 决策采用 LLM + Utility AI + Behavior Tree 混合架构。LLM 只能提出结构化意图，所有动作必须经过解析、合法性与前置条件校验；权威世界只能由确定性游戏规则修改。

## 文档索引

- [AGENTS.md](AGENTS.md)：长期开发规范与不可协商规则。
- [docs/GDD.md](docs/GDD.md)：游戏策划案 V1.0。
- [docs/TDD.md](docs/TDD.md)：技术设计文档 V1.0。
- [docs/ROADMAP.md](docs/ROADMAP.md)：当前开发进度、阶段顺序、首个纵向里程碑与验收条件的唯一来源。
- [docs/DECISIONS.md](docs/DECISIONS.md)：已确定设计决策、原因与待决问题。
- [docs/AI/SetupReport.md](docs/AI/SetupReport.md)：AI Native 开发环境安装、连接与端到端验收报告。
- [docs/AI/DailyUsageGuide.md](docs/AI/DailyUsageGuide.md)：功能、调试、UI、关卡、优化和测试示例提示词。
- [docs/AI/Toolchain.md](docs/AI/Toolchain.md)：最终工具链、版本、路径、许可和更新策略。
- [scripts/ai/start.cmd](scripts/ai/start.cmd)：一键启动 unityMCP 和 Unity Editor；也可双击桌面 Hearthvale AI 快捷方式。
- [openspec/config.yaml](openspec/config.yaml)：OpenSpec 项目上下文与规范约束。

## OpenSpec 工作流

`需求讨论 -> Proposal -> Design -> Specs -> Tasks -> 人工批准 -> Apply -> 测试与验收 -> Archive -> Git 提交`

- 所有游戏功能开发必须先创建 OpenSpec Change。
- 未获得人工批准不得进入 Apply。
- 只有实际实现并验收通过的功能才能进入正式规格。
- 文档或需求冲突必须先报告，不得擅自选择或覆盖。

常用检查命令：

```powershell
openspec list --json
openspec doctor
openspec validate --all
```

## 仓库结构

```text
Hearthvale/
├── AGENTS.md
├── README.md
├── .gitignore
├── docs/
├── openspec/
├── Assets/
├── Packages/
└── ProjectSettings/
```

后续自研 Unity 内容计划放在 `Assets/_Project/`，第三方内容计划放在 `Assets/ThirdParty/`。目录和程序集随实际功能逐步建立，不提前生成大量占位内容。

## 本地运行

1. 使用 Unity Hub 安装或选择 Unity `2022.3.62f3c1`。
2. 用该版本打开仓库根目录。
3. 首次打开会重新生成 `Library/` 等本地缓存，这些目录不会进入 Git。
4. 当前可打开 Village 正式 Low Poly 场景验证昼夜运行时、暂停/恢复、`1x/2x/4x/10x` 和视觉预览 Debug UI；场景尚不包含玩家控制、NPC 或可玩的游戏流程。
5. 正式场景证据采集入口为 `Hearthvale/Village Replacement/7.3-7.5 Capture Replacement Evidence`；输出位于 `docs/evidence/phase1-village-scene-replacement/`。近地视角只是临时取景，不代表玩家控制已实现。

## 安全与版本控制

- 不提交 API Key、令牌、本地密钥、运行时数据库或存档。
- 不忽略 `Assets/`、`Packages/`、`ProjectSettings/` 或必要 `.meta` 文件。
- 不擅自执行破坏性 Git 操作、提交或推送。
- 修改重要架构前先获得人工批准并更新 `docs/DECISIONS.md`。

## 当前已知缺口

- Village 已安装作者完整场景、六类功能区域、PlayerSpawn、17 个普通 Transform 锚点、项目 Collider 代理和四段安全边界；角色移动和 NPC 寻路尚未实现或验收。
- World Runtime 已形成独立于表现层的权威时间与强类型事件基础；尚无玩家移动、双模式摄像机、NPC 或可运行的玩法闭环。
- 尚未安装 AI Navigation、Newtonsoft.Json 或 SQLite。
- 尚无 Windows 可运行构建。
- NavMesh、玩家 CharacterController 碰撞和运行时通行尚未验证；FPS、Draw Call 与 GPU Frame Time 尚未测量。静态 Collider 验收不能替代这些运行时验证。
