# phase2-npc-roster-behavior — 本地 NavMesh 重烘焙结果

## 最终结果（PASS）

- 命令：Unity Editor 菜单 Tools/Hearthvale/Phase 2/Rebake Local Village NavMesh（MCP 调用）
- 生成资产：Assets/_Project/Navigation/Generated/Resources/Navigation/VillageNavMesh.asset
- Manifest：Assets/_Project/Navigation/Generated/NavigationBakeManifest.json
- agentTypeId=0, walkableAreaMask=1
- agentRadius=0.40（保持不变）
- agentHeight=1.80, agentSlope=45, agentClimb=0.30, voxelSize=0.125, tileSize=128, minRegionArea=2.0, buildHeightMesh=true
- sourceCount=901, walkableSourceCount=5, blockerSourceCount=797, modifierSourceCount=99
- vertexCount=9412, triangleCount=4262
- sourceFingerprint=818073c4e80715ee17c1817153146409dae9595a2611859c9448996416606a35
- geometryFingerprint=fce84898e6161fa0caa4e2b69ae744980475b796a005cc00cf71d83ef99fb6da

## 碰撞代理变化

- Farm/Plane.022 与 Residences/Plane.012 由人工 BoxCollider 替换旧 MeshCollider；Tavern/Plane.008 与 Tavern/Plane.005 由人工 BoxCollider 替换旧 MeshCollider。
- 旧 MeshCollider 禁用但保留在对应代理 GameObject 上；3 栋建筑共 6 个启用 BoxCollider（非 Trigger）；Tavern/Plane.005 由人工单个启用 BoxCollider 替换旧 MeshCollider（center=(-0.2566,6.7666,0.2858), size=(10.8670,13.8599,11.0986)）。
- Baker 按启用 Collider 收集 Blocker 与 ModifierBox，新手工碰撞代理全部纳入烘焙；作者 FullScene 1173 个 Collider 保持禁用，不参与烘焙。
- 之前试验“删除全部建筑 ModifierBox”的中间结果（vertices=10630/triangles=4848，内部可达 PathComplete=25）已回滚，不属于最终状态。

## 验证结论

- Village Navigation Validator：errors=0; anchors=21; bridges=2；21 个锚点全部 COMPLETE，双桥双向通过。
- Village Art Validator：PASS; Errors: 0（建筑代理替换、AuthorLayout Collider、Smithy 区域边界与 21 锚点均通过）。
- 构建前本地 NavMesh 预检在 Windows Development Build 中通过。
- 生成物为本地 ignore 数据，不加入 Git。
