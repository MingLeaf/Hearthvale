# Local NavMesh Rebuild Procedure (Phase 2 NPC Runtime & Navigation)

- 目标：重新获取 Hearthvale 仓库（及必要第三方资源）后，在本机可重复恢复有效的 Village NavMesh 数据，不依赖 Missing Reference 或提交生成物。
- 前置：Unity `2022.3.62f3c1`；`Packages/manifest.json` 包含 `com.unity.ai.navigation` `1.1.7`（UPM 自动解析）；正式场景 `Assets/_Project/Scenes/Village.unity`。

## 步骤

1. 用 Unity 2022.3.62f3c1 打开项目，等待包解析与脚本编译完成。
2. 执行烘焙命令（任选其一）：
   - 菜单：`Tools/Hearthvale/Phase 2/Rebake Local Village NavMesh`
   - 命令行：
     ```powershell
     & "E:\SoftWare\Unity Hub\Editor\2022.3.62f3c1\Editor\Unity.exe" -batchmode -nographics -quit `
       -projectPath "D:\codes\Unity\Hearthvale" `
       -executeMethod Hearthvale.Editor.Navigation.VillageNavMeshBaker.BakeFromCommandLine `
       -logFile "D:\codes\Unity\Hearthvale\.ai-tools\logs\local-navmesh-bake.log"
     ```
   生成（Git ignored）：
   - `Assets/_Project/Navigation/Generated/Resources/Navigation/VillageNavMesh.asset`
   - `Assets/_Project/Navigation/Generated/NavigationBakeManifest.json`
3. 执行验证命令（任选其一）：
   - 菜单：`Tools/Hearthvale/Phase 2/Validate Local NavMesh and 19 Anchors`
   - 命令行：`-executeMethod Hearthvale.Editor.Navigation.VillageNavigationValidator.ValidateFromCommandLine`
   期望输出：`[VillageNavigationValidator] Village Navigation Validator: errors=0; anchors=19; bridges=2`，并在报告行看到 19 个 `COMPLETE` 及 `bridge`/`bridge2` 的 W->E / E->W `PathComplete crossesOwnBridge=True`。
4. 运行 Windows Development Build（`scripts/ai/unity.ps1 build-windows`）；构建入口会自动执行本地 NavMesh 检查（缺失/设置不匹配/来源或几何指纹过期会直接失败并提示烘焙命令）。

## 说明

- 不要在 `Assets/_Project/Navigation/` 缺失时运行游戏或构建并期待自动生成：运行时会给出 `Local NavMeshData is missing at Resources path 'Navigation/VillageNavMesh'...` 的明确诊断；构建前检查也会失败。
- 生成物为本地数据，`Assets/_Project/Navigation/` 与 `Assets/_Project/Navigation.meta` 在 `.gitignore` 中；不要把其提交到 Git。
- 若修改了 Walkable/Blocker 碰撞代理、建筑/水/河床、Agent Type 0 设置或 `VillageNavMeshBaker.Agent* / VoxelSize / TileSize / MinRegionArea / BuildHeightMesh`，需重新烘焙；Validator 与构建前检查会通过指纹检测过期数据。
- 自 2026-12-18 起，烘焙固定启用 `BuildHeightMesh = true`（manifest `"buildHeightMesh": true`）；生成物包含 HeightMesh 精确高度数据，场景 `NavMeshSurface.m_BuildHeightMesh = 1` 与 `VillageNpcInstaller` 设置保持一致。不要删除该设置；旧 manifest（缺少该字段或为 false）会被 `TryValidateLocalForBuild` 拒绝并要求重烘焙。

## 2026-12-20 重建演练与校验口径

- 实际将 `Assets/_Project/Navigation/Generated/` 移出后，`CommandLineBuild.BuildWindowsDevelopment` 在构建前以 `BuildFailedException` 失败，诊断同时给出菜单 `Tools/Hearthvale/Phase 2/Rebake Local Village NavMesh` 与命令 `executeMethod Hearthvale.Editor.Navigation.VillageNavMeshBaker.BakeFromCommandLine`。
- 重新执行烘焙后，`TryValidateLocalForBuild` 通过；批处理 PlayMode 正常加载并绑定新数据。
- `geometryFingerprint` 采用顺序无关的规范几何（量化顶点去重排序、三角形三元组规范排序去重）。`NavMeshBuilder` 的原始顶点/三角形顺序及 Unity 序列化资产字节可能变化，因此不要用 `.asset` 文件 SHA-256 判断几何是否过期；以 manifest 的 `sourceFingerprint` / `geometryFingerprint` 为准。
- 两次连续烘焙的 manifest 文本一致；当前规范 `geometryFingerprint=b0fd6830239e1521a5a8914cee89fea57ce0ebb39e976e59ce302cf4f9c886b8`，manifest SHA-256 `6D432A5A4C565F21618383B9CE0BEC5C1B183DEDBC2846ABD7E1F3D63FDC21C9`。完整记录见 `REMAINING_TASKS_VERIFICATION.md`。
