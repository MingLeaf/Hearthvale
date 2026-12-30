# Spec Delta

## ADDED Requirements

### Requirement: Player control authority can delegate to bounded automatic approach

玩家自动接近 MUST 仍由 `PlayerController`/`PlayerMotor` 唯一驱动 `CharacterController`，复用既有子步、重力、碰撞与动画契约。接近期间玩家主动移动或冲刺输入 MUST 立即取消接近并恢复输入权威；`SetControlEnabled(false)`（含切换观察模式）MUST 取消接近；接近 MUST NOT 直接写 Transform、传送或吸附玩家；接近的位移与超时 MUST 遵守 WorldClock 暂停与倍率；接近到达、失败或取消后玩家 MUST 立即回到正常输入控制。

#### Scenario: Approach moves only through CharacterController under WorldClock time

- **WHEN** 自动接近在 `1x` 或 `4x` 下运行且世界未暂停
- **THEN** 玩家只经 `CharacterController.Move` 沿路径位移，动画速度来自实际位移；暂停时位移冻结，恢复后从原位置继续，不建立第二时钟

#### Scenario: Manual movement input cancels approach and restores input authority

- **WHEN** 自动接近进行中玩家按下移动键或冲刺
- **THEN** 接近立即取消，玩家不瞬移，随后按玩家输入移动，且不提交被取消的对话请求

#### Scenario: Disabling player control cancels approach

- **WHEN** 自动接近进行中 `SetControlEnabled(false)` 被调用（包括请求切换观察模式）
- **THEN** 接近立即取消，玩家水平速度清零并保持原地，恢复控制后不自动续接近

#### Scenario: Approach never teleports or writes Transform directly

- **WHEN** 自动接近开始、行进、重算或结束
- **THEN** 玩家位置变化只来自 `CharacterController` 位移，不存在直接设置 Transform 位置、吸附 NavMesh 或传送

### Requirement: Text input focus suppresses gameplay input

当已批准的文本输入控件（TMP InputField）获得焦点时，玩家 Gameplay 输入（Move/Sprint）MUST 被抑制且 MUST NOT 驱动角色移动；失去焦点后 MUST 以当前设备状态重新建立意图，不重放旧输入。该抑制 MUST 与观察相机既有的文本焦点抑制一致，并覆盖手动输入取消接近的判定。

#### Scenario: Typing in the dialogue input does not move the player

- **WHEN** 居民模式下玩家选中对话输入框并键入包含 WASD 的文字或按下 Left Shift
- **THEN** 玩家角色不移动、不冲刺，接近不被误判为手动移动输入

#### Scenario: Leaving the input field restores fresh input

- **WHEN** 玩家从输入框取消焦点后按下移动键
- **THEN** Gameplay 输入以当前设备状态重新生效，玩家按新输入移动，不重放聚焦期间的按键
