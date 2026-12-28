# npc-runtime-navigation Specification

## Purpose

为 Hearthvale 的 Phase 2 起点提供一名可观察、可调试的室外农夫 NPC，以及稳定地点身份、受控 NavMesh、室外导航安全和统一模拟时间接入，使后续自主行为能够复用结果而不越权修改世界。

## Requirements

### Requirement: Farmer NPC has stable identity and explicit lifecycle

正式 Village SHALL 包含且仅包含一名本项目拥有的农夫 NPC；身份 MUST 使用稳定、唯一、大小写敏感的 `NpcId`，不得使用 Unity InstanceID、对象名称或显示名称作为持久身份。静态定义 MUST 与可变运行时状态分离，ScriptableObject 不得保存权威可变状态。

#### Scenario: Formal village initializes one farmer
- **WHEN** 正式 Village 进入 Play Mode 且配置、地点注册与 NavMesh 有效
- **THEN** 恰好一名农夫被注册并初始化，其 `NpcId` 为 `npc.farmer.mira`、职业、显示名称和初始室外锚点 `anchor.farm.field_work` 与静态定义一致

#### Scenario: Duplicate or missing identity is rejected
- **WHEN** 场景中存在重复 `NpcId`、空 ID、缺失静态定义或非法初始锚点
- **THEN** NPC 初始化可见地失败并给出对象路径与字段原因，不注册部分实体、不启动导航，也不修改其他 NPC 状态

#### Scenario: Disable, re-enable and scene reload clean up owned state
- **WHEN** NPC、协调器或 Village 被禁用后重新启用、卸载或重新加载
- **THEN** 旧注册、路径、订阅与动画速度全部释放，重新启用/新场景只建立一套新实体与有效引用，旧状态或旧对象引用不会继续被消费

### Requirement: Farmer is visually distinct and grounded

农夫 SHALL 使用已批准的 Quaternius CC0 `Worker_Female` 或经批准同等资源，在比例、落地、朝向和 URP 材质上与正式村庄协调，并能与玩家角色明确区分。至少 MUST 具备可用 Idle 与 Walk；非必要的 Run 不得阻断仅需 Idle/Walk 的 MVP。

#### Scenario: Character is visually distinguishable and grounded
- **WHEN** 玩家与农夫同时位于正式 Village 的可观察区域
- **THEN** 两者可通过角色造型或材质明确区分，农夫脚底与站立面合理贴合，无缺失材质、异常缩放或错误朝向

#### Scenario: Required clips are validated without forcing Run
- **WHEN** 检查 Worker_Female 的 Unity 导入与动画资源
- **THEN** 至少 Idle 和 Walk 可用；若没有合适 Run，仍可使用独立 Idle/Walk 动画完成本 Change，不静默假定 Worker_Male 的 Generic Avatar/clip 必然兼容

### Requirement: NPC animation distinguishes movement, stopping and world pause

NPC Animator MUST 使用 Normal 更新模式与 `AlwaysAnimate`，关闭 Root Motion；`Moving` 时由真实位移驱动 `Speed`，停止移动时归零并正常播放 Idle，世界 Pause 时才冻结姿态。动画时间 MUST 与当帧实际消费的模拟秒一致，不额外乘倍率/`Time.timeScale`，恢复不补播。

#### Scenario: Movement follows actual displacement
- **WHEN** NPC 在 `Moving` 中真实前进或发生碰撞
- **THEN** `Speed` 与实际水平位移/实际消费模拟秒一致，碰撞滑动或原地阻挡不被表现为正常 Walk 前进

#### Scenario: Stopping enters Idle while pause freezes pose
- **WHEN** NPC 进入 `Idle`、`Arrived`、`Blocked` 或 `Cancelled`，随后世界进入 Pause 并恢复
- **THEN** 停止移动且未暂停时 `Speed=0` 且正常播放 Idle（到达后不冻结在 Walk）；Pause 时 Animator playback=0、保持当前姿态，恢复后不补播暂停期间动画

