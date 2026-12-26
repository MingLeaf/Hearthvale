# Spec Delta

## ADDED Requirements

### Requirement: Village roster contains five stable NPC identities — one simulated farmer and four static residents

正式 Village SHALL 包含且仅包含五名本项目拥有的 NPC：米拉（`npc.farmer.mira`/`Farmer`）、布兰（`npc.blacksmith.bran`/`Blacksmith`）、塞拉（`npc.merchant.sela`/`Merchant`）、欧文（`npc.tavernkeeper.owen`/`TavernKeeper`）与托马斯（`npc.woodcutter.tomas`/`Woodcutter`）。所有身份 MUST 使用稳定、唯一、大小写敏感的 `NpcId`，不得使用 InstanceID、对象名称或显示名称作为持久身份；静态定义 MUST 与可变运行时状态分离。米拉 MUST 为唯一模拟 agent，其余四名 SHALL 为轻量静态居民。

#### Scenario: Approved roster identities and anchors

- **WHEN** 校验五名 NPC 的批准清单
- **THEN** 米拉/农夫=`anchor.farm.field_work`、布兰/铁匠=`anchor.smithy.anvil_work`、塞拉/商人=`anchor.market.stall_02`、欧文/酒馆老板=`anchor.tavern.keeper_post`、托马斯/樵夫=`anchor.woodland.edge_work`

#### Scenario: Formal village initializes one simulated farmer and four static residents

- **WHEN** 正式 Village 进入 Play Mode 且配置、地点注册与 NavMesh 有效
- **THEN** 场景恰好存在五名上述 NPC；`NpcSimulationCoordinator.Agents` 恰好只包含米拉一名模拟 agent，四名新 NPC 以 `NpcStaticResident` 形式存在于各自锚点，每名 NPC 的 `NpcId`、中文显示名、职业与初始锚点与批准清单一致，且不存在第六名或未批准职业

#### Scenario: Duplicate or missing identity is rejected

- **WHEN** 场景中存在重复 `NpcId`、空 ID、缺失定义、未批准职业或非法初始锚点
- **THEN** 初始化可见地失败并给出对象路径与字段原因，不注册部分实体、不启动导航，也不修改其他 NPC 状态

#### Scenario: Four new NPCs are static residents that do not run behaviors

- **WHEN** 检查四名新 NPC 的场景组件、Prefab 与运行状态
- **THEN** 四名新 NPC 均为 `Visual`（Animator 循环 Idle）+ `NpcStaticResident`（持 `NpcDefinitionAsset` 与初始疲劳/社交初值）结构，不含 `CharacterController`/`NpcMotor`/`NpcRuntimeAgent`/`NpcNavigationRuntime`/`NpcRoutineDriver`；它们不进入 `NpcSimulationCoordinator`，不接 Needs/Utility/日程/占座/移动，不接受导航命令，站在各自初始锚点，位置与朝向不随时间变化

### Requirement: Static residents are lightweight and never block navigation

四名静态居民 SHALL 无 `CharacterController` 与影响导航的 Collider，其静态驻留 MUST NOT 阻挡米拉的 21 锚点调试路线、玩家通行或既有导航到达判定，也不得使米拉产生 `BlockedByObstacle`。`NpcStaticResident` 只读 session 暂停态设置 `Animator.speed`（暂停 0 / 运行 1），MUST NOT 建时钟、消费模拟 delta、写 Transform 或读改任何世界状态。

#### Scenario: Static residents do not block the farmer route

- **WHEN** 米拉执行覆盖 21 个锚点的调试测试路线，四名静态居民已放置到各自锚点
- **THEN** 米拉仍到达全部 21 个锚点并跨越两座桥，四名静态居民不产生 `BlockedByObstacle`，位置保持不变

#### Scenario: Static residents idle mirrors pause without simulation

- **WHEN** 世界运行、暂停并恢复
- **THEN** 运行时 `Animator.speed = 1`（Idle 循环播放），暂停时 `Animator.speed = 0`（姿态冻结），恢复后从当前姿态继续而不补播；`NpcStaticResident` 不创建时钟、不消费模拟 delta，四名静态居民的 Transform 位置与朝向始终不变

## MODIFIED Requirements

### Requirement: All existing anchors are audited and outdoor navigation coverage is complete

