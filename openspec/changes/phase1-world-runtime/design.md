# Design

## Context

- `village-art-integration` 已完成并验收，但 `Assets/_Project/` 仍只有美术、场景、设置与测试目录，不存在运行时 `Scripts/`、`Configs/` 或运行时 Assembly Definition。
- Village 当前只有一个 `Village` 场景根、一个固定 `VillageCamera`、一个位于 `Village/Lighting/Directional Light` 的方向光及 Trilight 环境光；场景 GUID 为 `48d50c9e36743b5478872439d8aacf31`，是唯一 Build Settings 场景。
- 现有 PlayMode 测试把 Village 内任何 `MonoBehaviour` 都视为违规；`VillageLayoutTests` 要求摄像机无控制器；Village Validator 还冻结灯光 Rotation、颜色、强度和环境光值。新增运行时后必须把这些检查演进为 allowlist 与动态昼夜验证。
- 工程使用 Unity `2022.3.62f3c1`、URP `14.0.12`、Input System `1.14.2`、UGUI `1.0.0` 和 TextMeshPro `3.0.7`。编辑器当前启用 Domain Reload，但运行时不得依赖它清理实例状态。
- 需求与正式规格冲突及范围调整见 `proposal.md`。本设计只覆盖 Proposal 中拟议的 World Time Runtime 与 Runtime Debug UI。

## Goals / Non-Goals

**Goals:**

- 用纯 C# 核心实现可确定性测试的权威世界时间、暂停/恢复、1x/2x/4x 和逐边界事件。
- 用实例所有、主线程同步的强类型 EventBus 建立可预测发布语义与失败可见性。
- 用最小的 Unity 适配层把时间映射到现有 Village 灯光，并提供可观察、可操作的调试 UI。
- 通过明确 allowlist、场景卸载/重载测试与原有 Village 回归测试，证明新增运行时没有破坏冻结美术或引入后续系统。

**Non-Goals:**

- 不建立通用 DI 容器、Service Locator、全局 Manager、跨线程消息队列、事件溯源、序列化框架或持久化基础设施。
- 不实现玩家、摄像机控制、NPC、导航、AI、LLM、认知、经济、委托、天气或最终 HUD。
- 不为未来未知系统创建空接口、空程序集、后台服务或存档数据结构。

## Decisions

### 1. 三个运行时程序集形成单向依赖

拟采用：

| 程序集 | 目录 | 依赖 | 职责 |
|---|---|---|---|
| `Hearthvale.Core` | `Assets/_Project/Scripts/Core/` | 仅 BCL，`noEngineReferences: true` | 时间快照、推进结果、时间事件契约、`WorldClock`、`WorldTimeController`、`TypedEventBus` |
| `Hearthvale.World` | `Assets/_Project/Scripts/World/` | Core、Unity Engine | `WorldTimeConfig`、`WorldBootstrap`、`DayNightCycle`、Unity 错误上报适配 |
| `Hearthvale.Presentation` | `Assets/_Project/Scripts/Presentation/` | Core、World、UGUI、TextMeshPro、Input System | `RuntimeDebugUI` 及其场景内控件绑定 |

依赖方向固定为 `Presentation -> World -> Core`；`World` 不得引用 `Presentation`，`Core` 不得引用 Unity。现有 EditMode/PlayMode 测试程序集直接增加对三个运行时的引用，不重命名或拆分现有测试程序集。

选择三个程序集而非单一程序集，是为了用编译边界强制纯 C# 核心与 UI 隔离；选择三个而非更多，是为了避免当前规模下按类创建空程序集。未来系统只有在出现真实边界需求时才扩展。

### 2. 世界时间使用单一累计时间源与增量边界扫描

`WorldClock` 使用从第 1 日 00:00 起算的 `double` 总游戏秒作为唯一时间状态，并通过 Kahan 补偿累计降低多帧浮点误差。每次有效推进先校验输入，再计算：

```text
gameDeltaSeconds = realDeltaSeconds * gameSecondsPerRealSecond * selectedScale
```

其中 `gameSecondsPerRealSecond` 默认 60。完整分钟索引基于总游戏秒向下取整；推进前保存上一分钟索引，推进后只扫描新跨过的分钟。不得每帧单独取整后丢弃余量。

每个跨过分钟生成一个有确定时间值的边界；小时与日期字段直接从该边界时间计算。单次推进跨多个边界时按分钟循环，不合并事件。对边界使用很小的浮点比较容差，测试同时覆盖正常帧、长帧、高倍率和同总量不同分帧；spec 的“相同时分与事件”按批准的容差验证，不承诺不同浮点输入在亚毫秒层完全逐位相等。

替代方案是每条帧按整数分钟累加或只保存 `DateTime`：前者会丢失余量，后者引入日历语义且不利于游戏日期扩展，因此不采用。

