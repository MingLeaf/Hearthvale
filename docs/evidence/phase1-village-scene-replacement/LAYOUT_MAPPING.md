# Village Spatial Layout Mapping

> Apply 空间任务 `3.2–3.4` 的实际场景证据。生成来源：正式 `Assets/_Project/Scenes/Village.unity` 的 Unity Editor API 与 Physics 查询；不是作者 Demo 截图，也不代表玩家移动、碰撞代理或 NavMesh 已验收。

## Formal ownership

- 正式场景：`Assets/_Project/Scenes/Village.unity`
- 场景 GUID：`48d50c9e36743b5478872439d8aacf31`
- 作者视觉源：`Village/AuthorLayout/Visual/FullScene` → `Assets/ThirdParty/OccaSoftware/LowPolyFantasyVillage/Samples/Demo/Scene/Village.fbx`
- 区域容器只提供项目自有语义与 Scene View 诊断，不修改作者 FullScene 内部节点。

## Functional areas

| 区域 | 稳定路径 | 实际世界范围 (X/Z) | 视觉与复用依据 | 映射限制 |
| --- | --- | --- | --- | --- |
| Market | `Village/Landmarks/Market` | X 2.0 至 50.0；Z 2.0 至 44.0 | 东部开放广场、箱笼群和长椅；作者场景没有专用摊位或水井模型 | crate.001-003、crate.016-023、bench.001-003 |
| Farm | `Village/Landmarks/Farm` | X -63.0 至 -17.0；Z -82.0 至 -8.0 | 河西侧农舍、马厩、草地和围栏形成的独立农业院落 | Plane.021、Plane.022、西侧草地与围栏 |
| Smithy | `Village/Landmarks/Smithy` | X -2.0 至 32.0；Z -51.0 至 -7.0 | 村庄西侧的手工业建筑、庭院箱笼和靠近主路的作业空间 | Plane.010、crate.004-007 |
| Tavern | `Village/Landmarks/Tavern` | X -3.0 至 27.0；Z -18.0 至 22.0 | 中央桥东侧的公共建筑、长椅与开放集散地 | Plane.005、bench.008-009 |
| Residences | `Village/Landmarks/Residences` | X 32.0 至 82.0；Z -84.0 至 38.0 | 东部连续住宅建筑群、庭院路径与生活道具 | Plane.012、Plane.015、Plane.017 及东部住宅群 |
| Woodland | `Village/Environment/Woodland` | X -102.0 至 -20.0；Z -100.0 至 50.0 | 河西连续林带、山脚植被和自然地图外缘 | 作者原始 Tree、Cliffs 与西侧林带 |

## PlayerSpawn

- 路径：`Village/Spawn/PlayerSpawn`
- 世界坐标：`(0.507,0.091,-43.260)`；世界朝向：`(0.000,19.290,0.000)`
- 语义：南部作者桥梁东侧、可通行村庄入口附近的开放地面；当前对象只有普通 Transform，不含 CharacterController、Collider 或玩家控制脚本。
- 取景/连通限制：静态地面与净空通过不代表 CharacterController 实际通行；玩家控制仍属于后续 Change。

## Verification scope

- 六个功能区域的可见性来自作者场景现有广场、农舍、手工业建筑、公共建筑、住宅群与林带；项目层只添加空 Transform 语义容器。
- 集市使用箱笼与长椅代替专用摊位；Market Bonfire 使用已批准 Bonfire_Lit CC0 视觉模型，Market Well 映射到河东可站立取水点；Tavern 使用 Lantern_Wall CC0 视觉模型，壁灯采用人工确认的墙面位置 `(9.549, 2.020, -12.170)` 与朝向 `(0, -0.7028981, 0, 0.7112907)`，夜间局部灯与模型同步。
- Smithy 与 Tavern 的工作/桌边语义使用现有箱笼、长椅和相邻场地，不新增大型美术资源。
- 本文档生成时作者 FullScene renderer 数量为 1173；该计数只证明正式场景引用已加载，不是性能基线。
- 正式玩法碰撞使用项目自有代理；作者 FBX 自动 Collider 仅保留在实例层并全部禁用，第三方源文件未修改。
- 所有锚点静态验证仅覆盖 1 m 站立半径、2 m 障碍净空、贴地误差 ≤ 0.15 m；未声明玩家移动、NavMesh 或 NPC 寻路验收。
