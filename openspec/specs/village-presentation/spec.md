# village-presentation Specification

## Purpose

规定 Hearthvale 村庄正式基础美术应提供的区域辨识度、可复用空间结构、URP 资源完整性和可重复验证行为，使玩家、NPC 与后续玩法能够依赖稳定的视觉与空间表现。

## Requirements

### Requirement: Village uses a coherent low-poly presentation

Village SHALL 在保留 80 × 80 米地图与既定区域布局的前提下，使用统一比例的 Low Poly 建筑、植被、家具和道具形成温暖、明亮、自然且具有生活气息的中世纪村庄表现；中央集市 SHALL 保留开放中心，农场 SHALL 保留既有种植空间，林地 SHALL 采用自然疏密变化，且主要功能区域 SHALL 具有与用途相符的辨识特征。

#### Scenario: Oblique overview distinguishes major areas
- **WHEN** 验收者从固定斜俯视视角查看正式 Village
- **THEN** 中央集市、农场、铁匠铺、酒馆、住宅区、林地与连接道路均具有清晰且互不混淆的视觉特征

#### Scenario: Functional areas keep their intended character
- **WHEN** 检查集市、农场、铁匠铺、酒馆和住宅区
- **THEN** 中央集市沿边缘布置活动设施并保留开放中心，农场保留既有种植地块和田垄表达，各职业场所通过建筑、工具、家具和生活道具体现不同用途

#### Scenario: Woodland avoids artificial uniformity
- **WHEN** 查看林地及地图外围植被
- **THEN** 树木使用不同种类、尺度、朝向和疏密形成自然层次，四边内侧形成连续但非整齐排列的森林缓冲带，弱化方形地面边界；森林仅承担自然视觉边界，不扩张 80 × 80 米地图

#### Scenario: Decorations do not obstruct authored routes
- **WHEN** 检查道路与功能区域边界上的建筑、树木、摊位和道具
- **THEN** 主通行区保持连续可读，模型没有明显悬浮、严重穿插、异常缩放或遮挡入口的情况

### Requirement: Village perimeter prevents leaving the authored map

Village SHALL 在地面可达范围外缘提供独立、不可见的静态安全边界，防止玩家或 NPC 离开 80 × 80 米地图；安全边界 MUST 由四段启用的非 Trigger `BoxCollider` 闭合组成，不得包含 Renderer、Rigidbody、运行时脚本或材质，且不得侵入道路、PlayerSpawn、入口和空间锚点的可用净空。

#### Scenario: Physical boundary closes the map
- **WHEN** 玩家或 NPC 尝试从 Village 地面边缘向外移动
- **THEN** 四段非 Trigger 安全 Collider 连续覆盖地图外缘并在四角重叠闭合，角色不能穿过边界离开可行走地图

#### Scenario: Safety boundary preserves inner circulation space
- **WHEN** 检查安全边界的 Collider 内表面与道路、PlayerSpawn、建筑入口和空间锚点的空间关系
- **THEN** 边界内表面与 Ground Collider 的 80 × 80 米外缘对齐，所有批准通行与交互空间仍位于边界内部且净空不变，墙体无需可见 Renderer 也不使用运行时阻塞器

### Requirement: Building and interaction prefabs separate visual, collision, and anchors

每个建筑或主要交互场所 Prefab SHALL 在根对象下提供名称稳定的 `Visual`、`Collision` 与 `Anchors` 子结构；`Anchors` 下的入口、工作或交互锚点 MUST 为普通 `Transform`，不得承载运行时业务系统。

#### Scenario: Prefab exposes the required structural contract
- **WHEN** 检查任一村庄建筑或主要交互 Prefab
- **THEN** 根对象下存在 `Visual`、`Collision` 和 `Anchors`，模型 Renderer 位于 `Visual`，碰撞体位于 `Collision`，且每个锚点是仅供空间定位的普通 `Transform`

#### Scenario: A building without applicable work anchor remains valid
- **WHEN** 某建筑不需要工作或交互锚点
- **THEN** 其 `Anchors` 至少包含指向可行走入口的 `Entrance`，且不创建无用途的空业务组件或交互框架

### Requirement: Prefab collision and anchors are spatially valid

建筑和主要交互场所的碰撞 SHALL 使用适用于静态布局的基础 Collider 组合；入口、工作和交互锚点 SHALL 贴地或位于可站立面、朝向合理，并保留至少 1 米站立半径与 2 米净空。验证时 MUST 分别检查模型 Visual Bounds 与实际 Collider 占用，不得以 Visual 聚合 Bounds 代替道路通行判断。

