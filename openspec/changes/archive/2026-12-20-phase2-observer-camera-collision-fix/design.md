# Design

## Context

- 基线：正式 `camera-system` 已归档并通过 Phase 1 验收；当前工作树另有未归档的 `phase2-npc-runtime-navigation` 与用户改动，本 Change 只处理相机观察模式的碰撞响应，不触碰 NPC/场景/建筑几何。
- 现场现象（用户确认）：观察模式下相机高度低于建筑高度并向建筑方向移动时，相机被外墙卡住；如果相机高于屋顶则能越过。
- 当前实现（`CameraRigController.cs`）：
  - `TickObserver` 由 WASD 计算观察中心 `Pivot`，再按 `ObserverCameraPose.CameraPosition` 得到期望相机位置；
  - 随后与居民模式共用 `ResolveSafeCameraTarget(_observerPose.Pivot, desired)` 与 `ClampCameraMotion`；
  - `IsObstacleCollider` 将路径包含 `/Collision/Buildings/` 的 Collider 视为障碍；`SphereCastNonAlloc` 以 `CameraCollisionRadius=0.28` 探测，碰撞时只把相机拉回最近安全距离，`ClampCameraMotion` 没有切向滑动或越过顶部的路径；
  - 观察中心只做地图边界与地面高度约束，不处理建筑体积；因此正对建筑持续输入时，`safeDistance` 退化为 0，相机停在墙前，表现为“撞墙卡住”。
- 规格约束：正式 `camera-system` 要求观察相机不得进入地面或建筑，最终相机路径经过碰撞验证，俯仰/缩放/地图边界受控，模式过渡持续应用安全距离；输入权威与 World Runtime 时间权威不得改变。用户选择方案 B：不放宽这些安全约束，也不允许穿墙，而是滑墙/自动抬高找出路。
- 治理备注：`docs/ROADMAP.md` 仍记录 Phase 1 关闭、Phase 2 尚未开始，与工作区存在的 `phase2-npc-runtime-navigation` 存在既有偏差；本设计不修改 ROADMAP，Apply 前若该偏差仍未解决需由人工确认处理方式。

## Goals / Non-Goals

**Goals:**
- 观察模式下，被建筑墙体阻挡且存在安全通路时不再原地卡死：可切向滑墙，或先平滑抬升越过障碍顶部再继续原方向移动。
- 任何时刻相机本体不进入地面、建筑、悬崖、大型障碍、桥梁、树干或批准障碍；最终候选路径都经过碰撞验证。
- 保持用户请求的观察中心、偏航、俯仰、缩放与地图边界语义；自动抬升为临时碰撞偏移，不污染保存的观察位姿。
- 最小改动，不改变 Resident 相机安全弹簧臂/树冠淡出，不改建筑 Collider、场景或第三方资源。

**Non-Goals:**
- 不移除观察模式全部碰撞、不开放穿墙/穿地、不做室内视角或建筑内部渲染。
- 不改变输入绑定、输入权威、WorldClock/WorldRuntimeSession 时间、模式状态机、场景生命周期、Resident 相机行为。
- 不做动态 NavMesh/建筑 carving、不做通用物理角色控制器或复杂的相机路径规划器，不引入新依赖。
- 不修改正式 Specs/历史归档、不 Archive、不提交/推送；不改变建筑或游戏玩法的既有其它契约。

## Decisions

### D1. 观察模式使用独立的碰撞响应流程，不与居民弹簧臂混用

`TickObserver` 在生成候选观察位姿后，不再直接使用 `ResolveSafeCameraTarget(pivot, desired)` 把观察距离按视线碰撞截短；改为观察模式专用的 `TryResolveObserverCameraPose`：

1. **直接候选**：按用户输入更新请求位姿；若从当前安全相机位置到候选位置的球形位移路径不碰障碍、候选位置无重叠、无穿地且在边界内，直接采用。
2. **切向滑墙**：若直接候选被阻挡，取最近有效障碍命中法线，把本次观察中心水平位移投影到障碍切平面（去除朝墙法向分量，保留切向分量，幅度不超过原输入位移）。用滑动后的观察中心重新计算相机位姿并验证完整路径；安全且有效进展时采用。此步处理斜向/贴墙输入，减少不必要的抬升。
3. **自动抬升**：若正对墙体、切向滑动无有效进展或滑动仍被阻挡，尝试在观察位姿上叠加向上的临时高度偏移 `observerLift`：以命中障碍的 `bounds.max.y + CameraCollisionRadius + CameraCollisionPadding`（或逐步探测得到的等价安全高度）为方向，在 `observerCollisionLiftMaxHeight` 上限内寻找候选相机位置和路径都安全的抬升高度。先平滑抬升，达到可通行高度后再推进观察中心；镜头继续朝向请求的观察中心（必要时由抬升后的相机位置重新计算视线旋转），不穿入建筑。
4. **安全失败**：若三类候选都不可行（障碍顶部被遮挡、配置上限耗尽、固定缓冲区饱和、初始重叠等），相机保持最后已验证安全位姿/当前位置；不穿模、不瞬移、不无限抬升。下一帧仍可重新响应输入，并在障碍消失后恢复。

