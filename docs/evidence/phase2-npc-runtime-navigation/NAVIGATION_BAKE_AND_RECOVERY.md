# NavMesh Bake, Version Control and Recovery Evidence (Phase 2 NPC Runtime & Navigation)

- Change: `phase2-npc-runtime-navigation`
- 验收日期: 2026-12-16 (Asia/Shanghai)
- Unity: `2022.3.62f3c1`（修订 `1623fc0bbb97`）
- 包：`com.unity.ai.navigation` `1.1.7`（registry: `https://packages.unity.cn`；依赖 `com.unity.modules.ai 1.0.0`；License: Unity Companion License for Unity-dependent projects）。`Packages/manifest.json` 与 `Packages/packages-lock.json` 已更新；未修改包源码。

## 1. 烘焙数据源（精确过滤）

- 几何来源：`NavMeshCollectGeometry.PhysicsColliders`（`~0` layer mask；仅启用的非 Trigger Collider）。
- Walkable（default area = `Walkable` index 0，cost 1）仅包含 3 个根下的 5 个碰撞代理：
  - `Village/Environment/Collision/Ground`（`ground`）
  - `Village/Environment/Collision/Paths`（`path.014.330`、`path.019`）
  - `Village/Environment/Collision/Bridges`（`bridge`、`bridge2`）
- Blockers（default area = `Not Walkable` index 1）包含 10 个根下的 794 个源：
  - `Village/Environment/Collision/Trees`
  - `Village/Environment/Collision/LargeObstacles`（含 `water-bed`）
  - `Village/Environment/Collision/Cliffs`
  - `Village/Environment/Collision/Water`
  - `Village/Environment/SafetyBoundary`
  - `Village/Landmarks/Market/Collision`
  - `Village/Landmarks/Farm/Collision`
  - `Village/Landmarks/Smithy/Collision`
  - `Village/Landmarks/Tavern/Collision`
  - `Village/Landmarks/Residences/Collision`
- `ModifierBox`（area = `Not Walkable` 1）共 96 个：来自 5 个 Landmark `Buildings` 子树的建筑 Collider AABB，以及 `Water/water` 与 `LargeObstacles/water-bed`。
- 排除策略：
  - 建筑内部/屋顶：建筑 Collider 不是 Walkable 源，且其 Buildings AABB 以 ModifierBox 标记 Not Walkable；作者 `Village/AuthorLayout` 完全不在 Walkable 源内。
  - 水域/河床：`Water/water` 与 `water-bed` 作为 Blockers + ModifierBox 标记 Not Walkable；桥面 `bridge`/`bridge2` 属于 Walkable 源，桥面高度高于水域排除体，Validator 的 19 锚点/两桥双向路径与 PlayMode 实际过桥均通过，说明水域排除未误伤桥面，同时水域/河床不可走。
  - 悬崖/树木/大障碍/安全边界：Blockers（Not Walkable 源）。
  - 地图外：无 Ground/Paths 源覆盖 → 无 NavMesh 区域，安全边界同时构成阻挡。
  - 未启用作者 1173 个禁用 Collider：仅收集启用且 active 的 Collider；`ValidateAuthorCollidersStayDisabled` 保持其全部禁用状态；未新增 NavMeshLink/室内/门。
- Agent/Area/Modifier 设置（`ProjectSettings/NavMeshAreas.asset` Agent Type 0 `Humanoid`）：radius `0.40`, height `1.80`, slope `45`, climb `0.30`, cell `0.125`, tile `128`, min region `2`, buildHeightMesh `true`（2026-12-18 修订）；walkable area mask = `1`（仅 Walkable；不含 Jump 等）；所有路径查询与站位采样使用同一 Agent Type 0 与 Mask 1。
- 与 CharacterController 匹配：Controller radius `0.32` < Agent radius `0.40`（保留边距）；Controller height `1.80` = Agent height；Controller slopeLimit `45°` = Agent slope；Controller stepOffset `0.30` = Agent climb；`NpcNavigationConfig` 校验上述一致性值。

## 2. 烘焙结果与可复现性（实际执行）

