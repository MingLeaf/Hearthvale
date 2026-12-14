# Hearthvale AI 工具链

- 固定日期：2026-12-14
- 原则：官方知识优先，Editor 自动化采用成熟开源方案，项目脚本负责确定性验证。

## 1. 最终组合

| 能力 | 工具 | 版本 | 位置 |
|---|---|---|---|
| Unity 官方知识 | Unity Technologies unity-agent-plugin | v0.1.10-beta | 市场源码 D 盘，插件缓存 C 盘 |
| Editor 自动化 | MCP for Unity | v10.3.0 | Git UPM 包 + 项目内 Python 包 |
| MCP 传输 | Streamable HTTP | 127.0.0.1:8080/mcp | 本机回环 |
| Unity 实例 | Hearthvale | 2022.3.62f3c1 | E 盘 Unity Editor |
| Python 运行 | 现有 Anaconda base | Python 3.13.9 | E:\SoftWare\Anaconda |
| 测试/构建 | 项目 PowerShell 自动化 | 仓库内脚本 | D 盘项目 |
| 构建目标 | Windows Standalone 64-bit | Development | Builds/Windows |
| 项目 Skills | 14 个 Unity 专用 Skill | 当前仓库 | .agents/skills |

## 2. 选择原因

### Unity 官方插件

- 官方维护，包含大量 Unity 官方游戏开发、URP、UI、性能、构建和多平台实践。
- 提供 Codex Marketplace 形态，适合作为长期知识层。
- 当前最新可固定版本仍为 Beta，因此固定 v0.1.10-beta，不使用移动 main。

### MCP for Unity 10.3.0

- MIT 许可，公开成熟，支持 Unity 2021.3 及以上。
- 当前完整工具组提供 49 个 MCP 工具、19 个资源；本轮最低连接状态下已验证 30 个核心工具，完整工具组重载后验证 49 个。
- 已实际验证 Unity 2022.3.62f3c1 的 Editor 状态、场景、对象、Console、Play Mode、截图和构建。
- 支持 stdio 与 HTTP；本项目选择 HTTP，避免每个 Codex 会话重复拉起服务并便于健康检查。

### 未选择的 Editor MCP

- IvanMurzak/Unity-MCP：能力强但本项目的 MCP for Unity 已覆盖所需闭环，不再安装功能重叠的第二套 Editor bridge。
- CoderGamester/mcp-unity：维护和工具覆盖不如 MCP for Unity 当前组合，不重复安装。
- 自定义 MCP：现有工具已经覆盖核心能力，仅增加轻量项目脚本和 Editor 自动连接，不造新 bridge。

## 3. 官方 Unity CLI

已查阅 Unity 官方 CLI 文档。当前 Unity Hub 为 3.3.3，未提供可用于本工程的 unity 命令，而 MCP + Unity batchmode 脚本已经覆盖 Editor 启动、测试和构建。

因此本轮不额外升级 Unity Hub 或安装第二套 CLI。若后续 Hub 升级到提供官方 unity 命令的版本，可评估替换重复的脚本入口。

## 4. GameCI

GameCI 未启用，原因：

- 本项目 Unity 版本为 China c1 构建，GameCI 镜像和许可证兼容性未验证。
- 当前没有已配置的 CI 许可证密钥和发布需求。
- 不提交未经验证的 CI 配置冒充可用流水线。

后续若需要远程 CI，应单独建立 Change，验证镜像、许可证和缓存成本。

## 5. 安装布局

D 盘项目内：

- .ai-tools/python-packages：MCP for Unity 10.3.0 及依赖，使用现有 Conda Python 加载。
- .ai-tools/src/unity-mcp：v10.3.0 源码副本，用于许可证、行为和版本核对。
- .ai-tools/src/unity-agent-plugin：v0.1.10-beta Marketplace 源。
- .ai-tools/logs：MCP、Unity、测试和构建日志。
- .ai-tools/test-results：自动化测试 XML。

C 盘例外：

- Codex 官方插件缓存由 Codex 管理在 C:\Users\Administrator\.codex\plugins\cache。
- Codex 全局配置位于 C:\Users\Administrator\.codex\config.toml。
- Unity 自身默认 GI/用户缓存位于用户目录。
这些属于应用级必选目录，未把项目依赖、源码或构建产物安装到 C 盘。

## 6. 全局 Codex 配置

已加入：

    [mcp_servers.unityMCP]
    url = "http://127.0.0.1:8080/mcp"

    [features]
    rmcp_client = true

MCP for Unity 的 StartupConfigRewrite 和 Setup Wizard 已实际更新同一配置。当前 Codex 版本为 0.177.1。

## 7. UPM 固定

Packages/manifest.json 固定：

    https://github.com/CoplayDev/unity-mcp.git?path=/MCPForUnity#v10.3.0

packages-lock.json 解析到 hash aa5fc638d623f56178d50329d9ad8c541a57fe66。

## 8. 管理命令

一键启动：

    scripts\ai\start.cmd

    powershell -NoProfile -ExecutionPolicy Bypass -File scripts/ai/start.ps1

重新创建桌面快捷方式：

    powershell -NoProfile -ExecutionPolicy Bypass -File scripts/ai/install-shortcut.ps1

    powershell -NoProfile -ExecutionPolicy Bypass -File scripts/ai/mcp-server.ps1 status
    powershell -NoProfile -ExecutionPolicy Bypass -File scripts/ai/mcp-server.ps1 restart

    powershell -NoProfile -ExecutionPolicy Bypass -File scripts/ai/unity.ps1 start
    powershell -NoProfile -ExecutionPolicy Bypass -File scripts/ai/unity.ps1 test-editmode
    powershell -NoProfile -ExecutionPolicy Bypass -File scripts/ai/unity.ps1 test-playmode
    powershell -NoProfile -ExecutionPolicy Bypass -File scripts/ai/unity.ps1 build-windows
    powershell -NoProfile -ExecutionPolicy Bypass -File scripts/ai/check-repository.ps1
    powershell -NoProfile -ExecutionPolicy Bypass -File scripts/ai/verify-environment.ps1

## 9. 更新策略

- Unity 官方插件：仅在验证新 Tag 后更新，不同步 main。
- MCP for Unity：先在一个 worktree 验证 Unity 2022.3、场景、Console、测试、截图和构建，再更新 manifest Tag。
- Python MCP 包版本必须与 UPM Tag 一致。
- Unity/URP/Input System 升级仍由独立批准的 Change 管理，AI 工具升级不得顺带升级游戏引擎。
- 每次升级保留旧版本 Tag、许可证、hash 和回滚方法。
