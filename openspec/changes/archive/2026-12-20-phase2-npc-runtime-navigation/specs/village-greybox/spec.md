# Spec Delta

## MODIFIED Requirements

### Requirement: Scene contains no deferred gameplay systems

Village SHALL permit only approved World Runtime, player, formal camera, runtime debug/mode UI, and this Change's exact one farmer NPC, Location Registry, outdoor NavMesh and single NPC coordinator. It SHALL NOT implement Utility AI, behavior trees, LLM, cognition, persistence, economy, abstract indoor state or other deferred systems. NavMesh MUST cover legal outdoor areas only and building collisions MUST remain closed and unchanged.

#### Scenario: Fixed camera remains controller-free

- **WHEN** 检查并运行 `Village/Camera` 与 `Village/Camera/VillageCamera`
- **THEN** 摄像机运行时只包含本 Change 批准的项目自有模式、输入、配置与取值职责；旧的 `TemporaryPlayerFollowCamera` 不存在，也不包含 Cinemachine、第二输入驱动者或第二主摄像机

#### Scenario: Runtime components coexist with art build tooling

- **WHEN** 在正式场景同时运行批准的场景集成校验、World Runtime 安装入口与摄像机组校验
- **THEN** 美术包装、Collider、锚点、安全边界、Camera、Lighting、Player、Bootstrap、EventSystem、唯一 NPC、Navigation、模拟协调器和调试/模式 UI 各自维持单一所有权，工具只维护自有对象且不删除或重新生成作者布局

#### Scenario: Foundation scene remains gameplay-neutral

- **WHEN** 检查 Village 场景对象、Prefab 和脚本
- **THEN** 作者美术、正式集成包装、静态 Collider 代理、19 个普通空间锚点、玩家控制、正式 Resident/Observer 摄像机组与 Editor 验证内容保持既定结构，场景仅新增本 Change 批准的唯一农夫 NPC、室外 NavMesh、Location Registry、NPC 模拟协调器与最小 NPC 调试区，不包含 Utility AI、Behavior Tree、LLM、认知、持久化、经济或室内生活系统

#### Scenario: Runtime hierarchy is exact and minimal

- **WHEN** Village runtime hierarchy is inspected
- **THEN** custom runtime code is limited to the exact approved World Runtime at `Village/WorldRuntime`, Player at `Village/Player`, camera-system responsibilities at `Village/Camera` and/or `Village/Camera/VillageCamera`, Runtime Debug/Mode UI at `Village/DebugCanvas` and `Village/DebugCanvas/NpcNavigationPanel`, one NPC runtime subtree at `Village/Npcs`, one Location Registry, NavMesh Surface and local NavMesh loader at `Village/Navigation`, and the approved EventSystem subtree; lights remain limited to the exact four approved paths

#### Scenario: Unapproved runtime system is rejected

- **WHEN** Village 中出现未批准的第二玩家/摄像机驱动者、临时跟随组件、Cinemachine、第二名 NPC、Utility AI、行为树、Rigidbody、持久化、其他未批准运行时组件，或任何额外 Directional/Point/Spot/Rect Light
- **THEN** 场景验证失败并报告具体对象与组件，不以“存在任意运行时脚本”或“存在任意 Light”作为放宽条件

#### Scenario: Runtime installer remains idempotent on replacement scene

- **WHEN** 批准的场景集成或摄像机组安装入口在替换后的正式场景重复执行
- **THEN** 它保留作者美术、集成包装、Collider 代理、17 个既有锚点及两个批准的导航校正锚点、安全边界、场景 GUID、Camera、Player、Bootstrap、EventSystem、模式 UI 和时间源，不创建重复根或静默覆盖人工调整

#### Scenario: Runtime components are removable without scene-art loss

- **WHEN** 移除 World Runtime、Player、正式摄像机组、NPC、Navigation、配置引用和调试/模式 UI
- **THEN** 作者美术实例、正式功能标记、Collider 代理、普通空间锚点、安全边界和批准灯光仍可独立保留，主摄像机可恢复为 Apply 记录的静态基础取景且不丢失场景 GUID
## ADDED Requirements

### Requirement: Two outdoor navigation anchors complete approved category coverage

正式场景除保留既有 17 个 Transform 锚点外，SHALL 新增 `FarmFieldWork` 与 `WoodlandEdgeWork` 两个仅含普通 Transform 的室外导航校正锚点，使批准清单总数为 19。新增锚点 MUST 位于现有合法室外空间、服务既有业务语义，且 MUST NOT 新增建筑内部、模型、门或碰撞结构。

#### Scenario: Correction anchors complete category coverage

- **WHEN** 检查正式 Village 的 Woodland 与 Farm 室外活动空间
- **THEN** `WoodlandEdgeWork` 与 `FarmFieldWork` 各存在一次，均为普通 Transform，位于现有室外场地并可由 NPC 连通 NavMesh 到达，不占用建筑内部或要求新增模型/碰撞

#### Scenario: Nineteen anchors retain distinct business semantics

- **WHEN** 验证器枚举全部批准锚点、Location Registry 与原 17 锚点名称
- **THEN** 原 17 个对象的名称、位置语义与 Transform-only 状态保持可追溯，新增两个锚点拥有独立 `AnchorId` 与业务归属，19 个锚点没有重复 ID、未知引用、室内目标或不合理 Link

#### Scenario: Failed anchor is corrected only within safe outdoor space

- **WHEN** 任一既有锚点的 NavMesh/净空/可达性审计失败
- **THEN** 仅可在其相邻合法室外场地局部调整该 Transform 的位置或朝向并记录前后值，不得删除或禁用建筑 Collider、进入建筑、添加跨河/建筑 Link、传送或新增美术来制造通过



