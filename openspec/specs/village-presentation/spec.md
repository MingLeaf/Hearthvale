# village-presentation Specification

## Purpose

规定 Hearthvale 村庄正式基础美术应提供的区域辨识度、可复用空间结构、URP 资源完整性和可重复验证行为，使玩家、NPC 与后续玩法能够依赖稳定的视觉与空间表现。

## Requirements

### Requirement: Village uses a coherent low-poly presentation

Village SHALL 保留作者已验收的 Low Poly Fantasy Village 整体布局、比例与视觉关系，并通过现有广场、建筑群、庭院、绿地、桥梁、林带和道路形成集市、农场、铁匠铺、酒馆、住宅区与林地的辨识度。方案 MUST NOT 强制旧地图尺寸、道路形态、建筑坐标或对象数量。

#### Scenario: Oblique overview distinguishes major areas

- **WHEN** 验收者从固定斜俯视视角查看正式 Village
- **THEN** 集市、农场映射、铁匠映射、酒馆、住宅区、林地与连接道路均具有清晰且互不混淆的视觉特征

#### Scenario: Functional areas keep their intended character

- **WHEN** 检查集市、农场、铁匠铺、酒馆和住宅区
- **THEN** 集市使用开放广场和现有活动设施，农场与铁匠铺通过既有房屋、庭院、工具或相邻场地表达用途，酒馆与住宅通过现有建筑、长椅和生活道具表达用途，不依赖新造大型美术

#### Scenario: Woodland avoids artificial uniformity

- **WHEN** 查看林地及地图外围植被
- **THEN** 保留作者原有的树种、尺度、朝向、疏密与地形层次，形成自然视觉边界，不重建旧地图四边森林缓冲区

#### Scenario: Decorations do not obstruct authored routes

- **WHEN** 检查道路与功能区域边界上的建筑、树木、摊位和道具
- **THEN** 作者布局仍保持连续可读，模型没有由迁移引入的悬浮、严重穿插、异常缩放或入口遮挡

### Requirement: Village perimeter prevents leaving the authored map

Village SHALL 在新场景实际可达范围外缘提供独立、不可见的静态安全边界，防止玩家或 NPC 离开可行走区域；边界 MUST 使用启用的非 Trigger Collider 连续闭合，不得包含 Renderer、Rigidbody、运行时脚本或依赖旧 `80 × 80 m` 地面，且不得侵入道路、PlayerSpawn、入口和空间锚点净空。

#### Scenario: Physical boundary closes the map

- **WHEN** 玩家或 NPC 尝试从新场景地面、桥或开放林缘向外移动
- **THEN** 分段静态 Collider 在可达外缘连续覆盖并重叠闭合，角色不能穿过边界进入不可恢复的空洞、地图外或悬崖区域

#### Scenario: Safety boundary preserves inner circulation space

- **WHEN** 检查安全边界内表面与道路、PlayerSpawn、桥梁、建筑入口和空间锚点的关系
- **THEN** 边界依据新地图实际范围布置，所有批准通行与交互空间位于边界内部，净空与静态碰撞验证结果一致

#### Scenario: Boundary remains a static authored contract

- **WHEN** 检查安全边界对象的组件与层级
- **THEN** 每段边界只有启用的非 Trigger Collider 和必要 Transform，不包含视觉 Renderer、Rigidbody、摄像机遮挡或运行时动态阻塞器，并可明确归属正式集成工具

### Requirement: Building and interaction prefabs separate visual, collision, and anchors

作者源 Prefab 与完整场景 FBX 不被强制改写内部结构；正式场景中承担建筑或交互契约的每个集成包装对象 SHALL 提供名称稳定的 `Visual`、`Collision` 与 `Anchors` 子结构或等价稳定路径。`Anchors` 下的入口、工作或交互锚点 MUST 为普通 `Transform`，不得承载运行时业务系统。

#### Scenario: Prefab exposes the required structural contract

- **WHEN** 检查任一承担正式建筑或交互契约的 Prefab 或场景包装对象
- **THEN** 其稳定路径能够分别定位作者视觉实例、项目所有的 Collision 代理与 Anchors 集合，锚点为普通 `Transform`，且不会为满足结构契约而改写第三方源 Prefab、FBX 或 `.meta`

#### Scenario: Formal integration wrapper exposes the required contract

- **WHEN** 检查正式场景中任一建筑或主要交互包装
- **THEN** 可定位作者视觉实例、受控碰撞代理和锚点集合；模型 Renderer 不需要从第三方源 Prefab 中拆出，但正式包装不把 Renderer 放入 `Collision` 或 `Anchors`

#### Scenario: A building without applicable work anchor remains valid

