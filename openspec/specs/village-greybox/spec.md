# village-greybox Specification

## Purpose

定义可供后续玩家移动、摄像机、NPC 与寻路功能复用的 Village 基础场景，使村庄区域、空间组织、正式 Low Poly 观感和入口验证稳定成立。

## Requirements

### Requirement: Village is the primary development scene
工程 SHALL 在 `Assets/_Project/Scenes/Village.unity` 提供 Village 场景，并将它配置为构建场景列表中的首个可加载场景。

#### Scenario: Village enters and exits Play Mode
- **WHEN** 开发者从 Unity Editor 打开 Village 并进入再退出 Play Mode
- **THEN** 场景正常加载和卸载，没有阻断性 Console 错误、缺失场景或未保存资源提示

### Requirement: Required village zones are visually identifiable

Village SHALL 使用作者已验收的完整 Low Poly 场景布局提供地面、道路、集市、农场、铁匠铺、酒馆、住宅区、林地与玩家出生点；Market 使用开放广场及现有设施，Farm 与 Smithy 可使用既有房屋/庭院和相邻绿地映射，Tavern 与 Residences 使用现有建筑群，Woodland 使用既有林带。六个功能区域 MUST 在不依赖场景层级名称时仍可辨认。

#### Scenario: Greybox exposes every required zone

- **WHEN** 检查正式 Replacement Scene 中由作者布局与自研功能标记组成的空间映射
- **THEN** Market、Farm、Smithy、Tavern、Residences、Woodland 与 PlayerSpawn 均具有明确、可达且互不混淆的区域表达；不再通过旧 graybox 程序化管理器重建地图，也不要求保留旧地图的小路、广场网格或灰盒对象

#### Scenario: Formal village exposes every required area

- **WHEN** 开发者在 Scene View 和 Play Mode 中查看正式 Village
- **THEN** 地面、道路、集市、农场、铁匠铺、酒馆、住宅区、林地和玩家出生点均存在，且六个功能区域具有不依赖场景层级名称也能辨认的视觉与空间特征

#### Scenario: Existing authored venues are reused

- **WHEN** 新场景没有专用农场建筑、铁匠铺建筑或集市摊位时
- **THEN** 方案复用现有房屋、庭院、开放广场、长椅、箱笼、桥梁或其他已导入设施表达对应用途，不新增大规模自研美术或要求保持旧地图对象数量

#### Scenario: Functional mapping is recorded

- **WHEN** 审核 Replace Change 的布局证据
- **THEN** Market、Farm、Smithy、Tavern、Residences、Woodland 与 PlayerSpawn 均记录正式层级路径、可辨识依据和映射限制，且地图不追求旧 `80 × 80 m` 尺寸、道路布局或建筑坐标

### Requirement: Layout preserves traversal clearance
Village 的主通路 SHALL 保持至少 4 米净宽，支路 SHALL 保持至少 3 米净宽，建筑与大型障碍边界之间 SHALL 保持至少 2 米净距，并连接各主要区域入口。

#### Scenario: Core routes remain walkable
- **WHEN** 检查村庄道路对象以及建筑、树干和大型道具的实际 Collider 占地
- **THEN** 主通路与支路连续连接出生点、集市、农场、铁匠铺、酒馆和住宅区，依据实际 Collider 测量的净宽分别满足 4 米和 3 米下限，建筑及大型障碍之间没有重叠或封闭通路；Visual Bounds 仅用于检查观察层面的穿插、遮挡和悬浮

### Requirement: Player spawn is a valid walkable anchor
Village SHALL 提供一个明确命名的玩家出生点，其位置位于可行走地面上且不与建筑、树木或道路障碍重叠。

#### Scenario: Spawn point is ready for future player control
- **WHEN** 检查出生点位置及其周边碰撞体
- **THEN** 出生点位于地面之上、处于开放通行区域，并可直接作为后续玩家控制器实例化位置

### Requirement: Village materials are URP compatible

Village 的所有可见 Renderer SHALL 使用非空、URP 兼容的材质与完整纹理，并在可用第三方美术资产形成正式区域表现时保持没有粉色材质、缺失纹理或不受支持 Shader。

#### Scenario: Village renders without pink materials
- **WHEN** 使用工程已启用的 URP 进入 Village Play Mode
- **THEN** 所有必需区域的可见 Renderer 均引用有效材质、受支持 Shader 和存在的纹理，没有粉色缺失材质表现，且不同区域仍具有可辨识的色彩与材质区分

#### Scenario: Imported material references remain complete
- **WHEN** 检查建筑、植被、家具和道具的材质引用
- **THEN** 不存在空材质槽、丢失纹理、Built-in Shader 或未映射的第三方材质路径，实际使用材质能够由 Unity Editor 重新加载并正常渲染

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

### Requirement: Scene references survive editor round-trip
Village 及其第三方模型、纹理、Prefab、材质和渲染设置 SHALL 保持有效引用与必要 `.meta` 文件，重新打开工程后不得出现缺失脚本、缺失资源、缺失材质或损坏 GUID。

#### Scenario: Reopen project without scene breakage
- **WHEN** 保存并关闭工程后重新使用同一 Unity 版本打开 Village
- **THEN** 场景、第三方资源、Prefab、材质、纹理、灯光和摄像机引用保持完整，Console 中没有由本 Change 引入的缺失引用或 GUID 冲突错误

### Requirement: Formal Village uses an approved standalone replacement scene

