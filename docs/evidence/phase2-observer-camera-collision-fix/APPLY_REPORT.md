# Phase 2 Observer Camera Collision Fix — Apply Report

- Change: `phase2-observer-camera-collision-fix`
- 日期: 2026-12-20 (Asia/Shanghai)
- 状态: **Apply 实现、自动化/真实场景证据采集、用户人工 Play Mode 复验、正式 Specs 同步与 Archive 全部完成（2026-12-20）**。归档位置 `openspec/changes/archive/2026-12-20-phase2-observer-camera-collision-fix/`；已随 `main` 推送至 `origin/main` `231cee1`。
- 批准依据：用户 2026-12-19 选择方案 B，并于随后明确“批准”进入 Apply：保留观察相机不进入建筑/地面的约束，撞墙时沿墙滑动或在配置上限内自动抬升越过屋顶；不整体移除碰撞。

## 0. Apply 基线

- HEAD: `20fbcecc3c734e213464c07a6675a31a5c99e86e`（`feat: complete phase1 camera system`）。
- 工作树在 Apply 前已包含当时尚未归档的 `phase2-npc-runtime-navigation`、NPC/导航源码与证据等既有脏/未跟踪内容；该 Change 现已归档于 `openspec/changes/archive/2026-12-20-phase2-npc-runtime-navigation/`。本 Change 在 Apply 轮未修改、未回滚这些文件，实际 diff 仅含本报告第 3 节列出的相机/配置/测试/文档与新增证据。
- 基线 `CameraSystemConfig.asset` 尚无观察碰撞抬升字段；正式 `Village.unity`、建筑 Collider、Prefab、Packages 未由本 Change 改动；`Builds/`、`.ai-tools/`、`docs/evidence/phase2-observer-camera-collision-fix/building-lift/` 均为本地/证据目录（Builds、.ai-tools ignored）。
## 1. 根因

- 观察模式 `TickObserver` 复用了居民模式 `ResolveSafeCameraTarget(pivot, desired)`：相机移动路径命中建筑时只截停在墙前，且没有切向滑动/越过顶部路径。
- 当观察相机高度低于屋顶并朝建筑移动时，安全距离退化为 0，持续输入无法推进，用户观察到的现象就是“撞墙卡住”。问题不是缺少碰撞，也不是输入失效。

## 2. 实现摘要

- `ObserverCameraMath.SlideAlongWall`：纯数学投射，将水平位移投影到障碍切平面，去除墙面法向分量并限制不超过原始位移；非有限/退化输入 fail-closed 返回零。
- `CameraSystemConfig`：新增 `observerCollisionLiftMaxHeight = 24f`（合法 1..60m）与 `observerCollisionLiftSmoothTime = 0.14f`（正有限值）；`TryValidate` 与配置资产已通过 Unity MCP/Editor 同步。
- `CameraRigController.TickObserver` 改为观察模式专用响应顺序：
  1. 直接安全候选；
  2. 命中最前有效障碍后尝试水平切向滑动；
  3. 正对墙体/滑动不足时，在 `observerCollisionLiftMaxHeight` 上限内平滑抬升相机（以障碍 `bounds.max.y + CameraCollisionRadius + CameraCollisionPadding` 计算所需净空）；
  4. 无安全解、顶部不可越、达到上限或查询饱和时保持最后安全位姿。
- 临时 `_observerLift`/`_observerLiftVelocity` 不写回 `CurrentObserverPose` 的 Pivot/Yaw/Pitch/Distance；抬升时相机仍朝向观察中心取景，障碍解除后平滑回落。进入/离开观察模式、过渡、组件禁用时清零。
- `TrySweepObserverCamera` 复用固定缓冲区/障碍白名单/最终路径验证；对“当前相机经 OverlapSphere 判明安全、但 SphereCast 因贴墙返回距离 0”的数值初始接触做过滤，仍以目标重叠检查兜底。
- Resident 相机安全弹簧臂、树冠淡出、模式过渡、输入权威与 WorldClock 契约保持不变；未改场景、Prefab、建筑 Collider 或第三方资源。

## 3. 修改文件

