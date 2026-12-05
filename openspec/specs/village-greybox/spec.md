# village-greybox Specification

## Purpose

定义可供后续玩家移动、摄像机、NPC 与寻路功能复用的 Village 灰盒场景，使村庄区域、空间组织、基础观感和入口验证在首个工程奠基 Change 中稳定成立。

## Requirements

### Requirement: Village is the primary development scene
工程 SHALL 在 `Assets/_Project/Scenes/Village.unity` 提供 Village 场景，并将它配置为构建场景列表中的首个可加载场景。

#### Scenario: Village enters and exits Play Mode
- **WHEN** 开发者从 Unity Editor 打开 Village 并进入再退出 Play Mode
- **THEN** 场景正常加载和卸载，没有阻断性 Console 错误、缺失场景或未保存资源提示

### Requirement: Required village zones are present
Village SHALL 包含地面、村庄道路、中央集市、农场、铁匠铺、酒馆、住宅区、林地和玩家出生点。

#### Scenario: Greybox exposes every required zone
- **WHEN** 开发者在 Scene 视图和 Play Mode 中查看 Village
- **THEN** 九类必需区域均存在且能在场景层级或空间布局中被清楚识别

### Requirement: Layout preserves traversal clearance
Village 的主通路 SHALL 保持至少 3 米净宽，建筑与大型障碍边界之间 SHALL 保持至少 2 米净距，并连接各主要区域入口。

#### Scenario: Core routes remain walkable
- **WHEN** 检查村庄地面、道路和建筑占地
- **THEN** 主要道路连续连接出生点、集市、农场、铁匠铺、酒馆和住宅区，且测量净宽满足规定值，没有建筑重叠或封闭主通路

### Requirement: Player spawn is a valid walkable anchor
Village SHALL 提供一个明确命名的玩家出生点，其位置位于可行走地面上且不与建筑、树木或道路障碍重叠。

#### Scenario: Spawn point is ready for future player control
- **WHEN** 检查出生点位置及其周边碰撞体
- **THEN** 出生点位于地面之上、处于开放通行区域，并可直接作为后续玩家控制器实例化位置

### Requirement: Greybox materials are URP compatible
Village SHALL 使用简单、非空的 URP 兼容材质区分地面、道路、集市、农场、铁匠铺、酒馆、住宅和林地，不得依赖外部美术资产。

#### Scenario: Village renders without pink materials
- **WHEN** 使用已启用的 URP 进入 Village Play Mode
- **THEN** 必需区域的可见渲染器均引用有效材质和受支持 Shader，没有粉色缺失材质表现，且不同区域具有可辨识的色彩区分

### Requirement: Temporary lighting and camera frame the village
Village SHALL 包含基础方向光和临时斜俯视摄像机，使核心村庄区域在进入场景时可见，不要求正式美术灯光或摄像机控制逻辑。

#### Scenario: Scene opens with a usable overview
- **WHEN** 加载 Village 并查看 Game 视图
- **THEN** 场景具有基础光照和标记为主摄像机的斜俯视视图，核心区域可辨识且没有全黑或明显曝光异常

### Requirement: Scene contains no deferred gameplay systems
Village SHALL NOT 实现玩家移动控制器、双模式摄像机、游戏时钟、EventBus、NPC、Utility AI、行为树、NavMesh 或存档系统。

#### Scenario: Foundation scene remains gameplay-neutral
- **WHEN** 检查 Village 场景对象、脚本和资源
- **THEN** 不存在本 Change 范围外玩法系统的控制器、运行逻辑或导航数据，仅包含灰盒场景所需的静态对象、灯光、摄像机和锚点

### Requirement: Scene references survive editor round-trip
Village 及其材质和渲染设置 SHALL 保持有效引用与必要 `.meta` 文件，重新打开工程后不得出现缺失脚本、缺失材质或损坏 GUID。

#### Scenario: Reopen project without scene breakage
- **WHEN** 保存并关闭工程后重新使用同一 Unity 版本打开 Village
- **THEN** 场景、材质、灯光和摄像机引用保持完整，Console 中没有由本 Change 引入的缺失引用错误