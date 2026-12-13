# Design

## Context

当前正式 `Village.unity` 由旧 Editor 工具生成，地图范围、道路、建筑 Prefab 结构与空间锚点路径均绑定旧美术基线。新导入的 OccaSoftware 完整 Low Poly Fantasy Village 已由用户完成视觉验收，当前位于 `Assets/Low Poly Fantasy Village/`，计划迁移到 `Assets/ThirdParty/OccaSoftware/LowPolyFantasyVillage/`；作者完整场景来自 `Samples/Demo/Scene/Village.fbx`（GUID `8e590819e6512cd4687400d3587d8f0e`）及其 Demo Scene（GUID `a6c782db10356fe4a93dd4985d7c143a`）。源 Demo 只有一个完整场景实例、一台相机和一盏方向光，没有正式玩法锚点或语义区域层级。

正式场景必须继续是 `Assets/_Project/Scenes/Village.unity`（GUID `48d50c9e36743b5478872439d8aacf31`），并保持 Build Settings 首位和单场景运行策略。`phase1-world-runtime` 与 `phase1-engineering-regression-guards` 均已验收并独立归档，后者的 `village-presentation` Delta 已进入最新正式 Specs；本 Change 的 Delta 已按归档后的基线复核，不与其冲突，也不得重新混合归档。

作者 FBX 的导入设置会生成 MeshCollider，完整场景又是单体视觉源，因此不能把导入碰撞直接当作最终玩法碰撞，也不能通过拆解或改写第三方 Prefab 来满足正式结构。新方案保留作者视觉布局，在项目拥有的层级中叠加受控碰撞、安全边界、空间锚点和运行时组件。详见 `proposal.md` 的动机与 Delta Specs 的行为要求。

## Goals / Non-Goals

**Goals:**

- 保持正式场景路径、GUID、Build Settings 与单场景身份不变，同时完整使用作者已验收布局。
- 建立可追溯的共享视觉源、功能区域、Integration Wrapper、静态碰撞代理、PlayerSpawn 和 17 个业务锚点。
- 在窄范围内适配现有 World Runtime 安装器与场景绑定，保持唯一时间源、Camera、Bootstrap、EventSystem 和 UI。
- 保持主光方向稳定，用暖橙黄色白天、深蓝色夜间及足够的强度/环境光可见度表达昼夜变化。
- 在不改写权威时间、暂停、预览和生命周期语义的前提下，为调试 UI 增加固定 `10x` 倍率档位。
- 让旧生成器无法覆盖新场景，并保留仍适用的验证、测试和证据能力。
- 提供可执行的回滚、授权审计、资源引用和静态/运行时验收路径。

**Non-Goals:**

- 不重建村庄美术，不逐件复制作者场景对象，不修改第三方源场景、FBX、Prefab、材质或纹理。
- 不实现玩家移动、双模式相机、NPC、AI Navigation、NavMesh 烘焙、地点注册或持久化。
- 不把静态 Collider 与净空检查声称为实际角色移动或 NPC 寻路验收。
- 不重写 World Clock、时间推进、Typed EventBus、昼夜调度或调试 UI 的命令、预览和生命周期行为；允许调整昼夜视觉样本，使表现从太阳转向驱动演进为固定方向的光色驱动，并新增已批准的固定 `10x` 调试倍率。

## Decisions

### 1. 保持正式场景身份，嵌入共享作者视觉源

正式场景继续使用现有 `Village.unity` 与 GUID。Apply 先通过 Unity Editor 把 OccaSoftware 包整体迁移到 `Assets/ThirdParty/OccaSoftware/LowPolyFantasyVillage/`，保持源资源与 `.meta`/GUID 不变。场景内只实例化一次迁移后的 `Village.fbx` 完整场景对象，作为 `Village/AuthorLayout/Visual/FullScene` 下的共享视觉源。作者 Demo Scene 不进入运行时场景集合，也不被正式组件改写。

目标层级如下，名称是正式验证契约；未列出的作者 FBX 内部节点由资源作者保留：

