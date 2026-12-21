# npc-daily-routine Specification

## Purpose

为单名 NPC 提供由权威游戏时间驱动的确定性日常作息，使玩家无需调试命令即可观察工作、回家与跨日循环，同时保持现有导航、时间与场景边界不变。

## Requirements

### Requirement: Mira follows a deterministic daily routine

米拉 SHALL 按权威游戏时间执行固定日常作息：08:00（含）至 17:00（不含）意图为停留在 `anchor.farm.field_work`；17:00（含）至次日 08:00（不含）意图为前往并停留在 `anchor.farm.house_entrance`；次日 08:00 意图回到 `anchor.farm.field_work`。该作息 MUST 只由配置与权威时间决定，不得依赖 LLM、Needs、Utility AI、Behavior Tree、玩家输入或调试按钮。

#### Scenario: Work period stays at the farm field

- **GIVEN** 米拉的日程配置有效且权威时间为 Day 1 08:00 至 16:59 之间
- **WHEN** 日程决策层评估当前时间
- **THEN** 当前意图指向 `anchor.farm.field_work`，米拉在该锚点停留并保持 Idle，不因调试 UI 未被点击而停止或漂移

#### Scenario: Evening boundary starts the walk home

- **GIVEN** 米拉位于 `anchor.farm.field_work` 且权威时间到达 17:00
- **WHEN** 日程驱动层处理该小时边界
- **THEN** 米拉自动通过现有室外导航走向 `anchor.farm.house_entrance`，到达后停留过夜，不瞬移、不穿建筑、不卡桥、不来回抖动

#### Scenario: Next morning returns to work

- **GIVEN** 米拉已到达 `anchor.farm.house_entrance` 且权威时间到达次日 08:00
- **WHEN** 日程驱动层处理该小时边界
- **THEN** 米拉自动走回 `anchor.farm.field_work` 并进入工作停留，形成跨日循环

### Requirement: Routine decisions are deterministic and engine-independent

日程决策层 SHALL 位于不引用 Unity 的纯 C# 程序集，输入仅包含权威时间快照或等价的日/小时/分钟值，输出仅包含当前意图类型与可选目标锚点 ID。决策层 MUST NOT 读取或修改 NPC 位置、导航状态、场景层级、玩家、相机或权威世界状态。

#### Scenario: Same time always yields the same intent

- **GIVEN** 有效的米拉日程配置
- **WHEN** 使用 Day 1 12:00 与 Day 2 12:00 分别评估日程
- **THEN** 两次输出均为工作点停留意图且目标为 `anchor.farm.field_work`，输出不因日期不同而改变

#### Scenario: Decision layer has no engine dependency

- **WHEN** 审计日程决策层的程序集引用
- **THEN** 它不引用 UnityEngine、Presentation、World 或导航运行时，也不能直接修改权威世界状态

### Requirement: Routine configuration is validated before activation

米拉的日常配置 SHALL 声明覆盖 24 小时的时段表，每个时段包含唯一开始小时、意图类型和必要的目标锚点 ID。配置 MUST 在运行前校验时段非空、开始小时合法且唯一、时段按时间单调且无重叠、锚点 ID 有效且存在于 Location Registry；非法配置 MUST 可见失败并阻止日程驱动，不得静默回退或使用默认日程。

#### Scenario: Valid Mira configuration activates

- **GIVEN** 配置包含 08:00 工作点停留与 17:00 回家移动，且两个锚点均存在
- **WHEN** 正式 Village 启动并初始化日程
- **THEN** 配置校验通过，日程驱动绑定现有导航运行时并开始按权威时间工作

#### Scenario: Invalid configuration fails visibly

- **GIVEN** 任一时段为空、开始小时重复、时段重叠、目标锚点缺失或锚点 ID 非法
- **WHEN** 正式 Village 启动并初始化日程
- **THEN** 日程驱动可见报告配置错误并拒绝发出导航命令，调试 UI 显示失败原因，不静默回退

### Requirement: Routine command submission is bounded by intent and context recovery

日程驱动层 SHALL 只在当前意图发生变化时提交一次移动命令；同一意图持续期间 MUST NOT 每帧重试、无限重算或直接写 Transform。上下文未就绪且命令尚未成功提交时，上下文恢复后的首个 Update SHALL 对同一意图最多补发一次；路径或阻挡类失败 SHALL 等待下一个意图边界。

#### Scenario: Stable intent does not repeat commands

- **GIVEN** 米拉处于 08:00–17:00 的工作停留意图
- **WHEN** 权威时间在多个帧内推进但未跨越日程边界
- **THEN** 日程驱动不重复提交导航命令，现有导航状态保持稳定

#### Scenario: Context recovery submits once and succeeds

- **GIVEN** 17:00 意图已变化，但导航运行时未绑定或 NavMesh/Registry/WorldRuntime 上下文未就绪，命令尚未成功提交
- **WHEN** 上下文在后续 Update 中恢复
- **THEN** 日程驱动对同一回家意图补发一次导航命令，米拉自动走向 `anchor.farm.house_entrance` 并到达停留

#### Scenario: Supplemental command is not repeated

