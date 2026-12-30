# 相机遮挡穿透与全模式虚化 — 证据（自动截图，非人工验收）

- 生成方式：Unity PlayMode 自动化测试在正式 Village 场景中渲染并保存；**均为自动截图，非人工 Game View 验收**。
- 人工 Game View 验收尚待负责人执行；本文件不作为人工验收证据。

## 1. 树冠遮挡淡出（居民模式，玩家）
- `tree-canopy-fade/resident-tree-unfaded.png`：玩家被正式 Village 树冠遮挡、未淡出。
- `tree-canopy-fade/resident-tree-faded.png`：同一视线树冠按 `OccludedAlpha` 淡出、玩家可见。
- 来源：`CameraOcclusionFadePlayModeTests.FormalVillageCanopyFadesWhenRayMissesTrunkCollider`（从 phase1 证据目录复制；原文件已 git 还原）。

## 2. 观察相机穿过正式建筑（不抬升、不阻挡）
- `observer-building-pass-through/frame-01..10.png`；`observer-building-pass-through/manifest.tsv`。
- manifest 关键列：`lift` 全程 `0.000`；`inside_building` 由 `0 → 1 … 1 → 0`，即相机在观察推进中直接穿过正式 Farm 建筑体，期间无抬升、不钻地、Pitch/Distance 保持。
- 来源：`CameraSystemPlayModeTests.CaptureObserverCameraBuildingPassThroughFrames`。

## 场景覆盖说明（截图 vs 自动化断言）
- 建筑/树穿透、观察不抬升：**截图覆盖**（上两节）。
- 居民模式 NPC 被树挡淡出、观察模式玩家/NPC 被建筑挡淡出、相机在建筑内仍淡出、离屏/背后不触发、多角色共享遮挡只淡一次、遮挡清除恢复、角色自身渲染器不淡出、稳定帧分配测量：由 `CameraOcclusionFadePlayModeTests` 的自动化用例断言覆盖（8/8 通过），本轮**未逐一产出独立截图**（批处理自动运行；人工 Game View 截图待验收阶段补）。
- 对焦不抬升/不因建筑失败：由 `NpcRosterObserverFocusPlayModeTests` 与 `CameraRigCollisionPlayModeTests.ObserverCameraPassesThroughBuildingWithoutLifting` 断言覆盖。