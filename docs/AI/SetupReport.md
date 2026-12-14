# Hearthvale AI Native 开发环境搭建报告

- 完成日期：2026-12-14
- 项目根：D:\codes\Unity\Hearthvale
- 状态：工具安装、连接、Editor 自动化、测试、Play Mode 截图和 Windows 构建均已实际验收

## 1. 结论

Hearthvale 当前已形成可执行的 Codex -> unityMCP -> Unity Editor -> Play Mode/测试/构建闭环。

本轮没有只写配置后停止，实际完成了：

- Unity 官方 Codex 插件安装与版本固定。
- MCP for Unity 10.3.0 的 UPM 包、Python 服务端和 Codex HTTP 配置。
- Unity Editor 实例连接与自动 Bridge 启动。
- 项目级 AI 文档和 14 个 Unity Skills。
- 项目统一 PowerShell 自动化入口。
- 场景与对象读取、临时对象创建/清理、Console、编译检查、Play Mode、截图、测试和构建验收。
- Windows Development Player 的真实启动与画面检查。

## 2. 当前项目架构

### Unity 运行层

- Core：WorldClock、权威时间快照和强类型 EventBus。
- World：WorldBootstrap、WorldRuntimeSession 与 DayNightCycle。
- Presentation：玩家输入、移动、动画、临时相机跟随、RuntimeDebugUI 和场景运行策略。
- Editor：资源导入、场景搭建、验证、证据捕获、构建和 AI 环境自启动。
- Tests：EditMode 与 PlayMode 覆盖。

### 正式场景

Assets/_Project/Scenes/Village.unity，Build Settings 索引 0。

根对象为 Village，当前一级子对象：

- Lighting
- Camera
- WorldRuntime
- DebugCanvas
- EventSystem
- AuthorLayout
- Landmarks
- Environment
- Spawn
- Player

### 版本与依赖

| 项 | 版本 |
|---|---|
| Unity | 2022.3.62f3c1 |
| URP | 14.0.12 |
| Input System | 1.14.2 |
| Test Framework | 1.1.33 |
| Newtonsoft Json | 3.0.2 |
| Codex CLI | 0.177.1 |
| Git | 2.53.0 |
| Windows 构建模块 | 已安装 |

## 3. 最终 AI 工具链

| 能力 | 最终选择 | 版本 | 许可/性质 |
|---|---|---|---|
| Unity 官方知识 | unity-agent-plugin | v0.1.10-beta | Unity Companion License |
| Editor 自动化 | MCP for Unity | v10.3.0 | MIT，第三方 |
| MCP 协议 | Streamable HTTP | 2025-11-25 handshake | 本地回环 |
| Python | 现有 Anaconda base | 3.13.9 | 未新建 Conda 环境 |
| 自动化 | 项目 PowerShell 脚本 | 当前仓库 | 项目自有 |
| Skills | 14 个项目级 Skills | 当前仓库 | 项目自有 |

未安装第二个 Unity MCP，避免工具重叠和 token 浪费。

### 安装位置

D 盘：

- .ai-tools/python-packages
- .ai-tools/src/unity-mcp
- .ai-tools/src/unity-agent-plugin
- .ai-tools/logs
- .ai-tools/test-results
- Builds/Windows

C 盘必要例外：

- Codex 官方插件缓存目录
- Codex 全局 config.toml
- Unity 自身用户缓存

没有把项目依赖、MCP 源码、测试产物或构建产物安装到 C 盘。

## 4. MCP 与 CLI 配置

### unityMCP

- URL：http://127.0.0.1:8080/mcp
- 服务版本：10.3.0
- Python 入口：现有 E:\SoftWare\Anaconda\python.exe
- Python 模块路径：.ai-tools/python-packages
- telemetry：禁用
- 传输：HTTP
- 自动工具组：最终 49 个工具、19 个资源
- Unity 实例：Hearthvale@9ded2a54216aa3e2
- Codex 配置：

    [mcp_servers.unityMCP]
    url = "http://127.0.0.1:8080/mcp"

    [features]
    rmcp_client = true

### UPM

Packages/manifest.json 固定：

    https://github.com/CoplayDev/unity-mcp.git?path=/MCPForUnity#v10.3.0

packages-lock.json 解析 hash：

    aa5fc638d623f56178d50329d9ad8c541a57fe66

