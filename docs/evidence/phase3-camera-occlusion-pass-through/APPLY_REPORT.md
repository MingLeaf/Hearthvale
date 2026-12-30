# APPLY_REPORT — phase3-camera-occlusion-pass-through

- 日期：2026-12-30
- 状态：**已人工 Game View 验收通过（2026-12-30）**；Apply 完成（实现 + 自动化 + 构建/smoke + 证据），已归档至 `openspec/changes/archive/2026-12-30-phase3-camera-occlusion-pass-through/`。

## 1. 实现摘要（与 Design D1–D7 对应）
- D1 几何穿透：`CameraRigController.IsObstacleCollider` 仅保留 `Village/Environment/Collision/Ground/` 与 `Cliffs/`；Trees/Buildings/Props/LargeObstacles/Bridges 不再参与居民弹簧臂、观察扫掠/重叠、过渡路径。地图边界仍由 `ObserverCameraMath.ClampPivot`、高度仍由 `ResolveObserverPivot`/`TryResolveGroundHeight` 约束。
- D2 观察响应：建筑类穿透；`TryRaiseObserverLift` 钝化为返回 false，`CurrentObserverLift` 恒 0；Ground/Cliff 保留切向滑动与保持最后安全位姿；`observerCollisionLiftMaxHeight/SmoothTime` 字段保留校验（钝化，注释 + D-035 标注）。
- D3 对焦：`TryFocusObserver` 移除抬升循环与 `IsCameraPositionClear` 门槛，仅 `ResolveObserverPivot`（边界 + 地面高度）+ 居民取景；失败仅未初始化 / 非 StableObserver / 非有限点；`ObserverCameraMath.TryCreateFocusPose` 保留。
- D4 全模式多目标虚化：`CameraOcclusionFade.Tick(Camera, dt)` 在 Resident/Observer/过渡均执行；玩家 + 5 NPC 头/躯干→相机 RaycastNonAlloc；手动 FOV/aspect 视锥 + 前方门控；并集 HashSet 共享一次；角色自身 Renderer/Collider 在探测/解析时按当前目标集合排除（不烘进一次性映射）；缓存 `Collider→path` 消除稳态 GetPath 字符串分配；树冠 Bounds 补充按每目标方向/距离；材质/阴影/透明恢复与泄漏处理。`BuildRendererMap` 延后到首次 Tick（一次性）以捕获首帧存在的渲染器。
- D5 目标获取：`CameraSystemController` 新增可选 `NpcSimulationCoordinator` 引用，仅在 `Agents` 数量/引用变化时同步 Transform（缺失降级仅玩家）。
- 场景接线：经 Editor 批处理方法（MCP 不可用时的等效手段）仅在 `Village/Camera` 的 `CameraSystemController` 登记 `npcSimulationCoordinator`（`{fileID: 228892681}`，指向 `NpcSimulationCoordinator`），保留 GUID，场景 diff 仅 1 行新增。

## 2. 修改文件（与 git diff 一致）
- 生产代码：`Assets/_Project/Scripts/Presentation/Camera/CameraRigController.cs`、`CameraOcclusionFade.cs`、`CameraSystemController.cs`、`CameraSystemConfig.cs`（仅字段注释）；`Assets/_Project/Editor/Camera/CameraSystemVillageInstaller.cs`（新增幂等接线方法）。
- 场景：`Assets/_Project/Scenes/Village.unity`（`npcSimulationCoordinator` 引用 +1 行）。
- 测试：`Assets/_Project/Tests/PlayMode/CameraRigCollisionPlayModeTests.cs`、`CameraSystemPlayModeTests.cs`、`PlayerOcclusionFadePlayModeTests.cs`、`NpcRosterObserverFocusPlayModeTests.cs`。（`CameraSystemCoreTests`/`CameraSystemConfigTests`/`CameraSystemInputHandoffPlayModeTests` 复核后无需改动。）
- 文档：`docs/AI/Architecture.md`、`docs/TDD.md`、`docs/DECISIONS.md`（新增 D-035）、`docs/ROADMAP.md`。
- 证据：`docs/evidence/phase3-camera-occlusion-pass-through/`（SCREENSHOTS.md、TEST_RESULTS.md、APPLY_REPORT.md、tree-canopy-fade/、observer-building-pass-through/）。
- 已 `git restore` 的自动化副作用文件：`NotoSansSC-Regular SDF.asset`、`Hearthvale-URP.asset`、phase1 树冠 PNG 与 `VILLAGE_VALIDATION_REPORT.md`、phase2 defect-fix 证据帧（恢复后不计入本次改动）。