```text
Village
  AuthorLayout
    Visual
      FullScene                  # 作者完整场景 FBX 实例
  Landmarks
    Market/Anchors
    Farm/Anchors
    Smithy/Anchors
    Tavern/Anchors
    Residences/Anchors
  Environment
    Collision
    SafetyBoundary
  Spawn
    PlayerSpawn
  Camera
    VillageCamera
  Lighting
    Directional Light
    NightFill
    NightSockets
      Bonfire
      Lantern
    NightLights
      Bonfire Light
      Lantern Light
  WorldRuntime
    DayNightCycle
  DebugCanvas
  EventSystem
```

建筑与交互场所通过 `Landmarks/<Area>` 的稳定路径取得业务归属；碰撞代理位于各包装的 `Collision` 路径或共享的 `Environment/Collision`，锚点位于 `Anchors`。视觉解析使用共享的 `AuthorLayout/Visual/FullScene`，不复制 Renderer，也不要求第三方 FBX 自身拥有 `Visual/Collision/Anchors` 结构。这是 Delta Spec 允许的“等价稳定路径”。

**替代方案及拒绝原因：**

- 直接打开作者 Demo Scene 后另存为正式场景：会混淆 Demo 参考与正式游戏所有权，且容易遗漏正式 GUID、Build Settings 和 Runtime 绑定。
- 按作者场景逐件重摆第三方 Prefab：虽然可得到更细的 Prefab 结构，但实际是在重建作者布局，违背本轮优先保留完整场景的目标，并增加视觉漂移风险。
- 通过 Additive 加载 Demo Scene：会产生两套场景内容、Camera、Lighting 或 Bootstrap，破坏单场景生命周期基线。

### 2. 功能区域采用语义绑定，不复制旧地图坐标

功能映射以作者现有空间和设施为依据，坐标、范围和对象数量在 Apply 中实测后写入证据。设计阶段固定以下语义路径和选择原则：

| 功能 | 正式映射路径 | 可辨识依据 | 映射限制 |
| --- | --- | --- | --- |
| Market | `Village/Landmarks/Market` | 中央开放广场、交叉道路、可聚集设施；Bonfire、四个 Stall 与 Well 语义以现有篝火/箱笼/长椅/中心设施复用 | 不新建旧式摊位阵列，不要求井或摊位专用模型 |
| Farm | `Village/Landmarks/Farm` | 与主住宅相邻的开阔庭院、绿地、围栏或生活道具；House 与 Stable 语义由两处现有建筑/棚舍承担 | 若没有耕地，以现有庭院和绿地表达农场用途并记录限制 |
| Smithy | `Village/Landmarks/Smithy` | 适合作为独立工作屋的住宅及相邻作业空地；Anvil 与 Workbench 使用现有工具面/箱笼/工作台类设施映射 | 若没有专用铁匠屋，必须选择视觉上可解释且入口可达的独立建筑 |
| Tavern | `Village/Landmarks/Tavern` | 最具公共聚集特征的主建筑、长椅、灯笼与生活道具 | 不为了酒馆重新搭建建筑或重构作者布局 |
| Residences | `Village/Landmarks/Residences` | 三个可区分的住宅入口及连续住宅道路 | 不要求沿用旧 A/B/C 建筑模型或原坐标 |
| Woodland | `Village/Environment/Woodland` | 作者原有树带、山体与外围自然层次 | 不重建四边整齐森林缓冲带，不扩张或裁剪作者地图 |
| PlayerSpawn | `Village/Spawn/PlayerSpawn` | 靠近正式入口或村庄通行起点的开放、可站立区域 | 不作为业务锚点，不添加控制器组件 |

每个区域必须能被 Game View 中的视觉与空间关系辨认，不能仅靠层级名通过。若实际布局无法同时满足某一语义和入口可达性，优先复用附近现有设施并记录映射限制；不得静默新增大型美术。

**替代方案及拒绝原因：**

- 强制保留旧 80 × 80 米分区与道路：会扭曲作者布局并制造模型穿插，已被本轮目标排除。
- 为每个区域制作新建筑或道具：超出世界替换范围，且破坏作者场景一致性。

### 3. 17 个锚点使用固定名称、普通 Transform 与统一测量规则

