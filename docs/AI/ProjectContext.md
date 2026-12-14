# Hearthvale 项目上下文

- 最后核实：2026-12-14
- 来源：实际文件系统、Unity Editor、MCP 会话和 Git 状态

## 1. 开发环境

| 项 | 当前值 |
|---|---|
| 操作系统 | Windows / PowerShell |
| 项目根 | D:\codes\Unity\Hearthvale |
| 仓库 | https://github.com/MingLeaf/Hearthvale.git |
| 当前分支 | main |
| Codex CLI | 0.177.1 |
| Git | 2.53.0 |
| Node.js | 24.13.0 |
| 现有 Conda | E:\SoftWare\Anaconda，使用 base Python 3.13.9 |
| Python 工具包目录 | D:\codes\Unity\Hearthvale\.ai-tools\python-packages |
| Unity Editor | E:\SoftWare\Unity Hub\Editor\2022.3.62f3c1\Editor\Unity.exe |

未创建新的 Conda 环境。MCP Python 包安装在项目内 D 盘目录，并通过现有 Conda 解释器运行。

## 2. Unity 与渲染

| 项 | 当前值 |
|---|---|
| Unity | 2022.3.62f3c1，China release |
| 渲染管线 | URP 14.0.12 |
| Input System | 1.14.2 |
| 激活输入模式 | Input System only |
| Color Space | Linear |
| 当前质量等级索引 | 5 |
| 正式场景 | Assets/_Project/Scenes/Village.unity |
| 序列化 | Force Text |
| Windows Standalone 模块 | 已安装 |

## 3. Packages

主要直接依赖：

- com.unity.render-pipelines.universal 14.0.12
- com.unity.inputsystem 1.14.2
- com.unity.textmeshpro 3.0.7
- com.unity.test-framework 1.1.33（由开发特性解析）
- com.unity.testtools.codecoverage 1.2.6
- com.unity.nuget.newtonsoft-json 3.0.2（由 MCP 包传递依赖）
- com.coplaydev.unity-mcp v10.3.0（Git 固定 Tag）

未安装 AI Navigation、SQLite 或生产 LLM SDK。

## 4. 代码结构

当前项目自有脚本集中在以下位置：

- Assets/_Project/Scripts/Core：时间与事件基础。
- Assets/_Project/Scripts/World：世界运行时与昼夜循环。
- Assets/_Project/Scripts/Presentation：玩家控制、UI 和场景策略。
- Assets/_Project/Editor：场景、资源、证据、构建和 AI 环境工具。
- Assets/_Project/Tests/EditMode：145 个测试用例。
- Assets/_Project/Tests/PlayMode：16 个测试用例，其中 1 个证据捕获测试显式跳过。

当前没有完整 Agent Runtime、Cognition、LLM、Economy、Quests 或 Persistence 模块。

## 5. 场景、Prefab 与 UI

- Village 是唯一启用的 Build Settings 场景，GUID 为 48d50c9e36743b5478872439d8aacf31。
- Village 根路径下包含 Lighting、Camera、WorldRuntime、DebugCanvas、EventSystem、AuthorLayout、Landmarks、Environment、Spawn 和 Player。
- Player 使用 CharacterController、项目自有 Gameplay Input Actions 和 Generic Avatar 动画。
- 运行时 UI 使用 uGUI + TextMeshPro；DebugCanvas 由 RuntimeDebugUI 拥有。
- 项目自有 Prefab 位于 Assets/_Project/Prefabs/Player 和 Assets/_Project/Prefabs/Village。
- 第三方资源位于 Assets/ThirdParty：OccaSoftware 与 Quaternius 包。

## 6. Git 现状

- 远程 main 最新已提交基线：dc6fd14，phase1 village scene replacement。
- 工作区存在用户正在开发的 phase1-player-controller 修改、资源和证据。
- 本轮 AI 环境建设会新增/修改工具链、文档、Skills、MCP 包清单和少量 Editor 自动化源码。
- 未执行 Git add、commit、push 或 worktree 删除。
- 不能把用户现有未提交的玩家控制器改动视为本轮改动。

## 7. 当前 AI 能力

已验证：

- Codex 官方 Unity 插件安装并可列出。
- 14 个项目 Skills 通过官方 quick_validate。
- unityMCP 10.3.0 HTTP 服务启动并通过 MCP 初始握手。
- Unity 实例 Hearthvale@9ded2a54216aa3e2 已注册。
- 可读取 Editor 状态、Village Hierarchy、Console、组件属性和测试目录。
- 可创建、查找并删除临时 GameObject。
- 可进入/退出 Play Mode，读取玩家运行时状态并保存 Game View 截图。
- 可执行 EditMode 和 PlayMode 套件。
- 可构建 Windows Development Player，并实际启动观察画面。
- 脚本语法验证可发现隔离错误并保持主工程可编译。

## 8. 当前限制

- Unity AI 官方插件仍为 0.1.10-beta，使用固定 Beta Tag。
- MCP for Unity 是第三方 MIT 项目，不是 Unity 官方产品。
- Codex 插件缓存由 Codex 应用放在 C 盘用户目录，无法在项目内完全迁移；其源码市场固定在 D 盘。
- 官方 Unity CLI 未安装，当前 Hub 3.3.3 未提供可直接使用的 unity 命令，MCP + 项目脚本已覆盖当前需求。
- GameCI 未启用；China 版 c1 Editor 镜像和许可证可用性尚未验证。
- UI 截图已做运行视觉检查，但未在多个分辨率和 DPI 做完整适配矩阵。
