# Design

## Context

- `phase1-village-art-integration` 已完成人工验收，Village 正式美术已冻结。Village 场景 GUID 为 `48d50c9e36743b5478872439d8aacf31`，是当前唯一 Build Settings 场景。
- 当前 Village 包含唯一固定主摄像机 `Village/Camera/VillageCamera`。最终运行时照明结构恰好四盏灯：主方向光 `Village/Lighting/Directional Light`、常驻低强度补光 `Village/Lighting/NightFill`，以及两盏局部 Point Light `Village/Lighting/NightLights/Bonfire Light` 与 `Village/Lighting/NightLights/Lantern Light`。初始 08:00 主方向光基线为 Euler `(50, 330, 0)`、颜色 `(1, 0.93, 0.82)`、强度 `1.25`、Soft Shadows 强度 `0.72`；NightFill 始终启用、无阴影、类型 Directional、固定强度 `0.3`；两盏局部灯初始为 disabled。Trilight 环境色分别为 sky `(0.56, 0.67, 0.84)`、equator `(0.72, 0.68, 0.58)`、ground `(0.34, 0.31, 0.24)`。任何额外 Light 均拒绝。
- 工程使用 Unity `2022.3.62f3c1`、URP `14.0.12`、Input System `1.14.2`、UGUI `1.0.0`、TextMeshPro `3.0.7` 和 Test Framework `1.1.33`。Input System only 配置不得改变，Enter Play Mode Options 不得为了测试而修改。
- 人工批准将本 Change 范围收缩为 World Runtime；居民移动、玩家角色和观察模式摄像机分别留给后续 `phase1-player-controller` 与 `phase1-camera-system`。本 Change 不创建或实施后两个 Change。
- 正式 Specs 需要精确演进 `village-greybox` 中“场景不得包含游戏时钟与 EventBus”的旧阶段约束，以及灯光/摄像机的静态冻结断言。`village-presentation` 的日间明亮、Low Poly 与固定摄像机要求经检查仍可由初始 08:00 昼夜采样兼容，不新增 Delta；若实施出现实质冲突则停止并报告。
- Apply 前 HEAD 为 `816cb580b03eba700c841f6eda7dcd1050334083`；用户指定基线 `de161bab7b735bb1950d783df726b5684874e7b1` 已确认是其祖先，不回退 Git。

## Goals / Non-Goals

**Goals:**

- 建立唯一权威游戏时间、确定性逐边界事件和实例所有的主线程 EventBus。
- 用最小的 Unity 适配层把权威时间映射到现有 Village 灯光，并提供可操作、可观察、生命周期安全的 Debug UI。
- 用精确 allowlist、原 Builder/Validator 回归、场景重载和实际 Game View 证据证明运行时增量未破坏冻结美术、碰撞、空间锚点、Prefab、道路和固定摄像机。
- 明确所有失败路径、线程边界、生命周期所有者和数值边界，使测试可以验证失败而不是靠静默容错。

**Non-Goals:**

- 不建立通用 DI、Service Locator、全局 Manager、异步消息队列、跨线程中间件、事件溯源、持久化或存档格式。
- 不实现居民移动、玩家角色、摄像机控制、NPC、导航、AI、LLM、认知、经济、委托、天气或正式 HUD。
- 不建设通用多场景框架，不支持 additive 组合同时运行多个 World Runtime。
- 不升级 Unity 或包版本，不修改第三方源码，不导入 Character Pack。

## Decisions

### 1. 三个运行时程序集形成单向依赖

| 程序集 | 目录 | 依赖 | 职责 |
|---|---|---|---|
| `Hearthvale.Core` | `Assets/_Project/Scripts/Core/` | 仅 BCL，`noEngineReferences: true` | 时间快照、边界结果、时间事件、`WorldClock`、`WorldTimeController`、`TypedEventBus` |
| `Hearthvale.World` | `Assets/_Project/Scripts/World/` | Core、Unity Engine | `WorldTimeConfig`、`WorldBootstrap`、`DayNightCycle`、Unity 错误上报适配 |
| `Hearthvale.Presentation` | `Assets/_Project/Scripts/Presentation/` | Core、World、UGUI、TextMeshPro、Input System | `RuntimeDebugUI`、场景运行时 allowlist 契约 |

