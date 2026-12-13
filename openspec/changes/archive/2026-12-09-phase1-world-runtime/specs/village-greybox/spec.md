# Spec Delta

## MODIFIED Requirements

### Requirement: Lighting and camera frame the formal village

Village SHALL contain one enabled fixed oblique top-down main camera, one enabled main directional light, one always-enabled fixed NightFill directional light and exactly the two approved point lights named in the scenarios. Initial Day 1 `08:00` SHALL remain warm, bright and recognizable with both point lights disabled and NightFill fixed at intensity `0.3`; the camera SHALL retain FOV `45` and contain no input, follow, switching or controller logic.

#### Scenario: Scene opens with a usable overview
- **WHEN** Village is opened and the authoritative initial time is Day 1 `08:00`
- **THEN** the formal village core is clearly recognizable under warm, bright lighting and the fixed oblique camera frames the authored village without clipping the main playable area

#### Scenario: Initial morning baseline is reproducible
- **WHEN** the approved World Runtime is disabled or shut down and its owned presentation baseline is restored
- **THEN** the main directional light returns to the authored initial morning baseline: local Euler `(50, 330, 0)`, warm color `(1, 0.93, 0.82)`, intensity `1.25`, soft shadows with strength `0.72`; NightFill is enabled, directional, shadowless and fixed at intensity `0.3`; the approved Trilight ambient baseline is restored; and both approved point lights return to disabled with their authored warm color, intensity, range and shadow settings

#### Scenario: Camera framing changes only affect acceptance framing
- **WHEN** the main camera is inspected or adjusted for acceptance framing
- **THEN** it remains the only main camera at `Village/Camera/VillageCamera`, uses FOV `45`, keeps the approved fixed oblique position and rotation, and contains no runtime input, follow, dual-mode or controller script

#### Scenario: Dynamic runtime presentation remains structurally bounded
- **WHEN** World Runtime applies authoritative or preview day-night presentation
- **THEN** total scene lighting remains exactly four approved lights: the main directional light at `Village/Lighting/Directional Light`, the fixed NightFill directional light at `Village/Lighting/NightFill`, and the point lights at `Village/Lighting/NightLights/Bonfire Light` and `Village/Lighting/NightLights/Lantern Light`; no additional Light or Camera is created, `RenderSettings.sun` continues to reference the main directional light, NightFill remains enabled with no shadows and intensity `0.3`, soft shadows remain enabled on the main light, Trilight ambient mode remains active, and fog remains disabled

#### Scenario: Night remains minimally readable
- **WHEN** World Runtime presents authoritative or preview midnight
- **THEN** approved Trilight ambient values and the fixed NightFill light keep the ground, buildings and roads minimally visible, and the bonfire and lantern point lights provide warm local illumination without requiring additional scene lights

### Requirement: Scene contains no deferred gameplay systems

Village SHALL permit only the approved World Runtime hierarchy and exact allowlisted runtime components for world initialization, authoritative time control, day-night presentation and runtime debug UI. It SHALL NOT implement player movement, dual-mode camera, NPCs, Utility AI, behavior trees, NavMesh, persistence or other later gameplay systems.

#### Scenario: Foundation scene remains gameplay-neutral
- **WHEN** 检查 Village 场景对象、Prefab 和脚本
- **THEN** 静态美术、基础 Collider、灯光、固定摄像机、普通空间锚点和 Editor 验证内容保持原结构，场景仅额外包含本 Change allowlist 批准且有明确职责的 World Runtime 与调试 UI 组件

#### Scenario: Runtime hierarchy is exact and minimal
- **WHEN** the Village runtime hierarchy is inspected
- **THEN** custom runtime code is limited to `WorldBootstrap` and `DayNightCycle` at `Village/WorldRuntime` and `RuntimeDebugUI` at `Village/DebugCanvas`; standard UGUI, TMP and EventSystem components are limited to the approved `Village/DebugCanvas` and `Village/EventSystem` subtrees; lights are limited to the exact four approved paths for the main directional light, NightFill and two NightLights; no broad `MonoBehaviour` or arbitrary Light exemption is accepted

#### Scenario: Unapproved runtime system is rejected
- **WHEN** Village 中出现玩家控制器、摄像机控制器或双模式逻辑、NPC、Utility AI、行为树、NavMesh、Rigidbody、Animator、持久化、其他未批准运行时组件，或任何额外 Directional/Point/Spot/Rect Light
- **THEN** 场景验证失败并报告具体对象与组件，不以“存在任意运行时脚本”或“存在任意 Light”作为放宽条件

#### Scenario: Fixed camera remains controller-free
- **WHEN** 检查 `Village/Camera/VillageCamera`
- **THEN** 摄像机仍是唯一启用的主摄像机、保持固定斜俯视模式且不包含输入、跟随、切换或控制器脚本

#### Scenario: Runtime components coexist with art build tooling
- **WHEN** `Tools/Hearthvale/Build Art Village` is run repeatedly after World Runtime integration
- **THEN** it preserves the approved World Runtime, `DebugCanvas`, `EventSystem`, configuration asset, NightLights and runtime references without deleting, overwriting or duplicating them, and all original art, collision, spatial anchor, scene GUID, Prefab, road and SafetyBoundary checks continue

#### Scenario: Runtime components are removable without scene-art loss
- **WHEN** 移除本 Change 增加的 World Runtime 根、配置引用和调试 UI
- **THEN** 原建筑、道路、Prefab 实例、空间锚点、SafetyBoundary、主方向光、NightFill、两盏批准局部灯和固定相机取景仍可独立保留并恢复
