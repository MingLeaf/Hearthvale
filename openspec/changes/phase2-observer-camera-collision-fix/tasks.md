# Tasks

## 1. Approval and Baseline

- [x] 1.1 记录用户 2026-12-19 选择方案 B（保留观察相机不进入建筑/地面，撞墙时沿墙滑动或自动抬高越过屋顶，不整体移除碰撞）并确认 Proposal/Design/Specs/Tasks 已获人工批准；验证：`openspec validate phase2-observer-camera-collision-fix --type change --strict` 与 `docs/ROADMAP.md`/活动 Change 的治理偏差已报告并得到处理指示。
- [x] 1.2 记录 Apply 基线：HEAD、Git 状态、未归档 `phase2-npc-runtime-navigation` 文件边界、正式 `CameraSystemConfig.asset` 与 `Village.unity` 基线；验证：只修改本 Change 批准范围，不覆盖用户脏文件、不改场景/Prefab/建筑 Collider。
- [x] 1.3 通过 Unity MCP/Editor 同步 `CameraSystemConfig.asset` 新观察碰撞参数并保存 `.meta`/GUID 不变；验证：配置资产新增字段与代码默认值一致，未手写/破坏场景或资源 GUID。

## 2. Pure Math and Configuration

- [x] 2.1 在 `ObserverCameraMath` 增加切向滑动纯函数：输入水平位移与障碍法线，输出去除朝墙分量且幅度不超过原始输入的水平位移；处理非有限、退化法线与零输入。验证：EditMode 数值测试覆盖垂直撞墙（滑动为零）、斜向/切向（切向分量保留且幅度受限）、反向/退化输入无 NaN。
- [x] 2.2 在 `CameraSystemConfig` 增加 `observerCollisionLiftMaxHeight`（默认 24m，合法范围 1..60m）与 `observerCollisionLiftSmoothTime`（默认 0.14s，正有限值），扩展 `TryValidate` 与 `CameraSystemConfigTests`；验证：默认配置有效，0/负数/NaN/Infinity/越界以准确字段名失败。
- [x] 2.3 运行 EditMode 定向测试 `CameraSystemCoreTests`/`CameraSystemConfigTests` 并保存结果路径；验证：新增数学与配置断言通过，既有相机状态机/边界测试不削弱。

## 3. Observer Collision Response

- [x] 3.1 为 `CameraRigController` 实现观察模式专用候选位姿求解：直接安全候选 -> 最近有效障碍法线上的水平切向滑动 -> 在 `observerCollisionLiftMaxHeight` 内自动抬升越过顶部 -> 保持最后安全位姿的保守回退；复用 `IsObstacleCollider` 白名单与现有固定查询缓冲区。验证：所有候选经过最终路径验证，查询饱和/无安全解不穿模。
- [x] 3.2 将自动抬升实现为独立临时状态：以观察中心为取景目标计算实际相机位置/视线，`CurrentObserverPose` 保持用户请求的受限 Pivot/Yaw/Pitch/Distance；抬升按 `observerCollisionLiftSmoothTime` 平滑进出、上限受配置约束，恢复到未抬升位姿前重新验证路径。验证：EditMode/PlayMode 断言请求位姿参数不被抬升污染，实际抬升不超过上限。
- [x] 3.3 处理观察抬升生命周期与模式边界：进入/退出观察、过渡开始/中止、组件禁用、场景重载时清零或重置抬升状态；观察输入继续使用 unscaled client frame time，不改 WorldClock/`Time.timeScale`、不改变输入权威或过渡安全收束。验证：重载/切换后无旧抬升或旧位姿残留。
- [x] 3.4 保持居民模式碰撞、树冠淡出、总览进入/恢复与模式过渡行为等价；若抽取共享查询仅做无行为变化的最小重构。验证：既有 Resident 相机碰撞/过渡测试全部通过，无新行为回归。

## 4. PlayMode and Visual Verification

- [x] 4.1 新增 PlayMode 合成建筑夹具覆盖：对角线输入沿墙滑动；正对建筑且低于屋顶时自动抬升并继续水平推进；每帧相机不与建筑/地面重叠；屏障移开后平滑回落；上限/顶部遮挡/查询饱和时安全停留。验证：测试实际运行并记录 XML；不以仅数学测试代替物理集成验证。
- [x] 4.2 新增正式 Village PlayMode 回归：在真实建筑旁以低于屋顶的观察相机向建筑推进，确认不再原地卡死且不穿模；检查边界/缩放/旋转、观察中心可见性、退出再进入与场景重载。验证：正式场景真实物理/导航无关相机行为通过，并记录观察结果。
- [x] 4.3 运行完整 EditMode 与 PlayMode 套件并记录真实总数/通过/失败/跳过/耗时/XML 路径；验证：失败为 0，既有 Explicit/Ignored 项如实说明，不删减断言。
- [x] 4.4 在 Unity Editor/MCP 中实际进入 Play Mode 人工脚本验证观察模式：低角度推进建筑、斜向滑墙、越过屋顶、抬升回落与 Resident 返回；保存适用的截图/GIF 与 manifest 到批准 `docs/evidence/` 路径。验证：UI/交互变更以实际画面与运行状态验收，不以代码完成替代。

## 5. Documentation and Acceptance

- [x] 5.1 运行 `Village` 相关 Validator、`openspec validate phase2-observer-camera-collision-fix --type change --strict`、`openspec validate --all --strict`、`scripts/ai/check-repository.ps1` 与适用的 Windows Development Build；验证：原始退出码/日志/结果路径记录，失败修复或报告。
- [x] 5.2 更新 `docs/TDD.md`、`docs/DECISIONS.md`、`docs/AI/*`（仅记录已执行结果与批准参数）、`docs/evidence/phase2-observer-camera-collision-fix/` 或批准证据位置，并列出修改文件与真实 diff；不修改正式 Specs/历史归档，不 Archive/Git add/commit/push。
- [x] 5.3 向用户提交最终报告：修改文件、自动化与人工验证结果、未验证项、已知风险与是否满足验收条件；等待用户明确验收后再请求正式 Specs 同步/Archive 授权。

## User acceptance confirmation (2026-12-20)

- 用户确认观察相机撞墙修复人工 Play Mode 复验通过，验收标记完成并纳入本轮本地提交；未 Archive、未同步正式 Specs、未 push。