#### Scenario: Failure and scale keep animation safe
- **WHEN** 发生 `SimulationDeltaExceeded`、初始化失败或 1x/2x/4x/10x 运行
- **THEN** 超限/失败不残留旧移动动画并进入安全 Idle/停止态；运行时 Animator 播放倍率由实际消费模拟秒/unscaled 帧时间计算，`Time.timeScale` 不改

### Requirement: Location registry separates business places from outdoor anchors

Location Registry SHALL 通过稳定 `LocationId` 表示业务地点，通过稳定 `AnchorId` 表示实际室外导航目标，并将两类身份分离。每个地点 MUST 声明 Market、Farm、Smithy、Tavern、Residences 或 Woodland 类别；每个锚点 MUST 关联一个地点并声明 Entrance、WorkPoint 或 InteractionPoint 语义，且不得向调用者暴露任意场景层级查询。

#### Scenario: Location and anchor identities remain separate
- **WHEN** 调用者请求六类地点的地点与目标信息
- **THEN** 返回值只包含已注册的业务地点、室外锚点身份、类别、位置与朝向快照，不以 GameObject 名称、完整 Transform 层级或硬编码世界坐标作为业务接口

#### Scenario: Duplicate or dangling references fail validation
- **WHEN** Registry 遇到重复 `LocationId`、重复 `AnchorId`、缺失 Transform、重复 Transform、未知地点引用或未注册锚点目标
- **THEN** 初始化失败并报告确切 ID 与路径，导航系统不进入可执行状态，也不静默选取第一个条目

#### Scenario: Registry rebuilds after scene reload
- **WHEN** 正式 Village 重新加载并重新捕获锚点
- **THEN** Registry 只包含当前场景的有效锚点，旧 Registry 与旧 Transform 引用不可继续被导航或调试 UI 使用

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

### Requirement: Residence entrances reserve an outdoor handoff without implementing interior state

住宅入口锚点 SHALL 位于合法室外 NavMesh 的完整路径端点，作为未来抽象室内握手的稳定室外位置。本 Change MUST NOT 实现回家、睡眠、隐藏表现、关闭实体碰撞、室内场景、门或传送；这些行为只能由后续 Change 在 NPC 真实抵达入口后设计。

#### Scenario: Residence entrances are safe outdoor handoff points
- **WHEN** 验证三个住宅入口锚点的位置、净空、NavMesh 采样与完整路径
- **THEN** 每个入口都在建筑外侧安全站立区且可从 NPC 连通区域到达，导航抵达不会进入室内或触发隐藏/碰撞关闭

#### Scenario: Abstract interior behavior remains out of scope
- **WHEN** 检查本 Change 的 NPC 状态、碰撞、场景、Prefab 和调试命令
- **THEN** 不存在回家、睡眠、室内状态、隐藏 NPC、禁用 NPC 碰撞、室内场景加载或入口传送逻辑，调试测试路线也不得将这些未实现状态显示为完成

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

### Requirement: Runtime navigation preserves standing validity and follows path corners safely

室外导航 MUST 逐角点跟随：单子步位移不得越过当前目标角点，角点切换使用明确容差。每个候选/实际位置 MUST 经有限 `SamplePosition`、水平偏差、高度偏差、真实承载面与 `NavMesh.Raycast`/等效检查；`CharacterController.Move` 后 MUST 复核真实位移与位置合法性，异常停止并最多一次有界重算或明确失败，不得吸附、直接写位置、传送或无限重试。段预检 MUST 从 NPC 实际位置在当前路径段上的投影起算并逐 0.20 m 采样至下一角点（水平偏差容差 0.15 m）；停滞判定 MUST 帧率无关：在 1.0 模拟秒窗口内累计 `effectiveProgress / requestedDistance`，比值低于 0.1 才判停滞，转向帧与零请求帧不计入窗口。诊断与复现见 `docs/evidence/phase2-npc-needs-utility/NAVIGATION_PATH_ISSUE.md` §9/§10。

#### Scenario: Corner following does not skip or overshoot a corner