### Unity Editor 自动连接

新增 Assets/_Project/Editor/Automation/AiEnvironmentBootstrap.cs：

- 设置 HTTP 模式。
- 设置 Editor 加载时自动启动 Bridge。
- 通过反射调用 MCP Bridge，不向项目 Editor 程序集引入硬依赖。
- 重开 Unity 后已验证自动连接成功。

### 官方 Unity CLI

已研究但未安装。当前 Unity Hub 3.3.3 没有可直接使用的 unity 命令；项目脚本 + MCP 已满足当前测试、构建和 Editor 自动化需求。后续可单独验证新版 Hub/CLI。

### GameCI

未启用。China c1 Editor 镜像和许可证尚未验证，不提交伪可用 CI。

## 5. 项目 Skills

已创建在 .agents/skills：

1. unity-feature
2. unity-debug
3. unity-playtest
4. unity-ui
5. unity-scene
6. unity-prefab
7. unity-asset
8. unity-optimize
9. unity-shader
10. unity-review
11. unity-test
12. unity-build
13. unity-refactor
14. unity-documentation

另有 .agents/skills/_shared/references/unity-mcp.md 提供渐进式工具速查。

全部 14 个 Skill 已通过 Codex 官方 quick_validate.py。

## 6. 自动化文件

- scripts/ai/start.ps1：一键启动 MCP、Unity、等待连接并执行环境检查。
- scripts/ai/start.cmd：Windows 双击入口。
- scripts/ai/install-shortcut.ps1：创建桌面 Hearthvale AI 快捷方式。
- scripts/ai/mcp-server.ps1：启动、停止、重启和检查 MCP 服务。
- scripts/ai/unity.ps1：启动 Editor、EditMode/PlayMode 测试、Windows 构建、资产检查。
- scripts/ai/check-repository.ps1：Git、敏感文件和 Assets .meta 完整性检查。
- scripts/ai/new-worktree.ps1：在 D 盘创建 codex/ 分支 worktree。
- scripts/ai/verify-environment.ps1：工具链与 Unity 连接检查。
- scripts/ai/unity_mcp_client.py：确定性 MCP JSON 客户端。
- Assets/_Project/Editor/Automation/CommandLineBuild.cs：Windows Development 构建入口。
- Assets/_Project/Editor/Automation/AiEnvironmentBootstrap.cs：Editor 自动连接 Unity MCP。

## 7. 文档

新增：

- docs/AI/Architecture.md
- docs/AI/ProjectContext.md
- docs/AI/CodingStandards.md
- docs/AI/DevelopmentWorkflow.md
- docs/AI/Toolchain.md
- docs/AI/Troubleshooting.md
- docs/AI/SetupReport.md
- docs/AI/DailyUsageGuide.md

更新：

- AGENTS.md：加入 AI 工具优先级、自主闭环、Worktree、停止条件和验收标准。
- .gitignore：忽略 .ai-tools 本地缓存、日志和临时工具源码。

## 8. 实际验收结果

### 环境

- verify-environment：10/10 检查通过。
- PowerShell 脚本语法：5/5 通过。
- unity_mcp_client.py py_compile：通过。
- Repo/Assets/敏感文件检查：通过。
- 本轮相关 tracked 文件 git diff --check：通过。全工作区 diff 的尾随空格仅来自用户现有 Village.unity 修改，未由本轮修复。
- 14 个项目 Skill quick_validate：14/14 通过。
- Assets 所有条目的 .meta 完整性：通过。

### MCP

- HTTP 健康检查：healthy。
- MCP 初始握手：通过。
- 完整工具组：49 tools / 19 resources。
- Editor 状态、Village 场景和 10 个一级子对象读取：通过。
- Console 读取：发现 4 个已有 CS0618 警告，0 编译错误。
- 临时对象 AI_Infra_Probe 创建、查找、删除和 Undo 恢复干净场景：通过。
- validate_script 对隔离错误返回 unbalanced delimiter：通过。
- validate_script 对 CommandLineBuild.cs 返回 0 errors / 0 warnings：通过。
- MCP run_tests 定向运行 PlayerLocomotionMathTests.WalkAndSprintTargetSpeedsAreDistinct：1/1 通过。
- 进入 Play Mode：通过。
- PlayerInputReader、PlayerMotor、PlayerAnimationDriver、PlayerController 初始化：全部通过。
- CharacterController isGrounded=true，PlayerController simulation delta 非零：通过。
- Game View 截图：docs/evidence/ai-development-environment/village-playmode-smoke.png。
- 退出 Play Mode：通过。

