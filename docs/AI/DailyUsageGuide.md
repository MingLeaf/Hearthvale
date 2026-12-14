# Hearthvale AI 日常使用指南

## 1. 每天启动

最简单的方式：双击桌面的 Hearthvale AI 快捷方式。

它会自动完成：

1. 启动 unityMCP。
2. 如果 Unity 尚未打开，则打开 Hearthvale 工程。
3. 等待 MCP 与 Unity 建立连接。
4. 运行环境检查并显示结果。

也可以在 PowerShell 中运行：

    scripts\ai\start.cmd

或：

    powershell -NoProfile -ExecutionPolicy Bypass -File scripts/ai/start.ps1 -Interactive

注意：Unity 首次打开可能自动迁移 ProjectSettings/EditorSettings.asset。该变化需要人工批准后才能保留，不能静默提交；详见 Troubleshooting。

之后再启动 Codex，或新建 Codex 会话。首次安装或服务晚于 Codex 启动时，需要重启一次 Codex，让 MCP 工具进入会话。

如果快捷方式丢失，可重新创建：

    powershell -NoProfile -ExecutionPolicy Bypass -File scripts/ai/install-shortcut.ps1

## 2. 任务提示词模板

### 功能开发

    使用 unity-feature 和 unity-test。先核对 docs/ROADMAP.md 与当前已批准 OpenSpec Change，在批准范围内实现“玩家与 NPC 的最小对话交互”。通过 Unity MCP 配置场景和组件，读取 Console 并修复编译错误，运行 EditMode/PlayMode，进入 Play Mode 做实际交互和截图验收。不要提交或推送。最终报告修改文件、测试结果、截图路径、未验证项和风险。

### Bug 修复

    使用 unity-debug。复现 Village 中玩家在桥面边缘卡住的问题。先读取 Unity Editor 状态、Console 和日志，找出最早因果错误；只做最小修复并添加回归测试。进入 Play Mode 实际复现和验证修复，截图记录结果。最多尝试三个修复假设，超过则报告阻塞。不要通过屏蔽错误或跳过测试完成。

### UI 搭建

    使用 unity-ui 和 unity-playtest。为 Village 增加一个委托对话 HUD，沿用现有 uGUI + TextMeshPro，不引入 UI Toolkit。通过 Unity MCP 创建布局和组件，保持 UI 不直接写游戏状态。在 1920x1080 下进入 Play Mode，验证布局、输入焦点、文本裁切和按钮点击，保存 Game View 截图并报告不能覆盖的分辨率风险。

### 关卡设计

    使用 unity-scene 和 unity-asset。在当前批准的 Change 范围内，用 Unity MCP 在 Village 河岸增加一条可通行小路和三个空间锚点。不得重生成作者场景，保留 .meta、GUID、Prefab 引用和现有 Camera/WorldRuntime/Player。运行场景完整性测试和实际 Play Mode 通行检查，保存截图并列出未验收的碰撞区域。

### 性能优化

    使用 unity-optimize 和 unity-playtest。对 Village 当前构建做基线 Profiler 测量，分别记录 CPU、GC Alloc、渲染和物理开销。选择最大瓶颈做一个有边界的优化，再用相同场景和设置复测。没有真实测量不得给出性能提升百分比。运行回归测试并进入 Play Mode 检查视觉结果。

### 自动化测试

    使用 unity-test。为当前修改识别缺失的 EditMode/PlayMode 覆盖，补充最小回归测试。运行全量套件，读取 XML 总数、通过、失败、跳过、耗时和 Ignore 原因。若失败，先用 unity-debug 修复根因，再重跑。不得改弱断言来换取通过。

### 代码审查

    使用 unity-review。审查当前工作区相对 Git HEAD 的 diff，重点检查 OpenSpec 范围、权威世界边界、LLM 合法性校验、异步取消/超时/过期结果、私人认知隔离、场景/Prefab/.meta 影响、测试真实性和敏感信息。按 blocker/high/medium/low 输出 findings，并区分本轮用户已有修改与本次建议。

### 构建发布

    使用 unity-build。关闭 Editor 后构建 Windows Development Player，检查 Build Settings、日志、产物大小和 hash，实际启动 Hearthvale.exe 并观察 Village 加载。保存 Player log 摘要和高层结果。若 Windows 模块或许可证不可用，报告环境阻塞，不切换到未批准平台。

### 文档维护

    使用 unity-documentation。根据本轮实际代码、测试、截图和 Git diff 更新 docs/AI 与 docs/evidence。不得把未执行的命令写成已验证，不修改 docs/ROADMAP.md 或正式 Specs，除非用户明确批准。

## 3. 验收提示规则

始终要求 Codex：

- 实际编译并读取 Console。
- 执行定向和全量相关测试。
- 进入 Play Mode 或启动构建产物。
- UI 任务获取真实截图。
- 报告 Ignore/Skip 原因。
- 明确列出未验证项和风险。
- 不自动提交、推送或归档。

## 4. 常见停止条件

- 当前 Change 未获人工批准。
- 需求与正式 Spec 冲突。
- 需要修改第三方源码或扩权。
- Unity 许可证、模块或 MCP 服务不可用。
- 三次修复仍不能解决同一错误。

遇到这些情况应停止相关实现并请求人工决策，而不是继续猜测。