- **WHEN** NPC 沿带多个角点的完整路径移动，某子步剩余时间足以超过当前角点
- **THEN** 该子步距离被限制为不超过当前角点剩余距离；进入明确容差并通过局部合法性检查后才切换到下一角点，不直接朝最终目标切角

#### Scenario: Standing sample distinguishes horizontal, height and support

- **WHEN** 对当前、候选或 Move 后位置执行有限采样检查
- **THEN** 系统分别验证水平偏差、高度偏差和实际承载面（Ground/Paths/Bridges 等允许表面），不仅凭 `SamplePosition` 返回 true 就接受；屋顶、建筑内、水/悬崖或承载面不匹配均视为非法

#### Scenario: Path deviation or blocked ray stops safely

- **WHEN** `NavMesh.Raycast` 检测到切边/非 Walkable，或 CharacterController.Move 后位置偏离合法 NavMesh/承载面
- **THEN** 立即停止当前子步和导航，不吸附/传送/直接写 Transform；若当前位置仍合法则使用同一命令唯一自动重算预算，否则进入带明确原因的 Failed（如 OffNavMesh、PathDeviation、InvalidStandingSurface、NavMeshBlocked）

#### Scenario: Segment precheck starts from the actual position projected onto the current path segment

- **GIVEN** 已切换到拐角 c_i（`_cornerIndex > 0`），NPC 实际位置距上一拐角 c_{i-1} 在 `CornerSwitchTolerance = 0.05 m` 内
- **WHEN** `TryCheckSegment` 对 c_{i-1}→c_i 段执行预检
- **THEN** 采样从 `TryEvaluateStanding(transform.position).NavMeshPosition` 在 c_{i-1}→c_i 段上的投影起算（clamp 在段内），仍按 0.20 m 间隔采样至 c_i，并在 `NavMesh.SamplePosition` 失败或水平偏差 > 0.15 m 时返回 `NavMeshBlocked`；实际位置本身仍必须通过 `TryEvaluateStanding`

#### Scenario: Actual path progress determines stuck

- **WHEN** NPC 持续发生碰撞滑动或其他水平位移，但沿当前路径的进展不足
- **THEN** 在 1.0 模拟秒窗口内累计 `effectiveProgress / requestedDistance`，仅当比值低于 0.1 时才按 Stuck 处理（最多一次自动重算，预算耗尽后明确 Failed）；正常前进（含高帧率下的细小步长）不误报

#### Scenario: High frame rate at 1x does not falsely report Stuck

- **GIVEN** CLI batchmode 约 2400 fps、1x 下每帧模拟步长约 0.4 ms、`requestedDistance` 约 0.85 mm（远低于旧 5 mm 绝对门槛）
- **WHEN** NPC 正常沿路径行走（如前往 `anchor.tavern.entrance`）
- **THEN** 窗口累计比值约 1.0 ≥ 0.1，不累计停滞，最终 Arrived 且 `Failure=None`，不出现 Stuck

#### Scenario: Turning frames and zero-request frames do not accumulate stuck

- **WHEN** 某帧只转向（`NpcHeading.IsWithinTolerance` 未满足、未发起位移）或 `requestedDistance <= 0`
- **THEN** 该帧不计入停滞窗口，纯转向/零请求不会导致 Stuck

#### Scenario: seating_01 to house_entrance passes the segment precheck

- **GIVEN** 米拉已到达 `anchor.tavern.seating_01`（到达点距锚点数厘米内），22:00 选择 HomeRest 并前往 `anchor.farm.house_entrance`
- **WHEN** 沿 7 拐角路径（c3(-1.875,0.001,-42.250) → c4(-14.625,0.001,-42.250) 等）行走并执行段预检
- **THEN** 段预检通过，不出现 `NavMeshBlocked`，最终 Arrived 且 `Failure=None`

#### Scenario: Existing navigation safety contracts remain unchanged

