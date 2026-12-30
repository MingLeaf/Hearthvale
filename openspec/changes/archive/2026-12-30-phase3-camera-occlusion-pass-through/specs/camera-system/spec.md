# Spec Delta

## MODIFIED Requirements

### Requirement: Resident camera handles formal-village occlusion

居民摄像机 SHALL 从玩家观察点向期望相机位置求解安全跟随位姿，仅对 `Ground`、`Cliffs` 与地图边界做几何约束（防钻地/穿出地图）；MUST NOT 因 Trees、Buildings、Props、LargeObstacles、Bridges 拉近、改变跟随距离或改变位姿，摄像机可直接穿过这些对象。查询未饱和时 MUST 遍历全部有效返回并选择最近的有效几何障碍；初始重叠或固定缓冲区饱和 MUST 使用最后一个已验证安全位姿或保守安全锚点。任何情况下实际安全距离 MUST 优先于配置的最小跟随距离。摄像机 MUST 忽略玩家自身、Trigger 与无关装饰对象。树冠/建筑等可虚化遮挡物不参与弹簧臂碰撞，其可见性由“All camera modes fade occluders for the player and every NPC”Requirement 处理。

#### Scenario: Nearest valid obstacle controls the spring arm

- **WHEN** `SphereCastNonAlloc` 返回多个命中且顺序未经排序，其中仅 Ground 与 Cliffs 属于保留的几何障碍
- **THEN** 摄像机只比较保留几何中的有效障碍并选择最近距离，不直接采用数组第一个命中；建筑、树、道具、大障碍与桥不参与该比较

#### Scenario: Initial overlap recovers to a safe pose

- **WHEN** 期望相机位置或当前相机球体已经与 Ground 或 Cliffs 重叠
- **THEN** 系统从最后一个有效安全位姿或观察点附近的保守锚点恢复，直到获得无重叠的安全位置，不把重叠状态作为正常跟随位姿；与建筑、树、道具、大障碍或桥重叠不视为需要恢复的状态

#### Scenario: Saturated query falls back safely

- **WHEN** 固定容量 SphereCast 或重叠查询达到缓冲区容量，无法证明已包含最近的有效几何障碍
- **THEN** 系统将查询视为饱和并使用最后一个已验证安全位姿或保守拉近位置，不假定当前结果完整或有序

#### Scenario: Obstacle clearing restores the view

- **WHEN** 造成遮挡的 Ground 或 Cliffs 离开摄像机到玩家的安全视线
- **THEN** 摄像机在配置时间内平滑恢复到许可跟随距离，不瞬移、不穿过仍存在的保留几何

#### Scenario: Tree canopy without a collider does not fully hide the player

- **WHEN** 摄像机到玩家头部的视线穿过正式 Village 中缺少碰撞几何的树冠或叶片 Renderer 包围盒
- **THEN** 居民弹簧臂不因树冠拉近或改变跟随距离，玩家可见性由“All camera modes fade occluders for the player and every NPC”Requirement 通过树冠淡出保持，视线清除后恢复原始材质、阴影与透明状态

#### Scenario: Irrelevant collider does not disturb the camera

- **WHEN** 玩家自身 Collider、Trigger、水面代理、SafetyBoundary、非遮挡装饰对象或可虚化遮挡物位于查询路径上
- **THEN** 它们不被错误视为需要拉近的几何障碍

#### Scenario: Final camera path is verified

- **WHEN** 居民跟随、观察移动、旋转、缩放或模式过渡产生新的相机候选位置
- **THEN** 仅对 Ground、Cliffs 与地图边界验证最终相机路径；建筑、树、道具、大障碍与桥不阻断路径；若保留几何路径不清晰则停在最近安全点，不穿地、不穿出地图、不瞬移

#### Scenario: Camera passes through buildings trees props large obstacles and bridges

- **WHEN** 期望相机位置或相机路径穿过 Trees、Buildings、Props、LargeObstacles 或 Bridges
- **THEN** 摄像机沿请求路径直接穿过这些对象，不拉近、不改变跟随距离、不抬升、不因这些对象改变位姿，也不接入阻挡

### Requirement: Observer mode supports independent bounded camera control

