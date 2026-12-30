# Proposal

## Why

当前相机把 Trees/Buildings/Props/LargeObstacles/Bridges 全部当作碰撞障碍：居民弹簧臂会因建筑/树木拉近，观察相机撞墙会切向滑动并临时抬升越顶，观察对焦会因建筑抬升或返回失败。这带来三个问题：

- 玩家在居民视角靠近房屋或树林时镜头频繁被拉近、贴脸，观看体验差；观察模式进入建筑群/树林时镜头被抬升或卡住，操作边界不可预期。
- 遮挡虚化只服务“玩家 + 居民模式”，观察模式下被关闭、过渡期被释放；观察模式（尤其镜头进入建筑内部）与其它 5 名 NPC 被遮挡时没有淡出，玩家看不到角色。
- 对焦在建筑后常因“抬升上限内无清晰位置”失败，与“点谁看谁”的预期不符。

负责人 2026-12-30 明确新契约：相机（居民弹簧臂、观察移动/旋转/缩放、观察对焦）不再与建筑及可虚化遮挡物碰撞，可直接穿过；仅 Ground、Cliffs、地图边界与既有观察枢轴/高度约束继续做几何约束（防钻地/穿出地图）。遮挡虚化常态化、面向所有可见玩家与 NPC、覆盖所有模式。本 Change 只做 OpenSpec Planning，不写代码、不改场景、不 Apply。

## What Changes

- **相机几何穿透**：把相机碰撞障碍集合收敛为仅 `Ground` 与 `Cliffs`（地图边界继续由观察枢轴 X/Z clamp、高度继续由地面高度解析约束）。Trees/Buildings/Props/LargeObstacles/Bridges 不再拉近、滑墙、抬升或因之拒绝对焦，相机可直接穿过。无安全位姿时保持最后一个已验证安全位姿（观察模式不引入传送/瞬移）。
- **观察碰撞响应重定义**：建筑/树/道具/大障碍/桥处相机直接穿过、不抬升、不改写请求位姿；Ground/Cliffs 仍约束，且不引入建筑越顶抬升。旧的切向滑动数学保留为对残余几何的通用处理，但不再作用于建筑。
- **一次性对焦简化**：对焦仅应用地图边界 clamp 与地面高度约束，不再因建筑抬升或失败；只对无效点（非有限/空配置）或非 StableObserver 失败并保留最后安全位姿。
- **全模式多目标遮挡虚化**：所有模式（StableResident / StableObserver / 过渡）每帧对“玩家 + 全部 5 名 NPC”检查：角色在相机视锥内且位于相机前方、且角色与相机之间存在可虚化遮挡物时，按现有 `OccludedAlpha`/`FadeDurationSeconds`/`FadeReleaseDelaySeconds` 淡出遮挡物，清除后平滑恢复。多角色共享遮挡只淡一次、遮挡物集合取并集；角色自身 Renderer 不淡出；非可虚化对象不淡出；离屏/相机后方角色不触发；从角色头/躯干向相机探射线以覆盖“相机在建筑内部”；稳定帧不新增分配、不重复工作；动态材质必须恢复、不得泄漏。
- **低耦合取目标**：相机模块经 `NpcSimulationCoordinator.Agents` 读取 5 名 NPC 的 `Transform`（仅 Transform，不依赖 NPC 领域逻辑），仅在目标集合变化时刷新；`CameraOcclusionFade` 保持可用注入的 Transform 列表独立测试。
- **测试迁移**：把旧“拉近/滑墙/抬升/拒绝对焦”断言改写为新契约（穿透不动 + 遮挡淡出 + 仅地面/边界安全约束），保留安全断言；新增多 NPC 虚化、相机在建筑内、离屏不触发、遮挡恢复、稳定帧、重载恢复用例；不删断言、不跳过。

## Capabilities

### New Capabilities

- 无新增能力。本 Change 仅在既有 `camera-system` 内新增一条遮挡虚化 Requirement 并修改相关 Requirements。

### Modified Capabilities

- `camera-system`：把“相机与建筑/可虚化遮挡物碰撞、观察抬升越顶、对焦因建筑失败”的旧契约改为“建筑与可虚化遮挡物可穿透，仅 Ground/Cliffs/地图边界/枢轴高度约束”；并新增“所有模式下对玩家与全部 NPC 的遮挡虚化”Requirement。

## Impact

- 代码与程序集：仅修改 `Hearthvale.Presentation` 的相机模块（`CameraRigController`、`CameraOcclusionFade`、`CameraSystemController`，必要时 `ObserverCameraMath` 新增纯数学辅助），不新增程序集或第三方包。相机仅通过 `Transform` 依赖 `NpcSimulationCoordinator.Agents`，不反向依赖 NPC 领域类型；核心判定尽量保持纯 C#/可 EditMode 测试。
- 场景与 Prefab：仅 Apply 获批后可能需要在正式 `Village.unity` 的 `CameraSystemController` 上登记 `NpcSimulationCoordinator` 引用（序列化字段），不新增 Prefab、相机、材质资产或第三方资源；保留场景 GUID 与既有对象引用。回滚：移除该引用并按需恢复旧碰撞/抬升/对焦分支。
- 依赖与兼容性：不新增包、SDK、API Key 或数据库；`observerCollisionLiftMaxHeight`/`observerCollisionLiftSmoothTime` 配置字段与校验保留（钝化不再参与建筑越顶），避免删除既有配置校验断言，并作为后续清理候选记录。
- 数据与存档：不涉及存档格式、数据库或持久化；遮挡虚化只在运行实例内存中克隆/恢复材质，场景重载后重新初始化。
- 架构：不改 WorldClock、NPC 行为/对话/UI/NavMesh、角色控制/动画、相机参数含义（保留字段语义说明）；不引入传送/瞬移。