- 烘焙命令：`Unity.exe -batchmode -nographics -quit -projectPath <repo> -executeMethod Hearthvale.Editor.Navigation.VillageNavMeshBaker.BakeFromCommandLine -logFile .ai-tools/logs/final-bake.log`（Editor 菜单 `Tools/Hearthvale/Phase 2/Rebake Local Village NavMesh` 等价入口）。
- 最终日志（`.ai-tools/logs/final-bake.log`）：
  `[VillageNavMeshBaker] Baked Assets/_Project/Navigation/Generated/Resources/Navigation/VillageNavMesh.asset; sources=895, walkable=5, blockers=794, modifiers=96, vertices=9384, triangles=4248, geometry=a7dd2ce89bba0a4c6d0d237b7b39ba03528197a01fd834427f9bfcd2e8fe30e9.`
- 清单文件 `Assets/_Project/Navigation/Generated/NavigationBakeManifest.json` 关键值：
  - `agentTypeId=0`, `walkableAreaMask=1`, `agentRadius=0.4`, `agentHeight=1.8`, `agentSlope=45`, `agentClimb=0.3`, `voxelSize=0.125`, `tileSize=128`, `minRegionArea=2`
  - `sourceCount=895`, `walkableSourceCount=5`, `blockerSourceCount=794`, `modifierSourceCount=96`
  - `vertexCount=9384`, `triangleCount=4248`
  - `sourceFingerprint=c652fcce124399dc5d419570cd569884fa297704013aff288d8e6c503ab86e72`
  - `geometryFingerprint=a7dd2ce89bba0a4c6d0d237b7b39ba03528197a01fd834427f9bfcd2e8fe30e9`
- 确定性：本次对同一输入连续执行两次烘焙，`NavigationBakeManifest.json` 前后 `Compare-Object` 无差异（相同 `sourceFingerprint` / `geometryFingerprint` / 计数）；最终重烘焙耗时约 12 秒（含 Unity 启动）。
- 来源指纹覆盖：`WalkableRoots`、`BlockerRoots` 的 Collider 路径/类型/启用状态/Transform/尺寸/网格文件哈希 + 每个建筑/水/河床 ModifierBox 的路径、尺寸、矩阵。`TryValidateLocalForBuild` 会重算并比对来源指纹与几何指纹，缺失/过期/设置不匹配则抛出 `BuildFailedException`（已在最终 Windows 构建中实际通过）。

## 3. 版本控制与本地恢复策略

- 本地生成产物（不提交 Git）：
  - `Assets/_Project/Navigation/Generated/Resources/Navigation/VillageNavMesh.asset`
  - `Assets/_Project/Navigation/Generated/NavigationBakeManifest.json`
  - 验证：`git check-ignore -v` 命中 `.gitignore:96:/Assets/_Project/Navigation/`；`Assets/_Project/Scenes/Village.unity` 的 `NavMeshSurface.m_NavMeshData` 保持 `{fileID: 0}`；`git status` 不包含该目录。
- 正式场景与 `VillageNavMesh` 的引用恢复：运行时 `VillageNavMeshLoader` 通过 `Resources.Load<NavMeshData>("Navigation/VillageNavMesh")` 加载，并将数据设置到唯一 `NavMeshSurface`（`agentTypeID=0`）后 `AddData()`；场景不序列化跨机失效引用，因此重新获取仓库后不会长期保留 Missing Reference。
- 重新获取仓库并恢复有效 NavMesh 的流程（另见 `LOCAL_NAVIGATION_REBUILD.md`）：
  1. 由 UPM 根据 `Packages/manifest.json` / `packages-lock.json` 恢复 `com.unity.ai.navigation@1.1.7`。
  2. 运行 Editor 烘焙命令（或菜单）生成本地 `VillageNavMesh.asset` + manifest。
  3. 运行 Validator 命令确认 `errors=0; anchors=19; bridges=2`。
  4. Windows 构建前 `CommandLineBuild` 自动执行 `TryValidateLocalForBuild` + `VillageNavigationValidator`，缺失或过期即失败并提示重建命令。
