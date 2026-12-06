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

Village SHALL 包含地面、村庄道路、中央集市、农场、铁匠铺、酒馆、住宅区、林地和玩家出生点的稳定空间根，并以正式 Low Poly 美术使各功能区域在 Scene 视图与 Game 视图中可辨识。

#### Scenario: Greybox exposes every required zone
- **WHEN** 开发者在 Scene 视图和 Play Mode 中查看正式 Village
- **THEN** 九类必需区域均存在，六个功能区域具有不依赖场景层级名称也能辨认的视觉与空间特征

#### Scenario: Formal village exposes every required area
- **WHEN** 开发者在 Scene 视图和 Play Mode 中查看正式 Village
- **THEN** 地面、道路、中央集市、农场、铁匠铺、酒馆、住宅区、林地和玩家出生点均存在，且六个功能区域具有不依赖场景层级名称也能辨认的视觉与空间特征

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

Village SHALL 包含提供统一、温暖且明亮自然基础光照的方向光，以及固定斜俯视主摄像机，使正式村庄核心区域在进入场景时清晰可见；摄像机不得增加控制或双模式逻辑。

#### Scenario: Scene opens with a usable overview
- **WHEN** 加载 Village 并查看 Game 视图
- **THEN** 场景具有有效方向光、标记为主摄像机的固定斜俯视视图且核心区域可辨识，没有全黑、明显过曝或粉色材质造成的观察障碍

#### Scenario: Camera framing changes only affect acceptance framing
- **WHEN** 为展示六个区域和道路而调整主摄像机位置或旋转
- **THEN** 摄像机保持斜俯视构图与单一固定模式，不引入运行时输入、跟随、切换或控制器脚本

### Requirement: Scene contains no deferred gameplay systems
Village SHALL NOT 实现玩家移动控制器、双模式摄像机、游戏时钟、EventBus、NPC、Utility AI、行为树、NavMesh 或存档系统。

#### Scenario: Foundation scene remains gameplay-neutral
- **WHEN** 检查 Village 场景对象、Prefab 和脚本
- **THEN** 场景仅包含静态美术、基础 Collider、灯光、固定摄像机、普通空间锚点和 Editor 验证所需内容，不存在本 Change 范围外玩法系统的控制器、运行逻辑或导航数据

### Requirement: Scene references survive editor round-trip
Village 及其第三方模型、纹理、Prefab、材质和渲染设置 SHALL 保持有效引用与必要 `.meta` 文件，重新打开工程后不得出现缺失脚本、缺失资源、缺失材质或损坏 GUID。

#### Scenario: Reopen project without scene breakage
- **WHEN** 保存并关闭工程后重新使用同一 Unity 版本打开 Village
- **THEN** 场景、第三方资源、Prefab、材质、纹理、灯光和摄像机引用保持完整，Console 中没有由本 Change 引入的缺失引用或 GUID 冲突错误