锚点存放在对应 `Landmarks/<Area>/Anchors` 下，名称固定如下：

| 锚点 | 稳定名称 | 用途与朝向 |
| --- | --- | --- |
| 1 | `FarmHouseEntrance` | 农场住宅入口外站立点，面向入口或入口通行方向 |
| 2 | `FarmStableEntrance` | 农场棚舍入口外站立点，面向通道 |
| 3 | `MarketBonfire` | 篝火/中央聚集设施的可用交互站位，面向视觉中心 |
| 4-7 | `MarketStall01` 至 `MarketStall04` | 四个现有集市设施的可达交互站位，面向各自设施 |
| 8 | `MarketWell` | 中心/水源类设施的可用交互站位，面向设施且位于安全岸侧 |
| 9-11 | `ResidenceEntranceA` 至 `ResidenceEntranceC` | 三个住宅入口外站立点，面向入口 |
| 12 | `SmithyAnvilWork` | 操作者站位，面向映射的实际工具面 |
| 13 | `SmithyEntrance` | 铁匠映射建筑入口外站立点 |
| 14 | `SmithyWorkbenchWork` | 操作者站位，面向映射的工作台面 |
| 15 | `TavernEntrance` | 酒馆映射建筑入口外站立点 |
| 16-17 | `TavernTable01` 与 `TavernTable02` | 两个现有公共桌面/长椅设施的可达交互站位 |

锚点对象只允许普通 `Transform`，不得带 Collider、Renderer、Rigidbody 或脚本。位置由作者实际入口/设施面推导，承载面高度与锚点高度差不超过现有 `0.15 m` 测量容差基线；朝向指向入口或交互目标；静态检查要求至少 `1 m` 站立半径与 `2 m` 障碍净空。视觉 Bounds 与 Collider Bounds 分开测量，不得用树冠或建筑装饰的聚合视觉范围替代碰撞判断。

若新场景没有名义上的摊位、井、铁砧或工作台，保留原业务名称但选择附近现有活动设施作为语义载体，并在证据表中记录“原对象不存在、采用何种设施映射、限制是什么”。不得创建无实际场景依据的悬浮锚点或空业务组件。

### 4. 关闭导入 MeshCollider，建立项目拥有的静态碰撞代理

作者 FBX 实例上的自动生成 MeshCollider 在正式场景实例层全部禁用，第三方源 Prefab 和导入设置保持不变。正式碰撞只使用 `Assets/_Project/` 可追溯、静态、无运行时脚本的代理：

- Ground/Routes：优先使用项目拥有的简化地面 Collider 或经实测的 Box/凸形 Collider 组合，只覆盖可行走地面和连续道路，不包含装饰物。
- Buildings：使用与建筑占地匹配的 BoxCollider 或少量简单 Collider 组合，入口不封死。
- Trees/Rocks/Fences/Cliffs：树干使用 Capsule/Box Collider，大型岩石、围栏和悬崖使用与视觉占地匹配的简化 Collider；花草和小石块不产生通行阻挡。
- Water：使用非 Trigger 静态阻挡体阻止直接涉水进入，并为未来水面交互保留独立可识别路径；本轮不添加水面脚本。
- Bridge：桥面使用连续可站立 Collider，两端与道路/地面相接；桥侧使用必要的栏杆或阻挡，避免掉落。
- SafetyBoundary：按当前作者地图实际可达外缘布置启用、非 Trigger、相互重叠闭合的分段 Collider，只有 Transform 和 Collider，不含 Renderer、Rigidbody 或脚本。

Ground、道路净宽、桥梁接缝和边界坐标全部从替换后场景测量。`4 m` 主路、`3 m` 支路、`2 m` 建筑/大型障碍净距继续作为可用性基线，但仅适用于实际存在的通行空间；旧 `80 × 80 m` Ground、四角边界和固定对象路径不得作为通过条件。

**替代方案及拒绝原因：**

