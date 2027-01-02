# Spec Delta

## MODIFIED Requirements

### Requirement: Pairing selection is deterministic and proximity-gated

选择层 SHALL 仅把同时满足以下条件的 NPC 对视为候选：双方都静止驻留（`Doing` 且非导航中）、都不在对话中、双方均无已受理且未结算的赴约请求、双方冷却已过、且水平距离 ≤ 约 `4m`。候选选择 MUST 确定性（最近优先，`NpcId` 作 tie-break），评估 MUST 低频或事件驱动而非每帧轮询；相同世界快照 MUST 产生相同配对与发起者，且不引入新的动机系统。

#### Scenario: Nearest eligible pair starts a conversation

- **WHEN** 一名 NPC 与两名以上同样合格的 NPC 都满足距离、驻留、空闲与冷却条件
- **THEN** 系统按最近优先、`NpcId` tie-break 确定性选出唯一一名对象并开始对话

#### Scenario: Non-stationary NPCs are excluded

- **WHEN** 一名候选 NPC 正处于导航中（非 `Doing` 驻留）
- **THEN** 该 NPC 不进入候选，不会被选为发起者或对象

#### Scenario: Distance, busy, and cooldown gate candidates

- **WHEN** 两名 NPC 距离大于阈值，或任一方已在对话中，或任一方仍在冷却期
- **THEN** 该对不开始新的对话

#### Scenario: Same snapshot yields the same pairing

- **WHEN** 以完全相同的世界快照、位置、驻留状态与冷却重复评估选择
- **THEN** 两次得到相同的配对对象与发起者，不因帧时序或字典顺序而变化

#### Scenario: Selection is not evaluated every frame

- **WHEN** 世界在无相关状态变化下连续推进多个稳定帧
- **THEN** 选择评估按低频节拍或事件触发发生，而不是每帧轮询，也不产生逐帧分配

#### Scenario: RS01 Accepted requests exclude both sides of new pairings

- **WHEN** 一名本来满足距离、需求、驻留和冷却条件的 NPC，处于赴约等待释放、行走或停留，且接着进入请求终态
- **THEN** 赴约期间不能成为新配对的发起人或对象；终态后恢复正常候选规则，已存在的邀请或活跃会话不会被赴约打断