依赖方向固定为 `Presentation -> World -> Core`。World 不引用 Presentation，Core 不引用 Unity。Editor 与测试程序集可以引用运行时程序集以进行精确类型检查；运行时不反向引用 Editor。

### 2. WorldClock 是唯一权威时间来源

- `WorldClock` 从 Day 1 00:00 起算，以 `double TotalGameSeconds` 为唯一时间状态，初始默认 Day 1 08:00 即 28,800 秒。
- 累计采用 Kahan 补偿。每次有效推进先计算 `gameDeltaSeconds = realDeltaSeconds * gameSecondsPerRealSecond * selectedScale`，再验证乘法结果有限、总时间未超出可表示日期范围；不得按帧截断或丢弃小数余量。
- Day 为 1 基、范围为 `1..1,000,000`。最大总秒数取最后一天结束前的可表示边界；Day、Hour、Minute、Second 均由唯一总秒数派生，不维护第二份时间。单次 `Advance` 的有效游戏时长上限为 7 个游戏日，以限制同步逐分钟事件的数量；超过上限属于极大有限输入，必须在提交状态前拒绝，不得截断。
- `WorldBootstrap` 是正常 Village 场景中唯一允许调用 `Advance(Time.unscaledDeltaTime)` 的所有者。普通业务消费者和 UI 只能读取不可变 `WorldTimeSnapshot` 或通过控制器执行受控的 `SetPaused`、`SetTimeScale` 命令。
- 只有 1x、2x、4x 合法。暂停时真实 delta 不消费、不补算；切换倍率不改变当前时间。负数、NaN、无穷、乘法溢出、无效倍率及超出日期范围必须在状态修改和事件发布前拒绝。

### 3. 边界事件使用各自不可变快照且顺序固定

- 推进前记录最后已处理的完整分钟索引，推进后扫描所有新跨过的分钟。每个分钟边界创建一个不可变 `WorldTimeSnapshot`，其时间值是该边界自身的确定时间，不是整个 `Advance` 的最终时间。
- 共享边界严格按 `Minute -> Hour -> Day` 生成。Day 1 23:58 推进到 Day 2 00:02 必须产生 4 个 Minute、1 个 Hour、1 个 Day，午夜三条事件均携带 Day 2 00:00 快照。
- 边界比较不使用浮动容差。判定规则固定为 `newTotalSeconds >= boundaryStartSeconds`（内部整数总秒边界转换为精确 `double`），是否已发布只由单调递增的“最后处理分钟索引”决定。这样不会因 epsilon 提前发布，也不会对同一分钟重复发布。
- 最终总秒数使用 Kahan 补偿并保留余量。相同总时长的不同分帧必须得到相同离散时间和有序边界序列；最终 `TotalGameSeconds` 只要求批准量级内的数值近似一致，不承诺浮点逐位一致。
- 每次 `Advance` 先把 clock 状态提交一次，再按边界顺序发布事件。因此在任意边界事件回调期间读取 `CurrentSnapshot`，看到的都是本次 `Advance` 完成后的最终状态；事件对象中的 `Snapshot` 则是该边界自身的不可变快照。
- 推进期间设置重入保护。任何监听器回调中调用 `Advance`、`SetPaused`、`SetTimeScale` 或其他时间状态修改命令都会在修改前抛出明确异常。禁止监听器在推进中途暂停、改变倍率或绕过控制器修改状态。

### 4. 世界时间异常策略不允许静默漏发或重复

