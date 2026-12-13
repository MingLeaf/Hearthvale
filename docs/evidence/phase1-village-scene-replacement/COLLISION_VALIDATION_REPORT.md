# Village Collision Validation Report

> STATIC VALIDATION ONLY. This report records Unity Editor physics queries and hierarchy checks. It does not claim CharacterController movement, AI Navigation, NavMesh baking or NPC pathfinding has passed.

## Source Collider Isolation

- 作者 FBX Collider 总数：1173
- 正式实例层启用数量：0
- 处理策略：保留实例组件，全部禁用；未修改 `Assets/ThirdParty/OccaSoftware/LowPolyFantasyVillage/Samples/Demo/Scene/Village.fbx` 或 Demo Scene。

## Project Collision Proxies

| Group | Collider count | Role |
| --- | ---: | --- |
| Ground | 1 | 不规则地形静态 MeshCollider 代理 |
| Paths | 2 | 作者道路 MeshCollider 代理 |
| Bridges | 2 | 双桥 MeshCollider 代理 |
| Water Surface | 1 | 作者水面范围静态阻挡代理 |
| Water Banks | 9 | 双岸分段阻挡代理，保留 Spawn 与锚点净空 |
| Water Bed | 1 | 河床阻挡代理 |
| Cliffs | 66 | 贴合作者不规则网格的非凸静态 MeshCollider |
| Trees | 527 | 简化树干 CapsuleCollider |
| LargeObstacles | 64 | 围栏、船、中型/大型不规则岩石及非装饰障碍 |
| Landmark Buildings | 20 | 贴合作者网格的非凸静态 MeshCollider |
| Landmark Props | 38 | 箱笼与长椅 BoxCollider |
| SafetyBoundary | 4 | 不可见闭合边界 BoxCollider |

- 项目 Collider 总数：734
- 所有项目代理均为启用、非 Trigger，且只含 Transform、BoxCollider、CapsuleCollider 或 MeshFilter+MeshCollider；无 Renderer、Rigidbody、运行时脚本或 Missing Script。

## Bridges And Water

| Object | World Bounds Center | World Bounds Size | Static Result |
| --- | --- | --- | --- |
| `Village/Environment/Collision/Bridges/bridge` | (-8.277,0.109,-43.260) | (12.369,2.633,4.235) | 桥面连续、两端接地、非 Trigger |
| `Village/Environment/Collision/Bridges/bridge2` | (-8.315,0.096,-0.832) | (12.369,2.633,4.235) | 桥面连续、两端接地、非 Trigger |
| `Village/Environment/Collision/Water/water` | (-4.453,-4.047,-15.017) | (26.192,0.733,191.227) | 水面范围静态阻挡、非 Trigger；不代表游泳或实际移动 |

## Safety Boundary

- 路径：`Village/Environment/SafetyBoundary`
- Collider 数量：4
- 四段：North、South、East、West；全部为启用、非 Trigger BoxCollider，并在四角重叠闭合。
- 边界依据作者 Ground 实际 world bounds 内缩 2.0 m；未恢复旧地图 80 × 80 m 约束。
- PlayerSpawn 与 17 个锚点均位于边界内圈净空之外。

## Spawn And Anchors

- PlayerSpawn 静态承载面：MeshCollider:Village/Environment/Collision/Paths/path.014.330
- 17 个锚点贴地误差上限：0.15 m
- 站立半径：1.00 m
- 障碍净空：2.00 m
- 详细坐标、朝向、承载面与语义见 `COLLISION_ANCHOR_MEASUREMENTS.tsv`。

## Explicit Limitations

- 本轮未安装 AI Navigation、未烘焙 NavMesh、未实现 CharacterController。
- 桥、水、道路、边界及锚点结论来自 Unity 静态 Physics 查询与 Collider 结构检查。
- 实际行走、跳跃、落水恢复与 NPC 寻路必须在后续 Change 中验证。
