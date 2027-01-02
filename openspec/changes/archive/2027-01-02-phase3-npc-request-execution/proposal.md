# Proposal

## Why

Phase 3 已能用自由文本对话，当前仍缺少从玩家发言到 NPC 实际移动的验证链。窗口 18 拟让玩家看到当前对话对象接受、拒绝或执行一条赴约请求，为路线图的「至少一条自然语言请求触发可观察的合法游戏行为」提供验收依据。

## What Changes

- 玩家可请当前对话对象去村内指定公开地点等一会儿。Provider 在同一条结构化回复中提出候选，游戏决定是否接受，拒绝时显示明确的系统说明。
- NPC 等玩家对话释放，再经现有导航前往目标、停留 30 模拟秒并恢复日常。休息优先，正在进行的玩家和 NPC↔NPC 对话优先，同一 NPC 只保留一条请求。
- Mock 支持确定性的中文请求识别与离线验证。DeepSeek 和 Ollama 复用现有单轮提示、权限和调度，仅扩展候选字段及公开地点键。
- 范围限于一条运行时赴约指令。任务系统、委托账本、奖励、好感度、记忆及存档、多 NPC 协作、物品、经济和通用动作框架留在本 Change 之外。

## Capabilities

### New Capabilities

- `npc-request-execution` 定义请求受理、公开目的地、对话释放、运行时执行、恢复和可见结算。

### Modified Capabilities

- `llm-dialogue-provider` 扩展玩家自由输入的可选候选字段、非法候选修复与外部 Provider 提示，明确对话层与游戏受理的边界。
- `npc-social-conversation` 将已有赴约请求的 NPC 排除出新配对候选。

## Impact

- 沿用现有 `Hearthvale.LLM`、`Hearthvale.Agents` 与 `Hearthvale.Presentation` 的依赖方向，在 Coordinator 接入显式运行时所有权；沿用正式 Village、现有导航与对话历史区域。
- 旧双字段响应兼容。赴约状态随运行时生命周期清空，场景、Prefab、资源、程序集引用、第三方依赖和存档格式均沿用现状。若需回滚，可整项移除赴约接线与协议增量，按原有双字段对话运行，无数据迁移。