`WorldTimeController` 在状态提交后，按顺序对每个已生成边界各尝试发布一次。单次 EventBus 发布抛出的异常被收集但不会阻止后续边界继续发布；全部边界处理完后，若存在一个或多个异常，则以聚合异常抛出。已处理过的边界不会因异常回滚或重放，后续 `Advance` 只从最后已处理分钟索引之后继续。

该策略保证：

- EventBus 监听器或错误报告器失败不会让同一 `Advance` 静默遗漏剩余边界。
- 已尝试发布的边界不会自动重复发布。
- `WorldBootstrap.Update` 必须捕获并记录该聚合异常，下一帧仍可继续权威时间；不得吞掉异常或把失败伪报为成功。
- EventBus 进入不可恢复的 disposed 状态时，控制器仍对本次每个边界各尝试一次并聚合失败；普通消费者之后只能看到明确的 disposed 错误。

### 5. TypedEventBus 使用主线程、快照和同步深度优先语义

- EventBus 为实例所有，不使用静态注册表、字符串主题、事件继承扫描或异步队列。创建时记录 owner managed thread；Subscribe、Publish、取消订阅、handle Dispose 和 EventBus Dispose 仅允许 owner thread，其他线程直接抛出可见错误且不修改订阅。
- 发布时复制当前订阅为不可变快照。发布期间新增订阅仅对后续发布生效；发布期间取消订阅不改变当前快照，当前快照中的回调仍可执行，但句柄在 Dispose 后立即失活，后续发布不再包含它。
- 同类型、同一 delegate 重复订阅被拒绝并报告，原订阅保持有效且只调用一次。不同 delegate 保持订阅顺序。
- 同步重入发布采用 depth-first：内层 Publish 立即完成自己的快照后才恢复外层剩余监听器。
- 每个监听器独立捕获异常并继续其余快照监听器，通过 `IEventErrorReporter` 报告事件类型、subscriber 诊断和异常。reporter 自身失败时继续其余监听器和报告尝试，最后以包含原始错误与 reporter 失败的聚合异常抛出。EventBus 不静默吞掉任何错误。
- `Dispose` 后 EventBus 永久失活，重复 Dispose 幂等。发布期间 Dispose EventBus 时，当前已取得的不可变快照仍完整执行，但后续 Publish/Subscribe 明确失败；该语义通过测试固定。订阅句柄重复 Dispose 幂等。
- 不引入事件源、异步中间件或跨线程派发。

### 6. WorldBootstrap 采用单一场景生命周期所有权

- 正常 Village 运行时，`WorldBootstrap` 是唯一时间推进所有者。它拥有 EventBus、WorldTimeController、错误上报适配、DayNightCycle 和 RuntimeDebugUI 的初始化与释放顺序。
- `OnEnable` 从 `WorldTimeConfig` 重新初始化一次完整新会话；`OnDisable` 停止推进、释放 UI 绑定、释放全部订阅与 EventBus，并让 DayNightCycle 恢复其拥有的灯光与 `RenderSettings` 基线。重新 `OnEnable` 从配置重新开始，不声称恢复旧会话或旧 UI。
- 初始化失败必须清理半初始化状态并输出包含对象路径和字段名的诊断；失败实例不得推进时间、伪造 UI 值或留下部分订阅。
- 场景内存在重复 `WorldBootstrap` 时，只有确定性的一个 owner 可初始化并推进，其余实例必须可见拒绝并且不得创建第二套时钟、EventBus、昼夜驱动或 UI。
- 当前只支持单个 Village 场景独立运行、卸载、重新加载和重复进入 Play Mode。若检测到 additive 多场景组合，WorldBootstrap 明确拒绝初始化并输出限制诊断；不实现跨场景协调或通用多场景框架。
- UI 所需的控制器、文本、按钮、昼夜驱动引用全部通过显式初始化注入，不依赖不确定的 `Awake`/`Start` 顺序。所有订阅和句柄由 WorldBootstrap 或明确 owner 持有，并在 shutdown 释放。
- 灯光与 `RenderSettings` 基线只由已成功初始化的 DayNightCycle 所有者恢复。未成功初始化、重复实例或后续场景不得越权恢复全局表现。