- 授权审计：`com.unity.ai.navigation` 为 Unity 官方包（Unity Companion License），无第三方源码改动/重新分发；`VillageNavMesh.asset` 是项目自有碰撞代理的派生数据，暂不提交，授权审计继续执行（“无第三方 GUID”不等于可公开分发）。

## 4. 桥边 HeightMesh 修订（2026-12-18 实测）

- 触发：用户人工 Play Mode 反馈地图上部分点位（尤其 `bridge2` 东端桥边）会卡住 NPC。原日志坐标 `(-2.401, 0.060, 0.081)`，路线 `FarmFieldWork -> MarketStall01`。
- 真因：原有烘焙（`buildHeightMesh=false`）生成近似 NavMesh；该点 `NavMesh.SamplePosition` 返回 `y=0.2127`，但 `bridge2` 东端坡面/支撑面高度约 `0.012-0.013`，高度差约 `0.200m`，刚好超过 `SupportHeightTolerance=0.20m`，触发 `SupportHeightMismatch -> InvalidStandingSurface`。问题不是“没有烘焙 NavMesh”，而是近似高度不足。
- 修复：`VillageNavMeshBaker` 新增固定常量 `BuildHeightMesh = true`，烘焙设置 `settings.buildHeightMesh = true`，manifest 写入 `"buildHeightMesh": true` 并纳入 `SettingsMatch`；`VillageNpcInstaller` 与场景 `NavMeshSurface.m_BuildHeightMesh` 同步为 `true/1`。未放宽容差，未改 A* 或运行时运动契约。
- 重烘焙实际输出（`.ai-tools/logs/local-navmesh-heightmesh-bake.log`）：`sources=895, walkable=5, blockers=794, modifiers=96, vertices=9384, triangles=4248`（主 NavMesh 顶点/三角形及 `geometryFingerprint=a7dd2ce8…30e9` 与旧烘焙相同，HeightMesh 为附加高度数据）。
- 生成物（Git ignored）：`VillageNavMesh.asset` SHA-256 `43477F50…D507DA674`，`NavigationBakeManifest.json` SHA-256 `B030E101…F8F8048`；manifest `buildHeightMesh=true`。
- Unity MCP 复核（重烘焙后）：`NavMeshData.hasHeightMeshData=true`；故障点 `SamplePosition` 返回 `(-2.4010, 0.0502, 0.0810)`（修订前 `y=0.2127`），与支撑面高度差约 `0.038m`，小于 0.20m 容差；`FarmFieldWork -> MarketStall01` 仍为 `PathComplete`、12 个路径角点，19 锚点/双桥 Validator 通过。
- 回归测试：EditMode `VillageNavigationTests.PreciseHeightMeshKeepsBridge2EastLandingStandable` 通过；PlayMode 新增 `FarmFieldWorkToMarketStall01ArrivesAcrossBridge2Landing` 通过（实际移动并抵达，无 `InvalidStandingSurface`）。
- 构建复核：`scripts/ai/unity.ps1 build-windows` 成功（`147002813 bytes, 00:00:09.0563568`）；构建前本地 NavMesh/Validator 检查通过，构建产物启动存活 12 秒且日志无异常（`build-smoke-heightmesh-player-2.log`）；未做新的视觉人工验收。

## 5. 规范几何指纹修订（2026-12-20）

- 复测发现 `NavMeshBuilder` 在相同输入下可能改变返回顶点/三角形顺序；旧 `a7dd2ce8…30e9` 是原始数组顺序哈希，会随顺序变化误报过期。顶点/三角形数量与规范几何未变。
- `CalculateGeometryFingerprint` 已改为对量化顶点与无序三角形三元组去重排序后哈希；当前规范值 `b0fd6830239e1521a5a8914cee89fea57ce0ebb39e976e59ce302cf4f9c886b8`，两次连续烘焙 manifest 文本一致。资产原始序列化字节 SHA-256 仍可能变化，不作为几何身份。
- 删除重建实测、构建前失败/恢复诊断与最终哈希见 `REMAINING_TASKS_VERIFICATION.md`。
