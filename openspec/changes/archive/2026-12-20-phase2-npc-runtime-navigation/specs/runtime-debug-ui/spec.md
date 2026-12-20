# Spec Delta

## ADDED Requirements

### Requirement: Runtime debug UI exposes minimal NPC navigation state

现有 Runtime Debug UI SHALL 提供明确标注为开发调试的 NPC Navigation 区，显示唯一 NPC 的稳定 ID、职业、当前位置、当前目标地点、导航状态和最近失败原因。该区域 MUST 从 NPC 运行时读取状态，不得直接读取并暴露场景层级，也不得把调试信息当作 NPC 自主知识或决策结果。

#### Scenario: Live NPC state is visible
- **WHEN** 正式 Village 启动且唯一农夫 NPC 初始化成功
- **THEN** 调试区显示该 NPC 的 `NpcId`、农夫职业、实时世界位置、当前目标地点、`Idle/PathPending/Moving/Arrived/Failed/Cancelled` 状态和最近失败原因

#### Scenario: Stable state does not churn display
- **WHEN** NPC 状态、位置、目标与失败原因在连续帧内没有变化
- **THEN** 调试区不重复改写相同文本，也不逐帧分配新的状态字符串

#### Scenario: Navigation unavailable is visible
- **WHEN** 本地 NavMesh 缺失/过期、NavMesh Loader/Location Registry/session 失效或 NPC 初始化失败
- **THEN** 调试区显示明确不可用状态与失败/恢复原因，禁用会产生移动的控件，不显示伪造的 Active 或 Moving 状态；有效 session/NavMesh/Registry 重建后显示重新绑定后的真实状态

### Requirement: Runtime debug UI routes NPC commands through the navigation boundary

NPC 调试区 SHALL 通过实际 UGUI/Input System 按钮路径选择已注册室外 `AnchorId`、发起移动、取消移动并触发明确标注的开发测试路线。按钮 MUST 调用与游戏系统相同的 NPC 导航命令入口，不得直接写 Transform、创建临时路径或跳过合法性检查。

#### Scenario: Valid target selection submits a real command
- **WHEN** 用户通过实际 `Button.onClick` 路径选择有效锚点并提交移动
- **THEN** 导航系统以该 `AnchorId` 接到命令，UI 在同一状态源中显示目标替换、PathPending、Moving、Arrived 或 Failed 结果

#### Scenario: Restarting or cancelling uses the same commands
- **WHEN** NPC 正在移动时，用户通过调试按钮取消或选择另一有效锚点
- **THEN** 当前路径被取消或替换，旧结果不再驱动 NPC，Transform 没有被 UI 直接写入

#### Scenario: Test routes are visibly development-only
- **WHEN** 用户触发内置导航测试路线
- **THEN** UI 明确标注这是开发调试命令，不得显示为农夫需求、Utility AI、Behavior Tree 或 LLM 自主选择，也不得在测试路线完成后声称自主决策已实现

### Requirement: NPC debug controls respect authoritative time, camera modes and lifecycle

NPC 调试区 MUST 只观察并由同一权威 `WorldClock` 与 Camera Mode 状态驱动，不得暂停、恢复、改变倍率或切换摄像机来伪造 NPC 行为。Pause、1x、2x、4x、10x 变化时 MUST 复用现有时间控制入口；场景卸载、NPC 初始化失败或 UI 禁用后 MUST 释放按钮监听与状态引用。

#### Scenario: Pause and scale tests reflect the existing runtime
- **WHEN** 用户通过现有 Pause 与 `1x/2x/4x/10x` 控件改变模拟状态并观察 NPC 调试区
- **THEN** NPC 状态、位置、动画和命令进度按同一权威时间契约变化，调试区不创建第二时钟或覆盖所选倍率

#### Scenario: Camera mode changes leave the same NPC observable
- **WHEN** 用户在 Resident 与 Observer 模式之间切换
- **THEN** 调试区仍显示同一个 NPC、同一命令与同一状态，调试操作不直接控制 Camera 或 Player 输入

#### Scenario: Reload or disable leaves no stale controls
- **WHEN** Village 卸载并重新加载，或 NPC 协调器与调试区被禁用后重新启用
- **THEN** 旧按钮监听与 NPC/Registry/NavMesh/session 引用全部释放，旧场景按钮不能再向新场景或已释放对象提交命令；重新启用后重新绑定当前有效运行时，不显示旧 Revision/目标

