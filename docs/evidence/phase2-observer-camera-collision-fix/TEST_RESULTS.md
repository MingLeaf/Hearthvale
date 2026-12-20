# Phase 2 Observer Camera Collision Fix — Test Results and Acceptance Ledger

- Change: `phase2-observer-camera-collision-fix`
- 日期: 2026-12-20 (Asia/Shanghai)
- 批准：用户 2026-12-19 选择方案 B，随后批准 Apply。
- 状态：Apply 自动化、真实 Village 证据采集与用户人工 Play Mode 复验完成（2026-12-20 用户确认通过）；正式 Specs 已同步并 Archive，已随 `main` push 至 `origin/main` `231cee1`。

## 1. 最终测试矩阵（本轮实际执行）

| Suite | Total | Passed | Failed | Skipped/Ignored | Duration | 结果文件 | SHA-256 |
|---|---:|---:|---:|---:|---:|---|---|
| EditMode 全量 | 193 | 167 | 0 | 26 Ignored | 6.967 s | `.ai-tools/test-results/editmode-observer-final.xml` | `8E67282C955197A37C85B9F4781D9F316314213DB91A3119CA2B9BA38138C2CE` |
| PlayMode 全量 | 59 | 58 | 0 | 1 Explicit skipped | 126.331 s | `.ai-tools/test-results/playmode-observer-final.xml` | `FEB9DFFAC50D8157403E97B04AAC4ABCEF7C416C13E811D37A50D0D58C3D7349` |
| CameraSystemCoreTests（定向） | 9 | 9 | 0 | 0 | 0.043 s | `.ai-tools/test-results/camera-observer-collision-editmode.xml` | — |
| CameraSystemPlayModeTests（含正式场景与采集） | 8 | 8 | 0 | 0 | 18.297 s | `.ai-tools/test-results/camera-system-playmode-observer.xml` | — |
| Observer 饱和查询定向 | 1 | 1 | 0 | 0 | 2.032 s | `.ai-tools/test-results/observer-saturation-playmode.xml` | — |

- PlayMode 唯一 Explicit skip 为既有 `PlayerRuntimeEvidenceCaptureTests.CaptureAutomatedWalkRunAndStopFrames`（Phase 1 既有交互式采集用例，与本 Change 无关）。
- EditMode 26 ignored 与既有基线一致；本 Change 未删除或改写既有 Ignore。

## 2. 新增/加强测试

### 2.1 EditMode

- `CameraSystemCoreTests.SlideAlongWallRemovesWallNormalComponent`：斜向位移沿墙面法线 `(0,0,-1)` 投射，仅保留 X 切向且保持幅度上限。
- `CameraSystemCoreTests.SlideAlongWallFailsClosedForDegenerateOrNonFiniteInputs`：垂直撞墙、NaN、Infinity、天花/地面法线与零法线返回零。
- `CameraSystemConfigTests.InvalidObserverCollisionLiftConfigurationIsRejected`：`observerCollisionLiftMaxHeight` 0/60.01 与 `observerCollisionLiftSmoothTime` 0/-0.1 均按字段名拒绝。
- `CameraSystemConfigTests.NonFiniteObserverCollisionLiftConfigurationIsRejected`：正无穷按字段名拒绝且给出非空消息。

### 2.2 PlayMode 合成夹具