### 3. `WorldClock` 与 `WorldTimeController` 分离状态和事件编排

- `WorldClock` 为纯 C# 时间状态机，只负责初始化、推进、暂停判定和返回本次跨越的边界。它不拥有 EventBus，也不读取 Unity 时间。
- `WorldTimeController` 为纯 C# 门面，拥有 `WorldClock` 和 EventBus 引用，提供只读 snapshot、`Advance(realSeconds)`、`SetPaused(...)` 与 `SetTimeScale(...)`。
- `WorldTimeController` 将边界转换为 `GameMinuteChanged`、`GameHourChanged`、`GameDayChanged`，并在状态真正改变时发布 `SimulationPauseChanged` 或 `TimeScaleChanged`。
- `Advance` 在暂停时直接返回且不消费传入的 real delta；恢复后只由后续调用推进。
- 非有限或负 real delta、非法 scale 采用“先校验、后变更”：抛出明确参数异常或返回失败结果前，clock 和事件均不改变。相同 pause/scale 请求幂等且不重复发布。

时间快照为只读值类型，至少包含 `Day`、`Hour`、`Minute`、`Second`、`FractionalSecond`、`TotalGameSeconds`、`IsPaused` 与 `TimeScale`。只暴露未来恢复所需信息，不创建 serializer、DTO 文件或存档接口。

### 4. 时间事件使用结构化值类型

事件契约放在 `Hearthvale.Core`：

- `GameMinuteChanged(WorldTimeSnapshot Time)`
- `GameHourChanged(WorldTimeSnapshot Time)`
- `GameDayChanged(WorldTimeSnapshot Time)`
- `TimeScaleChanged(int PreviousScale, int CurrentScale, WorldTimeSnapshot Time)`
- `SimulationPauseChanged(bool WasPaused, bool IsPaused, WorldTimeSnapshot Time)`

不同时在 payload 中复制可变 clock 引用。订阅者只能读取发布时状态，不能通过事件对象修改权威时间。每个跨越分钟的顺序为 minute，命中整点时追加 hour，命中午夜时再追加 day。

### 5. `TypedEventBus` 采用实例级同步快照分发

公开 API 保持最小：

```csharp
IDisposable Subscribe<TEvent>(Action<TEvent> handler);
void Publish<TEvent>(TEvent eventData);
```

实现语义：

- 构造时记录 owner managed thread；`Subscribe`、`Publish` 和取消订阅均要求在同一线程执行。
- 同一事件类型的完全相同 delegate 重复订阅时抛出明确错误，原订阅保留。
- 每次发布复制当前订阅快照。发布期间新增订阅从下一次发布生效；发布期间取消的句柄立即失活，但当前快照仍按既定顺序完成。
- 重入发布同步执行，形成 depth-first 顺序。
- 单监听器异常被捕获，继续运行当前快照其余监听器，并交给注入的 `IEventErrorReporter`。若 reporter 自身失败，在所有监听器完成分发后抛出包含原始错误与上报错误的聚合异常，避免静默吞噬。
- `Dispose` 清空并失活所有订阅。`IDisposable` 句柄重复 Dispose 安全。
- 不提供静态 `Instance`、字符串主题、异步队列或自动线程调度。

选择同步 snapshot 语义而非锁/队列，是因为当前所有事件来自 Unity 主线程且规模有限；每帧不通过 EventBus 发布视觉时间，正常 1x 最多约每秒 1 个分钟事件。少许快照分配比不可预测的跨线程投递更易测试和排查。

### 6. Unity 生命周期由场景实例拥有

场景新增单个 `Village/WorldRuntime` 子树，计划包含：

```text
Village/WorldRuntime
  WorldBootstrap          # WorldBootstrap
  DayNightCycle           # DayNightCycle
  EventSystem             # InputSystemUIInputModule
  DebugCanvas             # Canvas / CanvasScaler / GraphicRaycaster / RuntimeDebugUI
```

- `WorldBootstrap` 在 `Awake` 校验 `WorldTimeConfig`、方向光、环境设置和 `DayNightCycle` 引用；成功后创建唯一 EventBus、`WorldTimeController` 和 DayNight 驱动，并暴露只读 snapshot 及控制命令。
- `Update` 使用 `Time.unscaledDeltaTime` 调用 controller；不读取或修改 `Time.timeScale`。
- `DayNightCycle` 只在帧级表现更新中读取 controller snapshot，不累计自己的游戏时间。
- `RuntimeDebugUI` 是叶子层，通过序列化引用绑定 `WorldBootstrap` 与 `DayNightCycle`，在启用时订阅时间/状态事件，在禁用时释放句柄。World 不需要知道 UI 类型。
- `OnDisable`/`OnDestroy` 幂等释放 EventBus、订阅和 controller，并恢复启动时捕获的灯光变换、颜色、强度及 `RenderSettings` 值，避免 additive unload/reload 或停止 Play Mode 后残留运行时外观。
- 初始化失败时输出包含对象路径和字段名的诊断，禁用推进并清理已经创建的订阅；不保留半激活运行时。
- 实例字段不依赖静态缓存，防止重复时钟、重复 UI 和上一场景事件进入新场景。