观察模式 SHALL 允许摄像机脱离玩家并独立控制：WASD 相对当前偏航在平面上移动观察中心，Left Shift 加速移动，按住右键并移动鼠标旋转视角，滚轮缩放。水平移动方向 MUST NOT 因俯仰角变化而异常；俯仰角、缩放距离、观察中心和摄像机位置 MUST 受基于正式地图实际范围的限制。摄像机 MUST NOT 进入地面以下或穿出地图边界；Trees、Buildings、Props、LargeObstacles 与 Bridges 可被直接穿过。最远缩放在批准视野下 SHALL 能合理覆盖正式村庄。

#### Scenario: Planar movement is independent of pitch

- **WHEN** 观察摄像机保持相同偏航但改变俯仰角，然后按 W、A、S、D 移动
- **THEN** 相同按键在修改前后产生相同的水平世界移动方向，不因俯仰角产生垂直漂移或速度突变

#### Scenario: Rotation and zoom are clamped

- **WHEN** 用户持续旋转鼠标或滚动滚轮直到边界
- **THEN** 俯仰角和缩放距离停在配置范围内，画面没有翻转、倒置、无限缩放或数值跳变

#### Scenario: Observer center stays inside the formal map

- **WHEN** 用户持续向任一地图边缘移动观察中心
- **THEN** 观察中心停在根据当前正式 Village 实际范围配置的边界内，不沿用旧 `80 × 80 m` 约束，也不无限移出地图

#### Scenario: Observer camera avoids geometry

- **WHEN** 用户在建筑旁、树林、悬崖、桥或地形附近旋转和近距离缩放
- **THEN** 摄像机可穿过 Trees、Buildings、Props、LargeObstacles 与 Bridges，同时保持在地面以上、不穿出地图边界、不出现黑屏或失去观察中心；仅 Ground、Cliffs 与地图边界可约束相机位置

#### Scenario: Maximum zoom covers the formal village

- **WHEN** 用户从局部观察位置滚动到批准的最大缩放并调整到总览预设
- **THEN** 正式村庄的主要可玩区域、六个功能区与 17 个空间锚点所在范围能在合理取景中被整体辨认，而不是只覆盖小片局部

### Requirement: Camera transitions are continuous and use client frame time

居民模式与观察模式之间 SHALL 平滑插值摄像机位置和旋转。每帧 MUST 先计算对 Ground、Cliffs 与地图边界的安全目标并验证最终相机路径；过渡期间持续应用安全距离、地图限制和输入锁。过渡不得因保留几何无限卡住，也不得为满足固定时长而强制穿地或瞬移；持久阻挡时 MUST 在限定真实时间内平滑收束或中止并返回来源模式的安全位姿。建筑、树、道具、大障碍与桥不阻断过渡路径（可穿过）。过渡和自由摄像机控制 MUST 使用 unscaled client frame time，且 MUST NOT 修改 `Time.timeScale`。场景禁用或卸载 MUST 取消未完成过渡并清理旧引用、订阅和临时材质。

#### Scenario: Both transition directions are continuous

- **WHEN** 用户从居民模式切换到观察模式，或从观察模式返回居民模式
- **THEN** 摄像机位置与旋转连续变化，没有明显跳帧、瞬移、穿地或丢失目标

#### Scenario: Blocked transition resolves without penetration

- **WHEN** 过渡路径持续被 Ground、Cliffs 或地图边界阻挡
- **THEN** 摄像机沿安全路径调整或平滑中止，并在限定真实时间内完成稳定收束；不无限停留、不强制穿地、不以瞬移替代安全路径验证

#### Scenario: Transition completes during paused simulation

- **WHEN** World Runtime 处于暂停状态时用户切换模式
- **THEN** 摄像机过渡仍按真实客户端帧时间完成，世界日历时间、暂停状态和昼夜表现不被切换修改

#### Scenario: Scene unload aborts transition cleanly

- **WHEN** 模式切换尚未完成时 Village 被禁用或卸载
- **THEN** 过渡停止，输入状态与事件订阅被清除，没有旧摄像机继续驱动新场景或残留透明材质

#### Scenario: Transition passes through buildings and trees

- **WHEN** 过渡路径穿过 Trees、Buildings、Props、LargeObstacles 或 Bridges
- **THEN** 过渡沿插值路径直接穿过这些对象，不因它们中止、拉近、抬升或改变目标位姿

### Requirement: Observer camera recovers from blocked movement without penetrating geometry