- **WHEN** 运行既有的 19 锚点路线、两桥（`bridge` 南桥与 `bridge2` 中央桥）、玩家阻挡与 10x 长帧测试
- **THEN** 行为与既有验收一致：19 锚点全部到达且两桥均被真实跨越，玩家/障碍仍造成 `Blocked`/`BlockedByPlayer` 并在预算内有界恢复或失败，长帧仍以 `SimulationDeltaExceeded` 安全失败且不自动重试

### Requirement: Navigation commands expose deterministic states and results

导航能力 SHALL 以 `AnchorId` 接收 `MoveTo`，并至少区分 `Idle`、`PathPending`、`Moving`、`Arrived`、`Failed` 与 `Cancelled`。系统 MUST 先验证目标与起点、Registry、NavMesh、Agent Type/Area Mask、承载面和路径完整性，再允许移动；只有 Complete 路径可进入 `Moving`，Partial 或 Invalid 路径必须失败并给出原因。

#### Scenario: Valid command reaches target
- **WHEN** 农夫从有效 NavMesh 位置收到指向已注册、室外且可达 `AnchorId` 的命令
- **THEN** 状态按命令生命周期进入 PathPending、Moving 和 Arrived，角色真实移动到目标容差内并转向锚点要求的朝向，位移来自实际运动而非传送

#### Scenario: Invalid or partial path fails explicitly
- **WHEN** 命令使用未知锚点、越界目标、Off-NavMesh 起点或目标、非法承载面、Partial Path、Invalid Path 或当前场景无 NavMesh
- **THEN** 命令不产生移动，状态进入 Failed，并公开可区分的失败原因，例如 MissingAnchor、TargetOffNavMesh、OriginOffNavMesh、PartialPath、InvalidPath 或 NavMeshUnavailable

#### Scenario: Same target already reached becomes Arrived without displacement
- **WHEN** 农夫已处于目标站立、承载面与朝向容差内并收到同一 `AnchorId` 命令
- **THEN** 导航结果为 Arrived，Transform、朝向、动画和碰撞状态保持不变，并保持 Idle 姿态而非冻结 Walk

### Requirement: Navigation handles replacement, cancellation, blocking and bounded retry

导航执行 SHALL 支持目标替换与取消；取消或替换 MUST 立即使旧结果/Revision 失效并停止旧路径位移。遇到 Player、环境障碍或路径不可通行时，NPC MUST 保持真实物理阻挡，不允许传送、直接改 Transform 或忽略障碍；自动重试与卡住处理 MUST 共享有界预算且原因可见。

#### Scenario: Target replacement cancels stale work
- **WHEN** NPC 在 PathPending 或 Moving 时收到新的有效 `AnchorId`
- **THEN** 旧命令变为 Cancelled 或直接被替换且不再产生结果，NPC 以当前位置开始新路径计算；旧目标或过期 Revision 不得在后续帧覆盖新目标

#### Scenario: Cancel stops motion without changing position authority
- **WHEN** 调用者取消当前导航命令
- **THEN** 状态变为 Cancelled，水平移动与转向立即停止，移动 Speed 归零并播放 Idle，位置保持在取消时的合法状态，不产生回拉、传送或第二次位置写入

#### Scenario: Player or world obstruction blocks movement safely
- **WHEN** 玩家或其他生效 Collider 持续阻挡 NPC 的合法路径
- **THEN** NPC 被真实阻挡而不穿过碰撞体、不推挤 Player，在批准的模拟时间窗口内记录有效路径进展不足并在有限次数重算后失败或到达，不无限重试、不无限抖动

#### Scenario: Retry is explicit and bounded
- **WHEN** 路径失败、卡住或偏离后调用者重试同一有效目标
- **THEN** 每次命令最多执行配置的唯一自动重算，超过预算进入带原因的 Failed；调用者再次发起命令或显式 Retry 才建立新的重试预算

### Requirement: Navigation and animation consume authoritative simulation time exactly once

NPC 调度 SHALL 复用现有 `WorldRuntimeSession`、`WorldClock` 和 `SimulationFrameIndex`，不得创建独立权威时钟。每个 NPC 在每个成功推进的模拟帧最多消费一次 `LastSimulationDeltaSeconds`；不得再次乘日历压缩率或修改全局 `Time.timeScale`。相同真实时间随倍率产生相应模拟推进量，相同模拟时间在可比较条件下产生一致移动结果。