### 7. `WorldTimeConfig` 以可验证的 ScriptableObject 表达可调参数

配置资产位于 `Assets/_Project/Configs/WorldTime/`，主要字段包括：

- 初始 `day`、`hour`、`minute`；
- `gameSecondsPerRealSecond`，默认 60；
- 支持 scale 固定为 1/2/4，允许出现顺序固定；
- 太阳 pitch/yaw 的连续 24 小时曲线，首尾值一致；
- 太阳颜色 Gradient、强度 AnimationCurve；
- Trilight 的 sky/equator/ground Gradient 与环境光强度 AnimationCurve；
- 夜间最低环境可见度、阴影软度等必要参数。

Ramp/curve 以归一化 `0..1` 日进度采样。校验要求初始日期与时分有效、基础流速为正有限值、曲线/Gradient 非空且可采样、所有循环端点连续、方向光引用有效。配置失败不回退到硬编码替代值。默认值在 Apply 中结合实际 Village 画面调校；设计目标为 00:00 深夜、06:00 清晨、12:00 正午、18:00 黄昏，08:00 延续现有温暖明亮观感，夜间不黑屏。

### 8. 昼夜表现复用单一方向光与 Trilight

`DayNightCycle` 直接设置 `Village/Lighting/Directional Light` 的 local rotation、color 和 intensity，并更新 `RenderSettings.ambientSkyColor`、`ambientEquatorColor`、`ambientGroundColor` 与必要的 ambient intensity。`RenderSettings.sun` 始终指向该唯一方向光，fog 保持关闭，reflection intensity 保持原基线。

方向使用连续 24 小时旋转并在归一化 `0` 与 `1` 得到等价朝向；颜色和强度使用循环端点一致的 Gradient/Curve。不会新增第二盏灯、后处理体积、实时 GI、天气、粒子或额外渲染包。调试视觉预览通过无状态采样函数生成同一光照状态，不写入 clock、不修改 pause/scale、不发布时间事件；退出预览后立即按当前权威 snapshot 重算。

### 9. Runtime Debug UI 采用最小 UGUI + TMP 组合

`RuntimeDebugUI` 只提供 Proposal 批准的功能：

- 单行状态 `Day N | HH:mm | Nx`；
- Pause/Resume；
- 1x、2x、4x；
- Preview 00/06/12/18 与 Exit Preview；
- 明确 `PREVIEW` 状态，避免把预览误认为权威时间。

文本只在 minute/scale/pause/preview 状态改变时更新，不每帧拼字符串。暂停与预览按钮使用现有 Input System 的 `InputSystemUIInputModule` 处理。界面为英文，不引入中文 TMP 字体或外部大型字体。

当前工程尚无 TMP Settings/Font Asset。Apply 只有在确认缺失时，才使用 TextMeshPro `3.0.7` 官方包自带的 `TMP Essential Resources` 导入最小 Settings 与 LiberationSans SDF 字体/材质资源；不导入 Examples & Extras，不新增外部 TTF/OTF，不引入新依赖。新增资源必须保留 Unity 生成的 `.meta`。

### 10. 场景与验证器采用精确 allowlist

场景修改优先通过有限的 Unity Editor 工具或 Inspector 保存完成，不手工拼接 Unity YAML。只允许增加 `Village/WorldRuntime` 子树及指向配置、现有灯光和 UI 控件的序列化引用；建筑、Prefab 实例、材质、道路、锚点、SafetyBoundary、摄像机局部变换和场景 GUID 均保持不变。

旧约束演进方式：

- PlayMode 测试不再要求 Village 内 `MonoBehaviour` 为空，而是要求所有自定义运行时代码位于 `Village/WorldRuntime` 且类型属于 `WorldBootstrap`、`DayNightCycle`、`RuntimeDebugUI` allowlist；标准 UGUI/TMP/EventSystem 组件仅允许位于 DebugCanvas/EventSystem 子树。
- 摄像机测试继续要求唯一主摄像机、FOV 45、固定斜俯视和零控制器脚本。
- 灯光静态 Validator 继续检查唯一方向光、`RenderSettings.sun` 绑定、Soft Shadows、Trilight 与 fog 关闭，但不再要求在运行时可变的颜色、强度、旋转值始终等于 EditMode 基线；基线只用于无运行时驱动时的场景完整性，PlayMode 单独验证配置采样结果。
- Validator 继续拒绝玩家组件、双模式摄像机、NPC、Animator、非批准 Rigidbody、NavMesh 数据、持久化组件和其他未来系统；不把 allowlist 扩为“任意 Hearthvale 类型”或“任意 MonoBehaviour”。
- 现有地图尺寸、道路、碰撞、锚点、第三方资产、Prefab、材质、URP、场景加载和 Build Settings 检查保持有效。