任何分支最终候选都必须通过现有的最终路径碰撞验证、障碍白名单、地图边界与地面限制；不得绕过 `IsObstacleCollider` 白名单。

### D2. 观察位姿与临时碰撞抬升分离

- `_observerPose`（`CurrentObserverPose`）继续只保存用户请求并受配置限制的 `Pivot/Yaw/Pitch/Distance`；`CameraSystemController` 用于保存/恢复最后观察位姿的值不被自动抬升改写。
- 在 `CameraRigController` 内维护临时 `_observerLift` 及平滑速度；实际相机位置为请求位姿相机位置叠加世界向上抬升，实际取景仍瞄准观察中心。无障碍且请求位姿与恢复路径安全时，`_observerLift` 平滑衰减到 0。
- 进入/离开观察模式、过渡开始/中止、场景禁用/重载时清除抬升状态；重新进入使用保存的用户位姿并重新安全求解，不继承旧场景/旧抬升。
- 在观察模式切换/抬升中共用 unscaled client frame time；不触碰 `Time.timeScale` 或 World Runtime。

### D3. 配置与失败策略

- 在 `CameraSystemConfig` 增加：
  - `observerCollisionLiftMaxHeight`：最小 1、最大 60 米，默认 24 米（覆盖正式建筑/大型障碍约 17 米并留净空）；用于限制自动抬升，避免无限抬高。
  - `observerCollisionLiftSmoothTime`：正有限值（沿用 `ValidateFinitePositive` 约定），默认 0.14 秒；用于抬升/回落平滑，禁止瞬移。
- 在 `TryValidate` 中校验新字段；非有限、反向范围或超出上限时按既有失败路径拒绝初始化并报告字段。
- 观察模式碰撞查询复用 `RaycastHitCapacity`/`OverlapCapacity` 固定缓冲区；查询饱和、无有效命中或候选无法证明安全时保守回退到最后安全位姿，不假定数组有序或完整。
- 碰撞响应只影响相机 Transform；不修改玩家/NPC/世界状态；不新增网络/异步/数据库路径。

### D4. 纯数学最小拆分

- 在 `ObserverCameraMath` 增加无引擎物理依赖的小型纯函数：给定水平位移与墙面法线，投影得到安全切向位移（去除非有限值、去掉朝向墙面的分量、限制幅度不超过输入）。EditMode 直接测试其边界行为。
- 射线/球体/物理查询与状态管理仍留在 `CameraRigController`（Unity 适配层）；不为未需求预建通用碰撞框架。若现有工具可完全覆盖，则不新增多余类型。

### D5. Resident/Transition 兼容性

- `TickResident`、`ApplyResidentImmediate`、`ResolveSafeCameraTarget`、`ClampCameraMotion` 的 Resident 语义与树冠淡出不变；仅抽取共享安全查询辅助时保持输出等价。
- 模式过渡沿用现有 `TickTransition` 与 `BlockedHardLimit` 安全收束；开始/结束时清理观察临时抬升；进入观察的总览预设与返回居民路径不因本 Change 改变。
- 观察模式下 `occlusionFade.ReleaseAll()` 的现有行为保留，不把建筑改成透明淡出（避免新增材质/渲染系统）。

## Risks / Trade-offs

- **物理查询成本**：仅在观察模式被阻挡时增加少量 SphereCast/命中分析；使用固定缓冲区，不分配。需在 PlayMode 验证帧间无跳变、无 GC 峰值。
- **抬升观感**：自动抬升会改变实际取景高度/俯仰，但不会写回用户请求位姿；需要平滑时间与手动验收，避免突然弹高。无法越过屋顶或到达抬升上限时保守停在安全位姿，这是安全边界而非无限穿模。
- **障碍覆盖**：建筑代理可能由多个 MeshCollider/屋顶组成；使用命中 Collider 的 bounds 顶部可能高估高度，造成额外抬升；若实际验收过于夸张，可在 Apply 以同 Collider 的射线采样/更低保守上界修正，但不引入新物理层。
- **既有文档偏差**：ROADMAP 与活动 Change 的偏差不在本 Change 解决；Apply 前需人工确认治理处理。
- **回滚**：移除新字段、实现与测试，配置资产恢复旧值；无数据迁移或场景/Prefab/GUID 变更。

## Migration Plan

1. 人工批准本 Change 的 Proposal/Design/Specs/Tasks 后再进入 Apply。
2. 用 Unity Editor 更新 `CameraSystemConfig.asset` 新字段并保存；不手写场景/Prefab。
3. 完成实现、EditMode/PlayMode 自动测试、正式 Village 观察模式人工视觉验收，更新证据与设计记录；批准前不修改正式 Specs/归档、不提交。

## Open Questions

- 无阻断设计问题。默认抬升上限 24 米/平滑 0.14 秒作为批准起点，如人工验收认为过高/过低可在 Apply 校准并记录实际结果；不改变方案 B 的安全边界。