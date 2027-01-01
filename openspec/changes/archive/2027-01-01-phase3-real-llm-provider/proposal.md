# Proposal

## Why

玩家已经能在村庄里靠近 NPC 并自由发言，但确定性模板无法验证模型能否理解当次中文输入。根据 2026-12-31 的要求，拟让负责人在同一面板验证 DeepSeek 优先、Ollama 接替和两者都不可用时的真实体验，同时保留默认离线开发路径。

## What Changes

- 2027-01-01 负责人批准在本 Change 增加仓库外 `llm.local.json` 与无密钥示例。每项按环境变量、本地文件、默认值取值。DeepSeek 强制 HTTPS，仅允许明确的本机 HTTP 代理，禁重定向。Ollama 默认改为 `qwen2.5:3b`，仅补充告别约束与 leave 示例，意图仍由模型给出。

- 仅为玩家↔NPC 的自由输入和四个快捷短语增加可选真实 Provider。未选择时仍用确定性 Mock，指定单一服务时只调用该服务，显式 `auto` 才按 Key 可用性和请求结果选择 DeepSeek → Ollama。
- 两者共用非流式 Chat Completions 客户端。仅提交当次最小上下文，继续执行严格 JSON 校验、最多一次修复、取消、最新请求优先和过期结果隔离。给真实请求配置覆盖排队、回退和修复的总时限。
- 主面板与独立历史如实显示实际来源、意图和时间。失败可见、可手动重试，不生成替代台词，不自动下载模型。保护凭据与对话内容，禁止转发鉴权头。
- 自动化全程离线。真实联调由负责人配置环境，分别留存真实回复、回退及失败的脱敏证据。未执行项保持未验证。
- 不做 NPC↔NPC 真实台词或异步改造、记忆/RAG/Embedding、好感度、任务/委托或动作执行、存档、流式输出、工具调用、密钥设置界面、微调及其他供应商。

## Capabilities

### New Capabilities

无。沿用现有对话与名册能力。

### Modified Capabilities

- `llm-dialogue-provider` 解除玩家链路的全局离线限制，保留 Mock 与 NPC 社交离线要求，明确配置、真实协议、安全、超时、单向回退与修复计数。
- `village-npc-roster-ui` 将成功回复一律显示 `MOCK` 的约束限定到 Mock，规定外部来源、自动回退和安全失败的显示。

## Impact

- 拟在纯 C# `Hearthvale.LLM` 内扩展 Provider、调度与诊断，沿用 `ILLMProvider.GenerateAsync`、现有校验及内存历史。Presentation 仅调整 `NpcSimulationCoordinator` 和 `NpcDialoguePanelController` 的装配、释放与展示。保持程序集方向、世界权威和同步社交接口。
- 拟使用 Unity 2022.3.62f3c1 自带的 .NET API，经 Editor 和 Windows 验证，不引入新包，不改场景、Prefab、已有资产、ProjectSettings 或存档格式。切回 `mock` 并重启可恢复离线行为。
- 批准实施后同步 README、TDD、DECISIONS 与 AI 架构说明。不修改正式规格，不声明联调通过或 Phase 3 结项。