- `Assets/_Project/Scripts/Presentation/Camera/ObserverCameraMath.cs`
- `Assets/_Project/Scripts/Presentation/Camera/CameraSystemConfig.cs`
- `Assets/_Project/Scripts/Presentation/Camera/CameraRigController.cs`
- `Assets/_Project/Configs/CameraSystemConfig.asset`（仅新增两个观察碰撞字段）
- `Assets/_Project/Tests/EditMode/CameraSystemCoreTests.cs`
- `Assets/_Project/Tests/EditMode/CameraSystemConfigTests.cs`
- `Assets/_Project/Tests/PlayMode/CameraRigCollisionPlayModeTests.cs`
- `Assets/_Project/Tests/PlayMode/CameraSystemPlayModeTests.cs`
- `docs/TDD.md`、`docs/DECISIONS.md`、`docs/AI/Architecture.md`、`docs/AI/ProjectContext.md`
- `openspec/changes/archive/2026-12-20-phase2-observer-camera-collision-fix/tasks.md`
- `docs/evidence/phase2-observer-camera-collision-fix/`（本报告、测试结果、40 张连续帧 PNG、`manifest.tsv`、`building-lift.gif`）

## 4. 实际验证结果

| 验证 | 结果 |
|---|---|
| EditMode 全量 | **193 total / 167 passed / 0 failed / 26 ignored**，6.967 s；`.ai-tools/test-results/editmode-observer-final.xml`（SHA-256 `8E67282C…138C2CE`） |
| PlayMode 全量 | **59 total / 58 passed / 0 failed / 1 Explicit skipped**，126.331 s；`.ai-tools/test-results/playmode-observer-final.xml`（SHA-256 `FEB9DFFAC50D8157403E97B04AAC4ABCEF7C416C13E811D37A50D0D58C3D7349`） |
| 新增 EditMode 数学/配置 | `SlideAlongWall` 正负向测试；`observerCollisionLiftMaxHeight/SmoothTime` 范围/非有限校验；均通过 |
| 新增 PlayMode 合成夹具 | 对角输入沿墙滑动且不穿模；正对建筑自动抬升越过并回落、请求 Pitch/Distance 不变；抬升上限耗尽时安全停留；70 Collider 查询饱和时安全停留；全部通过 |
| 正式 Village PlayMode | `ObserverCameraClearsFormalBuildingWallWithoutStuckOrPenetration` 通过：真实 `Farm/Collision/Buildings/Plane.022` 的真实墙面法线方向推进，抬升越过、全程无建筑 Collider 重叠、结束后抬升回落 |
| 连续帧视觉采集 | `CaptureObserverCameraBuildingResponseFrames` 通过：40 帧 960×540 PNG + `manifest.tsv`；峰值抬升 `4.953m`（frame 34），峰值相机 Y `12.453m`，末帧抬升 `0.025m`，`penetrating=0` 全程，Pitch `30.000`/Distance `12.000` 恒定；`building-lift.gif` SHA-256 `5150FBB46DB94A554A3876E7973D0E510C109FC6B91D161EDAC24282136BF7FF` |
| Windows Development Build | 成功；`147010233 bytes, 00:00:09.1614187`；构建前本地 NavMesh/Validator 检查通过 |
| Windows Build 启动 smoke | 存活 ≥12 s；日志包含 `CameraSystemController` 初始化，无异常/错误（`.ai-tools/logs/build-smoke-observer-player.log`） |
| OpenSpec strict | change valid；`openspec validate --all --strict`：11 passed / 0 failed（11 items） |
| Repository/meta/secrets audit | exit 0；PASS every Assets entry has `.meta`；PASS no obvious credential/db/secret files |

## 5. 未验证项 / 风险 / 下一步

- **用户人工 Play Mode 验收已通过（2026-12-20 用户确认）**：正式 Village 中观察模式撞墙卡顿修复经用户复验通过；真实场景截图/GIF 作为辅助证据留存。
- 未做专门 GPU/帧耗时 profiler 测量；碰撞查询复用固定缓冲区，仅在观察模式被阻挡时增加少量物理查询。
- 观察模式仍遵守“不穿入地面/建筑”的安全边界；屋顶上方过高等配置上限不可越过的障碍会按设计安全停留，不会穿模。
- 治理备注已解决：最终收尾已同步 `camera-system` 等正式 Specs、将两个 Phase 2 Change 归档并更新 `docs/ROADMAP.md`；既有用户 Phase 1 证据脏文件仍未纳入提交。
- 下一步：本 Change 已完成正式 Specs 同步、Archive 并随 `main` push 至 `231cee1`；后续在 Phase 2 内另行创建 Needs、Utility AI、Behavior Tree 与基础自主行为方向的 Proposal。
