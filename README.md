# 炉火纪事 / Hearthvale

一款面向 Windows PC 的 Unity 单机 AI 沙盒社会模拟游戏。玩家可以作为村庄居民参与生活，也可以切到观察模式查看 NPC 的需求、记忆、关系、计划和行为，并向世界投放事件。

> 当前状态：**Phase 2 的运行时、观察相机修复、确定性日常作息、Needs/Utility、五名完整 NPC 行为与中文名册面板已完成；`phase3-llm-provider-dialogue`（2026-12-28）与 `phase3-dialogue-input-approach`（2026-12-30，人工复验通过）均已归档**。正式 Village 恰有 5 名完整 agent（米拉/布兰/塞拉/欧文/托马斯），按疲劳/社交双需求与 Utility 选择 Work/TavernSocial/HomeRest/LeaveRest，酒馆两座先到先得、`anchor.tavern.entrance` 为共享大厅、正式 Routine 有界绕行其他活跃 NPC；欧文 Work `16:00–02:30`、HomeRest `02:30–16:00`、`TavernSocial` 禁用；4 名新 NPC 有 Idle/Walk/Run 动画；1m 净空统一与人工复核 BoxCollider 建筑代理已生效。中文名册面板统一显示真实 NEEDS/ACTIVITY、头像和观察对焦，并已接入纯 C# `Hearthvale.LLM` 的离线 Mock 对话：中文自由输入（TMP InputField + 回车/发送）、四个快捷短语、模型按文本判意图（continue/leave）、独立历史面板（每 NPC 上限 128、主面板最近 3 条 + “… 更早 N 条”）、失败/超时/取消可见与重试、切 NPC/连点/场景重载隔离；仅居民模式可发起对话，超出交谈距离（XZ 2.5 m）时由 `PlayerApproachController` 自动接近后提交（SprintSpeed 4.8、有界失败、最多一次重算、受 WorldClock 暂停/倍率约束），观察/过渡/控制不可用原因经输入框 placeholder 显示；普通对话不修改 NPC 行为或权威世界；赴约候选另由游戏受理和执行。玩家对话另可显式选择 DeepSeek、Ollama 或自动回退，真实模型已于 2027-01-01 通过[负责人验收](docs/evidence/phase3-real-llm-provider/MANUAL_VERIFICATION.md)。NPC 间对话保持离线。工程继续使用 Unity `2022.3.62f3c1`、URP `14.0.12`、Input System `1.14.2` 与 AI Navigation `1.1.7`。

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

`Assets/_Project/Scenes/Village.unity` 是当前 Build Settings 的首个场景，并保留 GUID `48d50c9e36743b5478872439d8aacf31`。当前正式美术来源是 OccaSoftware `Low Poly Fantasy Village Environment` `0.1.0`（Standard Unity Asset Store EULA，Extension Asset）；作者完整场景实例来自隔离目录中的 `Samples/Demo/Scene/Village.fbx`。源资源保持本地导入并按精确忽略规则不提交，恢复步骤见 [docs/LOCAL_THIRD_PARTY_IMPORT.md](docs/LOCAL_THIRD_PARTY_IMPORT.md)。Quaternius CC0 `Ultimate Animated Character Pack` 导入玩家 `Worker_Male`、米拉 `Worker_Female` 与四名 NPC `Viking_Male`/`OldClassy_Female`/`Chef_Male`/`Casual2_Male`，各自项目自有 URP Lit 材质与 Idle/Walk/Run Locomotion。AI Navigation `1.1.7` 已安装并验证；Newtonsoft.Json 仅为间接包，LLM 未使用它。SQLite 尚未接入。