- **WHEN** 某建筑映射不需要工作或道具交互锚点
- **THEN** 其包装至少提供可达入口语义，不创建无用途的空业务组件或交互框架

#### Scenario: Third-party source structure stays untouched

- **WHEN** 审核源 FBX、Demo Prefab 与正式场景包装
- **THEN** 作者资源的层级、GUID 与 `.meta` 没有被为了满足正式 `Visual/Collision/Anchors` 契约而改写，正式契约由自研集成层承担

### Requirement: Prefab collision and anchors are spatially valid

正式建筑、地形和主要交互场所 SHALL 使用适用于静态布局的受控 Collider 代理；入口、工作和交互锚点 SHALL 贴地或位于可站立面、朝向合理。净空要求统一为：所有锚点类型 MUST 至少具有 `1 m` 站立半径（物理必需，不含承载地面与 Player/Npcs 子树）。

- `Entrance` / `InteractionPoint` / `WorkPoint` 均不额外强制 `2 m` 障碍净空；门口、长椅和靠墙岗位的 `1 m` 站立半径已保证角色不穿模（角色 CC 半径 0.32 m + 走路摆动余量）。
- 建筑/大型障碍之间的 `2 m` 间距要求继续按既有村落布局规则检查，不从锚点净空规则推导。

验证 MUST 分别检查视觉 Bounds 与实际 Collider 占用。

#### Scenario: Entrance anchors are reachable

- **WHEN** 检查每个入口锚点与其周边地面、道路和桥
- **THEN** 锚点位于可行走侧并朝向或直接连接通行区域，没有落入墙体、树木、道具、水域或其他碰撞体内部

#### Scenario: Anchors provide usable stand space

- **WHEN** 检查 Entrance、Work 和 Interaction 锚点
- **THEN** 每个锚点高度与承载地面匹配，朝向对应通行方向或交互目标，并具有至少 `1 m` 站立半径；所有锚点类型均不要求 `2 m` 障碍净空；没有实际用途的锚点不被创建

#### Scenario: Entrance anchors adjacent to buildings are accepted

- **WHEN** 一个 `Entrance` 锚点位于建筑正门旁且靠近建筑 Collider
- **THEN** 只要该锚点满足 `1 m` 站立净空（无 1m 胶囊交叠），净空检查通过

#### Scenario: InteractionPoint anchors adjacent to furniture are accepted

- **WHEN** 一个 `InteractionPoint` 锚点位于长椅、桌子等道具旁且 2 m 范围内存在道具 Collider
- **THEN** 只要该锚点满足 `1 m` 站立净空，净空检查通过

#### Scenario: WorkPoint anchors adjacent to their assigned building are accepted

- **WHEN** 一个 `WorkPoint` 锚点位于其工作建筑或岗位旁且靠近该建筑 Collider
- **THEN** 只要该锚点满足 `1 m` 站立净空、合法承载面和 NavMesh 可达性，净空检查通过

#### Scenario: Small decorative geometry does not create traversal blockers

- **WHEN** 检查草、花、小石块等作者装饰实例
- **THEN** 正式碰撞代理排除或替换会阻碍 CharacterController 与未来 NPC 通行的小型 MeshCollider，不因整场景 FBX 碰撞设置而自动阻断

#### Scenario: Visual range and physical clearance are measured separately

- **WHEN** 检查树冠、建筑装饰和高处模型与道路或入口的关系
- **THEN** 验证分别报告 Visual Bounds 与实际 Collider 占地；树冠等高处视觉范围不得被误当作地面碰撞，实际 Collider 也不得侵占批准净空

### Requirement: Village renderers use complete URP-compatible resources

正式场景中所有可见 Renderer SHALL 引用非空、URP 兼容的材质与完整纹理，不得出现粉色材质、缺失纹理或依赖 Built-in Shader 的资产。

#### Scenario: Formal scene renders without missing materials
- **WHEN** 使用工程现有 URP `14.0.12` 进入 Village Play Mode
- **THEN** 场景内第三方模型和自研 Prefab 均正常着色，可见 Renderer 没有粉色材质、缺失纹理、无效 Shader 或阻断性渲染错误

#### Scenario: Repeated meshes reuse approved materials
- **WHEN** 检查树、岩石、建筑和道具的材质引用
- **THEN** 复用模型共享批准的 URP 材质，材质槽与导入前计划映射一致，并记录实际材质和纹理数量

### Requirement: Village art build tooling is idempotent and ownership bounded

旧 `Tools/Hearthvale/Build Art Village` MUST NOT 再生成、清空或覆盖正式 replacement scene；保留的正式校验或运行时安装入口 SHALL 只通过 Unity Editor API 检查和维护其拥有的集成对象，重复执行不得复制工具对象、覆盖人工调整或修改作者源资源。