#### Scenario: Entrance anchors are reachable
- **WHEN** 检查每个建筑 Prefab 实例的 `Entrance` 与其周边地面
- **THEN** 锚点位于可行走侧并朝向或直接连接通行区域，没有落入墙体、树木、道具或其他碰撞体内部

#### Scenario: Anchors provide usable stand space
- **WHEN** 检查 Entrance、Work 和 Interaction 锚点
- **THEN** 每个锚点的高度与承载地面匹配，朝向对应通行方向或交互目标，并具有至少 1 米站立半径和 2 米净空；没有实际用途的锚点不被创建

#### Scenario: Small decorative geometry does not create traversal blockers
- **WHEN** 检查草、花、小石块等装饰实例
- **THEN** 这些装饰不添加会阻碍玩家 CharacterController 或未来 NPC 通行的碰撞体

#### Scenario: Visual range and physical clearance are measured separately
- **WHEN** 检查树冠、建筑装饰和高处模型与道路或入口的空间关系
- **THEN** 验证分别报告 Visual Bounds 与实际 Collider 占地；树冠等高处视觉范围不得被误当作地面碰撞，实际 Collider 也不得侵占批准的道路净宽或建筑净距

### Requirement: Village renderers use complete URP-compatible resources

正式场景中所有可见 Renderer SHALL 引用非空、URP 兼容的材质与完整纹理，不得出现粉色材质、缺失纹理或依赖 Built-in Shader 的资产。

#### Scenario: Formal scene renders without missing materials
- **WHEN** 使用工程现有 URP `14.0.12` 进入 Village Play Mode
- **THEN** 场景内第三方模型和自研 Prefab 均正常着色，可见 Renderer 没有粉色材质、缺失纹理、无效 Shader 或阻断性渲染错误

#### Scenario: Repeated meshes reuse approved materials
- **WHEN** 检查树、岩石、建筑和道具的材质引用
- **THEN** 复用模型共享批准的 URP 材质，材质槽与导入前计划映射一致，并记录实际材质和纹理数量

### Requirement: Village art build tooling is idempotent and ownership bounded

`Tools/Hearthvale/Build Art Village` SHALL 仅通过 Unity Editor API 执行导入设置、材质适配、Prefab 创建和场景摆放；重复执行不得复制工具拥有的对象、覆盖手工修改或删除非工具对象。

#### Scenario: Second build run creates no duplicates
- **WHEN** 在同一场景与相同生成内容上连续执行两次 `Tools/Hearthvale/Build Art Village`
- **THEN** 工具拥有的 Prefab 实例和场景对象数量保持稳定，已有手工对象与手工调整不被删除或静默覆盖，并明确报告跳过、更新或冲突情况

#### Scenario: Tool encounters an ownership conflict
- **WHEN** 待生成位置存在无工具所有权标记的手工对象或资源
- **THEN** 工具停止覆盖该对象并报告冲突，不删除场景对象、不拼接 Unity YAML，等待人工处理

### Requirement: Village validation reports measured results

`Tools/Hearthvale/Validate Village` SHALL 验证场景加载、区域、道路净宽、建筑净距、出生点、材质、纹理、Prefab 契约与空间锚点，并报告实际测量的对象、Renderer、材质、纹理和三角形数据。道路、净距和站立空间 MUST 依据实际 Collider 占用测量；Visual Bounds MUST 单独用于悬浮、穿插和入口遮挡检查。

#### Scenario: Validation passes with executable evidence
- **WHEN** Apply 运行 Village 验证
- **THEN** 报告列出实际检查项、通过结果和测量计数，包括实际 Collider 道路净宽、Visual Bounds 检查、锚点站立空间和树冠视觉/树干碰撞区分，并能为失败项指出对象或资源路径

#### Scenario: Validation finds an invalid scene condition
- **WHEN** 发现粉色材质、缺失引用、道路阻塞、悬浮模型、锚点不可达或 Prefab 契约缺失
- **THEN** 验证失败并报告具体对象与原因，不以警告吞掉错误或使用硬编码结果声明通过

### Requirement: Formal village acceptance includes actual visual evidence

Apply SHALL 从实际 Unity Scene View 或 Game View 生成村庄全景和主要区域截图，并在证据文档中标明“实际截图，非概念参考图”。

#### Scenario: Required screenshots are present
- **WHEN** 审核 `docs/evidence/phase1-village-art-integration/`
- **THEN** 至少存在全景、集市、农场、铁匠铺、酒馆、住宅区和林地/道路七张真实截图，文件名与区域用途可对应

#### Scenario: Screenshot provenance cannot be established
- **WHEN** 截图来自概念图、外部参考、未实现的场景或其他非本工程画面
- **THEN** 该图片不得作为验收证据，验收保持未通过并说明需要重新在 Unity 中截取
