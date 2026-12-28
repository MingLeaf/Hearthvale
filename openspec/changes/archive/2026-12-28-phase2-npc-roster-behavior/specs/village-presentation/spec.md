# village-presentation

## MODIFIED Requirements

### Requirement: Prefab collision and anchors are spatially valid

正式建筑、地形和主要交互场所 SHALL 使用适用于静态布局的受控 Collider 代理；入口、工作和交互锚点 SHALL 贴地或位于可站立面、朝向合理。净空要求统一为：所有锚点类型 MUST 至少具有 `1 m` 站立半径（物理必需，不含承载地面与 Player/Npcs 子树）。

- `Entrance` / `InteractionPoint` / `WorkPoint` 均不额外强制 `2 m` 障碍净空；门口、长椅和靠墙岗位的 `1 m` 站立半径已保证角色不穿模（角色 CC 半径 0.32 m + 走路摆动余量）。
- 建筑/大型障碍之间的 `2 m` 间距要求继续按既有村落布局规则检查，不从锚点净空规则推导。

验证 MUST 分别检查视觉 Bounds 与实际 Collider 占用。

#### Scenario: Entrance anchors are reachable

- **WHEN** 检查每个入口锚点与其周边地面、道路和桥
- **THEN** 锚点位于可行走侧并朝向或直接连接通行区域，没有落入墙体、树木、道具、水域或其他碰撞体内部

#### Scenario: Anchors provide usable stand space

- **WHEN** 检查 Entrance、Work 和 Interaction 锚点
- **THEN** 每个锚点高度与承载地面匹配，朝向对应通行方向或交互目标，并具有至少 `1 m` 站立半径；所有锚点类型均不要求 `2 m` 障碍净空；没有实际用途的锚点不被创建

#### Scenario: Entrance anchors adjacent to buildings are accepted

- **WHEN** 一个 `Entrance` 锚点位于建筑正门旁且靠近建筑 Collider
- **THEN** 只要该锚点满足 `1 m` 站立净空（无 1m 胶囊交叠），净空检查通过

#### Scenario: InteractionPoint anchors adjacent to furniture are accepted

- **WHEN** 一个 `InteractionPoint` 锚点位于长椅、桌子等道具旁且 2 m 范围内存在道具 Collider
- **THEN** 只要该锚点满足 `1 m` 站立净空，净空检查通过

#### Scenario: WorkPoint anchors adjacent to their assigned building are accepted

- **WHEN** 一个 `WorkPoint` 锚点位于其工作建筑或岗位旁且靠近该建筑 Collider
- **THEN** 只要该锚点满足 `1 m` 站立净空、合法承载面和 NavMesh 可达性，净空检查通过

#### Scenario: Small decorative geometry does not create traversal blockers

- **WHEN** 检查草、花、小石块等作者装饰实例
- **THEN** 正式碰撞代理排除或替换会阻碍 CharacterController 与未来 NPC 通行的小型 MeshCollider，不因整场景 FBX 碰撞设置而自动阻断

#### Scenario: Visual range and physical clearance are measured separately

- **WHEN** 检查树冠、建筑装饰和高处模型与道路或入口的关系
- **THEN** 验证分别报告 Visual Bounds 与实际 Collider 占地；树冠等高处视觉范围不得被误当作地面碰撞，实际 Collider 也不得侵占批准净空
