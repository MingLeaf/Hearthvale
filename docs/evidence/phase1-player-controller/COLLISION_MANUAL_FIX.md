# Village 手动碰撞修补

在正式 Village 中先用 1x 复现，记录 Player 世界坐标、方向和对象路径。退出 Play Mode 再改，逐段保存。不要运行 Install and Validate Collision，它会重建默认岸墙。不要动 AuthorLayout、PlayerSpawn、SafetyBoundary 或角色半径。

## 先查河岸长墙

1. 在 Hierarchy 展开 `Village/Environment/Collision/Water`。现有 6 段 `bank-east-*` 和 3 段 `bank-west-*` 直接在 Water 下。东侧各段中心 X 约 8.39，西侧约 -17.30。选中疑似挡路段按 F，打开 Gizmos，切俯视检查与真实岸线、道路及房屋的关系。
2. 在 Play Mode 仅临时取消疑似那一段 Box Collider 的启用勾选，原方向重试，随后恢复。若房前通路恢复，优先修该墙。未恢复则检查 Buildings、Props、LargeObstacles 和 Trees。一次只排除一个对象。
3. 退出运行。若已有墙位置错误，先调整相应段的位置、Y 旋转和 Box Collider 的 Size，勿只叠加新墙。新增段在 Water 下创建空物体，命名 `bank-manual-01` 等，保持单位缩放，只加启用、非 Trigger 的 Box Collider。默认安装器会删除并重建直接子级 bank-east-* 和 bank-west-*。
4. 沿岸线用短段近似弯道。可从厚 0.5 m、高 4 m、长 3–6 m 开始，底面埋入岸面约 1 m，接头重叠约 0.2 m。用侧视图复核高度，坡岸按实际高差调整。两座桥的四个桥头留开口，墙端接到桥侧，防止从接缝落水。与出生点和 17 个锚点保持至少 2 m 水平净距。

## 建筑

在 `Village/Landmarks/<区域>/Collision/Buildings` 找到具体网格。正式校验要求保留原路径、MeshFilter 和非凸 MeshCollider。若整体错位，可在编辑态微调代理位置或朝向，对照整栋外墙复查。若只有局部形状不准，保留原代理，记录场景图、对象路径和玩家位置交给开发处理。不要直接改成 BoxCollider、勾 Convex 或删除。检查入口外侧和绕行道路，不要求建筑内部开放。

## 复测

保存后在 1x 步行、跑步和 10x 冲刺下检查房前双向通行、沿岸斜撞、墙段接头、双桥往返。记录修补前后位置、旋转、Size、复测结果。不要用会重装碰撞的菜单代替校验。静态校验通过也需复测真实路线。