## 3. 验证（实际执行）
详见 `TEST_RESULTS.md`。摘要：
- EditMode 全量：**370 / 344 passed / 0 failed / 26 skipped**。
- PlayMode 全量（首次）`.ai-tools/test-results/playmode-results-final.xml`：**130 / 128 passed / 1 failed / 1 skipped**；唯一失败为 `NpcDefectVisualCaptureTests.CaptureResidentCameraWithPlayerAndNpcMovingTogether` 输入模拟时序抖动（“Simulated S input did not move the formal Player. Expected >0.35, was 0.0”）。
- 该失败隔离复跑 `.ai-tools/test-results/npcdefect-only.xml`：**1 / 1 passed**；**重跑全量** `.ai-tools/test-results/playmode-results-rerun.xml`：**130 / 129 passed / 0 failed / 1 skipped（Passed）**，确认首次失败为全量批量输入模拟抖动、与相机改动无关。
- 相机虚化定向 8/8 通过（`.ai-tools/test-results/playmode-fade-only.xml`）；`PlayerControllerPlayModeTests.WorldClock…` 隔离 1/1 通过（`playmode-player-only.xml`）。
- VillageNavigationValidator `errors=0; anchors=21; bridges=2`；VillageArtVillageValidator `VILLAGE_VALIDATION_OK;errors=0`；check-repository meta/sensitive PASS。
- Windows Development Build 成功；启动 smoke `Player.log` EXCEPTION_MATCHES=0。

## 4. 未验证项 / 限制 / 风险
- 人工 Game View 观感验收（穿墙近裁剪/内壁、遮挡淡出观感、对焦取景、6 角色探针帧开销）尚待负责人执行；自动截图非人工验收。
- 未逐一产出全部场景独立截图（多 NPC、相机在建筑内、离屏、共享、切模式/重载、稳定帧），这些由 PlayMode 断言覆盖（8/8）。
- 已知限制：未来角色处于建筑 Collider 内部（室内状态）时角色→相机射线起点在 Collider 内、不会命中该建筑（当前玩家与 5 NPC 均室外）。
- 风险：相机穿入建筑的近裁剪/内壁观感；探针与 Bounds 相交成本；动态材质恢复/泄漏；旧测试迁移量大；观察相机失去建筑阻挡后的可操作边界。

## 5. OpenSpec 校验原始输出
```
> openspec validate phase3-camera-occlusion-pass-through --type change --strict
Change 'phase3-camera-occlusion-pass-through' is valid

> openspec validate --all --strict
...
Totals: 16 passed, 0 failed (16 items)
```

## 6. 人工 Game View 验收

- 负责人 2026-12-30 于 Unity Game View 人工验收结论：**通过**。
- 验收项：居民/观察相机对建筑/树/道具/大障碍/桥穿透、不拉近不抬升；观察对焦成功不失败；全模式玩家+5 NPC 遮挡虚化、共享一次、离屏不触发、清除恢复；地面/悬崖/地图边界仍安全；切换/重载无残留材质。
- 说明：`SCREENSHOTS.md` 中自动截图仍标注为“自动截图，非人工验收”；本条为负责人人工 Game View 验收记录。