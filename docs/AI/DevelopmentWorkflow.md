# Hearthvale AI 开发工作流

## 1. 任务前置检查

每个非平凡任务按顺序检查：

1. 用户当前明确指令。
2. AGENTS.md。
3. docs/ROADMAP.md 当前阶段和 Change。
4. 适用的 OpenSpec Change、正式 Specs。
5. docs/TDD.md、docs/DECISIONS.md、GDD。
6. 相关 docs/AI 文档和 Skill。
7. Git 状态与用户未提交改动。

发现需求、Spec、当前实现或文档冲突时停止相关修改并报告。

## 2. 游戏功能流程

    需求讨论 -> Proposal -> Design -> Specs -> Tasks -> 人工批准 -> Apply -> 测试与验收 -> Archive -> Git 提交

- 无人工批准不得进入 Apply。
- 任务勾选不等于验收。
- 只有实现和验收通过的功能才能同步正式 Specs 并 Archive。
- AI 工具链维护不属于游戏功能，但也必须保持边界、验证和记录。

## 3. 标准自主闭环

1. 分析项目与 Change 范围。
2. 找出最小可验证纵向切片。
3. 编写实现与测试。
4. 通过 Unity Editor 配置场景、Prefab 和组件。
5. 等待编译，读取 Console。
6. 修复第一个因果错误。
7. 执行定向测试。
8. 执行全量 EditMode 和 PlayMode。
9. 进入 Play Mode，读取运行状态并截图。
10. 执行构建和构建产物启动检查。
11. 清理临时对象与文件。
12. 生成报告并等待人工验收。

单个修复假设最多尝试三次。不得无限重试。

## 4. 工具优先级

| 场景 | 首选 |
|---|---|
| Unity 已打开且 MCP 正常 | unityMCP |
| 需要精确场景/Prefab/资源操作 | unityMCP |
| 需要全量 EditMode/PlayMode | scripts/ai/unity.ps1，先关闭 Editor |
| 需要 Windows 构建 | scripts/ai/unity.ps1 build-windows |
| 需要文件与源码修改 | 仓库文件工具 |
| 需要官方 Unity 知识 | Codex Unity 插件 using-unity Skill |
| 需要隔离语法验证 | validate_script + Assets 下 Unity 忽略目录 |

## 5. 统一命令

从仓库根执行：

    powershell -NoProfile -ExecutionPolicy Bypass -File scripts/ai/mcp-server.ps1 start
    powershell -NoProfile -ExecutionPolicy Bypass -File scripts/ai/mcp-server.ps1 status
    powershell -NoProfile -ExecutionPolicy Bypass -File scripts/ai/unity.ps1 start
    powershell -NoProfile -ExecutionPolicy Bypass -File scripts/ai/unity.ps1 test-editmode
    powershell -NoProfile -ExecutionPolicy Bypass -File scripts/ai/unity.ps1 test-playmode
    powershell -NoProfile -ExecutionPolicy Bypass -File scripts/ai/unity.ps1 build-windows
    powershell -NoProfile -ExecutionPolicy Bypass -File scripts/ai/check-repository.ps1
    powershell -NoProfile -ExecutionPolicy Bypass -File scripts/ai/verify-environment.ps1

MCP 服务状态接口：http://127.0.0.1:8080/health

## 6. 证据要求

- 编辑器和运行日志放在 .ai-tools/logs，共享受版本控制的正式证据放 docs/evidence。
- 测试结果 XML 必须保留总数、通过、失败、跳过和耗时。
- 截图必须是实际 Game View 或构建产物画面。
- 构建证据包含输出路径、文件大小、哈希和启动结果。
- 最终报告区分已验证、未验证和已知限制。

## 7. Worktree 并行开发

创建 worktree：

    powershell -NoProfile -ExecutionPolicy Bypass -File scripts/ai/new-worktree.ps1 -Name <name>

默认位置 D:\codes\Unity\Hearthvale-worktrees\<name>，分支 codex/<name>。

规则：

- 每个 worktree 独立 Library、Temp 和 Unity 进程。
- 不共享 Unity 缓存。
- 不在两个 worktree 并行编辑同一场景、Prefab 或 ScriptableObject。
- 不自动删除 worktree，不自动提交或推送。

## 8. 停止条件

出现以下情况停止相关实现并报告：

- 未获批准或需求冲突。
- 必须修改第三方源码、ProjectSettings 或正式 Spec 才能继续。
- 当前用户未提交修改与目标不可分离。
- 三次修复仍无法通过同一错误。
- Unity 许可证、模块、网络或服务不可用且无本地替代。
- 测试或运行证据无法取得，但任务验收依赖它。