#### Scenario: Same real time scales simulation proportionally
- **WHEN** NPC 在 1x、2x、4x 和 10x 下运行相同真实时间且路线无阻挡、未提前到达
- **THEN** 实际消费的模拟推进量、位移距离、路径进度、转向与动画时间按 1/2/4/10 对应变化，日历压缩率不重复放大实体速度，全局 `Time.timeScale` 保持 1

#### Scenario: Same simulation time produces comparable movement
- **WHEN** 在不同倍率下给 NPC 相同的有效实体模拟时间，且路线无阻挡、未提前到达、初始条件可比较
- **THEN** 移动距离、路径进度和动画推进一致，倍率只改变到达该模拟时间所需的真实时间

#### Scenario: Duplicate simulation frames are not consumed twice
- **WHEN** 同一 Unity 帧内调度器被重复调用或场上有多个 NPC
- **THEN** 每个 NPC 对同一 `(session, SimulationFrameIndex)` 最多消费一次模拟步长，不重复移动或重复动画推进

### Requirement: Pause, long frames and invalid time inputs are handled safely

权威 Pause MUST 作为合法零 delta 处理并冻结 NPC 的位置、转向、有效进展/重试计时与 Animator 姿态。单帧 `5.0` 模拟秒上限 MUST 在第一导航子步前检查；超限、负值或非有限 delta 必须 fail-fast 为明确失败，不积压、不补偿、不传送、不先移动部分距离再报告错误。

#### Scenario: Pause freezes all NPC behavior without becoming error
- **WHEN** 权威模拟在 NPC 移动、PathPending 或卡住计时中暂停，然后恢复
- **THEN** Pause 期间 Transform、朝向、有效进展/重试计时、路径解析与 Animator 姿态全部冻结且状态不是 Failed；恢复后不产生累计位移跳跃、不补播暂停期间动画

#### Scenario: Long frame within budget uses bounded substeps
- **WHEN** 一次新模拟 frame 的 delta 在 0 与 5.0 模拟秒之间且未暂停
- **THEN** 移动拆分为最多 0.05 模拟秒的子步，逐角点/局部合法性/真实位移检查均执行，路径、碰撞、动画和计步一致且不瞬移；10x 下重点验证 0.4–0.5 秒真实长帧

#### Scenario: Over-budget or invalid delta fails before first substep
- **WHEN** 新 frame 的 `LastSimulationDeltaSeconds` 大于 5.0、为负、为 NaN/Infinity 或 session 不可用
- **THEN** 在执行任何导航子步前，当前命令进入 Failed(SimulationDeltaExceeded/InvalidSimulationDelta/WorldRuntimeUnavailable)，NPC 不移动、不部分补偿、不积压、不传送，Speed 归零并进入安全 Idle/停止态

### Requirement: NPC runtime and scene ownership are explicit and remountable

正式 Village SHALL 只装配一个 NPC 模拟调度入口、一个 Location Registry、一个有效本地 NavMesh Loader/Surface 和五名完整 NPC agent。NPC MUST 不依赖 Gameplay Input、玩家相机方向、Resident/Observer 模式或摄像机可见性；初始化/绑定不得只依赖一次性 Start，禁用后再启用与 session 失效/重建 MUST 安全重新绑定。

#### Scenario: Runtime initializes in the approved order
- **WHEN** 正式 Village 启动且 World Runtime、本地 NavMesh Loader、Registry 与 NPC 均有效
- **THEN** 权威会话先可用，NavMesh 与 Registry 完成校验，再由唯一 Coordinator 注册并初始化五名 NPC；各 NPC 在玩家、摄像机和调试 UI 切换模式下保持同一身份与状态

