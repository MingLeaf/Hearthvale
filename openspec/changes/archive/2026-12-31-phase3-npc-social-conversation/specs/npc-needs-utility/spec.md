# Spec Delta

## ADDED Requirements

### Requirement: Conversation hold suspends routine decisions and movement without changing Needs or Utility rules

NPC↔NPC 对话期间，被 hold 的 NPC 的 Routine SHALL 暂停决策与移动：hold 期间 MUST NOT 发起 Utility 决策、MUST NOT 提交新的导航、MUST NOT 直接写 Transform、MUST NOT 改变锚点占用，其小时决策点 MUST 延迟而非丢弃。释放 hold 时 MUST 由既有 `TryAdvanceTo` 按当前权威时间补算需求并重新决策，且 MUST NOT 强制回到原锚点。Needs/Utility 评分与衰减规则、占用语义 MUST NOT 被修改；hold 仅对处于静止驻留（`Doing`）的 NPC 可用，导航中或离开类状态 MUST NOT 被 hold，场景卸载或重绑 MUST 清除 hold。

#### Scenario: Hold suspends decisions and movement

- **WHEN** 一名处于 `Doing` 的 NPC 被 hold 并跨多个稳定帧
- **THEN** 期间不产生 Utility 决策、不提交导航、不移动、不直接写 Transform，也不改变锚点占用

#### Scenario: Deferred hour-boundary decision is processed once on release

- **WHEN** 被 hold 的 NPC 在对话期间跨越一个整点边界
- **THEN** 该边界决策不在 hold 期间执行，而在释放 hold 后经由既有补算恰好处理一次，不被丢弃也不重复

#### Scenario: Release catches up needs and re-decides

- **WHEN** 经过一段模拟时长后释放 hold
- **THEN** 既有 `TryAdvanceTo` 按当前权威时间与当前活动速率补算 Needs 并重新决策，NPC 不被强制送回原锚点

#### Scenario: Non-stationary or leaving NPCs cannot be held

- **WHEN** 一名 NPC 处于导航中（非 `Doing`）或离开/回家类关键状态
- **THEN** 该系统不会对其应用对话 hold

#### Scenario: Shutdown or rebind clears any hold

- **WHEN** 场景卸载、组件禁用再启用或会话重绑发生时该 NPC 仍处于 hold
- **THEN** hold 状态被清除，重绑后不继承旧 hold 或旧待补算状态

#### Scenario: Hold introduces no conversation activity or need-rate change

- **WHEN** 检查被 hold NPC 期间与释放后的 Needs 计算
- **THEN** 不存在新的“对话”活动类型或对话专用需求速率，Needs 仅按既有时间积分规则变化