### 11. 测试策略

- `Hearthvale.Core` EditMode：初始时间、暂停/恢复、scale、非法输入、跨分钟/小时/午夜/多日、高倍率/长帧、不同分帧总量、事件顺序与次数、snapshot 一致性。
- EventBus EditMode：类型路由、重复订阅、订阅/取消 snapshot 语义、重入顺序、监听器异常、reporter 失败、后台线程拒绝、Dispose 幂等与清理。
- `Hearthvale.World` EditMode：配置校验、昼夜采样在 00/06/12/18 的差异、0/1 端点连续性、08:00 基线、暂停不采样推进、缺失引用失败。
- PlayMode：Village 加载后唯一 runtime 初始化、真实时间推进、pause/resume、scale、UI 状态、预览不改变时钟、灯光随权威 snapshot 更新、additive unload/reload 后无重复实例或残留订阅。
- 既有 Village 测试与 Validator 更新后全部运行；人工在 Unity Game View 检查 08:00 初始画面、1x/2x/4x、暂停、四个预览时刻、午夜过渡与 Console。截图和实测结果在 Apply 中记录，不用文档预期值冒充结果。

## Risks / Trade-offs

- [不同帧划分的浮点累计可能在边界附近产生亚毫秒差异] → 使用单一总秒源、Kahan 补偿、明确容差与“不提前每帧取整”的测试；不承诺无业务意义的位级浮点一致。
- [EventBus 每次发布复制订阅数组会产生少量分配] → 时间事件频率低且每帧视觉更新绕过 EventBus；先保证语义可预测，性能数据在 Apply 实测，不提前引入池化复杂度。
- [长时间帧跨越大量边界会同步发布大量事件] → 严格逐边界发布以不丢业务事件；测试长帧和高倍率，若未来确有性能问题再以独立 Change 设计批量/预算策略。
- [监听器异常或错误报告器异常可能掩盖后续错误] → 每个监听器独立捕获，报告器失败在分发结束后以聚合异常显式抛出。
- [动态灯光会违反旧 Validator 的固定数值] → 用类型/层级 allowlist 和 PlayMode 行为测试精确演进，不删除唯一灯光、摄像机或环境完整性约束。
- [RenderSettings 与灯光在 additive scene 切换中可能残留] → 启动捕获基线，在正常 shutdown/卸载恢复，并用重载测试验证。
- [TMP 首次导入可能提示 Essential Resources 或增加非自研文件] → 使用官方 `3.0.7` 包最小 Essential Resources，禁止外部字体与 Examples，并在 Apply 记录实际导入文件和体积。
- [TMP/UGUI/EventSystem 组件扩大 MonoBehaviour 数量] → allowlist 按 runtime 类型与标准 UI 子树双层限定；其他位置仍必须无自定义脚本。
- [ROADMAP 仍列出玩家移动与双模式摄像机] → Proposal 已显式标注范围冲突；只有人工批准后才能 Apply，且在后续治理更新前不把二者写成已完成。

## Migration Plan

1. 人工批准 Proposal、Specs 与本设计，并确认缩小 ROADMAP 中的当前 Change 范围；未确认时停止。
2. 记录 Apply 前 Git 状态、Village GUID/Build Settings、场景结构和灯光/环境基线；不得手工重写 Unity YAML。
3. 新增三个运行时程序集及纯 C# 测试，先完成 WorldClock、WorldTimeController 与 TypedEventBus。
4. 增加 WorldTimeConfig、WorldBootstrap、DayNightCycle 与 Unity 错误适配，先以无场景测试验证配置和采样。
5. 仅在 Village 增加 `Village/WorldRuntime` 子树、串行化引用及最小 TMP/UGUI 资源；不触碰冻结美术与 Prefab。
6. 更新 Village Validator、既有 EditMode/PlayMode 测试，并增加场景重载和 UI/昼夜集成测试。
7. 执行 Unity 编译、EditMode、PlayMode、Validator、重复加载与 Git 状态检查；在 Game View 完成人工验收并记录实际截图/证据。
8. 若失败，恢复本 Change 新增脚本/配置/UI/场景引用和测试到批准基线；不删除现有美术，不修改历史归档。

## Open Questions

无。影响规格、实现路径或任务拆分的决策已在本设计与 Proposal 中明确；具体光照参数只在 Apply 中通过实际画面调整，不改变行为契约。