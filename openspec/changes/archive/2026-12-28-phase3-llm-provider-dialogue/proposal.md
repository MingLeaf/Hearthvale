# Proposal

## Why

正式 Village 的五名 NPC 已经有真实 Needs/Utility/日程/导航行为，但名册面板的“打招呼”“闲聊”“询问”“告别”四个对话按钮仍是禁用占位，历史区永远显示“暂无对话记录”。项目需要一个最小、可测试、不会污染权威世界状态的 LLM 纵向切片：先以纯 C# 抽象、确定性 Mock Provider、异步调度、结构化输出校验和每 NPC 内存历史打通“点击按钮 → 看到有来源标注的 Mock 回复”，为后续真实 Provider、记忆与委托保留干净的接入边界，同时明确不伪装成真实 LLM 或已执行行为。

## What Changes

- 新增纯 C# 程序集 `Hearthvale.LLM`（`noEngineReferences`，仅依赖 `Hearthvale.Core`）：
  - `ILLMProvider` 与确定性 `MockLLMProvider`；后者可注入延迟、超时、取消协作、异常与非法输出，不接真实 API 或网络。
  - 异步请求调度器：有界队列、并发上限、单请求总超时、`CancellationToken`、异常分类、版本/请求/会话过期检测，以及由主线程显式取走完成结果的回调边界。
  - 结构化对话响应 `{text, intent: "continue" | "leave"}` 的零第三方依赖解析与校验，包含去角色名前缀、长度上限、括号动作拒绝、最近三条自身台词重复检测、非法输出最多一次修复重试；最终失败以明确失败状态呈现，不伪装为正常模型回复。
  - 每 NPC 独立的内存对话历史模型，记录说话者、文本、意图、来源 Provider/固定选项、权威时间快照与失败原因；不持久化，不包含记忆或好感度。
- 修改玩家可见 NPC 面板的对话区：
  - 四个既有中文按钮启用为固定台词入口，按当前选中 NPC 的名字与职业构造最小请求，显示 Mock 回复与来源标注。
  - 用按 NPC 隔离的历史显示替换空状态占位；失败、超时、取消与“被新请求取代”在对应 NPC 历史中可见且可再次点击重试。
  - 通过独立 Presentation 控制器处理按钮、主线程完成队列与 UI 刷新；切 NPC 不串话、连点最新优先、场景卸载取消并丢弃旧完成，稳定帧不重算历史文本。
- `RuntimeScenePolicy` 与场景/策略测试增加新控制器的精确路径批准；既有名册、观察对焦、五名 NPC 行为和旧调试面板保持不变。
- 明确不做：真实 DeepSeek/Ollama/任意网络调用、API Key、自由文本输入、记忆/RAG/反思、好感度、委托/动作执行、存档、语音、玩家 HUD 重做、NPC 间对话、Behavior Tree；不修改 `WorldClock`、`WorldRuntimeSession`、Player、Camera、导航位移或 Needs/Utility/日程。

## Capabilities

### New Capabilities

- `llm-dialogue-provider`: 纯 C# Provider 抽象、确定性 Mock、异步有界调度、超时/取消/异常/过期语义、结构化响应解析与一次修复重试、每 NPC 内存历史，以及不得阻塞主线程或修改权威世界的边界。

### Modified Capabilities

- `village-npc-roster-ui`: 将“对话按钮与历史仅为无功能占位”的要求替换为可由玩家触发、带 Mock 来源标注、失败可见、可重试且按 NPC 隔离的内存对话交互；保留只读模拟详情、中文显示、观察对焦以及不产生 NPC 行为副作用的要求。

## Impact

- 代码与程序集：新增 `Assets/_Project/Scripts/LLM/` 与 `Hearthvale.LLM.asmdef`；`Hearthvale.Presentation` 和测试程序集增加对 `Hearthvale.LLM` 的引用；新增 Presentation 对话面板控制器并调整 `NpcRosterView`/`RuntimeScenePolicy` 的职责与测试。
- 场景与 UI：仅在 Apply 获批后，通过 Unity Editor 在现有 `Village/DebugCanvas/NpcRosterPanel` 上挂接新控制器并绑定现有四个按钮与历史文本；不新增 Prefab、头像、字体或第三方资源。无场景改动则无法完成面板接线，回滚时移除新组件/绑定并恢复占位逻辑即可。
- 依赖与兼容性：不新增包依赖、SDK、原生库或 API Key；仅使用 Unity 2022.3 可用的 BCL 与现有 Noto Sans SC TMP 字体。
- 数据与存档：历史仅存在于当前面板运行实例的内存中，场景重载即清空；没有数据库、存档格式或迁移。
- 架构：依赖方向为 `Core <- LLM`、`Core/Agents/World/LLM <- Presentation`；LLM 层不引用 Unity，后台线程不触碰任何 Unity 对象，Presentation 只在主线程排空完成结果并写入 UI。