# Spec Delta

## MODIFIED Requirements

### Requirement: Village roster contains five stable NPC identities, all complete agents

正式 Village SHALL 包含且仅包含五名本项目拥有的 NPC：米拉（`npc.farmer.mira`/`Farmer`）、布兰（`npc.blacksmith.bran`/`Blacksmith`）、塞拉（`npc.merchant.sela`/`Merchant`）、欧文（`npc.tavernkeeper.owen`/`TavernKeeper`）与托马斯（`npc.woodcutter.tomas`/`Woodcutter`）。所有身份 MUST 使用稳定、唯一、大小写敏感的 `NpcId`，不得使用 InstanceID、对象名称或显示名称作为持久身份；静态定义 MUST 与可变运行时状态分离。五名 NPC SHALL 均为完整 agent，MUST NOT 存在 `NpcStaticResident`。

#### Scenario: Approved roster identities and anchors

- **WHEN** 校验五名 NPC 的批准清单
- **THEN** 米拉/农夫=`anchor.farm.field_work`、布兰/铁匠=`anchor.smithy.anvil_work`、塞拉/商人=`anchor.market.stall_02`、欧文/酒馆老板=`anchor.tavern.keeper_post`、托马斯/樵夫=`anchor.woodland.edge_work`

#### Scenario: Formal village initializes five complete agents in approved order

- **WHEN** 正式 Village 进入 Play Mode 且配置、地点注册与 NavMesh 有效
- **THEN** 场景恰有五名上述 NPC；`NpcSimulationCoordinator.Agents` 包含全部五名且顺序为米拉、布兰、塞拉、欧文、托马斯；每名 NPC 的 `NpcId`、中文显示名、职业与初始锚点与批准清单一致，且不存在第六名或未批准职业

#### Scenario: Duplicate or missing identity is rejected

- **WHEN** 场景中存在重复 `NpcId`、空 ID、缺失定义、未批准职业或非法初始锚点
- **THEN** 初始化可见地失败并给出对象路径与字段原因，不注册部分实体、不启动导航，也不修改其他 NPC 状态

#### Scenario: Four new NPCs are complete agents that run behaviors

- **WHEN** 检查四名新 NPC 的场景组件、Prefab 与运行状态
- **THEN** 四名新 NPC 已升级为完整 agent，均拥有 `NpcRuntimeAgent`、`NpcMotor`、`NpcAnimationDriver`、`NpcNavigationRuntime`、`NpcRoutineDriver` 与 `CharacterController`；`NpcStaticResident` 不再存在于场景或 `RuntimeScenePolicy` 批准集合

### Requirement: Five complete agents do not block the isolated debug route

四名新 NPC SHALL 已从 `NpcStaticResident` 升级为完整 agent，各自携带 `CharacterController`；`NpcStaticResident` SHALL 从正式 Village 与 `RuntimeScenePolicy` 批准集合中移除。米拉的 21 锚点调试路线 MUST 通过禁用 5 份 routine driver 与 4 名新 agent 的 `CharacterController` 完成真实到达与双桥跨越，MUST NOT 削弱 21 锚点或双桥断言，也 MUST NOT 排除被占锚点或跳过测试。

#### Scenario: Disabled new-agent colliders do not block the farmer route

- **WHEN** 米拉执行覆盖 21 个锚点的调试测试路线，5 份 routine driver 与 4 名新 agent 的 `CharacterController` 均已禁用
- **THEN** 米拉仍到达全部 21 个锚点并跨越两座桥，断言数量与既有验收一致；4 名新 agent 的导航/日程组件存在性断言保留

#### Scenario: New agents mirror pause through the existing animation contract

- **WHEN** 世界运行、暂停并恢复
- **THEN** 四名新 NPC 作为完整 agent，其动画暂停/恢复语义由既有完整 agent 契约（`NpcAnimationDriver`）覆盖；不再存在 `NpcStaticResident` 的独立暂停镜像行为

### Requirement: Navigation acceptance uses actual Unity behavior and preserves Phase 1 regressions

Apply SHALL 使用正式 Village 的真实 Play Mode NPC 行为验证导航、双桥各自双向、21 锚点、桥边/河岸/建筑转角路径偏离、碰撞、动画、时间倍率、长帧、离屏、摄像机模式与重载，不得以静态 NavMesh 或单元测试替代真实移动验收。实现 MUST 保留适用 Phase 1 回归并生成最新 Windows Development Build 与实际启动验证。

#### Scenario: Actual NPC route covers all approved features

- **WHEN** 在 Unity Editor Play Mode 中执行批准的 NPC 测试路线，并禁用 5 份 routine driver 与 4 名新 agent 的 `CharacterController`
- **THEN** 米拉从 `FarmFieldWork` 出发/到达，真实经过合法室外道路与两座桥并到达 21 个批准锚点；两桥各自双向结果与每段命令/最终状态/失败原因/证据均被记录

#### Scenario: Path safety, blocking and time cases are exercised in Play Mode

- **WHEN** 在 Play Mode 中测试桥边、河岸、建筑转角、实际碰撞导致的路径偏离，以及 Player 阻挡、Cancel/Replace/Retry、Pause、四倍率、10x 长帧和异常超限帧
- **THEN** 上述契约行为与既有验收一致，任一 agent 出现的失败可见且不自动重试或静默恢复

