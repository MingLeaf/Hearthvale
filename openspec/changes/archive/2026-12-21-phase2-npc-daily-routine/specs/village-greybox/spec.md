# Spec Delta

## MODIFIED Requirements

### Requirement: Scene contains no deferred gameplay systems

Village SHALL permit only approved World Runtime, player, formal camera, runtime debug/mode UI, the exact one farmer NPC, Location Registry, outdoor NavMesh, single NPC coordinator, and the single approved NPC routine driver. It SHALL NOT implement Utility AI, behavior trees, LLM, cognition, persistence, economy, abstract indoor state or other deferred systems. NavMesh MUST cover legal outdoor areas only and building collisions MUST remain closed and unchanged.

#### Scenario: Fixed camera remains controller-free

- **WHEN** 检查并运行 `Village/Camera` 与 `Village/Camera/VillageCamera`
- **THEN** 摄像机运行时只包含批准的项目自有模式、输入、配置与取值职责；旧的 `TemporaryPlayerFollowCamera` 不存在，也不包含 Cinemachine、第二输入驱动者或第二主摄像机

#### Scenario: Runtime components coexist with art build tooling

- **WHEN** 在正式场景同时运行批准的场景集成校验、World Runtime 安装入口与摄像机组校验
- **THEN** 美术包装、Collider、锚点、安全边界、Camera、Lighting、Player、Bootstrap、EventSystem、唯一 NPC、Navigation、模拟协调器、唯一日程驱动器和调试/模式 UI 各自维持单一所有权，工具只维护自有对象且不删除或重新生成作者布局

#### Scenario: Foundation scene remains gameplay-neutral

- **WHEN** 检查 Village 场景对象、Prefab 和脚本
- **THEN** 作者美术、正式集成包装、静态 Collider 代理、19 个普通空间锚点、玩家控制、正式 Resident/Observer 摄像机组与 Editor 验证内容保持既定结构，场景仅包含批准的唯一农夫 NPC、室外 NavMesh、Location Registry、NPC 模拟协调器、唯一日程驱动器与最小 NPC 调试区，不包含 Utility AI、Behavior Tree、LLM、认知、持久化、经济或室内生活系统

#### Scenario: Runtime hierarchy is exact and minimal

- **WHEN** Village runtime hierarchy is inspected
- **THEN** custom runtime code is limited to the exact approved World Runtime at `Village/WorldRuntime`, Player at `Village/Player`, camera-system responsibilities at `Village/Camera` and/or `Village/Camera/VillageCamera`, Runtime Debug/Mode UI at `Village/DebugCanvas` and `Village/DebugCanvas/NpcNavigationPanel`, one NPC runtime subtree at `Village/Npcs`, the approved NPC routine driver at `Village/Npcs/FarmerMira`, one Location Registry, NavMesh Surface and local NavMesh loader at `Village/Navigation`, and the approved EventSystem subtree; lights remain limited to the exact four approved paths

#### Scenario: Unapproved runtime system is rejected

- **WHEN** Village 中出现未批准的第二玩家/摄像机驱动者、临时跟随组件、Cinemachine、第二名 NPC、Utility AI、行为树、Rigidbody、持久化、其他未批准运行时组件，或任何额外 Directional/Point/Spot/Rect Light
- **THEN** 场景验证失败并报告具体对象与组件，不以“存在任意运行时脚本”或“存在任意 Light”作为放宽条件

#### Scenario: Runtime installer remains idempotent on replacement scene

- **WHEN** 批准的场景集成或摄像机组安装入口在替换后的正式场景重复执行
- **THEN** 它保留作者美术、集成包装、Collider 代理、17 个既有锚点及两个批准的导航校正锚点、安全边界、场景 GUID、Camera、Player、Bootstrap、EventSystem、模式 UI、时间源、唯一日程驱动器与日程配置引用，不创建重复根或静默覆盖人工调整

#### Scenario: Runtime components are removable without scene-art loss

- **WHEN** 移除 World Runtime、Player、正式摄像机组、NPC、Navigation、日程驱动器、配置引用和调试/模式 UI
- **THEN** 作者美术实例、正式功能标记、Collider 代理、普通空间锚点、安全边界和批准灯光仍可独立保留，主摄像机可恢复为 Apply 记录的静态基础取景且不丢失场景 GUID
