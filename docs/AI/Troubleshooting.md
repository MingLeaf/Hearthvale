# Hearthvale AI 环境故障处理

## 1. 先收集事实

按顺序检查：

1. unityMCP health：http://127.0.0.1:8080/health
2. MCP 实例资源：mcpforunity://instances
3. Editor 状态资源：mcpforunity://editor/state
4. Unity Console 错误和 stack trace
5. .ai-tools/logs/unity-editor.log
6. .ai-tools/logs/unity-mcp.stdout.log 与 stderr.log
7. Git 状态和最近修改

MCP 工具握手成功但没有 Unity 实例，不等于 Editor 自动化已完成连接。

## 2. PowerShell 被错误重定向到 WSL

观察到的症状：

- 命令没有真正执行。
- 输出出现 WSL networkingMode NAT 或 Access denied 信息。
- 普通 PowerShell 文件读取卡住并最终失败。

处理：

- 使用显式 PowerShell：
    powershell.exe -NoProfile -NonInteractive
- 在 Codex 工具中避免 login shell 与 bash shell 混用。
- 所有项目脚本使用 Windows PowerShell 语义和绝对 Windows 路径。
- 不使用 WSL 路径执行 Unity 或项目脚本。

## 3. unityMCP 服务未启动

检查：

    powershell -NoProfile -ExecutionPolicy Bypass -File scripts/ai/mcp-server.ps1 status

启动或重启：

    powershell -NoProfile -ExecutionPolicy Bypass -File scripts/ai/mcp-server.ps1 restart

常见原因：

- 8080 端口被其他程序占用。
- PYTHONPATH 未指向 .ai-tools/python-packages。
- 现有 Conda Python 路径变化。
- 旧 Python 进程仍在运行但 PID 文件过期。

查看日志：

    Get-Content .ai-tools/logs/unity-mcp.stderr.log -Tail 100
    Get-Content .ai-tools/logs/unity-mcp.stdout.log -Tail 100

## 4. MCP 服务正常但无 Unity 实例

验证资源：

    mcpforunity://instances

若 instance_count 为 0：

1. 确认 Unity 已完整打开 Village。
2. 打开 Window > MCP for Unity。
3. 检查 Server Status 与 Unity Bridge。
4. 点击 Start Bridge 或 Auto-Setup。
5. 等待 Editor 编译和 Domain Reload 完成。
6. 重新读取 Editor 状态。

本项目有 AiEnvironmentBootstrap.cs，正常情况下 Editor 加载后会将传输设为 HTTP 并启动 Bridge。若新脚本刚加入而 Editor 尚未刷新，正常关闭并重开 Unity 以触发编译。

## 5. UPM 包导入失败

检查：

- Packages/manifest.json 的 MCP Tag 是否仍为 v10.3.0。
- Packages/packages-lock.json 是否存在 com.coplaydev.unity-mcp。
- Library/PackageCache/com.coplaydev.unity-mcp@... 是否生成。
- Git 是否可从 Unity 进程环境访问。
- Console 是否报告 package resolution 或 compilation 错误。

不要直接修改 Library/PackageCache 第三方源码。回滚时改回 manifest 固定版本并让 Unity 重新解析。

## 6. Editor 编译错误

1. 读取 Console 第一条 CS 错误。
2. 使用 validate_script 检查目标脚本。
3. 修复项目自有源码。
4. 请求 refresh_unity。
5. 等待 mcpforunity://editor/state 中 compilation 完成。
6. 再进入测试或 Play Mode。

隔离错误检测可以在 Assets 下以波浪号结尾的 Unity 忽略目录创建临时脚本，完成验证后删除。不得把故意错误文件留在主工程。

## 7. 测试命令报告 Editor 已打开

批量测试和构建会独占 Unity 项目。

处理：

1. 保存需要保存的工程修改。
2. 正常关闭 Unity Editor。
3. 确认 Get-Process Unity 无实例。
4. 重新运行 scripts/ai/unity.ps1 test-editmode、test-playmode 或 build-windows。

不要强制终止带有未保存修改的 Unity。

## 8. Play Mode 或截图失败

- 确认 Editor 状态 play_mode.is_playing。
- 等待场景初始化结束。
- 读取 Console 是否有初始化异常。
- 使用 manage_camera action screenshot，输出到 docs/evidence。
- 截图请求可能是异步的，等待文件出现后再检查。
- 若 Game View 被最小化或没有渲染，先恢复 Editor 窗口。
- 结束验收后必须 stop Play Mode。

## 9. 测试失败或跳过

- 读取 EditMode 或 PlayMode XML。
- 区分 Failed、Skipped、Inconclusive 和 Not Run。
- 显式 Ignore 必须有原因。
- 不允许通过删测试、改断言或关闭日志解决产品错误。
- 修复后先跑目标测试，再跑全量相关套件。

## 10. Windows 构建失败

检查：

1. Windows Standalone Support 是否安装。
2. Build Settings 是否有启用场景。
3. CommandLineBuild 是否可编译。
4. .ai-tools/logs/build-windows.log 第一条错误。
5. 输出路径是否在 D 盘且可写。
6. 关闭 Editor 后重试。

构建成功不等于发布验收。必须启动 Hearthvale.exe、观察画面并检查 Player log。

## 11. 缺失 .meta 或敏感文件

运行：

    powershell -NoProfile -ExecutionPolicy Bypass -File scripts/ai/check-repository.ps1

- 缺失 .meta：让 Unity 重新导入或恢复正确文件，不手工生成随机 GUID。
- 第三方源码变化：停止并报告，不覆盖。
- 敏感文件：立即移除并轮换已暴露密钥，不把内容写入报告。

## 12. Unity 自动迁移 EditorSettings

Unity 2022.3.62f3c1 打开旧基线工程时，可能把 ProjectSettings/EditorSettings.asset 从 serializedVersion 11 自动升级到 12。

处理规则：

- 这是 ProjectSettings 变化，未经批准不得静默保留或提交。
- 将生成文件保存到 .ai-tools/backups 后再恢复 Git HEAD 基线。
- 若同一迁移每次打开都出现，需要单独建立维护 Change，审查序列化字段、Play Mode 设置和团队兼容性后再批准。
- 不要用 Git skip-worktree 或过滤器隐藏该变化。