#### Scenario: Phase 1 baseline and Windows build remain applicable

- **WHEN** NPC 实现完成后运行完整 EditMode、PlayMode、Village Validator、OpenSpec 严格校验、最新 Windows Development Build 并实际启动
- **THEN** 原有 World Runtime、Player、Camera、UI、资源 GUID、场景路径和 Build Settings 回归保持适用且通过；构建产物包含本地 NavMesh 数据，未执行项、跳过项或新增限制均被明确报告

#### Scenario: Resident locomotion matches actual movement

- **WHEN** 五名居民中的任意 NPC 在 Play Mode 中沿合法路径移动
- **THEN** 其 Animator 使用包含 Idle/Walk/Run 的 Locomotion Blend Tree；Speed 参数与动画播放速度随实际水平速度驱动，抵达后 Speed 归零并恢复正常 Idle；不得出现仅位移而停在 Idle 姿态的滑步

### Requirement: NavMesh covers legal outdoor space and each bridge connects independently

正式 Village SHALL 使用 Unity 官方 AI Navigation 与受控 NavMesh 数据，只覆盖合法室外活动区域。NavMesh MUST 使用统一 Agent Type 0/Walkable Area Mask，排除建筑内部与屋顶、水域、河床、悬崖、地图外和不可活动区域；每座桥 MUST 各自具备真实双向连通，不能以绕行另一座桥替代。建筑排除体 SHALL 由 `Landmarks/<Area>/Collision/Buildings` 下已启用的受控 Collider 生成，允许人工复核的 `BoxCollider` 替换；`AuthorLayout` 作者 Collider 必须全部禁用。

#### Scenario: Each bridge is independently connected in both directions

- **WHEN** 分别对两座桥各自的相邻两岸起点查询正反方向路径
- **THEN** 每座桥都获得 Complete 路径，路径实际经过本桥走廊并保持合法室外承载面；不允许用另一座桥的绕行路径作为本桥通过证据

#### Scenario: Buildings remain closed and excluded

- **WHEN** 采样建筑内部、屋顶及每个已启用建筑碰撞代理，并运行建筑接近测试
- **THEN** 不存在可用 NavMesh 多边形或 `PathComplete` 路径进入已启用建筑碰撞代理内部或屋顶；人工替换的 BoxCollider 与剩余 MeshCollider 均保持启用、非 Trigger，旧 MeshCollider 只作为已被 BoxCollider 替换的禁用记录，作者 1173 个 Collider 保持禁用，也没有用于进入建筑的 `NavMeshLink`

#### Scenario: Restricted and unsafe surfaces are not navigable

- **WHEN** 在河床、水域、悬崖、地图外、作者禁用 Collider 及不合理 shortcut 区域采样
- **THEN** NavMesh 数据不生成可通行路径或可接受目标，作者原有 1173 个禁用 Collider 保持禁用；水域排除体不误伤合法桥面，NPC 不会为抵达目标穿越这些区域

#### Scenario: NavMesh or loader absence fails safely

- **WHEN** 场景加载时缺少本地 NavMesh 数据、加载器 / Surface 缺失或数据与当前来源不匹配
- **THEN** NPC 保持安全 Idle 并报告明确失败原因，不创建路径、不移动、不修改 Transform，调试 UI 显示导航不可用

## ADDED Requirements

### Requirement: Shared tavern entrance and bounded NPC routing preserve physical navigation safety

TavernSocial commands SHALL treat `anchor.tavern.entrance` as a shared hall with no exclusive owner; multiple guests MAY arrive in its shared-arrival circle when blocked by another NPC CharacterController. Routine commands MAY use bounded local routing around another active `NpcRuntimeAgent` only after NavMesh, standing, clearance and segment checks pass. Real Collider blocking MUST remain: no bypass, teleport, Transform writes, queues, NavMesh rebake or anchor movement.

#### Scenario: Multiple guests reach the shared entrance without exclusive ownership

- **GIVEN** two guests occupy `seating_01` and `seating_02` and two more remain in TavernSocial with target `anchor.tavern.entrance`
- **WHEN** the remaining guests navigate to the entrance while other CharacterControllers occupy the exact point
- **THEN** each guest remains `TavernSocial`, reaches `Arrived/Doing` within the shared-arrival circle around the target NavMesh point, no exclusive entrance owner is registered, and no queue/waiting state or collision bypass is created

#### Scenario: A routine NPC routes around a stationary NPC on its path

- **GIVEN** another active NPC's CharacterController lies ahead on the current legal routine path
- **WHEN** a left or right detour candidate provides two valid standing NavMesh points and all three connecting segments pass `TryCheckSegment`
- **THEN** the runtime inserts that bounded detour, keeps real CharacterController collision active, continues on the same command/route to arrival, and never changes the target anchor or NavMesh

#### Scenario: Bounded detours never replace visible failure

- **GIVEN** a routine command whose detour attempts are exhausted or whose left and right candidates both fail standing/NavMesh/segment validation
- **WHEN** the NPC remains blocked by another NPC or obstacle
- **THEN** no more detours are inserted, the command fails visibly by the existing bounded replan/failure contract, and Player/static-obstacle blocking retains existing `BlockedByPlayer`/`BlockedByObstacle` behavior
