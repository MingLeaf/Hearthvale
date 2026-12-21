# Design

## Context

本设计基于 `main @ 82ff597`、Phase 2 已归档的 NPC Runtime & Navigation、正式 Specs 与当前源码。现有能力已经提供唯一权威时间、`npc.farmer.mira`、19 个室外锚点、`NpcNavigationRuntime.TryMoveTo`、模拟时间调度和最小 NPC 调试区；本 Change 只在这些能力之上增加一个最小日程驱动，不重写导航、时间、玩家或相机。

当前工作树已有与本 Change 无关的脏文件：两张 Phase 1 遮挡截图和两份 Phase 1 Village 验证报告。本规划不修改、不回滚、不暂存这些文件。

## Goals / Non-Goals

**Goals:**

- 让玩家不点击任何 NPC 调试按钮即可看到米拉 08:00–17:00 在农田工作点停留、17:00 自动走回住宅入口过夜、次日 08:00 自动返回工作点。
- 将日程决策保持在 `Hearthvale.Agents` 的纯 C# 层，输入只有权威时间，输出只有当前意图与可选锚点。
- 用最小 Presentation 驱动组件把意图变化转换为现有导航命令，并严格限制重试边界。
- 用小型 ScriptableObject 保存米拉时段表，启动前完成结构与锚点校验。
- 在现有 NPC Navigation 调试区增加只读 ROUTINE 行，沿用有界刷新。
- 保持场景、NavMesh、碰撞、动画、时间和导航契约不变，不新增依赖。

**Non-Goals:**

- 不实现 Needs、Utility 评分、Behavior Tree、LLM、对话、委托、经济、存档、认知或持久化。
- 不实现进屋隐藏、碰撞关闭、抽象室内状态、酒馆活动或其余四名 NPC。
- 不新增动画、NavMesh 重烘焙、建筑/锚点坐标修改、场景重排或第三方资源。
- 不新增产品用时间跳转命令；测试只使用现有权威倍率与真实等待。

## Decisions

### D1. 纯 C# 日程决策放在 `Hearthvale.Agents`

新增一个小的日程定义/评估类型，例如 `NpcRoutineDefinition`、`NpcRoutineIntent` 与 `NpcRoutineSchedule`。它只依赖 `Hearthvale.Core` 的权威时间快照和现有 `AnchorId`，不引用 UnityEngine、Presentation、World 或导航运行时。

意图契约为：

- `StayAtAnchor`：长期停留在一个锚点，例如 08:00–17:00 的农田工作点。
- `MoveToAnchor`：前往一个锚点，例如 17:00 后的住宅入口。
- `StayInPlace`：原地停留，不发出移动命令；该值用于表达契约中的“原地停留”，米拉配置本轮不使用。

米拉配置使用两个覆盖 24 小时的时段：08:00 `StayAtAnchor(anchor.farm.field_work)`，17:00 `MoveToAnchor(anchor.farm.house_entrance)`。评估器只按小时选择当前时段，日期不影响结果，因此跨日循环自然闭合。

### D2. ScriptableObject 只做配置适配

新增 `NpcRoutineConfigAsset`（Presentation）保存可序列化的时段表：开始小时、意图类型、锚点 ID。资产调用纯 C# 定义校验，不保存可变运行时状态。米拉资产放在 `Assets/_Project/Configs/Npcs/NpcRoutine_Farmer_Mira.asset`。

启动校验分两层：

1. 纯 C# 定义校验：时段非空、开始小时 0..23 且唯一、按时间排序、覆盖 24 小时、无重叠/空洞、意图合法、需要锚点的意图具有合法 `AnchorId`。
2. 场景绑定校验：所有目标锚点都存在于当前 `LocationRegistryScene`，且现有导航运行时已绑定。

任一层失败都进入可见初始化失败，驱动不发出导航命令，调试 UI 显示原因。

### D3. 驱动组件放在 `Village/Npcs/FarmerMira`