### 7. 昼夜表现只采样权威时间并支持隔离预览

- DayNightCycle 驱动 Village 主方向光、Trilight 环境光、fog-off 基线与固定 NightFill，并驱动恰好两盏精确批准的局部 Point Light，不创建额外灯或独立累计器。主光随采样改变；NightFill 始终启用、Directional、无阴影并保持固定强度 `0.3`；局部灯仅随采样调整 enabled 和由保存基线强度乘采样系数得到的实际强度，不改写其批准颜色、range 或阴影设置。
- 视觉采样使用当前权威 snapshot 或 UI 提供的预览时间。方向使用实际 `Quaternion`/方向向量连续计算；23:59 到 00:00 通过旋转夹角和方向连续性检查，不以 Euler 数值相邻作为唯一证据。
- 初始 08:00 必须保留温暖、明亮的可辨识 Village 画面，且两盏局部灯关闭。00:00、06:00、12:00、18:00 分别呈现深夜、清晨、正午和黄昏差异；00:00 保留足够 Trilight 补光，并通过篝火与 tavern 灯笼的暖色 Point Light 使用户能辨认建筑、地形和道路。该补光是最小全局表现，不建设完整烘焙 GI。
- 视觉预览只改变 DayNightCycle 的表现采样。进入或替换预览不得隐式修改暂停、倍率或权威时间，也不得发布正常时间事件。退出预览立即恢复当前权威 snapshot 对应表现。
- UI 在预览时显式显示 `PREVIEW` 标识和预览时刻，同时继续显示独立的权威时间，使审核者能区分两者。

### 8. Debug UI 使用 Input System only 与最小官方 TMP 资源

- RuntimeDebugUI 使用 UGUI 按钮、TextMeshProUGUI 文本与 EventSystem，输入模块固定为 `InputSystemUIInputModule`，不使用旧 Input API 或 `StandaloneInputModule`。
- 控件至少提供 Pause/Resume、1x/2x/4x、00:00/06:00/12:00/18:00 Preview 和 Exit Preview。暂停态仍可操作。
- 文本只在展示的 Day/Minute/Pause/Scale/Preview 状态变化时重写，避免每帧无条件分配和赋值。
- PlayMode 或人工验收必须通过实际 Button 事件/`EventSystem` 交互验证关键按钮，不得仅直接调用业务方法冒充 UI 交互已验证。
- 仅在确有需要时导入官方 TextMeshPro `3.0.7` 的 `TMP Essential Resources.unitypackage`，源文件来自 `Library/PackageCache/com.unity.textmeshpro@3.0.7/Package Resources/`。不导入 Examples & Extras，不添加额外字体。若官方资源使用默认 `Assets/TextMesh Pro/` 目录，则将其记录为有限且不可扩大的资源目录例外，并记录来源、授权、目录、文件、大小和 `.meta`。

### 9. Village 集成使用精确 allowlist，不冻结运行时动态值

- 允许的自定义运行时层级固定为：
  - `Village/WorldRuntime`：`WorldBootstrap`
  - `Village/WorldRuntime/DayNightCycle`：`DayNightCycle`
  - `Village/DebugCanvas`：`RuntimeDebugUI` 与批准的标准 UGUI/TMP 组件
  - `Village/EventSystem`：`EventSystem` 与 `InputSystemUIInputModule`
  - `Village/Lighting/Directional Light`：批准的唯一主方向光
  - `Village/Lighting/NightFill`：唯一批准且固定强度的补光方向光
  - `Village/Lighting/NightLights/Bonfire Light`、`Village/Lighting/NightLights/Lantern Light`：两盏批准的局部 Point Light