当观察相机被 Ground、Cliffs 或地图边界阻挡时，系统 SHALL 在防钻地、不穿出地图边界的前提下，优先沿障碍表面水平切向滑动；无有效进展、查询饱和或到达地图边界时 MUST 保持最后一个已验证安全位姿，不穿地、不越界、不瞬移。系统 MUST NOT 因 Trees、Buildings、Props、LargeObstacles 或 Bridges 滑动、抬升或保持位姿——这些对象可被直接穿过；MUST NOT 为建筑越顶做自动抬升。

#### Scenario: Observer camera slides along a blocking wall

- **WHEN** 观察相机被 Cliff（保留几何）表面斜向阻挡，且沿该表面切向滑动路径安全且在边界内
- **THEN** 相机沿 cliff 表面切向滑动并继续产生有效位移，不进入地面、不越过地图边界，滑动位移不超过原始输入对应的位移

#### Scenario: Observer camera rises over a blocking building

- **WHEN** 观察相机推进至建筑（历史上曾需要越顶抬升的场景）
- **THEN** 建筑不再阻挡、相机不抬升地直接穿过；本标题仅为满足 OpenSpec MODIFIED 的既有场景名对齐而保留（场景名不可删除），新契约的完整断言见下一条 “Observer camera passes through a blocking building without lifting”

#### Scenario: Observer camera passes through a blocking building without lifting

- **WHEN** 观察相机推进使路径进入 Trees、Buildings、Props、LargeObstacles 或 Bridges
- **THEN** 相机沿请求位姿直接穿过这些对象，不滑动、不抬升，`CurrentObserverLift` 保持 0，用户请求的 Pivot、Yaw、Pitch、Distance 不被改写

#### Scenario: Observer collision response fails safe

- **WHEN** 悬崖/地面/地图边界处不存在安全切向滑动路径、碰撞查询饱和或到达地图边界
- **THEN** 相机保持最后已验证安全位姿，不穿地、不越界、不瞬移；输入停止或障碍移开后能够恢复正常响应

#### Scenario: Collision lift is transient and bounded

- **WHEN** 相机在建筑或树处移动、旋转、缩放或切换模式，随后返回居民模式、卸载场景或重新加载 Village
- **THEN** `CurrentObserverLift` 恒为 0，不产生也不继承建筑越顶抬升；相机位姿仅受用户请求参数与 Ground/Cliffs/地图边界约束

### Requirement: Observer camera can one-shot focus on an external world point

观察相机 SHALL 支持经外部显式请求对焦到某个世界点位：仅当相机处于观察模式且已完成进入过渡（`CameraMode.Observer` 且 `Phase==StableObserver`）时，系统 MUST 以该世界点位加上居民相机目标高度作为观察 Pivot，复用现有 `CameraSystemConfig`/`CameraRigController` 的 resident 偏航、俯仰、距离与目标高度参数生成观察位姿，不得新增或另造相机参数。该对焦 MUST 只生效一次、不跟随目标移动。对焦位姿 MUST 仅经地图边界 clamp 与地面高度约束；MUST NOT 因 Trees、Buildings、Props、LargeObstacles 或 Bridges 抬升或失败。仅当相机未初始化、非 `StableObserver` 或对焦点为无效/非有限点时 MUST 拒绝并保持最后安全位姿、返回明确失败原因。对焦 MUST 使用不缩放时间，且不得改变 Resident 相机、过渡契约、世界时间或玩家/NPC 行为。

#### Scenario: Explicit focus request recenters the observer camera on the world point

- **WHEN** 相机处于观察模式 StableObserver，外部显式请求对焦到某世界点位（如某 NPC 的位置）
- **THEN** 相机以该点位（加居民目标高度）作为观察中心重新取景，且仅在本次生效；此后该世界点对应实体移动时相机保持不动（不跟随）

#### Scenario: Focus reuses resident framing parameters

- **WHEN** 观察相机按外部请求对焦到某世界点位
- **THEN** 生成的观察位姿使用现有 resident 偏航、俯仰、距离与目标高度参数（不新造参数），使观察相机相对 Pivot 的位移与 Resident 相机对同一目标点的取景一致

#### Scenario: Focus is rejected outside stable observer mode

- **WHEN** 相机处于 Resident 模式，或正处于进入/返回观察的过渡阶段，外部请求对焦
- **THEN** 系统拒绝该请求、不改变相机位姿、不扰动 Resident 跟随或进行中的过渡，并返回明确原因

#### Scenario: Focus succeeds regardless of buildings or trees