新增 `NpcRoutineDriver`（Presentation，`DefaultExecutionOrder` 在 `NpcSimulationCoordinator` 之后）并挂载在 `Village/Npcs/FarmerMira`，不放在 `Village/Npcs` 协调器节点。该组件持有日程配置、`NpcRuntimeAgent`/`NpcNavigationRuntime`、`LocationRegistryScene` 与 `WorldBootstrap` 引用。

选择 FarmerMira 节点的原因：日程是单个 NPC 的表现层驱动，不应成为未来多 NPC 协调器的一部分；同时 `RuntimeScenePolicy` 可以继续用精确路径拒绝第二驱动者。

### D4. 使用 `GameHourChanged`、初始快照评估与异常 containment

驱动绑定成功后先读取当前权威快照并建立初始意图；随后订阅当前 `WorldRuntimeSession` 的 `GameHourChanged`。小时边界回调只做三件事：评估新意图、比较是否变化、必要时调用现有导航命令。回调内不调用 `SetPaused`、`SetTimeScale` 或 `Advance`，也不创建第二时钟。

回调内部必须包含驱动自己的异常边界：任何回调异常都由 `NpcRoutineDriver` 捕获、记录为 ROUTINE 可见失败原因，并按失败类别进入一次性补发或等待下一个意图边界；异常不得重新抛回 `WorldTimeController` 或时间发布链，避免被聚合为 `TimePublicationException`。若异常发生在命令提交前后，驱动以自身记录的提交状态为准，不假设命令已成功。

如果 `WorldRuntimeSession` 重建，驱动在 Update 中检测绑定会话变化并重新绑定/重新订阅；重新绑定后的首次评估视为初始化，而不是同一意图的重试。旧订阅、旧意图缓存和旧失败原因在重建前必须释放。组件禁用再启用遵循相同语义；若当前意图相同且 NPC 已在目标锚点，`TryMoveTo` 允许最多一次幂等提交并返回 `Arrived`，测试断言不产生重复位移。

### D5. 意图变化、上下文恢复与一次性补发

驱动缓存当前意图。只有当新意图与缓存不同时才执行一次动作：

- `StayAtAnchor` / `MoveToAnchor`：调用 `NpcNavigationRuntime.TryMoveTo(target)`；如果已在目标，现有运行时会返回 `Arrived`，不产生位移。
- `StayInPlace`：如果正在移动则调用 `TryCancel`，否则不动作。

失败分为两类：

1. **上下文未就绪**：导航运行时未绑定、`WorldRuntimeUnavailable`、`NavMeshUnavailable`、`RegistryUnavailable`。若当前意图的命令尚未成功提交，驱动记录“待补发”状态；在上下文恢复后的首个 Update，对同一意图最多补发一次 `TryMoveTo`。补发成功后清除待补发状态；补发仍失败则不再重复，等待下一个意图边界。
2. **路径/阻挡类失败**：例如 `PartialPath`、`InvalidPath`、`PathDeviation`、`NavMeshBlocked`、`BlockedByPlayer`、`BlockedByObstacle`、`Stuck`。命令已成功提交但执行失败时，NPC 停在现有导航安全停止位置，驱动记录失败原因并等待下一个意图边界。

同一意图持续期间不调用 `TryMoveTo`、`TryRetry` 或 `TryCancel`；上下文恢复只允许一次补发，不允许每帧重试或无限重算。现有导航自身的一次有界自动重算能力保持不变。

### D6. ROUTINE 调试行复用现有面板与缓存模式

在 `Village/DebugCanvas/NpcNavigationPanel` 下增加一个只读 TMP 文本行（例如 `Routine`），并扩展现有 `NpcNavigationDebugView`，不新增第二个调试 MonoBehaviour。显示内容为当前时段、意图、目标锚点与最近失败原因。

刷新逻辑沿用现有 `SetTextIfChanged` 和快照缓存：只有时段、意图、目标、失败原因或可用性变化时才格式化并写文本；稳定帧不分配新字符串。该行不提供按钮，不显示为 Needs/Utility/Behavior Tree/LLM 决策。