#### Scenario: Coordinator and session rebind after disable or rebuild
- **WHEN** Coordinator 被禁用后重新启用，或 WorldBootstrap session 失效/重建
- **THEN** 旧路径、旧 frame 标记和失效引用立即停止使用；重新启用/新 session 出现后 Coordinator 自动重新绑定有效 Registry/NavMesh/session，停在当前合法位置进入 Idle，继续下一新 frame，不依赖只执行一次的 Start

#### Scenario: Duplicate coordinator or invalid scene assembly fails closed
- **WHEN** 场景存在第二个 NPC 协调器、重复 Registry/Loader、错误路径组件、缺失 Collider/动画/配置或不受支持的引用
- **THEN** 场景验证和运行时初始化失败并报告对象与字段，NPC 不移动，系统不保留事件订阅、路径或动画所有权

#### Scenario: Off-screen and camera mode changes do not alter navigation
- **WHEN** NPC 离屏运行，或用户连续在 Resident 与 Observer 模式之间切换
- **THEN** 同一次 Navigation 命令继续按模拟时间推进且身份、目标、状态、位置和失败原因不被重置或修改

### Requirement: Local NavMesh generation is reproducible, recoverable and not committed

生成的 NavMeshData SHALL 仅保存在本地被 Git 忽略的稳定目录，不纳入 Git。Editor MUST 提供可重复烘焙/重建命令、精确来源和配置指纹、规范几何验证、本地重建文档及构建前缺失/过期检查；场景 MUST 通过稳定路径加载并安全失败，不长期保留 Missing Reference。

#### Scenario: Local bake is reproducible and recoverable
- **WHEN** 在具有仓库与必要第三方资源的本地工程执行批准烘焙命令两次，或删除本地生成数据后重新执行
- **THEN** 命令重建稳定本地路径的 NavMeshData 与 manifest，相同来源/配置/Agent 参数的规范几何哈希一致；场景不需手写修改或恢复丢失 GUID，Loader 可重新绑定有效数据

#### Scenario: Missing or stale local data fails build visibly
- **WHEN** Windows 构建前本地 NavMeshData 缺失、为空、Agent/Mask/配置不匹配或来源指纹过期
- **THEN** 构建前检查以明确恢复命令失败，不生成使用路线残缺数据的构建；场景在编辑器/运行时载入时无 Missing Reference，NPC 失败关闭并显示导航不可用原因

#### Scenario: Generated data is not committed or misrepresented
- **WHEN** 审计 Git 跟踪、场景引用和生成数据内容
- **THEN** 生成 `.asset`/`.meta`/manifest 位于精确忽略目录且未进入 tracked diff，场景不引用它们；来源只含项目自有代理/排除体，不包含第三方 GUID/源 FBX 路径/材质/纹理，且“无第三方 GUID”不被表述为公开分发许可

### Requirement: Minimal development debug UI exposes NPC navigation

现有开发调试 UI SHALL 提供最小 NPC Navigation 区，能够查看 NPC ID、职业、当前位置、目标地点、导航状态和失败原因，并支持选择有效锚点、发起移动、取消移动、验证 Pause 与四个倍率以及运行明确标注的测试路线。该区域 MUST 明确属于开发调试功能，不得冒充自主决策，也不得把场景层级暴露给未来 LLM。

#### Scenario: Debug UI shows live NPC navigation state
- **WHEN** 打开正式 Village 的 Runtime Debug UI
- **THEN** UI 显示 NPC 的稳定 ID、职业、实时位置、当前目标地点、导航状态和最近失败原因，并在状态变化时进行有界更新

#### Scenario: Valid target button drives the real command path
- **WHEN** 用户通过实际 UI 按钮选择已注册锚点并确认移动或取消
- **THEN** 操作调用与游戏系统相同的导航命令入口，显示目标替换、取消、失败或到达结果，不直接写入 Transform

#### Scenario: Test route and scale checks are explicitly development-only
- **WHEN** 用户触发重复测试路线或在 Pause、1x、2x、4x、10x 下观察 NPC
- **THEN** UI 明确标注测试路线为开发调试命令，不声称 Utility AI 或 Behavior Tree 已决策，且观察结果与权威时间、真实位移和动画一致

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