当前正式场景使用单次 `Village/AuthorLayout/Visual/FullScene` 实例，并已建立 Market、Farm、Smithy、Tavern、Residences、Woodland、PlayerSpawn 及 21 个稳定锚点（含酒馆 `keeper_post`/`keeper_door`）。区域范围、锚点坐标和静态净空见 [LAYOUT_MAPPING.md](docs/evidence/phase1-village-scene-replacement/LAYOUT_MAPPING.md) 与 [COLLISION_ANCHOR_MEASUREMENTS.tsv](docs/evidence/phase1-village-scene-replacement/COLLISION_ANCHOR_MEASUREMENTS.tsv)。项目自有 Collider 代理与安全边界已通过静态检查；玩家 CharacterController 的出生、输入、walk/run、时间倍率联动、重载、双桥、六区、17 锚点、水域/悬崖/边界及遮挡恢复已完成自动化和用户人工验收。NPC 寻路与 Draw Call、FPS、GPU Frame Time 尚未验证。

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
4. 当前可打开 Village 正式场景，用 WASD 与 Left Shift 操作居民角色，验证昼夜运行时、暂停/恢复、`1x/2x/4x/10x`、Resident/Observer 双模式相机、NPC 导航 Debug UI（NEEDS/ACTIVITY 行，含 VIA）与五名完整 NPC 按疲劳/社交需求 + Utility 选择的活动（工作/酒馆/在家/请假，酒馆先到先得、共享大厅与有界 NPC 绕行）；21 锚点、本地 NavMesh、双模式相机、Needs/Utility 活动、中文 NPC 名册面板（真实 NEEDS/ACTIVITY、头像、观察模式一次性对焦）与离线 Mock 对话（四按钮、来源/意图、失败/重试、按 NPC 隔离的内存历史，旧调试面板仍隐藏）已实现并验收；DeepSeek、Ollama 与自动回退已在 Windows Development Build 联调通过，Behavior Tree、记忆/RAG、通用委托系统与存档仍未实现。
5. 玩家视觉证据入口为 `Tools/Hearthvale/Capture Player Visual Evidence`；自动化运行帧与 GIF 位于 `docs/evidence/phase1-player-controller/`。
6. 锚点手工摆放辅助：Unity Editor 菜单 Hearthvale/Debug/Show Anchor Placement Overlay 开关 Editor-only Scene 视图叠层，显示本地烘焙 NavMesh 三角面（半透明蓝）、21 锚点世界坐标与 standing/1m 净空通过（绿）/失败（红）标签、以及启用 BoxCollider 轮廓；不写场景/资产/运行时，关闭后无残留（AnchorPlacementOverlay.cs）。

## 玩家对话配置

居民模式下，可在村民对话框用自由文本提出「去酒馆等我」之类的赴约请求；可选真实模型理解五处公开地点，离线 Mock 只识别「去酒馆／去井边」搭配有限等待词。见[人工验收与截图](docs/evidence/phase3-npc-request-execution/MANUAL_VERIFICATION.md)。

无需配置即可离线使用 `mock`。玩家对话逐项采用 **非空环境变量 > 本地文件 > 默认值**，未填写、空白或 null 跳到下一层。场景启动时异步读取一次。更改后完全重启 Unity Hub 与 Editor，或从新终端启动 Windows Player。已用 `setx` 设置的变量会覆盖文件，改用文件前请先移除对应的用户变量。

### 本地文件

可将仓库根目录的 [llm.config.example.json](llm.config.example.json) 复制到 `Application.persistentDataPath` 并改名为 `llm.local.json`。本项目 Windows 路径为 `%USERPROFILE%\AppData\LocalLow\DefaultCompany\Hearthvale\llm.local.json`。以下 PowerShell 命令仅在文件不存在时创建副本。

```powershell
$folder = Join-Path $env:USERPROFILE 'AppData\LocalLow\DefaultCompany\Hearthvale'
New-Item -ItemType Directory -Force -Path $folder | Out-Null
$file = Join-Path $folder 'llm.local.json'
if (-not (Test-Path -LiteralPath $file)) { Copy-Item -LiteralPath .\llm.config.example.json -Destination $file }
```

文件使用 UTF-8 JSON 对象（支持带 BOM），最大 64 KiB。只填需要的字段即可。请勿在示例或项目目录中填写 Key。本地文件明文存储，依赖用户目录权限保护，勿分享、同步或截图。仓库忽略 `*.local.json` 和 `.env*`，游戏不会加载 .env。需要读取的文件损坏时只提示配置名，请检查拼写、类型、引号及尾逗号。显式环境 mock 可跳过坏文件。

| 环境变量 | JSON 字段 | 默认值与约束 |
|---|---|---|
| `HEARTHVALE_LLM_PROVIDER` | `provider` | `mock`，可选 `ollama`、`deepseek`、`auto` |
| `DEEPSEEK_API_KEY` | `deepseekApiKey` | 空，仅 deepseek / auto 取用 |
| `DEEPSEEK_MODEL` | `deepseekModel` | `deepseek-flash` |
| `DEEPSEEK_BASE_URL` | `deepseekBaseUrl` | `https://api.deepseek.com`，可带 /v1，追加 /chat/completions |
| `OLLAMA_HOST` | `ollamaHost` | `http://127.0.0.1:11434`，追加 /v1/chat/completions，无鉴权 |
| `OLLAMA_MODEL` | `ollamaModel` | `qwen2.5:3b` |
| `HEARTHVALE_LLM_TIMEOUT_SECONDS` | `timeoutSeconds` | 真实服务 30 秒，整数 1–300。Mock 固定 5 秒 |

