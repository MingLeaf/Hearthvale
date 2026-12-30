# Tasks

> 本 Change 当前仅完成 OpenSpec Planning（proposal/design/specs delta/tasks）。以下任务在人工批准前不得执行（Apply 前状态全为未勾选）。只有实际完成并验证后才能勾选，禁止占位实现或虚构结果。

## 1. 基线、冲突检查与人工批准门

- [x] 1.1 人工批准本 Change 的 Proposal / Design / Specs Delta / Tasks 且范围未变化；用 `git status --short`、`openspec list`、`docs/ROADMAP.md` 复核工作树仅本 Change、无其他活跃 Change，批准前不修改实现/场景/资产/正式 Specs/历史归档
- [x] 1.2 Apply 首步重新 `grep` 正式 Specs 与 `docs/`（`抬升/Lift/遮挡/Occlusion/碰撞/虚化/淡出`），确认除 `camera-system` 外无新增冲突引用；确认 `village-npc-roster-ui` 对焦 Requirement 仍兼容（无需 Delta）

## 2. 相机几何穿透（D1/D2）

- [x] 2.1 将 `CameraRigController.IsObstacleCollider` 收敛为仅 `Village/Environment/Collision/Ground/` 与 `Village/Environment/Collision/Cliffs/`（继续排除 Trigger 与 `followTarget`），移除 Trees/LargeObstacles/Bridges/Buildings/Props；验证：由 EditMode/PlayMode 覆盖该谓词（可提取为纯函数测试），居民弹簧臂/观察扫掠/过渡路径均复用同一集合
- [x] 2.2 保持观察枢轴地图边界 clamp 与地面高度解析（`ObserverCameraMath.ClampPivot`、`ResolveObserverPivot`、`TryResolveGroundHeight` 中 Ground/Paths/Bridges 作为可行走高度）；验证：Ground/Cliff 仍防钻地/收拢/回退，建筑/树不再拉近
- [x] 2.3 观察碰撞响应：建筑/树/道具/大障碍/桥穿透、`CurrentObserverLift` 恒 0、不抬升、不改写请求位姿；Ground/Cliffs 保留切向滑动与安全保持；`observerCollisionLiftMaxHeight/SmoothTime` 字段与校验保留但钝化，注释与 `DECISIONS.md` 标注“保留/钝化，后续清理候选”；验证：抬升/滑墙旧断言迁移为穿透 + lift==0，Cliff 滑动/保持安全仍覆盖

## 3. 观察一次性对焦简化（D3）

- [x] 3.1 `TryFocusObserver` 移除抬升循环与 `IsCameraPositionClear` 门槛，仅用 `ResolveObserverPivot`（地图边界 + 地面高度）+ 居民取景生成位姿，非有限即失败；`ObserverCameraMath.TryCreateFocusPose` 纯数学保留；验证：建筑/树前后对焦成功不抬升、不失败；非 StableObserver/非有限点失败并保留最后安全位姿

## 4. 全模式多目标遮挡虚化（D4/D5）

- [x] 4.1 `CameraOcclusionFade` 改为多目标：`SetTargets(player, IReadOnlyList<Transform> npcs)`，玩家 + 5 NPC；全模式（Resident/Observer/Transition）每帧 `Tick(targetCamera, dt)`，移除观察/过渡 `ReleaseAll`；仅禁用/销毁/失败/卸载 `ReleaseAll`
- [x] 4.2 每目标可见性门控（`WorldToViewportPoint` z>0 且视口内）与“角色头/躯干→相机”射线探测；命中可虚化白名单（Trees/Buildings/Props/LargeObstacles/Bridges）加入并集 HashSet；共享遮挡只淡一次；非可虚化不淡；角色自身 Renderer/Collider 排除必须在探测/解析时按“当前目标集合”判断，不得烘入一次性映射
- [x] 4.3 零分配与幂等：缓存 `Collider→几何类别（Ground/Cliff/其它）` 与 `Collider→是否可虚化` 判定，移除稳态 `IsObstacleCollider`/`ProbeOccluders` 的 `GetPath` 字符串分配；复用射线数组/并集/目标列表/视口临时量；`BuildRendererMap` 仅一次；`FadeState` 仅首次遮挡创建；树冠 Bounds 补充探测按每目标方向/距离；稳定帧不 `new`、不重复应用
- [x] 4.4 材质恢复与泄漏：`ReleaseAll` 还原 `sharedMaterials`/`shadowCastingMode`/透明状态并销毁克隆；重载/切模式/禁用均恢复；验证：多目标淡出→恢复、重载无残留
- [x] 4.5 目标获取：`CameraSystemController` 新增可选 `NpcSimulationCoordinator` 序列化引用，读取 `Agents` 的 `Transform` 与玩家组合，仅在数量/引用变化时刷新并传给 rig→fade；协调器为空安全降级为仅玩家；不依赖 NPC 领域类型