- 保留 FBX 自动 MeshCollider：会将装饰物、复杂地形和单体场景拓扑直接暴露给 CharacterController/NavMesh，无法证明净空与可恢复性。
- 把整场景 MeshCollider 作为地面：高面数、非简单拓扑且不可按区域审计，入口和装饰物容易形成隐性阻挡。
- 因缺少最终角色控制而省略碰撞：会让下一阶段重新承担场景安全问题，并无法完成本轮静态验收。

### 5. Runtime 只做安装器、场景绑定与昼夜视觉配置适配

`WorldClock`、`WorldTimeController`、`TypedEventBus`、`WorldBootstrap`、`WorldRuntimeSession`、`DayNightCycle`、`RuntimeDebugUI` 和 `RuntimeScenePolicy` 的核心实现保持原样。`WorldTimeConfig` 作为数据载体允许更新昼夜视觉样本，但不得改变时间推进、事件或生命周期语义。只允许：

- 更新 `WorldRuntimeVillageInstaller` 中旧美术锚点常量，把局部灯光位置改为 `Village/Lighting/NightSockets/Bonfire` 与 `Village/Lighting/NightSockets/Lantern`。
- 更新正式场景序列化绑定，保持 `WorldRuntime/DayNightCycle`、`WorldTimeConfig`、主方向光、NightFill、两盏局部灯、Debug UI、EventSystem 的唯一引用。
- 更新 `WorldTimeConfig` 中 `00:00`、`06:00`、`08:00`、`12:00`、`18:00` 等样本：主光 `SunEuler` 全部使用同一固定方向；白天使用暖橙黄色，夜间使用深蓝色，并通过强度、Trilight 环境色和两盏局部灯维持地面、建筑、桥梁及道路的基本可读性。
- 调整验证器与测试读取新正式层级、Collider 代理、锚点、相机、灯光和色彩/方向基线；不改变运行时业务语义。

安装器继续以“恰好一个 `Village` 根”为前置条件，并在写入前检查重复 Bootstrap、DayNightCycle、Camera、EventSystem、UI 或时间推进对象；发现冲突即拒绝。单场景生命周期仍由 `WorldRuntimeSession.Dispose` 与 `RuntimeScenePolicy` 保证。

昼夜表现不依赖太阳方向模拟。固定方向保留稳定阴影和统一观察条件，颜色与可见度承担时段辨识：`06:00/08:00/12:00/18:00` 应呈现暖橙黄色系并具有合理明暗差异，`00:00` 应为深蓝色但保留清晰的场景轮廓和关键通行区域。若仅更新配置无法满足颜色分离、插值连续性或午夜可读性，先停止并报告；只有证据证明必要且不改变已验收的 World Runtime 契约时，才允许对 `DayNightCycle` 做最小实现变更。

相机初始值保留源 Demo 的 FOV `60` 作为候选基线，但最终位置、旋转和 FOV 必须从正式新场景 Game View 中审核后记录；Morning、Midnight、Dawn/Noon/Dusk 均由 `WorldTimeConfig` 和既有昼夜逻辑推进，不由相机或场景脚本接管。若实际画面需要调整取景，只改固定相机验收值，不引入输入、跟随或双模式逻辑。

### 6. 旧 Builder 失败关闭，通用验证保留

`VillageArtVillageBuilder` 的 `Tools/Hearthvale/Build Art Village` 入口在写入前检测正式 replacement 所有权标记或新场景标识；一旦匹配，抛出明确错误并停止，绝不清理、生成或保存场景。旧地图专属 Prefab 路径、80 × 80 尺寸、道路数组和 `Visual/Collision/Anchors` Prefab 内部契约从正式构建器中退役。

`VillageArtVillageValidator` 不只改名，而是保留仍有效的通用检查：场景身份/GUID、Build Settings、URP 材质/纹理、缺失引用、唯一 Camera/Bootstrap/EventSystem、17 个锚点、Collider 净空、边界闭合和生命周期。地图专属检查改为新区域、代理碰撞、作者视觉源和复用地形范围。既有 EditMode/PlayMode 业务测试保留；只更新依赖旧场景路径或旧尺寸的夹具。

### 7. 旧场景先备份，替换后才允许确认删除或保留