- 标准 UGUI/TMP/EventSystem 组件只允许存在于 DebugCanvas 或 EventSystem 子树。批准灯光只允许存在于上述四条准确路径；每盏批准对象恰好一个 Light，主光与 NightFill 类型为 Directional，两盏局部灯类型为 Point。Validator、Builder、EditMode 与 PlayMode 测试使用同一精确类型+路径契约，不允许宽泛 `MonoBehaviour`、任意 Hearthvale 类型或任意 Light 豁免。
- Builder 重复执行不得删除、覆盖、重复创建 WorldRuntime、DebugCanvas、EventSystem、配置资产或运行时引用。若这些对象已存在，Builder 必须保留并验证必要引用；未知新增强制冲突必须中止且无部分修改。
- Validator 继续检查主方向光唯一、`RenderSettings.sun`、Soft Shadows、Trilight、fog 关闭、唯一主摄像机、FOV 45、固定斜俯视和零摄像机控制器；同时检查场景总灯光数为 4、恰好两盏启用的 Directional Light（主光与 NightFill）、恰好两盏 Point Light 位于批准 NightLights 路径、每盏引用唯一，任何额外 Directional/Point/Spot/Rect Light 均拒绝。NightFill 必须启用、Directional、无阴影且强度固定 `0.3`。运行时合法的主光 Rotation、颜色、强度、局部灯 enabled 状态和环境采样不再按 EditMode 静态值冻结。
- 保留所有既有地图尺寸、道路、碰撞、空间锚点、Prefab、场景 GUID、材质、URP、SafetyBoundary 和 Build Settings 检查。Editor asmdef 按需增加对运行时程序集、UGUI/TMP/Input System 的引用，不引入运行时到 Editor 的反向引用。
- 重复 Build Art Village 后 WorldRuntime/DebugCanvas/EventSystem/配置引用仍唯一且完整；重复场景关闭重开后 scene GUID、对象引用和 `.meta` 保持有效。

### 10. 正式规格与既有工具回归结论

- `village-greybox` Delta 需要 MODIFIED：
  - `Scene contains no deferred gameplay systems`：允许本 Change 的 World Runtime 与 Debug UI allowlist，继续禁止玩家、摄像机控制、NPC、NavMesh、持久化等后续系统。
  - `Lighting and camera frame the formal village`：保留初始 08:00 温暖明亮、主方向光唯一、NightFill 固定补光、两盏批准局部 Point Light、唯一固定斜俯视主摄像机、FOV 45 和无摄像机控制器，允许运行时昼夜改变主方向光、环境与局部灯 enabled/强度。
- `village-presentation` 的夜间基本可辨识要求通过提高 Trilight 最低补光、固定 NightFill 与两盏局部灯满足，不新增 Lightmap、Light Probe、额外 URP GI 管线或大型光照框架。
- `village-presentation` 的日间明亮、Low Poly、无缺失材质要求与初始 08:00 采样兼容，不需要 Delta。实施中若发现它与动态昼夜或 UI 产生实质冲突，停止实现并报告。
- 必须回归 `VillageArtVillageBuilder`、`VillageArtVillageValidator`、`VillageArtToolingTests`、`VillageLayoutTests` 和 `VillageSmokeTests`，并新增 allowlist/动态灯光测试夹具。
- 不修改正式 Specs、历史归档或 OpenSpec 自动生成的工作流文件；正式 Specs 只在后续人工批准 Archive 时同步。

### 11. 测试与验证策略