#### Scenario: Second build run creates no duplicates

- **WHEN** 在相同正式场景连续执行两次批准的替换场景集成、场景校验或 World Runtime 安装入口
- **THEN** 正式包装、Collider 代理、锚点、灯光、运行时根和 UI 数量保持稳定，已有手工调整不被删除或静默覆盖，并明确报告跳过、更新或冲突情况

#### Scenario: Tool encounters an ownership conflict

- **WHEN** 待更新位置存在无正式集成所有权标记的手工对象或资源
- **THEN** 工具停止覆盖该对象并报告冲突，不删除场景对象、不拼接作者资源 YAML，等待人工处理

#### Scenario: Legacy generator is invoked on replacement scene

- **WHEN** 开发者在替换后的 Village 执行旧 Build Art Village 菜单
- **THEN** 工具在写入前识别 replacement scene 并拒绝执行，正式场景、Prefab、材质、锚点和 GUID 保持不变

### Requirement: Village validation reports measured results

`Tools/Hearthvale/Validate Village` SHALL 验证正式场景加载、功能映射、道路连通、建筑净距、PlayerSpawn、材质、纹理、集成包装、17 个锚点、代理碰撞、安全边界、唯一 Camera/Bootstrap/EventSystem 与单场景策略，并报告实际测量的对象、Renderer、材质、纹理和 Collider 数据。

#### Scenario: Validation passes with executable evidence

- **WHEN** Apply 运行 Village 验证
- **THEN** 报告列出实际检查项、通过结果和测量计数，包括功能区域路径、道路净宽、Visual Bounds 检查、Collider 代理、锚点站立空间、边界闭合和运行时唯一性，并能为失败项指出对象或资源路径

#### Scenario: Validation finds an invalid scene condition

- **WHEN** 发现粉色材质、缺失引用、断路、悬浮模型、锚点不可达、包装契约缺失、额外 Camera/Light 或边界未闭合
- **THEN** 验证失败并报告具体对象与原因，不以警告吞掉错误或使用硬编码结果声明通过

#### Scenario: Validation uses stored measured baselines

- **WHEN** 验证结果包含道路净宽、锚点净空、地图边界或资源计数
- **THEN** 基线来自当前正式场景与 Collider 的测量，不在测试或工具中回填旧 `80 × 80 m` 数值、旧对象数量或伪造通过结果

### Requirement: Formal village acceptance includes actual visual evidence

Apply SHALL 从替换后的实际 Unity Scene View 或 Game View 生成完整验收证据，覆盖村庄与功能区、居民近地视角、五个批准时间点、夜间局部灯、Runtime UI 以及碰撞/边界/锚点；证据 MUST 标明“实际截图，非概念参考图”，旧地图或作者 Demo 截图 MUST NOT 作为 replacement Change 的通过证据。

#### Scenario: Required screenshots are present

- **WHEN** 审核 `docs/evidence/phase1-village-scene-replacement/`
- **THEN** 至少存在新场景全景、居民近地临时视角、Market、Farm、Smithy、Tavern、Residences 和 Woodland 的真实截图，文件名与区域用途可对应，且近地截图明确标注为临时取景而非已实现的 Player Controller

#### Scenario: Required lighting screenshots are present

- **WHEN** 审核昼夜视觉证据
- **THEN** 分别存在正式场景 `00:00`、`06:00`、`08:00`、`12:00` 和 `18:00` 的实际截图，并包含夜间篝火与灯笼工作表现；全部时间点主光方向一致，白天呈暖橙黄色，午夜呈深蓝且场景最低限度可读

#### Scenario: Runtime UI screenshots are present

- **WHEN** 审核 World Runtime 交互证据
- **THEN** 存在实际 Game View 中暂停、恢复、`1x/2x/4x` 倍率与 Preview/Exit Preview 的截图或按操作记录关联的截图，能与 PlayMode 结果及 Console 检查对应

#### Scenario: Spatial validation evidence is present

- **WHEN** 审核 Scene View 静态空间证据
- **THEN** 存在可辨认的 Collider 代理、安全边界和全部 17 个空间锚点截图或视图集，并注明它们属于静态空间验证，不代表实际角色移动或 NPC 寻路已通过

#### Scenario: Screenshot provenance cannot be established

- **WHEN** 截图来自作者 Demo、概念图、外部参考、旧 Village 或未在正式场景中实现的画面
- **THEN** 该图片不得作为验收证据，验收保持未通过并说明需要从正式场景重新截取

### Requirement: Third-party models are validated before placement