1. `CameraRigCollisionPlayModeTests.ObserverCameraSlidesAlongBuildingWallWithoutEnteringGeometry`：对角输入沿真实 `BoxCollider` 墙面滑动，X 前进 >1.2m，未穿墙，未触发抬升。
2. `CameraRigCollisionPlayModeTests.ObserverCameraLiftsOverBuildingHeadOnAndRecoversRequestedPose`：正对 11m 高建筑，相机 Y=9.952m；抬升越过（峰值 >0.5m 且 ≤24m），请求 Pitch/Distance 不变，越过后平滑回落；退出/重新进入观察模式后临时抬升清零。
3. `CameraRigCollisionPlayModeTests.ObserverCameraHoldsSafePoseWhenBuildingCannotBeClearedWithinLiftLimit`：`liftMax=1m` 不足以越过 11m 建筑，相机安全停在墙前，未穿入 Collider，抬升 ≤1m。
4. `CameraRigCollisionPlayModeTests.ObserverCameraHoldsSafePoseWhenCollisionQueryIsSaturated`：70 个重叠 BoxCollider 使固定缓冲区饱和，相机安全停在前方，不穿模、不编造抬升。
5. 既有 Resident 碰撞/过渡/饱和/初始重叠 5 个用例继续通过；未削弱断言。

### 2.3 正式 Village PlayMode

- `CameraSystemPlayModeTests.ObserverCameraClearsFormalBuildingWallWithoutStuckOrPenetration`：
  - 加载正式 `Assets/_Project/Scenes/Village.unity` 并完成 Resident→Observer 过渡；
  - 对 `Village/Landmarks/Farm/Collision/Buildings/Plane.022` 从真实 MeshCollider 射线取得实际墙面点与法线，沿墙面内法线构造正对撞墙路径（Pitch 30°、Distance 12m、相机 Y=7.5m < 屋顶 12.72m）；
  - 持续输入 W，断言相机沿内法线越过 19m 以上、峰值抬升 >0.5m 且 ≤配置上限、每帧 `Physics.OverlapSphere` 不与真实 MeshCollider 重叠、Pitch/Distance 不变、越过后抬升回落到 ≤0.05m；通过。
- `CameraSystemPlayModeTests.CaptureObserverCameraBuildingResponseFrames`：
  - 同一正式场景/建筑/输入路径，输出 40 帧 960×540 PNG 到 `building-lift/`，同时生成 `manifest.tsv` 与 `building-lift.gif`；
  - 实际 manifest：`peakFrame=34, peakLift=4.953m, peakCameraY=12.453m, lastFrame=40, lastLift=0.025m, penetrating=0, pitch=30.000, distance=12.000`；
  - `building-lift.gif` SHA-256 `5150FBB46DB94A554A3876E7973D0E510C109FC6B91D161EDAC24282136BF7FF`。

## 3. 其它验证

| 验证 | 实际结果 |
|---|---|
| `openspec validate phase2-observer-camera-collision-fix --type change --strict` | exit 0；`Change 'phase2-observer-camera-collision-fix' is valid` |
| `openspec validate --all --strict` | exit 0；`Totals: 11 passed, 0 failed (11 items)` |
| `scripts/ai/check-repository.ps1` | exit 0；PASS .meta audit；PASS sensitive-file audit |
| `scripts/ai/unity.ps1 build-windows` | 成功；`Windows development build succeeded ... (147010233 bytes, 00:00:09.1614187)`；`Builds/` 保持 ignored |
| Windows Build 启动 smoke | 启动存活 ≥12 s；`CameraSystemController` 初始化，未发现异常/错误；`.ai-tools/logs/build-smoke-observer-player.log` |
| OpenSpec / 仓库审计（Apply 轮） | 两项均 exit 0；该轮未修改正式 Specs/历史归档、未执行 Archive/Git 写操作；最终收尾的同步、归档与 push 状态见顶部与 `APPLY_REPORT.md` |

## 4. 未验证项与限制

- 用户人工 Play Mode 复验已完成并于 2026-12-20 确认通过；真实场景截图/GIF 为辅助证据。
- 无 GPU/帧耗时 profiler 数据；查询成本只在被阻挡时的少量物理投射/重叠查询，使用固定缓冲区。
- 未新增动态障碍/建筑 carve 或任何场景几何改动。
- `docs/ROADMAP.md` 与现有活动 Change 的既有治理偏差仍在；本 Change 未修改 ROADMAP。
