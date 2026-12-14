# Spec Delta

## MODIFIED Requirements

### Requirement: Lighting and camera frame the formal village

Village SHALL contain one main camera, one main directional light, one always-enabled NightFill light and exactly two approved local lights. Day-night SHALL keep a fixed main-light direction and vary color, intensity and ambient color, with warm daytime and readable deep-blue midnight. Camera SHALL retain the approved fixed oblique baseline. Play Mode MAY use one temporary fixed-offset follow adapter that does not read input, rotate, zoom, switch modes or create a camera.

#### Scenario: Initial morning baseline is reproducible

- **WHEN** 从重建的工程或干净场景状态打开正式 Village，并将权威时间设为 Day 1 `08:00`
- **THEN** 固定相机取景、主方向光、环境光、夜光补灯、两盏局部灯与后处理恢复为 Apply 记录的批准值，Game View 可重复得到与证据截图一致的初始早晨画面

#### Scenario: Scene opens with a usable overview

- **WHEN** Village 打开并处于权威初始时间 Day 1 `08:00`
- **THEN** 主村庄、集市、农场、铁匠映射、酒馆、住宅、林地和可活动道路在固定斜俯视画面中可辨认，没有裁切主要可玩区域或明显遮挡

#### Scenario: Play Mode keeps the player visible without owning the camera contract

- **WHEN** 玩家在本 Change 批准的控制路径上移动
- **THEN** 唯一主摄像机可通过临时固定偏移适配保持玩家及周边通行区域可见，同时没有读取移动输入、改变旋转、缩放、切换居民/观察模式或创建 Cinemachine/第二摄像机

#### Scenario: Temporary framing remains insufficient
- **WHEN** the existing VillageCamera rotation, FOV, and a fixed world-space follow offset cannot provide usable framing during normal player movement
- **THEN** the temporary-follow attempt is reported as a blocking framing issue with the tested parameters; it is not expanded into camera input, orbit, zoom, mode switching, Cinemachine, or a formal Camera System without a separate approved Change
#### Scenario: Camera and lighting baseline is reproducible

- **WHEN** World Runtime 被禁用或关闭、临时跟随适配被关闭并恢复其拥有的表现基线
- **THEN** 场景只有一个启用的主摄像机、一个主方向光、一个固定 NightFill 和两盏批准局部灯；相机位置、旋转、FOV、音频监听器与灯光初始值恢复为 Apply 中记录的最终基线，画面与证据一致

#### Scenario: Camera framing changes only affect acceptance framing

- **WHEN** 主摄像机被检查或为本 Change 调整取景
- **THEN** 它仍是 `Village/Camera/VillageCamera` 的唯一主摄像机，采用经实际 Game View 审核并记录的新位置、旋转与 FOV；除本 Change 明确列出的临时固定偏移适配外，不包含输入、旋转、缩放、双模式或通用控制器脚本

#### Scenario: Dynamic runtime presentation remains structurally bounded

- **WHEN** World Runtime 应用权威或预览昼夜表现
- **THEN** 灯光集合仍只包含 `Village/Lighting/Directional Light`、`Village/Lighting/NightFill`、`Village/Lighting/NightLights/Bonfire Light` 和 `Village/Lighting/NightLights/Lantern Light`；不创建额外 Camera 或 Light，`RenderSettings.sun`、NightFill、Trilight ambient、soft shadows 和 fog 状态符合最终批准基线

#### Scenario: Main light direction remains fixed through the day

- **WHEN** World Runtime 依次应用权威或预览 `00:00`、`06:00`、`08:00`、`12:00` 和 `18:00`
- **THEN** `Village/Lighting/Directional Light` 在全部时间样本中保持同一世界朝向，场景阴影方向不随昼夜循环旋转，时段变化来自光色、强度与环境光

#### Scenario: Daytime uses a warm orange-yellow palette

- **WHEN** 检查 `06:00`、`08:00`、`12:00` 和 `18:00` 的主光与环境光
- **THEN** 主光呈现暖橙黄色系而非纯白、冷蓝或深蓝，且相邻时段仍有合理的色温与强度差异，场景保持清晰可读

#### Scenario: Midnight uses deep blue with minimum visibility

- **WHEN** World Runtime 展示权威或预览 `00:00`
- **THEN** 主光呈现深蓝色，地面、建筑、桥梁和道路仍具有可辨认轮廓与通行区域，Trilight 环境光不降至不可读黑屏，两盏暖色局部灯在批准位置正常启用

#### Scenario: Midnight transition is color driven and continuous

- **WHEN** 时间从 `23:59` 推进到 `00:00`
- **THEN** 主光朝向前后一致，光色、强度和环境光连续过渡，没有方向跳转、闪黑或额外灯光突然创建

#### Scenario: Night remains minimally readable

- **WHEN** World Runtime 展示权威或预览午夜
- **THEN** 场景地面、建筑、桥梁和道路仍最低限度可见，两盏局部灯在批准位置提供暖色照明，且没有依赖未登记额外灯光才能辨认