Apply 开始时将当前工作树中的正式 `Village.unity` 和其 `.meta` 原文快照保存到 `docs/evidence/phase1-village-scene-replacement/backup/`（使用非 `.unity` 的文本扩展名，避免 Unity 把备份导入为场景），记录 SHA-256、Git HEAD、当时的 `git status` 和 Runtime 绑定摘要。正式场景修改只通过 Unity Editor API 完成。

如果验收失败，恢复备份内容及对应 `.meta`，再撤销本 Change 对正式场景和安装器的窄改动。若验收通过，备份作为可恢复证据保留，删除旧场景内容需另行人工批准，不在本 Change 自动删除历史成果。

### 8. 调试倍率新增固定 10x，编辑态保持可读

调试 UI 的批准固定倍率集合扩展为 `1x/2x/4x/10x`。`10x` 沿用现有命令边界，不建立独立时间推进源，不改变暂停、预览、事件发布、场景生命周期或权威时间连续性语义；`RuntimeDebugUI` 新增稳定的 `speedTenButton` 引用，`WorldRuntimeVillageInstaller` 负责幂等创建 `Speed10xButton` 并绑定，冲突时继续失败关闭。

正式场景保存的编辑态基线清除覆盖整屏的序列化雾效并采用可读的 Trilight 环境光；运行时由 `DayNightCycle` 继续拥有雾效、环境光和灯光基线，在 Shutdown 时恢复。编辑态可见性修复不得绕开 Runtime 权威状态，也不得通过复制灯光或场景脚本制造第二套昼夜驱动。

`10x` 和编辑态可见性均属于用户在本 Change Apply 期间明确批准的补充，必须由本 Change 的 Delta Specs、Tasks 和证据记录覆盖；正式 Specs 在 Archive 前保持归档基线，不直接预写 Delta。

### 9. 夜间地标复用已批准 CC0 道具模型

前序 `phase1-village-art-integration` 已导入并建立了两个项目自有装饰 Prefab：

- `Assets/_Project/Prefabs/Village/Bonfire_Lit.prefab`（Quaternius CC0）
- `Assets/_Project/Prefabs/Village/Lantern_Wall.prefab`（Quaternius CC0）

本 Change 只在正式场景中实例化这两个 Prefab，稳定路径分别为 `Village/Landmarks/Market/Art/HV_Market_Bonfire` 与 `Village/Landmarks/Tavern/Art/HV_Tavern_Lantern`。篝火模型根部与 `MarketBonfire` 锚点地面对齐；壁灯模型放在 `TavernTable01` 锚点上方的现有夜间局部灯附近，朝向由该交互锚点确定。模型实例的所有 Collider 必须禁用，且不得包含 Light、Camera、CharacterController、Rigidbody 或运行时业务脚本。

安装器必须幂等创建或复用两个 Prefab 实例，校验 Prefab 来源 GUID、稳定路径、位置和禁用 Collider 状态；冲突对象必须失败关闭。`WorldRuntime` 的局部灯仍只有批准的 Bonfire Light 与 Lantern Light 两盏，现有 NightSocket 不新增，只保持与模型视觉中心对齐。该补充不引入新第三方包、不修改源 Prefab，也不扩大玩家、NPC 或交互系统范围。

## Risks / Trade-offs

