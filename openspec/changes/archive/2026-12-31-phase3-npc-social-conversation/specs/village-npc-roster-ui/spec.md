# Spec Delta

## ADDED Requirements

### Requirement: NPC-to-NPC records are shown read-only in roster history

NPC 面板的主面板历史区与独立历史面板 SHALL 只读显示所选 NPC 的 NPC↔NPC 记录，并标明对方、来源“NPC 对话”、意图（如有）与权威时间；这些记录同样服从最近 `3` 条 + “… 更早 N 条”与每 NPC `128` 上限。显示 MUST NOT 允许玩家加入或改变对话，稳定帧 MUST NOT 逐帧重复格式化或重新布局。

#### Scenario: History shows NPC-to-NPC lines with counterpart labels

- **WHEN** 玩家选中一名刚参与过 NPC↔NPC 对话的 NPC 并查看主面板或历史面板
- **THEN** 记录以只读方式显示，其他 NPC 台词带对方名字，来源标注为“NPC 对话”，并显示意图（如有）与权威时间

#### Scenario: Main panel keeps latest three with older count

- **WHEN** 所选 NPC 拥有超过 3 条混合的玩家对话与 NPC↔NPC 记录
- **THEN** 主面板只显示最近 3 条并提示“… 更早 N 条”，完整记录仍可在独立历史面板查看

#### Scenario: Read-only display cannot join or alter the conversation

- **WHEN** 玩家在历史面板上查看正进行中的 NPC↔NPC 记录
- **THEN** 面板不提供加入或改变该对话的入口，对话状态与记录保持不变

#### Scenario: Stable history display does not churn

- **WHEN** 历史、选中项与进行状态在连续稳定帧内不变
- **THEN** 历史文本不重复格式化、不重复布局，也不产生台词或 Provider 调用

### Requirement: Player submission to a busy NPC shows a visible rejection and writes no history

当所选目标 NPC 正参与或即将参与 NPC↔NPC 对话时，玩家提交快捷短语或自由文本 MUST 在面板显示可见拒绝原因（如“{name}正在和{other}交谈，稍后再试”），且 MUST NOT 提交请求、MUST NOT 写历史、MUST NOT 进入待处理；若提交时目标空闲但接近途中目标进入对话，则到达前再次校验并同样拒绝（保留草稿），MUST NOT 打断该 NPC↔NPC 对话。

#### Scenario: Quick phrase to a busy NPC is rejected visibly

- **WHEN** 目标 NPC 正在 NPC↔NPC 对话中，玩家点击任一快捷短语
- **THEN** 面板显示可见拒绝原因，该 NPC 历史与待处理状态保持不变

#### Scenario: Free text to a busy NPC is rejected without history

- **WHEN** 目标 NPC 正在 NPC↔NPC 对话中，玩家发送合法自由文本
- **THEN** 面板显示可见拒绝原因，不写历史、不进入待处理，对话继续不受影响

#### Scenario: Arrival-time rejection keeps the draft and writes no history

- **WHEN** 玩家提交时目标空闲并在自动接近途中目标进入 NPC↔NPC 对话，玩家到达后再次校验被拒
- **THEN** 面板显示可见拒绝原因，输入草稿保留、不写历史、不进入待处理，目标 NPC↔NPC 对话继续不受影响