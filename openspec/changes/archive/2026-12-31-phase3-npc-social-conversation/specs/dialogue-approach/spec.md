# Spec Delta

## ADDED Requirements

### Requirement: Dialogue submission to a busy NPC is rejected before approach begins

当目标 NPC 正参与 NPC↔NPC 对话时，玩家在居民模式提交快捷短语或自由文本 MUST 在启动自动接近与提交对话请求之前被拒绝并显示可见原因；MUST NOT 启动自动接近、MUST NOT 移动玩家、MUST NOT 提交对话请求、MUST NOT 写历史，且 MUST NOT 改变正在进行的 NPC↔NPC 对话。该限制 MUST 同时适用于已处于交谈距离内与距离外两种情形。

#### Scenario: Out-of-range submission to a busy NPC does not start approach

- **WHEN** 玩家与正在 NPC↔NPC 对话的目标 NPC 距离大于交谈距离并提交快捷短语或自由文本
- **THEN** 面板显示可见拒绝原因，不启动自动接近、不移动玩家、不提交对话请求，目标 NPC 的对话继续

#### Scenario: In-range submission to a busy NPC does not submit

- **WHEN** 玩家与正在 NPC↔NPC 对话的目标 NPC 距离在交谈距离内并提交快捷短语或自由文本
- **THEN** 面板显示可见拒绝原因，不提交对话请求、不写历史，目标 NPC 的对话继续

#### Scenario: Ongoing NPC-to-NPC conversation is untouched by the rejection

- **WHEN** 玩家对一名正在 NPC↔NPC 对话中的 NPC 发起被拒的提交
- **THEN** 该 NPC↔NPC 对话的双方、台词序列、时长与结束条件均保持不变

### Requirement: Approach arrival re-validates the target before submitting

自动接近到达时、在真正提交对话请求之前，系统 MUST 再次校验目标 NPC 是否已参与 NPC↔NPC 对话。若目标在接近途中变为忙碌，则 MUST 以可见原因拒绝、保留玩家草稿、MUST NOT 写历史、MUST NOT 提交请求，并 MUST NOT 打断目标 NPC 正在进行的 NPC↔NPC 对话；若目标仍空闲则按既有契约正常提交。

#### Scenario: Target becomes busy during approach and arrival rejects

- **WHEN** 玩家提交时目标空闲并开始自动接近，接近途中目标进入了 NPC↔NPC 对话，玩家到达
- **THEN** 到达回调再次校验并以可见原因拒绝，保留草稿、不写历史、不提交请求，且不打断该 NPC↔NPC 对话

#### Scenario: Target remains free and arrival submits normally

- **WHEN** 玩家自动接近到达时目标 NPC 仍空闲且未参与任何对话
- **THEN** 系统按既有契约正常提交原对话请求并显示待处理与后续回复或失败

#### Scenario: Arrival rejection restores player control

- **WHEN** 到达回调因目标忙碌而拒绝
- **THEN** 自动接近结束并恢复玩家输入控制，不瞬移、不重试、不进入新的自动接近