- Core EditMode 测试覆盖：默认状态、暂停/恢复、倍率、Kahan 余量、分钟/小时/日边界快照与顺序、23:58 到 00:02、边界恰好/前后、不同分帧、多日、重入与非法状态修改、极大有限输入与日期上限前置拒绝、事件发布异常后不重复不遗漏。
- EventBus EditMode 测试覆盖：类型路由、重复 delegate、发布期间新增/取消、depth-first 重入、非 owner 线程、监听器异常隔离、reporter 失败聚合、发布期间 Dispose EventBus、取消与重复 Dispose、实例隔离。
- World/PlayMode 测试覆盖：配置校验与失败清理、08:00 基线、00/06/12/18 差异、夜间最低 Trilight 与固定 NightFill 可见度、两盏局部灯采样与关闭阈值、午夜实际方向连续性、预览隔离、InputSystemUIInputModule、实际按钮事件、暂停、倍率、唯一实例、单 Village 卸载/重载、旧订阅失效以及主光/NightFill/局部灯/RenderSettings 完整基线恢复。
- Builder/Validator 回归覆盖合法 allowlist、未批准类型、未批准层级、动态灯光不误报、重复 Build 保留运行时对象与配置引用及场景快照稳定。
- 最终执行 Unity 编译、全部新增及既有 EditMode、全部新增及既有 PlayMode、Village Validator、Builder 回归与幂等性、场景关闭重开引用检查、`.meta`/Git 范围审计和 OpenSpec strict validation。
- Game View 人工验收需要实际截图：Day 1 08:00、00:00、06:00、12:00、18:00、暂停和视觉预览，并明确标注权威时间与预览时间。批量编译或直接方法调用不能替代实际按钮交互与视觉检查。

## Risks / Trade-offs

- [事件发布失败后状态已提交] → 明确故障策略：每个边界各尝试一次、聚合错误、不自动重放；测试异常后的后续推进和重复发布计数。
- [长帧跨大量分钟需同步发布] → 严格逐边界保证正确性；不提前引入批处理或并发。当前倍率与场景规模足够小。
- [Kahan 与不同分帧仍可能有末位浮点差异] → 边界判定不使用 epsilon，最终值按批准量级近似比较，离散时间与事件序列严格一致。
- [动态灯光与旧 Validator 冲突] → 通过精确类型与层级 allowlist 演进，保留主方向光唯一、固定 NightFill、两盏批准局部 Point Light、摄像机、环境模式和既有美术检查。
- [夜间全局补光被误当成完整 GI] → 本 Change 只调整 Trilight 最低补光、增加固定 NightFill 与两盏局部 Point Light，不承诺烘焙 GI、Light Probe 或全局实时反射；后续若需要完整 GI 必须另立 Change。
- [场景卸载期间全局 RenderSettings 残留] → DayNightCycle 捕获并只恢复自己的基线，重载测试验证新场景正常采样。
- [TMP 默认目录扩大第三方资产面] → 只导入官方 Essential Resources 必需文件，记录来源与文件清单，不导入 Examples 或额外字体。
- [单场景限制影响测试夹具] → 限制只针对 additive 运行时组合；独立场景构造/卸载测试仍可用于 WorldBootstrap 生命周期验证。

## Migration Plan

1. 同步本 Design、三个 Delta 与 Tasks，执行 `openspec validate phase1-world-runtime --strict` 和 `openspec validate --all --strict`。
2. 执行 `openspec instructions apply --change "phase1-world-runtime" --json`，按返回任务源逐项实现与勾选。
3. 新增 Core/World/Presentation asmdef 和运行时代码，先完成并验证纯 C# 时间/EventBus。
4. 实现配置、Bootstrap、昼夜驱动和 Debug UI，再通过 Editor 工具最小导入 TMP Essential Resources 并增量安装 Village 运行时子树。
5. 演进 Builder/Validator/既有测试 allowlist，增加新测试；每次只做批准范围内修改。
6. 完整运行编译、测试、Validator、Builder 幂等性、场景重开与审计，生成仓库外源码审核报告并采集 Game View 证据。
7. 完成自动化验证；人工 Game View 与按钮交互验收保留为明确的 carryover 警告。用户于 2026-12-09 明确授权在警告保留的前提下归档；不 commit 或 push。

## Open Questions

无。用户已批准当前时间模型、EventBus、昼夜、Bootstrap、Debug UI、三程序集、TMP 最小导入与单 Village 范围。其他实质冲突必须停止并报告。