第三方模型 MUST 在进入 Prefab 或场景前，于 Unity 中对照 `1 m` 单位参考实测尺寸、Bounds、Pivot、落地接触、正面朝向和材质槽；异常模型 MUST 记录排除原因或受控补偿方式，不得仅以任意缩放掩盖导入适配问题。

#### Scenario: Candidate model has measured placement evidence

- **WHEN** 某第三方模型被选为建筑、植被、家具或道具
- **THEN** 适配证据记录源路径、实际 Bounds、尺度、Pivot 或落地偏差、正面朝向、材质槽和采用的补偿，且在 Prefab 或场景中的使用与该记录一致

#### Scenario: Model scale or pivot is unsuitable

- **WHEN** 模型明显小于或大于目标用途，或 Pivot、地面接触和 Bounds 偏移无法通过合理摆放修正
- **THEN** 模型被排除并记录原因；确需使用时只能在 Prefab 或实例层施加有明确范围与复核结果的受控补偿，不得通过任意全局缩放掩盖问题

#### Scenario: Model facing differs from authored direction

- **WHEN** 模型真实正面或入口方向与约定轴向不一致
- **THEN** Prefab 根或摆放朝向按实测结果校正，入口和交互锚点依据实际可达侧布置，并通过场景检查确认没有背向道路或落入实体

### Requirement: URP material channels retain semantic meaning

URP Lit 材质 MUST 仅在导入纹理语义与目标通道一致时建立引用；BaseColor、切线空间法线、ORM 通道和 Alpha Clipping MUST 按 URP Lit 语义映射，不确定或不受支持的纹理不得以文件名相似为依据直接接线。

#### Scenario: Unsupported ORM and normal sources remain unconnected

- **WHEN** Fantasy 资源仅确认 BaseColor 可用，而 ORM、法线打包或 Unreal 法线约定未完成适配验证
- **THEN** 材质仅映射已确认的 BaseColor，未支持通道保持未连接并在材质证据中记录，不将原始 ORM 或 Unreal 法线直接接入 URP Lit

#### Scenario: Foliage transparency uses alpha clipping

- **WHEN** 树叶、草花或松针纹理包含镂空 Alpha
- **THEN** 正式材质启用 URP Lit Alpha Clipping，使用经视觉检查的 Cutoff、正确 Color Space 与适用的 Render Face，且场景中没有因不透明背景或错误双面设置产生的明显花屏

#### Scenario: Material semantic mismatch is detected

- **WHEN** 纹理包含未知通道、错误法线空间或与 URP Lit 槽位不兼容的数据
- **THEN** 该映射被拒绝或先转换为已记录且可复核的语义，不得以无说明的通道接线、缺失纹理或粉色材质完成导入

### Requirement: Night landmark lights use approved visual props

正式 Village SHALL 在前序已批准的 Quaternius CC0 资源范围内使用 `Bonfire_Lit` 与 `Lantern_Wall` Prefab 为两盏夜间局部灯提供可视地标。模型实例 MUST 位于 `Village/Landmarks/Market/Art/HV_Market_Bonfire` 与 `Village/Landmarks/Tavern/Art/HV_Tavern_Lantern`，保持现有四灯集合不变，并禁用装饰模型自身的玩法 Collider。

#### Scenario: Approved source props are instantiated

- **WHEN** 检查正式 Village 的两个夜间地标
- **THEN** 两个稳定路径分别引用 `Assets/_Project/Prefabs/Village/Bonfire_Lit.prefab` 与 `Lantern_Wall.prefab` 的项目自有 Prefab 实例，不加载新的第三方资源包

#### Scenario: Existing lights align with their visual landmarks

- **WHEN** 检查 Bonfire 和 Lantern 的局部灯与视觉模型
- **THEN** `Village/Lighting/NightSockets/Bonfire` 对齐篝火视觉中心，`Village/Lighting/NightSockets/Lantern` 对齐壁灯视觉中心，场景仍只有批准的四盏 Light，不新增光源

#### Scenario: Decorative props do not obstruct gameplay

- **WHEN** 检查两个模型实例的组件与 Collider
- **THEN** 实例层的 Collider 全部禁用，且不含 Light、Camera、Rigidbody、CharacterController 或运行时业务脚本；PlayerSpawn、17 个锚点和原有通行 Collider 不受阻挡

#### Scenario: Prop installation is idempotent

- **WHEN** 在正式场景重复执行替换场景安装与校验入口
- **THEN** 两个 Prefab 实例各保持恰好一个，Prefab 来源、稳定路径、位置和禁用 Collider 状态不变，不复制模型或覆盖无所有权的手工对象