正式场景 MUST 保留现有 17 个普通 Transform 锚点及其业务语义，并保留已批准的 `FarmFieldWork`、`WoodlandEdgeWork`；本 Change SHALL 新增 `anchor.tavern.keeper_post` 与 `anchor.tavern.keeper_door` 两个仅含普通 Transform 的室外锚点，使批准锚点总数为 21。新增锚点 MUST 位于合法室外空间、服务酒馆老板上班位与住处门口语义，不得新增建筑内部、模型、门或碰撞结构。所有导航目标 MUST 位于合法室外区域。

#### Scenario: Nineteen existing and correction anchors form the audited inventory

- **WHEN** Validator 枚举正式层级中的既有导航锚点
- **THEN** 原 17 个锚点及其名称/语义均保留，`FarmFieldWork` 与 `WoodlandEdgeWork` 各出现一次，原有 19 个锚点均有唯一 `AnchorId`、唯一所属地点和批准类别，且对象只有普通 Transform

#### Scenario: Every navigation target is outdoors and reachable

- **WHEN** 对全部 21 个锚点执行物理净空、有限 NavMesh 采样、承载面与完整路径验证
- **THEN** 每个锚点都在建筑内部、屋顶、水域、悬崖、地图外或封闭障碍之外；目标在批准的 Agent Type/Area Mask 与批准采样容差内合法，具有站立/碰撞净空并从 NPC 可达区域获得 Complete 路径

#### Scenario: Work and leisure use outdoor space

- **WHEN** 目标代表农场工作、铁匠作业、集市活动或酒馆休闲
- **THEN** 导航目标位于现有室外场地、箱笼作业区、开放广场或室外长椅站位，不要求进入建筑内部；农场工作使用 `FarmFieldWork`，铁匠和酒馆继续使用现有室外锚点

#### Scenario: Twenty-one approved anchors form the audited inventory

- **WHEN** Validator 枚举正式层级中的导航锚点与 `LocationRegistryScene` 绑定
- **THEN** 原 17 个锚点、`FarmFieldWork`、`WoodlandEdgeWork`、`anchor.tavern.keeper_post` 与 `anchor.tavern.keeper_door` 各出现一次，21 个锚点都有唯一 `AnchorId`、唯一所属地点和批准类别，且每个对象只有普通 Transform

#### Scenario: Tavern keeper anchors are outdoor work and door positions

- **WHEN** 检查 `anchor.tavern.keeper_post` 与 `anchor.tavern.keeper_door`
- **THEN** `keeper_post` 是酒馆入口外侧可站立、面向入口的 `WorkPoint`，`keeper_door` 是酒馆老板住处外侧可站立、面向通行方向的 `Entrance`；两者均不进入建筑、不新增室内状态或碰撞结构

### Requirement: Navigation acceptance uses actual Unity behavior and preserves Phase 1 regressions

Apply SHALL 使用正式 Village 的真实 Play Mode NPC 行为验证导航、双桥各自双向、21 锚点、桥边/河岸/建筑转角路径偏离、碰撞、动画、时间倍率、长帧、离屏、摄像机模式与重载，不得以静态 NavMesh 或单元测试替代真实移动验收。实现 MUST 保留适用 Phase 1 回归并生成最新 Windows Development Build 与实际启动验证。

#### Scenario: Actual NPC route covers all approved features

- **WHEN** 在 Unity Editor Play Mode 中执行批准的 NPC 测试路线
- **THEN** 农夫从 `FarmFieldWork` 出发/到达，真实经过合法室外道路与两座桥并到达 21 个批准锚点；两桥各自双向结果与每段命令/最终状态/失败原因/证据均被记录

#### Scenario: Path safety, blocking and time cases are exercised in Play Mode

- **WHEN** 在 Play Mode 中测试桥边、河岸、建筑转角、实际碰撞导致的路径偏离，以及 Player 阻挡、Cancel/Replace/Retry、Pause、四倍率、10x 长帧和异常超限帧
- **THEN** 局部合法性/有界重算/失败原因生效，NPC 不发生穿模、瞬移、吸附、原地滑步、残留移动动画或重复位移，自动测试结果与实际观察一致

#### Scenario: Phase 1 baseline and Windows build remain applicable

- **WHEN** NPC 实现完成后运行完整 EditMode、PlayMode、Village Validator、OpenSpec 严格校验、最新 Windows Development Build 并实际启动
- **THEN** 原有 World Runtime、Player、Camera、UI、资源 GUID、场景路径和 Build Settings 回归保持适用且通过；构建产物包含本地 NavMesh 数据，未执行项、跳过项或新增限制均被明确报告