### D7. 场景策略与测试边界

`RuntimeScenePolicy.CustomRuntimePaths` 增加 `NpcRoutineDriver -> Village/Npcs/FarmerMira`。新增 UI 文本继续作为标准 UI 类型位于批准的 DebugCanvas 子树，不需要新的自定义路径。

测试设计：

- EditMode 纯日程：08:00/12:00/16:59、17:00/23:00/07:59、次日 08:00、跨日循环、`StayInPlace`、非法配置矩阵。
- EditMode 资产/场景：米拉配置资产有效、驱动组件路径精确、非法配置可见失败、调试行缓存。
- PlayMode 正式 Village：使用现有 `SetTimeScale(WorldTimeScale.Ten)`，从默认 08:00 真实等待到 17:00（约 54 秒）验证自动到达住宅入口；继续等待到次日 08:00 验证返回工作点。测试用 `WaitUntil` 轮询权威快照与导航状态，不新增时间跳转命令。
- PlayMode 失败路径：在日程边界前使导航上下文不可用（例如禁用 NavMesh Loader），验证失败可读、原地停止、不重复重试；上下文恢复后的首个 Update 对当前意图补发一次，并验证补发后不再重复。

## Risks / Trade-offs

- [PlayMode 全循环耗时较长] → 使用现有 10x 权威倍率和明确超时；测试只等待真实权威时间，不添加产品时间跳转命令。
- [`GameHourChanged` 回调重入或生命周期遗漏] → 驱动只调用导航命令，不修改时间；回调异常在驱动内部捕获并转为 ROUTINE 可见失败，订阅与 NPC 绑定同生命周期，session 重建时重新绑定并释放旧订阅。
- [10x 下真实帧超过约 0.5 s] → 现有导航契约会产生 `SimulationDeltaExceeded` 并进入 Failed；本 Change 不做瞬时重试，等待下一个意图边界。PlayMode 测试遇到该失败必须直接失败，不得吞掉或自动重试。
- [意图语义被误解为完整 AI] → 契约只包含三个显式意图，调试 UI 标注 ROUTINE，不引入 Needs/Utility/Behavior Tree。
- [配置非法导致静默回退] → 启动前完成纯定义与锚点存在双重校验，失败关闭驱动并在 UI/日志中显示原因。
- [调试 UI 增加每帧分配] → 复用现有文本缓存模式，稳定帧不格式化、不写文本。
- [驱动与协调器执行顺序不稳] → 驱动执行顺序设置在 NPC 协调器之后，并在绑定前检查协调器与导航运行时状态。
- [导航失败后长时间不动] → 这是本 Change 的明确边界：只等待下一个日程意图变化，不做无限重试；失败原因必须可读。

## Migration Plan

1. 人工审核并批准本 Change 后进入 Apply。
2. 在 `Hearthvale.Agents` 实现纯日程定义/评估与 EditMode 测试。
3. 在 Presentation 实现配置资产、`NpcRoutineDriver`、调试行扩展和 `RuntimeScenePolicy` 精确路径。
4. 通过 Unity Editor 在 `Village/Npcs/FarmerMira` 挂载驱动、创建/绑定米拉日程资产，并在 NpcNavigationPanel 增加 Routine 文本。
5. 运行定向 EditMode、资产/场景策略与 PlayMode 日程测试。
6. 运行相关完整 EditMode/PlayMode 回归与 OpenSpec strict 校验。
7. 人工在 Game View 按批准脚本验收 17:00 收工段与次日回工作点。
8. 回滚时移除新增驱动组件、配置资产、调试文本、类型与测试，并恢复场景/Prefab 引用；不修改正式 Specs、历史归档或既有导航/时间核心。

## Open Questions

无。组件位置、时间事件、意图契约、失败重试边界与测试等待方式均在本设计中确定。


