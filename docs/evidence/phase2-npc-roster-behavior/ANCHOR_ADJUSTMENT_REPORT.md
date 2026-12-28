# phase2-npc-roster-behavior — 锚点、碰撞与运行时动画复验报告

## 结论：PASS

- Village Navigation Validator：errors=0; anchors=21; bridges=2；21 个锚点全部 COMPLETE，双桥 W->E/E->W 均 PathComplete 且 crossesOwnBridge=True。
- Village Art Validator：PASS；Errors: 0。
- 全量 EditMode：246 total / 220 passed / 0 failed / 26 skipped。
- 全量 PlayMode：87 total / 86 passed / 0 failed / 1 skipped。
- agentRadius 保持 0.40；未修改正式 Specs、未 Archive、未 git add/commit/push。

## 根因与方案

VillageNavMeshBaker 对每个 Landmarks/*/Collision/Buildings/Plane.xxx 的 MeshCollider 使用 sharedMesh.bounds 生成整栋建筑的 ModifierBox。该包围盒大于实际屋顶/墙壳碰撞面，导致建筑门口的锚点虽满足 1m 站立净空，却落在 Not Walkable 包围盒内部。AnchorPlacementOverlay 先前画出的红色线框同样来自 meshCol.bounds，不代表真实碰撞面。

曾试验完全移除建筑 ModifierBox：21 锚点 NavMesh 均恢复，但 NavMesh 进入建筑内部，12 栋建筑有 25 个内部核心采样点可从锚点获得 PathComplete。该试验已回滚，最终采用人工复核的 BoxCollider 替换方案，并保留建筑内部排除目标。

## 老大手工锚点最终坐标（相对 main@438b6d2）

| 锚点 | main@438b6d2 | 当前最终坐标 |
| --- | --- | --- |
| FarmFieldWork | (-45.000,0.000,-29.000) | (-51.890,0.000,-40.670) |
| FarmHouseEntrance | (-28.708,0.000,-34.507) | (-36.590,0.000,-19.390) |
| FarmStableEntrance | (-33.901,0.000,-51.667) | (-51.440,0.000,-55.750) |
| ResidenceEntranceA | (36.667,0.000,-76.186) | (45.160,0.000,-58.360) |
| ResidenceEntranceB | (59.450,0.000,-4.153) | (60.710,0.000,-3.990) |
| ResidenceEntranceC | (61.822,0.091,15.262) | (60.680,0.091,17.720) |
| SmithyAnvilWork | (6.875,0.029,-9.724) | (11.840,0.029,-6.760) |
| TavernEntrance | (3.352,0.000,2.133) | (5.000,0.000,-4.370) |
| TavernKeeperDoor | (6.000,0.091,-8.000) | (11.240,0.091,8.710) |
| TavernKeeperPost | (2.000,0.091,2.000) | (5.260,0.091,4.500) |
| TavernTable01 | (5.144,0.000,-9.600) | (3.390,0.000,-9.750) |
| TavernTable02 | (4.518,0.000,-3.386) | (4.810,0.000,0.950) |

其余 9 个锚点保持基线坐标。完整 21 锚点最终坐标与结果见 ANCHOR_AUDIT.tsv（21/21 PASS）。

## 人工复核的建筑碰撞代理

均在 Landmarks 下的项目碰撞代理对象上操作；AuthorLayout/Visual/FullScene 下 1173 个作者 Collider 仍全部禁用（enabled=0）。旧 MeshCollider 禁用但保留，新 BoxCollider 启用且非 Trigger。

| 代理路径 | BoxCollider Center | BoxCollider Size |
| --- | --- | --- |
| Village/Landmarks/Farm/Collision/Buildings/Plane.022 | (-3.968,6.228,-3.919) | (12.531,12.813,8.428) |
| 同上 | (-2.292,6.228,-1.393) | (4.458,12.813,13.480) |
| Village/Landmarks/Residences/Collision/Buildings/Plane.012 | (-2.215,6.228,-1.393) | (4.595,12.813,13.480) |
| 同上 | (-3.968,6.228,-3.891) | (12.531,12.813,8.482) |
| Village/Landmarks/Tavern/Collision/Buildings/Plane.008 | (-3.968,6.228,-3.878) | (12.531,12.813,8.508) |
| 同上 | (-1.049,6.228,-1.393) | (6.693,12.813,13.480) |
| Village/Landmarks/Tavern/Collision/Buildings/Plane.005 | (-0.2566,6.7666,0.2858) | (10.8670,13.8599,11.0986) |

VillageNavigationValidator、VillageReplacementSpatialInstaller 与 VillageArtVillageValidator 已同步：允许同一代理 GameObject 上启用 BoxCollider 时退役旧 MeshCollider；未替换的代理仍必须持有有效非凸 MeshCollider；负向测试仍拒绝删除/禁用无替换的建筑 Collider。

## 净空、区域与运行时修正

- 所有锚点类型统一仅要求 1m 站立净空，不再强制 2m 障碍净空；建筑/道路的既有 2m 间距规则不变，PlayerSpawn 既有 2m 净空检查不变。
- Smithy 验证区域北边界由 Z=-7 扩到 Z=-6：center=(15,6,-28.5), size=(34,24,45)，南边界 Z=-51 不变，用于覆盖视觉确认的 SmithyAnvilWork。
- BlacksmithBran 初始场景 Transform 已同步到 SmithyAnvilWork；TavernKeeperOwen 已同步到 TavernKeeperPost；MerchantSela、WoodcutterTomas 与各自锚点一致；Mira 保持运行时按初始锚点放置契约。
- 运行时“其余 NPC 到点不移动”的根因是 TavernEntrance 曾被移到 Plane.005 旧排除体内，17:00 TavernSocial 第一步返回 TargetOffNavMesh；老大将 TavernEntrance 调整为 (5.000,0.000,-4.370) 并替换 Plane.005 BoxCollider 后，重烘焙 NavMesh，4 名客人可正常进入 TavernSocial 路径。
- 运行时“酒馆老板走路无动画”：4 名新 NPC 原先只有 Idle controller；已为 Blacksmith/Merchant/TavernKeeper/Woodcutter 生成各自 Idle/Walk/Run 循环片段及 *Locomotion.controller（Speed 1D Blend Tree，阈值 0/2.1/4.8），更新 Prefab、场景实例、VillageNpcRosterInstaller 与 NpcRosterContractTests。Play Mode 实测移动中 SpeedParam=2.10、animSpeed=2.10、nav=Moving，normalizedTime 递增。

## 导航烘焙结果

- 生成物：Assets/_Project/Navigation/Generated/Resources/Navigation/VillageNavMesh.asset
- Manifest：Assets/_Project/Navigation/Generated/NavigationBakeManifest.json
- agentRadius=0.40, agentHeight=1.80, agentSlope=45, agentClimb=0.30, voxelSize=0.125, tileSize=128, minRegionArea=2.0, buildHeightMesh=true
- sources=901, walkable=5, blockers=797, modifiers=99
- vertices=9412, triangles=4262
- sourceFingerprint=818073c4e80715ee17c1817153146409dae9595a2611859c9448996416606a35
- geometryFingerprint=fce84898e6161fa0caa4e2b69ae744980475b796a005cc00cf71d83ef99fb6da

## 最终自动验证证据

- EditMode XML：.ai-tools/test-results/editmode-results-anchor-adjusted.xml，SHA-256 4837f8c9c28680b8e5f9f75df26ac9f94e4b79f9a9b5bb7533cf3f8ba1182135
- PlayMode XML：.ai-tools/test-results/playmode-results-anchor-adjusted.xml，SHA-256 4ece45a07f84be9eb088f2ca8e75cb7ea0922a0e150472c47ca56b11185ddd12
- Windows Development Build：Builds/Windows/Hearthvale.exe；启动 smoke 运行 12 秒存活，smoke-player-locomotion-fix.log 显示 CameraSystemController mode=Resident 初始化，无异常。

## 证据口径

- ANCHOR_AUDIT.tsv 已按最终保存场景重新生成，21/21 PASS。
- 自动采集与 Validator 结果不等同于人工 Game View 验收；5.2 人工验收仍待老大确认。