- **WHEN** 对焦目标与相机之间存在或重叠 Trees、Buildings、Props、LargeObstacles 或 Bridges
- **THEN** 对焦仍成功，相机可穿过这些对象，不抬升、不因这些对象拒绝对焦，仅受地图边界与地面高度约束

#### Scenario: Unsafe focus keeps the last safe pose and reports failure

- **WHEN** 对焦点为无效/非有限点，或相机未初始化、非 StableObserver，导致无法生成有效位姿
- **THEN** 相机保持最后验证的安全位姿、不穿地、不越界、不瞬移，并向调用方返回明确失败原因

#### Scenario: Focus pose becomes the restored observer view

- **WHEN** 观察相机对焦到某世界点位后切回 Resident 模式，随后再次进入观察模式
- **THEN** 相机恢复到最后一次聚焦的观察位姿（偏航、俯仰、距离与观察中心），与既有“再次进入观察恢复最后有效观察视图”的语义一致

## ADDED Requirements

### Requirement: All camera modes fade occluders for the player and every NPC

所有相机模式（StableResident、StableObserver、进入/返回过渡）SHALL 每帧对玩家与全部 5 名 NPC 评估遮挡：当角色在相机视锥内且位于相机前方，且角色与相机之间存在可虚化遮挡物（Trees、Buildings、Props、LargeObstacles、Bridges）时，系统 MUST 按现有 `OccludedAlpha`、`FadeDurationSeconds`、`FadeReleaseDelaySeconds` 参数淡出这些遮挡物；遮挡清除后 MUST 平滑恢复。多个角色共享同一遮挡物 MUST 只淡出一次，遮挡物集合取并集。角色自身 Renderer MUST NOT 淡出；非可虚化对象 MUST NOT 淡出；离屏或位于相机后方的角色 MUST NOT 触发淡出。为覆盖相机进入建筑内部，探测 MUST 从角色头/躯干向相机方向进行（或等效方法）。遮挡 MUST NOT 永久修改共享材质或泄漏运行时材质；稳定帧 MUST NOT 新增分配或重复工作。

#### Scenario: Resident-view NPC occluded by a tree fades

- **WHEN** 居民模式下某 NPC 位于相机视锥内且在相机前方，其与相机之间存在可虚化树
- **THEN** 该树按配置参数淡出到 `OccludedAlpha`，使该 NPC 保持可见，遮挡清除后平滑恢复

#### Scenario: Observer-mode building occlusion fades the player and NPCs

- **WHEN** 观察模式下玩家或任一 NPC 被建筑遮挡
- **THEN** 该建筑淡出；当玩家与多个 NPC 同时被遮挡时，各自的遮挡物都淡出

#### Scenario: Camera inside a building still fades occluders

- **WHEN** 相机位于建筑内部，而角色在建筑外部且位于相机前方
- **THEN** 从角色头/躯干向相机方向的探测命中该建筑并触发淡出，不因相机处于 Collider 内部而漏检

#### Scenario: Off-screen or behind targets do not trigger fade

- **WHEN** 角色位于相机视锥之外，或位于相机后方（视口 z≤0）
- **THEN** 该角色不触发任何遮挡淡出

#### Scenario: Shared occluder fades once

- **WHEN** 多个角色与相机之间是同一可虚化遮挡物
- **THEN** 该遮挡物 Renderer 只进入淡出集合并只淡出一次

#### Scenario: Occluder clearing restores original state

- **WHEN** 遮挡物离开角色到相机的视线或被移除
- **THEN** 依据 `FadeReleaseDelaySeconds` 平滑恢复到原始 alpha，并还原原始材质、阴影与透明状态，不永久修改共享材质

#### Scenario: Mode switch and reload restore fade state

- **WHEN** 用户在居民/观察模式之间切换，或卸载并重新加载 Village
- **THEN** 遮挡虚化在各模式持续正确生效；重载后新的相机实例重新初始化为无遮挡状态，不残留任何透明材质或旧遮挡状态

#### Scenario: Character renderers are never faded

- **WHEN** 玩家或任一 NPC 自身的 Renderer 位于某目标的遮挡判定路径
- **THEN** 角色自身 Renderer 不进入淡出集合，不被淡出

#### Scenario: Stable frames do not allocate or repeat work

- **WHEN** 连续稳定帧内遮挡关系不变
- **THEN** 系统不产生新的托管分配（含不逐命中重建几何/可虚化类别路径字符串——类别判定必须缓存）、不重复构建 Renderer 映射、不重复应用相同材质状态