- **GIVEN** 上下文恢复后同一意图已补发一次，但补发仍未成功提交
- **WHEN** 后续多个 Update 中上下文再次变化或保持不可用
- **THEN** 日程驱动不再重复提交该意图的导航命令，等待下一个日程意图边界

#### Scenario: Path failure waits for the next boundary

- **GIVEN** 17:00 的回家命令已成功提交，但路径、阻挡、卡住或模拟超限导致导航失败
- **WHEN** 同一日程意图持续期间继续推进时间
- **THEN** 米拉停在当前位置，失败原因保持可读，日程驱动不重试；到达次日 08:00 的新意图边界后才再次提交工作点命令

### Requirement: Routine preserves authoritative time and navigation contracts

日常作息 SHALL 复用唯一权威时间与现有 NPC 导航执行链，MUST NOT 创建第二时钟、修改 `WorldClock`/`WorldRuntimeSession`/`PlayerController`/Camera 契约、直接写 Transform 或绕过导航合法性校验。时间边界处理内 MUST NOT 调用暂停、倍率或时间推进命令；世界暂停时日程驱动的导航执行 MUST 冻结且不视为错误。

#### Scenario: Pause freezes routine movement without failure

- **GIVEN** 米拉正在按日程移动
- **WHEN** 玩家暂停权威世界时间
- **THEN** 米拉位置与导航进度冻结，日程意图和失败原因不被清除，恢复后从当前位置继续，不产生错误或时间跳跃

#### Scenario: Long ten-times frame fails safely without instant retry

- **GIVEN** 米拉在 10x 权威倍率下按日程移动
- **WHEN** 单个真实帧超过约 0.5 s，使导航消费的模拟增量超过现有单帧上限
- **THEN** 导航按现有契约进入 `SimulationDeltaExceeded` 失败，日程驱动不做瞬时重试并等待下一个意图边界；自动化测试遇到该失败必须直接失败，不得吞掉或自动重试
#### Scenario: Time scale changes only affect progression speed

- **GIVEN** 米拉处于同一日程意图
- **WHEN** 玩家在 1x、2x、4x 或 10x 之间切换权威倍率
- **THEN** 日程边界与导航移动按现有权威时间契约加速或减速，不出现重复消费、第二时钟或额外导航命令

### Requirement: Routine hour callback exceptions are contained

日程驱动的时间边界回调 SHALL 捕获自身处理过程中的异常，并将异常转换为 ROUTINE 可见失败原因；异常 MUST NOT 重新抛回权威时间控制器或时间发布链。

#### Scenario: Callback exception does not poison time publication

- **GIVEN** 日程驱动在处理 `GameHourChanged` 时发生异常
- **WHEN** 权威时间控制器继续发布该时间边界及后续边界
- **THEN** 异常被日程驱动记录为 ROUTINE 失败，时间发布链不产生由该回调引起的 `TimePublicationException`，后续时间事件仍可被处理

### Requirement: Routine driver lifecycle is explicit and remountable

日程驱动 SHALL 在场景卸载重载、组件禁用再启用或 `WorldRuntimeSession` 重建时释放旧订阅和旧状态，重新绑定当前有效 session，且不重复提交命令、不继承旧意图或旧失败原因。

#### Scenario: Scene unload and reload creates a fresh routine driver

- **GIVEN** 正式 Village 中的日程驱动已订阅当前 session
- **WHEN** Village 卸载并重新加载
- **THEN** 旧订阅被释放，新场景只有一个日程驱动绑定新 session，初始意图按新权威时间建立，不重复发命令或继承旧失败原因

#### Scenario: Disable and re-enable rebind without duplicate commands

- **GIVEN** 日程驱动已绑定并缓存当前意图
- **WHEN** 驱动组件被禁用后重新启用
- **THEN** 旧订阅与待补发状态被清理，驱动重新绑定当前有效 session 和导航运行时；同一意图最多发生一次幂等提交且不产生重复位移

#### Scenario: Session rebuild uses the new session only

- **GIVEN** `WorldRuntimeSession` 重建且日程驱动仍持有旧订阅
- **WHEN** 驱动检测到绑定会话变化
- **THEN** 旧订阅被释放，驱动绑定新 session 并重新评估当前意图，不消费旧 session 快照、不继承旧意图或旧失败原因
### Requirement: Routine behavior is observable without debug commands

在正式 Village 中，玩家 SHALL 能在不点击任何 NPC 调试按钮的情况下观察米拉完成工作停留、17:00 自动回家和次日返回工作点。该行为 MUST 使用现有室外导航与动画状态，不瞬移、不修改建筑碰撞、不进入室内、不隐藏实体或关闭碰撞。

#### Scenario: Normal play observes the routine

- **GIVEN** 正式 Village 从默认 08:00 启动且米拉日程有效
- **WHEN** 玩家仅观察 Game View 并将权威倍率设为 10x
- **THEN** 米拉从工作点停留开始，在 17:00 自动走向住宅入口并到达停留，无需点击任何 NPC 调试按钮

#### Scenario: Existing navigation safety remains authoritative

- **GIVEN** 米拉按日程移动
- **WHEN** 导航经过道路、桥梁或建筑附近
- **THEN** 现有室外导航安全、碰撞、动画和到达规则保持不变，日程驱动不通过传送、吸附或关闭碰撞来制造到达假象