- [作者提供的是单体完整场景，难以按建筑拆分视觉所有权] → 使用共享 `AuthorLayout/Visual/FullScene` 加语义 `Landmarks` 包装；以稳定路径和测量证据约束，不强行拆第三方 Prefab。
- [FBX 自动碰撞覆盖装饰物且拓扑复杂] → 在实例层禁用全部自动 MeshCollider，改用项目拥有的简化静态代理，并单独检查装饰物通行性。
- [作者布局可能没有专用摊位、井、铁匠工具或酒馆桌] → 复用附近的箱笼、长椅、庭院或中心设施表达业务语义，证据中明确记录替代关系，不新增大型美术。
- [水域、桥和 cliff 的地形边界不规则] → 逐段测量桥面、岸线和实际可达外缘，使用连续重叠代理与封闭边界；任何悬空/缝隙都作为验证失败。
- [作者场景已有相机和灯光，可能与正式 Runtime 基线冲突] → 不实例化 Demo Scene 的相机/灯光对象，只在正式场景建立自己的 Camera 与 Lighting 层级；Game View 和午夜画面作为最终验收。
- [新地图的真实视觉范围高于可站立 Collider 或树冠侵占锚点净空] → Visual Bounds 与 Collider Bounds 分开检查，锚点按地面和实际障碍而非视觉轮廓判定。
- [资源包没有内嵌显式许可证文本] → 文档指向 Asset Store/Standard EULA 的权威来源并记录用户确认的免费公开获取事实；若无法建立可复核依据，停止公开 Git 入库并报告阻塞。
- [深蓝色夜间导致地面、建筑、桥和道路可读性不足] → 以实测 Game View 校准主光强度、Trilight 环境色、NightFill 和两盏局部灯，午夜截图必须证明关键轮廓与通行区域仍可辨认；不以全局提亮抹平日夜差异。
- [固定主光方向降低模型立体感] → 在稳定的斜向照明下通过强度、环境光层次和局部暖灯维持体积感，并在 `08:00/12:00/18:00` 截图中复核，不以恢复太阳转向规避。
- [244 文件/约 21.2 MB 的导入增量、未提交工作树与已归档的前置 Change] → 以已归档基线建立实施前快照，精确区分用户既有改动和本 Change 增量，审计文件级 Git 范围、最大文件和 `.meta`；不启用 LFS、不暂存无关文件、不删除用户已有改动。
- [FOV 60/Pose 与旧验收截图不一致] → 只把源值作为候选，必须在正式替换场景 Game View 中重新取景、记录最终值和完整证据集；旧截图不得复用。

## Migration Plan

1. 确认 `phase1-world-runtime` 与 `phase1-engineering-regression-guards` 均已验收并独立归档；复核 regression-guards 的任务、测试证据、人工验收记录及归档后的正式 Specs 基线。
2. 记录当前 Git HEAD、干净/脏文件范围、场景 GUID、`.meta`、Build Settings、Runtime 引用和资源授权证据；备份当前正式场景与 `.meta`。
3. 通过 Unity Editor 将 `Assets/Low Poly Fantasy Village/` 迁移到 `Assets/ThirdParty/OccaSoftware/LowPolyFantasyVillage/`，比对迁移前后文件清单、字节数和 GUID，确认 Demo Scene 与 FBX 引用保持有效。
4. 在 `Village.unity` 中建立正式 `Village/AuthorLayout/Visual/FullScene` 包装并实例化作者完整场景；验证 Demo Scene、FBX 和源资源内容未变。
5. 禁用实例层自动 MeshCollider，建立 `Environment/Collision`、`Landmarks/*/Collision`、桥梁/水域/悬崖代理和 `Environment/SafetyBoundary`。
6. 将作者实际场所映射到六个功能区域，建立 `PlayerSpawn` 与 17 个固定语义锚点；记录路径、坐标、朝向、承载面和净空。
7. 建立唯一 Camera、Lighting、WorldRuntime、DebugCanvas、EventSystem；用窄改动安装器接入 NightSockets，将主光方向固定，配置暖橙黄色白天、深蓝色夜间及午夜可见度，并验证时间、暂停、倍率、预览和重载。
8. 更新旧 Builder 为失败关闭，演进 Validator、测试、文档和证据；保留通用测试与第三方源文件。
9. 运行 Unity 编译、正式场景加载、静态验证、运行时 PlayMode、重开工程、Build Settings、资源引用与 Git 范围审计；生成全景、居民近地视角、六个功能区、五个时间点、夜间局部灯、Runtime UI 以及 Scene View 碰撞/边界/锚点的完整证据集。
10. 人工验收通过后才进入 Apply 后续完成/归档流程；本轮只提交计划，不执行以上场景修改。

## Open Questions

无影响规格、技术路线或任务拆分的开放问题。新场景的具体坐标、朝向、区域范围和最终相机 FOV 属于 Apply 中必须实测并写入证据的数据，不是可在设计阶段虚构的常量。
