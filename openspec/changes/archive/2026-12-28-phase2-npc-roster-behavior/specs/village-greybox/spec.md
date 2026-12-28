# Spec Delta

## MODIFIED Requirements

### Requirement: Scene contains no deferred gameplay systems

Village SHALL permit only approved World Runtime, player, formal camera, runtime debug/mode UI, the five approved NPCs (all complete agents with per-NPC routine configurations), Location Registry, outdoor NavMesh, single NPC coordinator, five per-NPC routine drivers, the Chinese roster panel and hidden legacy debug panel. It SHALL NOT implement LLM, cognition, persistence, economy, abstract indoor state, `NpcStaticResident` or other deferred systems.

#### Scenario: Fixed camera remains controller-free

- **WHEN** 检查并运行 `Village/Camera` 与 `Village/Camera/VillageCamera`
- **THEN** 摄像机运行时只包含批准的项目自有模式、输入、配置与取值职责；旧的 `TemporaryPlayerFollowCamera` 不存在，也不包含 Cinemachine、第二输入驱动者或第二主摄像机

#### Scenario: Runtime components coexist with art build tooling

- **WHEN** 在正式场景同时运行批准的场景集成校验、World Runtime 安装入口与摄像机组校验
- **THEN** 美术包装、Collider、锚点、Camera、Lighting、Player、Bootstrap、EventSystem、五名批准 NPC、Navigation、模拟协调器、五名 NPC 日程驱动器（每人一份独立配置资产）、新 NPC 面板和隐藏调试/模式 UI 各自维持单一所有权，工具只维护自有对象且不删除或重新生成作者布局

#### Scenario: Foundation scene remains gameplay-neutral

- **WHEN** 检查 Village 场景对象、Prefab 和脚本
- **THEN** 作者美术、正式集成包装、静态 Collider 代理、21 个普通空间锚点、玩家控制、正式 Resident/Observer 摄像机组与 Editor 验证内容保持既定结构；场景仅包含批准的五名 NPC（均为完整 agent：NpcRuntimeAgent/Motor/AnimationDriver/NavigationRuntime/RoutineDriver + CharacterController，每人绑定独立 `NpcRoutineConfigAsset`）、室外 NavMesh、Location Registry、NPC 模拟协调器、五名日程驱动器、中文 NPC 面板与隐藏的 NPC 调试区，不包含 `NpcStaticResident`（该类型及其引用已删除）、LLM、行为树、认知、持久化、经济或室内生活系统

#### Scenario: Runtime hierarchy is exact and minimal

- **WHEN** Village runtime hierarchy is inspected
- **THEN** custom runtime code is limited to the exact approved World Runtime at `Village/WorldRuntime`, Player at `Village/Player`, camera-system responsibilities at `Village/Camera` and/or `Village/Camera/VillageCamera`, Runtime Debug/Mode UI at `Village/DebugCanvas`, NPC roster panel under `Village/DebugCanvas`, legacy hidden panel at `Village/DebugCanvas/NpcNavigationPanel`, one NPC subtree at `Village/Npcs` containing five complete agents at `Village/Npcs/FarmerMira`, `Village/Npcs/BlacksmithBran`, `Village/Npcs/MerchantSela`, `Village/Npcs/TavernKeeperOwen` and `Village/Npcs/WoodcutterTomas`, one Location Registry, NavMesh Surface and local NavMesh loader at `Village/Navigation`, and the approved EventSystem subtree; lights remain limited to the exact four approved paths

#### Scenario: Unapproved runtime system is rejected

- **WHEN** Village 中出现未批准的第二玩家/摄像机驱动者、临时跟随组件、Cinemachine、第六名 NPC、`NpcStaticResident`、LLM、行为树、Rigidbody、持久化、其他未批准运行时组件，或任何额外 Directional/Point/Spot/Rect Light
- **THEN** 场景验证失败并报告具体对象与组件，不以“存在任意运行时脚本”或“存在任意 Light”作为放宽条件

#### Scenario: Runtime installer remains idempotent on replacement scene

- **WHEN** 批准的场景集成或摄像机组安装入口在替换后的正式场景重复执行
- **THEN** 它保留作者美术、集成包装、Collider 代理、原 17 锚点及两个导航校正锚点与两个酒馆驻留锚点（共 21）、安全边界、场景 GUID、Camera、Player、Bootstrap、EventSystem、模式 UI、时间源、五名完整 agent 与各自日程配置引用、中文 NPC 面板，不创建重复根或静默覆盖人工调整

#### Scenario: Runtime components are removable without scene-art loss

- **WHEN** 移除 World Runtime、Player、正式摄像机组、五名 NPC、Navigation、日程驱动器、配置引用、NPC 面板和调试/模式 UI
- **THEN** 作者美术实例、正式功能标记、Collider 代理、普通空间锚点、安全边界和批准灯光仍可独立保留，主摄像机可恢复为 Apply 记录的静态基础取景且不丢失场景 GUID

### Requirement: Two outdoor navigation anchors complete approved category coverage

正式场景除保留既有 17 个 Transform 锚点外，SHALL 保留 `FarmFieldWork`、`WoodlandEdgeWork` 并保留 `anchor.tavern.keeper_post` 与 `anchor.tavern.keeper_door` 两个仅含普通 Transform 的室外锚点，使批准清单总数保持 21。锚点 MUST 位于合法室外空间、不新增建筑内部、模型、门或碰撞结构。

#### Scenario: Correction anchors complete category coverage

- **WHEN** 检查正式 Village 的 Woodland、Farm 与 Tavern 室外活动空间
- **THEN** `WoodlandEdgeWork`、`FarmFieldWork`、`TavernKeeperPost`、`TavernKeeperDoor` 各存在一次，均为普通 Transform，位于现有室外场地并可由 NPC 连通 NavMesh 到达，不占用建筑内部或要求新增模型/碰撞

#### Scenario: Nineteen anchors retain distinct business semantics

- **WHEN** 验证器枚举全部 21 个批准锚点、Location Registry 与原 17 锚点名称
- **THEN** 原 17 个对象的名称、位置语义与 Transform-only 状态保持可追溯，`FarmFieldWork`、`WoodlandEdgeWork`、`TavernKeeperPost`、`TavernKeeperDoor` 拥有独立 `AnchorId` 与业务归属，21 个锚点没有重复 ID、未知引用、室内目标或不合理 Link

#### Scenario: Failed anchor is corrected only within safe outdoor space

- **WHEN** 任一既有锚点的 NavMesh/净空/可达性审计失败
- **THEN** 校正仅允许在现有合法室外空间内做局部调整或重新放置 Transform；如需 NavMesh 重烘焙须单独获得人工批准，不得通过新增建筑内部、门或模型来解决；修正过程与结果记录到证据

#### Scenario: Anchor clearance requirements are kind-specific

- **WHEN** 验证器对 21 个锚点执行净空检查
- **THEN** 所有锚点类型统一满足 `1 m` 站立半径；`Entrance`、`InteractionPoint` 与 `WorkPoint` 均不要求 `2 m` 障碍净空（建筑门口、长椅与靠墙岗位的锚点贴墙贴家具是有意设计，1 m 站立半径已保证角色不穿模）