### 自动化测试

- EditMode：145 total / 119 passed / 0 failed / 26 ignored / 4.88 秒。
- PlayMode：16 total / 15 passed / 0 failed / 1 explicit skipped / 11.19 秒。
- EditMode 的 26 个 Ignore 都是旧地图 safety/validator 测试的明确替代说明。
- PlayMode 唯一 Skip 为 PlayerRuntimeEvidenceCaptureTests.CaptureAutomatedWalkRunAndStopFrames，label 为 Explicit。
- XML 证据：docs/evidence/ai-development-environment/editmode-results.xml 和 playmode-results.xml。

### Windows 构建

- 构建结果：Success。
- 构建时间：30.148 秒。
- Unity 报告总大小：145,503,576 bytes。
- 输出：Builds/Windows/Hearthvale.exe。
- exe 大小：666,624 bytes。
- exe SHA-256：FA01CCDBAA5F74C777609235B99BA8988285B2BF0754445E85BBA268B2E61EB7。
- 构建后实际启动 Player：进程响应，Village 画面正常显示。
- Player log 未发现 NullReferenceException、MissingReferenceException 或未处理异常。
- 玩家窗口画面已完成实际视觉检查。

## 9. 修改文件

本轮新增或修改的仓库文件：

- .gitignore
- AGENTS.md
- Packages/manifest.json
- Packages/packages-lock.json
- Assets/_Project/Editor/Automation.meta
- Assets/_Project/Editor/Automation/AiEnvironmentBootstrap.cs
- Assets/_Project/Editor/Automation/AiEnvironmentBootstrap.cs.meta
- Assets/_Project/Editor/Automation/CommandLineBuild.cs
- Assets/_Project/Editor/Automation/CommandLineBuild.cs.meta
- .agents/skills/ 下 14 个 Skill 与 _shared 参考
- scripts/ai/ 下 6 个自动化文件
- docs/AI/ 下 8 个文档
- docs/evidence/ai-development-environment/ 下截图、测试 XML、构建日志和验收索引

未修改场景、Prefab、ProjectSettings 或第三方源码。工作区中已有玩家控制器和 Village 修改属于用户当前 Change，未被本轮覆盖。

## 10. 尚未解决和需人工操作

1. 重启 Codex 应用一次，使新 MCP 和官方 Unity 插件进入 Codex 的可用工具/Skill 列表。本次会话中已通过 Python MCP 客户端完成实际协议验收，但已加载的聊天会话不会动态增加工具。
2. 每日先启动 unityMCP，再打开 Unity 和 Codex。服务不会在本次关机后自动启动。
3. Unity 官方插件仍是 Beta；关注稳定版本后再评估升级。
4. 官方 Unity CLI 和 GameCI 未启用。
5. 项目现有 4 个 CS0618 警告属于历史 TextureImporter.normalmap 用法，本轮未改，因为不在 AI 环境范围内。
6. 现有玩家控制器的房屋/河岸人工通行验收仍属于 phase1-player-controller，不由本轮 AI 环境验收替代。
7. Unity 打开时可能自动将 ProjectSettings/EditorSettings.asset 从 serializedVersion 11 升级到 12。该文件已恢复到 Git 基线，生成副本保存在 .ai-tools/backups；若要永久保留迁移，需要单独人工批准。
8. Unity 打开或构建时曾自动重写 Hearthvale-URP.asset 的 shader prefilter 字段。已保存生成副本到 .ai-tools/backups，并将该文件恢复为 Git HEAD 基线；本轮最终未留下该无关改动。

## 11. 日常使用

参见 docs/AI/DailyUsageGuide.md。

最简单启动：双击桌面 Hearthvale AI，或运行 scripts\ai\start.cmd。

手动等价命令：

    powershell -NoProfile -ExecutionPolicy Bypass -File scripts/ai/start.ps1 -Interactive

然后在 Codex 中直接请求使用对应 unity-* Skill。所有游戏功能仍必须先满足 OpenSpec 人工批准闸门。