正式世界 MUST 保持 `Assets/_Project/Scenes/Village.unity`、GUID `48d50c9e36743b5478872439d8aacf31`、Build Settings 首位和单场景加载；作者 Demo Scene 只作为未修改的源资产，正式场景 MUST 自包含运行，不依赖额外加载场景。

#### Scenario: Scene identity remains stable

- **WHEN** Unity 打开工程、Build Settings 和正式 Village
- **THEN** 正式场景路径与 GUID 未改变，仍是首个构建场景，并在 Single 模式进入和退出 Play Mode 时正常加载、卸载且无缺失场景

#### Scenario: Source Demo remains unchanged

- **WHEN** Apply 完成后审计第三方包
- **THEN** `Assets/ThirdParty/OccaSoftware/LowPolyFantasyVillage/Samples/Demo/Scene/Village.unity` 及其源 FBX、材质、纹理和 `.meta` 内容未被正式集成改写，源场景仍可独立打开

#### Scenario: Formal scene does not additively load the demo

- **WHEN** 检查正式 Village 的运行时场景集合与场景脚本
- **THEN** 只有一个正式 Village active scene，没有通过 Additive 加载源 Demo，也没有第二套 Bootstrap、Camera、EventSystem 或时间推进来源

### Requirement: Seventeen spatial anchors preserve the established business semantics

正式场景 SHALL 提供 17 个普通 `Transform` 锚点，分别表达 Farm House entrance、Farm Stable entrance、Market Bonfire、四个 Market Stall、Market Well、三个 Residence entrance、Smithy Anvil work、Smithy entrance、Smithy Workbench work、Tavern entrance 与两个 Tavern Table interaction。锚点 MUST 根据新场景实际入口、工具面和社会对象重新定位，不得创建完整地点注册或业务组件。

#### Scenario: Anchor inventory is complete

- **WHEN** 验证器枚举正式层级中的批准锚点
- **THEN** 17 个语义均恰好出现一次，名称稳定且每个对象只有普通 `Transform`，没有碰撞体、Renderer、运行时脚本或业务状态

#### Scenario: Entrances face usable routes

- **WHEN** 检查四个建筑入口锚点及其他 Entrance 语义
- **THEN** 每个锚点位于建筑或通道外侧的可站立面，朝向实际入口或通行方向，并与新场景道路、桥或开放地面连续连接

#### Scenario: Work and interaction positions face their targets

- **WHEN** 检查 Smithy Anvil/Workbench、Market Bonfire/Stall/Well 与 Tavern Table 锚点
- **THEN** 工作锚点代表操作者站位并朝向实际工具面，交互锚点位于对象可达侧并以合理方向面向交互目标，不落入水体、树木、墙体、箱笼、长椅或其他碰撞体

#### Scenario: Anchors provide future controller clearance

- **WHEN** 对每个锚点执行静态地面与净空测量
- **THEN** 锚点贴地或位于匹配的站立面，至少具有 `1 m` 站立半径和 `2 m` 障碍净空；本轮以静态检查为限，不声明已通过实际移动或寻路

### Requirement: Formal collision follows the authored replacement map

正式场景 SHALL 基于作者实际地图建立受控静态碰撞代理与不可见安全边界，使地面、道路、建筑、水域、桥梁、悬崖、围栏和主要障碍形成可审计的可活动区域；第三方 MeshCollider 与 FBX 导入碰撞不得未经审核直接作为最终玩法碰撞。

#### Scenario: Gameplay collision proxies cover authored blockers

- **WHEN** 检查正式集成层级中的 Collider 代理
- **THEN** 地面与连续道路可站立，建筑、树干、水域、桥、悬崖、围栏和大型障碍具有与视觉模型匹配的静态阻挡或边界，装饰草花和小型景物不会形成无意义阻碍

#### Scenario: Bridges and water remain unambiguous

- **WHEN** 检查桥面、河岸与水域代理
- **THEN** 桥梁提供连续可站立连接，水域不可直接穿越，桥两端与新场景道路或地面连接，且没有悬空 Collider、缝隙或错误 Trigger 让角色落入不可恢复区域

#### Scenario: Boundary follows actual authored extent

- **WHEN** 验证安全边界与地图可达外缘
- **THEN** 启用、非 Trigger 的不可见静态边界按新地图实际范围闭合，与地面或林带协调并保留出生点、道路、桥和 17 个锚点净空；不要求或重建旧 `80 × 80 m` 边界

#### Scenario: Collision validation does not overclaim gameplay acceptance

- **WHEN** Apply 报告碰撞与安全结果
- **THEN** 报告明确这是静态 Collider、地面和净空验证，尚未安装 AI Navigation、未烘焙正式 NavMesh、未实现 CharacterController，也不代表实际角色移动或 NPC 寻路已通过

### Requirement: Legacy art generation cannot replace the formal scene

旧地图专属 `Tools/Hearthvale/Build Art Village` SHALL 在 replacement Change 后不能重新生成、清空或覆盖正式 Village；若条目保留，它 MUST 在检测到替换场景所有权时明确拒绝执行并提示恢复或迁移路径。

#### Scenario: Legacy build command is attempted

- **WHEN** 开发者在替换后的正式场景执行旧 Build Art Village 菜单
- **THEN** 工具拒绝修改场景、Prefab、材质或 GUID，并报告替换场景不允许旧地图生成器接管

#### Scenario: Valuable validation remains available

- **WHEN** 旧生成路径被禁用
- **THEN** GUID/`.meta`、URP 资源、唯一 Camera/Bootstrap/EventSystem、碰撞净空、17 个锚点和场景生命周期等通用验证仍通过正式校验入口运行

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
