# Spec Delta

## MODIFIED Requirements

### Requirement: Lighting and camera frame the formal village

Village SHALL contain one main Camera, one main directional light, one always-enabled NightFill plus two approved local point lights. Only the project-owned Resident/Observer responsibilities approved by this Change may drive the unique `Village/Camera/VillageCamera`; Cinemachine and third-party camera drivers are prohibited. Day-night SHALL keep one main-light direction and vary color, intensity and ambient color; daytime MUST read warm orange-yellow, midnight deep blue with minimum visibility.

#### Scenario: Initial morning baseline is reproducible

- **WHEN** 从重建的工程或干净场景状态打开正式 Village，并将权威时间设为 Day 1 `08:00` 且运行时进入默认居民模式
- **THEN** 居民起始取景、主方向光、环境光、夜光补灯、两盏局部灯与后处理恢复为 Apply 记录的批准值，Game View 可重复得到经审核的初始早晨画面

#### Scenario: Scene opens with a usable overview

- **WHEN** Village 打开并处于权威初始时间 Day 1 `08:00`
- **THEN** 居民模式画面可辨认玩家及近邻区域；首次进入观察模式时，主村庄、集市、农场、铁匠映射、酒馆、住宅、林地和主要道路可在经实际 Game View 验收的总览取景中合理辨认，没有被裁切的必要可玩区域

#### Scenario: Play Mode keeps the player visible without owning the camera contract

- **WHEN** 玩家在本 Change 批准的居民控制路径上移动
- **THEN** 唯一主摄像机由批准的项目自有流水线保持玩家及周边通行区域可见；该流水线拥有明确的输入/模式/跟随职责，不通过临时组件或第二摄像机越权实现

#### Scenario: Temporary framing remains insufficient

- **WHEN** 正式 Resident/Observer 摄像机在当前批准参数下无法提供可用取景或通过遮挡安全约束
- **THEN** 实现必须以可操作诊断失败或报告参数阻塞，不得重新扩展临时跟随、第二摄像机、Cinemachine 或未批准控制逻辑来掩盖问题

#### Scenario: Camera and lighting baseline is reproducible

- **WHEN** 摄像机系统或 World Runtime 被禁用、关闭或场景重新加载
- **THEN** 场景只有一个启用的主摄像机、一个主方向光、一个固定 NightFill 和两盏批准局部灯；相机基线变换、FOV、Near/Far Clip、音频监听器与灯光初始值恢复为 Apply 中记录的最终验收值，旧运行时不继续驱动新场景

#### Scenario: Camera framing changes only affect acceptance framing

- **WHEN** 主摄像机的居民参数、观察总览预设、FOV 或裁剪范围被检查或调整
- **THEN** 它仍是 `Village/Camera/VillageCamera` 的唯一主摄像机，采用经实际 Game View 审核并记录的值，且运行时控制仅来自 `Village/Camera` 与 `Village/Camera/VillageCamera` 上批准的项目自有摄像机组；不包含 Cinemachine、临时跟随组件或未批准的控制器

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
- **THEN** 场景地面、建筑、桥梁和道路在新场景中仍最低限度可见，两盏局部灯在批准位置提供暖色照明，且没有依赖未登记额外灯光才能辨认

### Requirement: Scene contains no deferred gameplay systems

Village SHALL permit only the approved World Runtime, player-controller and formal camera-system hierarchy plus exact allowlisted runtime components for world initialization, authoritative time control, day-night presentation, player control, Resident/Observer camera control and runtime debug/mode UI. It SHALL NOT implement NPCs, Utility AI, behavior trees, NavMesh, persistence or other later gameplay systems.

#### Scenario: Fixed camera remains controller-free

- **WHEN** 检查并运行 `Village/Camera` 与 `Village/Camera/VillageCamera`
- **THEN** 摄像机运行时只包含本 Change 批准的项目自有模式、输入、配置与取值职责；旧的 `TemporaryPlayerFollowCamera` 不存在，也不包含 Cinemachine、第二输入驱动者或第二主摄像机

#### Scenario: Runtime components coexist with art build tooling

- **WHEN** 在正式场景同时运行批准的场景集成校验、World Runtime 安装入口与摄像机组校验
- **THEN** 美术包装、Collider、锚点、安全边界、Camera、Lighting、Player、Bootstrap、EventSystem 和调试/模式 UI 各自维持单一所有权，工具只维护自有对象且不删除或重新生成作者布局

#### Scenario: Foundation scene remains gameplay-neutral

- **WHEN** 检查 Village 场景对象、Prefab 和脚本
- **THEN** 作者美术、正式集成包装、静态 Collider 代理、普通空间锚点、玩家控制、正式 Resident/Observer 摄像机组与 Editor 验证内容保持既定结构，场景不包含 NPC、NavMesh、持久化或其他后续玩法系统

#### Scenario: Runtime hierarchy is exact and minimal

- **WHEN** Village runtime hierarchy is inspected
- **THEN** custom runtime code is limited to the exact approved World Runtime at `Village/WorldRuntime`, Player at `Village/Player`, camera-system responsibilities at `Village/Camera` and/or `Village/Camera/VillageCamera`, Runtime Debug/Mode UI at `Village/DebugCanvas`, and approved EventSystem subtree; lights remain limited to the exact four approved paths

#### Scenario: Unapproved runtime system is rejected

- **WHEN** Village 中出现未批准的第二玩家/摄像机驱动者、临时跟随组件、Cinemachine、NPC、Utility AI、行为树、NavMesh、Rigidbody、持久化、其他未批准运行时组件，或任何额外 Directional/Point/Spot/Rect Light
- **THEN** 场景验证失败并报告具体对象与组件，不以“存在任意运行时脚本”或“存在任意 Light”作为放宽条件

#### Scenario: Runtime installer remains idempotent on replacement scene

- **WHEN** 批准的场景集成或摄像机组安装入口在替换后的正式场景重复执行
- **THEN** 它保留作者美术、集成包装、Collider 代理、17 个锚点、安全边界、场景 GUID、Camera、Player、Bootstrap、EventSystem、模式 UI 和时间源，不创建重复根或静默覆盖人工调整

#### Scenario: Runtime components are removable without scene-art loss

- **WHEN** 移除 World Runtime、Player、正式摄像机组、配置引用和调试/模式 UI
- **THEN** 作者美术实例、正式功能标记、Collider 代理、空间锚点、安全边界和批准灯光仍可独立保留，主摄像机可恢复为 Apply 记录的静态基础取景且不丢失场景 GUID

## REMOVED Requirements

### Requirement: Temporary camera fades mapped occluders