## 5. 测试迁移与新增（D6）

- [x] 5.1 迁移 `CameraRigCollisionPlayModeTests`：居民/观察的“建筑/大障碍拉近/滑墙/抬升”改为 Cliff/Ground 覆盖安全 + 新增建筑/树穿透用例；障碍选择/饱和/重叠恢复改 Cliff；过渡阻挡改 Cliff/边界并断言建筑不阻挡；不删断言、不跳过
- [x] 5.2 迁移 `CameraSystemPlayModeTests`：正式 Farm 建筑 `ClearsFormalBuildingWall…` 与 `CaptureObserverCameraBuildingResponseFrames` 改为穿透证据（不钻地、lift==0、Pitch/Distance 不变）
- [x] 5.3 迁移/适配 `PlayerOcclusionFadePlayModeTests`：既有树冠淡出/恢复适配新签名保留；新增多 NPC、观察模式玩家/NPC 建筑挡、相机在建筑内、离屏/背后不触发、共享一次、清除恢复、切模式/重载恢复、稳定帧零分配、角色自渲染器不淡出
- [x] 5.4 `CameraSystemCoreTests`（SlideAlongWall/对焦纯数学保留，必要时补遮挡门控纯数学）、`CameraSystemConfigTests`（lift 字段校验保留、复核默认有效）、`CameraSystemInputHandoffPlayModeTests`（复核穿透后平移/缩放/加速仍成立）、`NpcRosterObserverFocusPlayModeTests`（对焦“stays clear”改为不钻地/在地图内、允许与建筑重叠，保留一次性/不跟随）
- [x] 5.5 运行定向 EditMode/PlayMode 后全量 EditMode/PlayMode，记录总数/通过/失败/跳过与结果文件路径；确认无新增编译错误、既有警告与新增警告区分
- [x] 5.6 场景合同 / RuntimeScenePolicy / VillageNavigationValidator / VillageArtVillageValidator / check-repository 回归，记录各自原始输出（errors、anchors、bridges、PASS/0、repository check 结果）

## 6. 场景/编辑器接线与文档同步（Apply 阶段，人工批准后）

- [x] 6.1 经 Unity Editor/MCP 仅在 `Village/Camera` 的 `CameraSystemController` 上登记 `NpcSimulationCoordinator` 引用（保留 GUID/引用，不新增 Prefab/相机/材质）；刷新资源、等编译、读 Console
- [x] 6.2 同步文档：`docs/AI/Architecture.md`（相机行、Observer 撞墙/抬升描述）、`docs/TDD.md`（L33/L267/L273/L276/L277）、`docs/DECISIONS.md`（L213/L214 + 新增本 Change 决策）、`docs/ROADMAP.md`（归档登记），改写为“穿透 + 仅地面/悬崖/边界 + 全模式多目标虚化”
- [x] 6.3 制作 Windows Development Build 并启动 smoke，扫描 `Player.log` 异常（要求异常匹配为 0），记录构建结果/大小与日志路径

## 7. 验证、证据与最终报告

- [x] 7.1 Unity Play Mode 在正式 Village 获取自动截图证据到 `docs/evidence/phase3-camera-occlusion-pass-through/`：居民 NPC 树挡淡出、观察玩家/NPC 建筑挡淡出、相机在建筑内淡出、建筑/树穿透不拉近不抬升、对焦不抬升；明确标注自动截图非人工验收
- [x] 7.2 编写 `docs/evidence/phase3-camera-occlusion-pass-through/APPLY_REPORT.md` 与 `TEST_RESULTS.md`：测试数字取 XML 原始结果文件（含总数/通过/失败/跳过与路径），截图明确标注为自动截图、非人工验收，列出已验证/未验证/风险/证据路径
- [x] 7.3 运行 `openspec validate phase3-camera-occlusion-pass-through --type change --strict` 与 `openspec validate --all --strict`，保存原始输出并全绿；确认未改正式 Specs、未 Archive
- [x] 7.4 汇总修改文件（与 `git diff` 一致）、实际执行验证（总数/通过/失败/跳过/路径）、未验证项/风险/下一步；不自动 Commit/Push/Archive