DeepSeek 强制 HTTPS，仅允许 `http://127.0.0.1` 或 `http://localhost`（可指定端口）作为本机代理。禁止在地址中加入用户信息、查询或片段，不跟随重定向。只使用可信地址，尤其要确认本地文件中的基址可信后再配置环境密钥。远程 Ollama 使用 HTTP 有明文风险。

### 选择与验证

- **离线或回滚**　不设置任何项，或执行 `setx HEARTHVALE_LLM_PROVIDER mock` 后重启。
- **纯本地 Ollama**　若服务未运行，先执行 `ollama serve`，另开终端执行 `ollama pull qwen2.5:3b`。文件写 `{"provider":"ollama"}` 或执行 `setx HEARTHVALE_LLM_PROVIDER ollama`。404 时检查地址并手动拉取指定模型，游戏不会自动下载。更大显存可用 `OLLAMA_MODEL` 覆盖。两处历史应显示 `PROVIDER · Ollama`。
- **DeepSeek**　文件写 `{"provider":"deepseek"}` 或执行 `setx HEARTHVALE_LLM_PROVIDER deepseek`。在 Windows 用户环境变量界面设置 `DEEPSEEK_API_KEY`，也可以仅在仓库外文件中填入 `deepseekApiKey`。勿将真实值粘贴到命令历史、聊天、日志或截图。在居民模式靠近空闲村民发送中文，主面板和独立历史应显示 `PROVIDER · DeepSeek`。
- **自动切换**　文件写 `{"provider":"auto"}`。有 Key 时优先 DeepSeek，失败可切换到 Ollama，缺 Key 直达 Ollama。两端均失败可手动重试，不自动切到 Mock。单服务模式不会切换。

真实模式会向所选服务发送本次玩家发言、NPC 显示名及职业等最小信息，可能产生费用。auto 可能发给两端。总时限内至多一次切换和一次格式修复。NPC 之间的台词始终离线。

## 安全与版本控制

- 不提交 API Key、令牌、本地密钥、运行时数据库或存档。
- 不忽略 `Assets/`、`Packages/`、`ProjectSettings/` 或必要 `.meta` 文件。
- 不擅自执行破坏性 Git 操作、提交或推送。
- 修改重要架构前先获得人工批准并更新 `docs/DECISIONS.md`。

## 当前已知缺口

- Village 已形成正式场景、六类功能区域、PlayerSpawn、21 个 Transform 锚点、项目 Collider 代理（含人工复核 BoxCollider 建筑代理）、四段安全边界、可操作 Player CharacterController、五名完整可行动 NPC 与本地 NavMesh；玩家通行、21 锚点可达、两桥各自双向与 NPC 导航均已验收。
- World Runtime 已形成独立于表现层的权威时间与强类型事件基础；玩家移动、NPC 模拟与动画由 WorldClock 的暂停/倍率驱动，Resident/Observer 双模式相机已实现并验收；五名 NPC 均按疲劳/社交需求 + Utility 选择四类活动（工作/酒馆/在家/请假）；酒馆两座先到先得、入口共享大厅、目标实时刷新、正式 Routine 有界 NPC 绕行；Needs 仅 2 项且不持久化；本地 3b 模型可能生成出戏或重复的台词，好感度、存档、经济/委托与完整玩法闭环尚未实现。
- AI Navigation `1.1.7` 已安装并验证；Newtonsoft.Json 与 SQLite 尚未安装。
- 本次 Windows Development Build 与离线启动检查记录见 `docs/evidence/phase3-real-llm-provider/TEST_RESULTS.md`。
- 五名完整 NPC、21 锚点、本地 NavMesh、双模式相机、确定性日常作息、Needs/Utility 活动、共享酒馆大厅、有界 NPC 绕行、中文 NPC 名册面板与离线 Mock LLM 对话（`Hearthvale.LLM`、调度器、校验/重试、每 NPC 内存历史 128、四快捷短语 + 中文自由输入、独立历史面板、靠近才能对话与自动接近）已实现并验收；Needs 仅 2 项且不持久化，对话默认 Mock，真实服务需显式开启。Behavior Tree、真实行为委托与完整玩法闭环仍未实现。FPS、Draw Call 与 GPU Frame Time 尚未测量。

