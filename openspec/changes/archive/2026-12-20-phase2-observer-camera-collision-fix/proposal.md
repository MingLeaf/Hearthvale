# Proposal

## Why

用户人工 Play Mode 验收中确认：观察模式下，当相机高度低于建筑高度并向建筑方向移动时，相机被建筑外墙挡住并停在原地，连续输入也无法继续推进。当前实现中，观察模式复用了居民模式从观察中心到相机的安全弹簧臂路径碰撞，移动路径命中 `/Collision/Buildings/` 后仅截停在墙前，没有切向滑动或越过屋顶的恢复路径；这使观察模式在建筑附近不可用。

用户已明确选择方案 B：**保留观察相机不进入建筑/地面的约束，不允许整体移除相机碰撞，但撞墙时不再原地卡住，而是沿墙滑动或自动抬高越过屋顶后继续移动**。

## What Changes

- 为观察模式增加独立的碰撞响应策略，不改变居民模式现有的安全弹簧臂、树冠淡出、地图边界和最终路径验证契约。
- 当观察相机候选位置或移动路径被建筑等批准障碍阻挡时：
  - 先尝试保留用户请求位姿，沿障碍表面的水平切向滑动相机/观察中心，让斜向或贴墙输入能够继续产生位移；
  - 当正对墙体、切向分量不足或仍被阻挡时，在配置上限内自动抬高相机，越过屋顶或障碍顶部后继续沿原方向移动；
  - 任一候选都必须经过最终路径碰撞验证，不能穿入建筑、地面、悬崖、大型障碍、桥梁或树干；若不存在安全滑动/抬升路径，停留最后安全位姿并保持可恢复。
- 自动抬升是临时碰撞偏移，不写回用户请求的观察中心、偏航、俯仰和缩放参数；镜头仍以观察中心为取景参考，抬升平滑受控，并在障碍解除或离开观察模式后回落/清零。
- 在 `CameraSystemConfig` 增加有限的观察碰撞响应参数（最大自动抬升高度与抬升平滑时间），并在 Apply 时同步配置资产与配置校验测试。
- 新增 EditMode 数学/配置测试、PlayMode 合成障碍与正式 Village 观察模式回归，以及实际 Play Mode 视觉/交互验收证据。
- 不改变输入权威、World Runtime/WorldClock 时间权威、模式过渡契约、场景/建筑碰撞几何、居民模式行为或任何正式 Specs/历史归档；不执行 Archive、`git add/commit/push`。

## Capabilities

### Modified Capabilities

- `camera-system`: 保留“观察相机不得进入地面或建筑”的既有安全约束，并补充观察模式下撞墙后的切向滑动、自动抬升、临时状态回收与安全失败行为，避免相机在建筑旁原地卡死。

## Impact

- 代码范围（Apply 时）：`Assets/_Project/Scripts/Presentation/Camera/CameraRigController.cs`、`ObserverCameraMath.cs`（纯数学辅助）、`CameraSystemConfig.cs` 及对应 EditMode/PlayMode 测试；必要时只增加最小测试辅助读取接口。
- 配置范围：`Assets/_Project/Configs/CameraSystemConfig.asset` 通过 Unity Editor 增加观察碰撞响应参数；不修改场景、Prefab、建筑 Collider、第三方源或包依赖。
- 运行时约束：碰撞处理只在观察模式响应输入时执行，复用固定缓冲区、无新依赖、无网络/数据库/主线程阻塞；使用 unscaled client frame time。
- 回滚：移除观测碰撞响应代码、配置字段与新增测试，恢复配置资产默认值即可；无存档或数据迁移。
- 工作树说明：当前工作树存在未归档的 `phase2-npc-runtime-navigation` 及其未提交文件；Apply 时只改本 Change 范围内的相机文件/配置/测试/证据，不混入 NPC 改动，不覆盖既有用户修改。
- 治理备注：`docs/ROADMAP.md` 当前仍记录 Phase 1 关闭、Phase 2 尚未开始，与工作区中已有的 `phase2-npc-runtime-navigation` Change 存在既有文档偏差；本 Proposal 不修改 ROADMAP，待既有 Change 验收归档/人工确认后按流程统一更新。