### Requirement: Scene contains no deferred gameplay systems

Village SHALL permit only the approved World Runtime hierarchy, runtime debug UI, this Change's exact allowlisted player input/locomotion/animation roles at `Village/Player`, and its temporary fixed-offset camera adapter at `Village/Camera/VillageCamera`. It SHALL NOT implement a formal dual-mode camera, NPC runtime, Utility AI, behavior trees, NavMesh, persistence, combat, swimming, climbing, jumping or other later gameplay systems.

#### Scenario: Fixed camera remains controller-free

- **WHEN** 检查 `Village/Camera/VillageCamera`
- **THEN** 摄像机只包含取得批准画面所需的 Camera、Transform、AudioListener、已登记后处理组件，以及可选的本 Change 临时固定偏移跟随组件；该组件不读取玩家输入、不旋转、不缩放、不切换第一/第三人称或居民/观察模式，也不使用 Cinemachine 或通用摄像机控制器

#### Scenario: Runtime components coexist with art build tooling

- **WHEN** 在正式场景同时运行批准的场景集成校验与 World Runtime 安装入口
- **THEN** 美术包装、Collider、锚点、安全边界、Camera、Lighting、Bootstrap、EventSystem、调试 UI 与玩家 Prefab 各自维持单一所有权，工具只维护自有对象且不删除或重新生成作者布局

#### Scenario: Foundation scene remains gameplay-neutral

- **WHEN** 检查 Village 场景对象、Prefab 和脚本
- **THEN** 作者美术、正式集成包装、静态 Collider 代理、普通空间锚点和 Editor 验证内容保持既定结构，场景仅在既有 World Runtime/调试 UI 之外增加本 Change 明确批准的 PlayerSpawn 实例、玩家控制与临时跟随组件

#### Scenario: Runtime hierarchy is exact and minimal

- **WHEN** Village runtime hierarchy is inspected
- **THEN** custom runtime code is limited to `WorldBootstrap`, `DayNightCycle`, `RuntimeDebugUI`, the approved player input/control/motor/animation roles under `Village/Player`, and the optional temporary fixed-offset follow role on `Village/Camera/VillageCamera`; `Village/Player/Visual` may contain the single player Animator, and no other GameObject may contain unapproved gameplay, Animator, Rigidbody, AI or camera logic

#### Scenario: Unapproved runtime system is rejected

- **WHEN** Village 中出现未批准的玩家组件、第二玩家、摄像机输入/旋转/缩放/模式切换、第二摄像机、NPC、Utility AI、行为树、NavMesh、额外 Rigidbody、非玩家 Animator、持久化、其他未批准运行时组件，或任何额外 Directional/Point/Spot/Rect Light
- **THEN** 场景验证失败并报告具体对象与组件，不以“存在任意玩家脚本”“存在任意 Animator”或“存在任意 Light”作为放宽条件

#### Scenario: Runtime installer remains idempotent on replacement scene

- **WHEN** `Tools/Hearthvale/Install World Runtime in Village` 或本 Change 的场景安装入口在替换后的正式场景重复执行
- **THEN** 它保留作者美术、集成包装、Collider 代理、17 个锚点、安全边界、场景 GUID、Camera、Bootstrap、EventSystem、时间源与玩家 Prefab 的唯一实例，不创建重复根或静默覆盖人工调整

#### Scenario: Runtime components are removable without scene-art loss

- **WHEN** 移除 World Runtime 根、配置引用、调试 UI、玩家实例和临时相机适配
- **THEN** 作者美术实例、正式功能标记、Collider 代理、空间锚点、安全边界、批准灯光和摄像机基线仍可独立保留并恢复

## ADDED Requirements

### Requirement: Temporary camera fades mapped occluders

The temporary VillageCamera adapter SHALL raycast to the player head and torso and use a `Tree*` visual-bounds fallback for canopies without matching colliders. It SHALL fade matching occluder Renderers with runtime URP Lit materials and restore them without changing camera rotation/FOV, input, player state or third-party source assets.

#### Scenario: Tree canopy fades without a matching canopy collider

- **WHEN** the camera-to-player ray passes through a tree canopy Renderer but misses the trunk collider
- **THEN** the `Tree*` visual Renderer is detected through its bounds and fades using the same temporary transparent-material path
- **AND WHEN** the ray leaves the canopy bounds, the original tree materials and shadow mode are restored

#### Scenario: Camera-visible player is not hidden by mapped scene occluders

- **WHEN** the temporary camera ray from its world position to the player's head or torso intersects an approved building, tree, prop, bridge or large-obstacle collision proxy
- **THEN** the matching visible Renderer smoothly fades using runtime URP Lit transparent materials, without modifying third-party source materials, changing camera rotation/FOV, reading input or altering player movement
- **AND WHEN** the obstruction no longer intersects the rays after the configured release delay
- **THEN** the original shared materials, render queue and shadow-casting mode are restored
