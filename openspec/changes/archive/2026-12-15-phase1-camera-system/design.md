# Design

## Context

见 `proposal.md - Why`。本设计以当前工作树中的正式 Village、World Runtime 和 `phase1-player-controller` 已验收实现为基线，而不是以尚未包含玩家控制器的 HEAD 场景为基线。

当前实查约束：

- Unity `2022.3.62f3c1`、URP `14.0.12`、Input System `1.14.2`；`Hearthvale.Presentation` 已引用 Input System、Physics、Animation、UGUI 与 TMP，无需新增程序集依赖。
- 正式场景 `Assets/_Project/Scenes/Village.unity`、GUID `48d50c9e36743b5478872439d8aacf31`、Build Settings 首位。
- 唯一运行时对象：1 Camera、1 AudioListener、1 EventSystem、1 WorldBootstrap、1 Player、1 `TemporaryPlayerFollowCamera`。
- `VillageCamera` 当前为透视相机：位置约 `(34,57,-42)`、欧拉角约 `(47,320,0)`、FOV `45`、Near `0.3`、Far `500`。运行时临时组件将相机移动到玩家加固定 world offset。
- `PlayerController` 已公开 `SetControlEnabled(bool)`；禁用时关闭 Gameplay map、清除缓存、停止水平运动并重置动画。居民移动使用当前 Camera 的水平 forward/right 基。
- 正式可活动地面 Collider 范围约为 X `[-97.0, 96.5]`、Z `[-110.6, 74.3]`、Y `[-7.19, 0.00]`。建筑/大型障碍代理最高约 `17.0 m`，树 Collider 包围盒最高约 `35.7 m`。`AuthorLayout/Visual/FullScene` 的 Renderer 总包围盒包含远景/山体装饰，不能作为观察移动边界。
- WorldClock 由 `WorldBootstrap.Update()` 使用 `Time.unscaledDeltaTime` 推进；相机不得读取或修改其内部状态，也不得写 `Time.timeScale`。

## Goals / Non-Goals

**Goals:**

- 用最小模块划分实现稳定居民跟随、独立观察、双向平滑切换和输入互斥。
- 让摄像机感觉与遮挡处理基于正式 Village 碰撞代理而不是旧地图尺寸。
- 明确所有输入生命周期、焦点、按住键、重复切换和场景卸载语义。
- 提供可自动验证的纯数学/状态逻辑和真实 Unity PlayMode 集成覆盖。
- 用显式控制权握手消除 Player/Camera 初始化顺序竞态，同时保持既有 Player WorldClock 时间契约。
- 在 Apply 后用真实 Game View 定稿参数，并完成 Windows 构建冒烟。

**Non-Goals:**

- 不建立通用摄像机框架、策略插件系统、可扩展相机状态机或运行时脚本热插拔。
- 不实现 Cinemachine、自由环绕、第一人称、电影运镜、Timeline、NPC 选择/跟随。
- 不改变 World Runtime、Player 移动时间契约、正式地图、第三方资源或正式 Specs。

## Decisions

### D1：继续使用 Unity 原生 Camera 与项目自有轻量职责

只在正式 `VillageCamera` 上保留一个实际渲染 Camera。摄像机组分为以下窄职责：

- `CameraSystemController`：模式、过渡阶段、输入控制权、模式事件、UI 请求入口与生命周期。
- `CameraRigController`：根据当前模式计算/应用 Camera Transform，执行居民跟随、观察移动与碰撞约束。
- `CameraInputReader`：独占 ObserverCamera 与 ModeControl 输入订阅、焦点策略与缓存清理，不控制 Camera Transform；Gameplay 继续由 `PlayerInputReader` 独占。
- `CameraSystemConfig`：ScriptableObject，保存居民与观察参数及地图边界。
- `CameraModeStateMachine`：纯 C# 小状态机，只处理稳定模式和过渡完成/拒绝重复请求。
- `ObserverCameraMath`：纯 C# 平面基、俯仰/距离/边界和相机位姿计算。
- `RuntimeModeUI`：现有 `DebugCanvas` 下的最小模式文本/按钮适配器。

依赖方向为 Presentational Camera Module -> Player 公共控制接口 + Unity Camera/Physics/Input；`PlayerController` 仅继续依赖 Camera Transform，并增加一个窄的“初始化前已请求控制权”状态，不反向依赖 Camera System 类型。UI 只向 `CameraSystemController` 提交模式请求并订阅模式状态，不直接写 Camera Transform。

未采用 Cinemachine：当前需求只有一种居民跟随和一种观察控制器，原生 Camera + 小型数学已足够；引入新依赖会增加版本、许可证、场景和回滚面。

未采用两个可切换 Camera：双 Camera 会带来渲染切换、AudioListener、深度和场景策略重复所有权，使用一个 Camera 更容易保证唯一性和平滑过渡。

### D2：模式状态使用四个稳定阶段，不做通用状态机

`CameraModeStateMachine` 使用：

- `Resident`
- `EnteringObserver`
- `Observer`
- `ReturningResident`

`RequestToggle()` 仅在 `Resident` 或 `Observer` 时接受。`EnteringObserver`/`ReturningResident` 中重复键盘或 UI 请求被忽略，不排队。过渡完成进入稳定模式并发布一次模式变更通知。

切换到观察时执行顺序严格为：

1. `PlayerController.SetControlEnabled(false)`，停止玩家水平速度和动画主动速度。
2. 禁用 Gameplay 与 ObserverCamera 主动输入；保留 ModeControl。
3. 捕获/确定观察目标并开始过渡。
4. 过渡期间处理摄像机碰撞与地图限制。
5. 到达后进入 `Observer`，重新建立观察输入。

返回时执行顺序严格为：

1. 保存最后一次有效观察中心/偏航/俯仰/距离。
2. 禁用 ObserverCamera 主动输入与 Gameplay。
3. 以玩家当前位置计算居民目标并平滑返回。
4. 到达居民安全位姿后进入 `Resident`。
5. 重新采样当前设备状态并启用 Gameplay，不重放过渡期的历史输入。

### D3：Input System 使用三个职责明确的 Action Map

扩展现有 `Assets/_Project/Input/HearthvaleGameplay.inputactions`，保持资源路径/GUID：

- `Gameplay`：`Move`（WASD Vector2）、`Sprint`（Left Shift Button），行为不变，仅由 `PlayerInputReader` 拥有。
- `ObserverCamera`：`Move`（WASD Vector2）、`Boost`（Left Shift Button）、`Rotate`（Mouse Delta Vector2）、`RotateModifier`（Right Mouse Button）、`Zoom`（Mouse Scroll Y Axis），仅由 `CameraInputReader` 拥有。
- `ModeControl`：`ToggleObserver`（V Button），仅由 `CameraInputReader` 拥有。

控制权：

- `Resident`：Gameplay enabled；ObserverCamera disabled；ModeControl enabled。
- `Observer`：Gameplay disabled；ObserverCamera enabled；ModeControl enabled。
- 过渡：Gameplay/ObserverCamera 均 disabled；ModeControl enabled，但状态机拒绝重复切换。
- 文本输入控件获得焦点：三类玩法 map 均暂停，V/移动/旋转/缩放不进入游戏逻辑；失去文本焦点后重新采样当前设备状态。
- 鼠标指针位于 UI 上：滚轮和新的右键旋转起点被忽略。已开始的右键拖动可继续到窗口内其他区域，直到右键释放。

所有权规则：

- PlayerInputReader 只允许管理 Gameplay；CameraInputReader 只允许管理 ObserverCamera 与 ModeControl。
- CameraSystemController 不直接操作 Action Map，只调用 Reader/PlayerController 的显式控制接口协调当前权限。
- 不允许两个组件共同启用、禁用、读取或清空同一个 Map。

初始化握手：

- 当前 `PlayerController.TryInitialize()` 会无条件设置 `_controlEnabled=true` 并启用 Gameplay，这可能在 Camera System 先请求权限后被 Player 后续初始化覆盖。
- Apply 对 `PlayerController` 做最小修订：`SetControlEnabled(bool)` 在未初始化时记录“已请求的权威状态”；`TryInitialize()` 只应用该已记录状态，没有请求时才使用既有默认值。
- CameraSystemController 在自身初始化和 Player 初始化事件/显式检查中应用当前模式所需权限；Player先初始化或Camera先初始化都必须得到相同结果。
- Camera 配置失败时请求的禁用状态同样不得被后续 Player 初始化覆盖。
- 不建立通用 Input Context Framework。

输入恢复语义：

- 禁用时关闭对应 map、撤销其回调并清空缓存。
- 重新启用时先清除缓存，再从当前设备建立一次意图。
- 禁用期间不排队按键、鼠标 Delta 或滚轮事件。
- 任一输入源单独变化时，不清除其他仍按住输入的状态。
- 按住 V 跨过过渡完成不会重复切换；释放并重新按下后才能再次切换。
- `OnApplicationFocus(false)` 统一清理并禁用主动输入；焦点恢复时不清空 ModeControl 的“V must be released”锁存，避免按住切换键重触发。

### D4：居民模式使用固定朝向、平滑跟随和安全弹簧臂

居民参数由 `CameraSystemConfig` 提供：

- follow point = Player 根位置 + `residentFollowHeight`。
- 固定世界 yaw、pitch、距离和 FOV；Player rotation 不参与 Camera rotation。
- `LateUpdate` 使用 `Time.unscaledDeltaTime` 更新 Camera，确保 Player `Update` 已消费当前帧移动。
- 水平位置使用 `Vector3.SmoothDamp` 或等价阻尼；偏航/俯仰保持不变。初始化和场景重载直接建立安全居民位姿，不用长距离插值追赶出生点。
- Player `PlayerController` 继续从 Camera 当前世界 forward/right 推导水平基；因为居民 Camera 的 rotation 固定，跟随位置变化不会改变移动轴。

参数数值在 Apply 中以当前 Player 高度 `1.797 m` 和正式地图实测：
- 先采用可调的 35°–50° 俯角、12–18 m 距离范围作为调参区间；
- 用实际 Game View 选择和记录最终值；
- 不把提案中的区间写成已验收最终值。

未采用每帧 Camera LookAt 玩家：这会随玩家转向/位置变化持续改变画面旋转，并让移动基反馈到自身。固定朝向更符合村庄探索、降低晕动，也避免玩家和摄像机输入互相耦合。

### D5：遮挡处理采用“碰撞拉近优先，树冠可视淡化补充”

居民 Camera 主遮挡策略：

1. 从观察点到期望 Camera 位置执行固定容量 `Physics.SphereCastNonAlloc`，`QueryTriggerInteraction.Ignore`。
2. 只接受正式 Village 中明确路径语义的 Ground、Buildings、Trees、LargeObstacles、Bridges 和 Cliffs Collider；排除 Player、SafetyBoundary、Water、Paths、UI 和 Trigger。
3. 查询未饱和时遍历全部返回命中，按实际 distance 选择最近的有效障碍；不得假定 NonAlloc 数组有序，也不得直接使用第一个元素。
4. 实际相机距离使用最近障碍距离减 Camera 半径和安全 padding；安全距离优先于配置的 `minDistance`，障碍过近时可低于正常最小跟随距离。
5. 初始重叠恢复：若当前或期望 Camera 球体与有效障碍重叠，使用最后验证安全位姿；没有安全位姿时，从观察点附近的保守锚点开始搜索/收束，直到获得无重叠位置。
6. 缓冲区饱和：SphereCast 或重叠查询达到固定容量时视为结果不完整，回退到最后验证安全位姿或保守拉近锚点，不继续使用可能遗漏最近障碍的结果集。
7. 每次居民跟随、观察移动/旋转/缩放和模式过渡的新 Camera 候选位置，均验证从上一安全位置到候选位置的最终运动路径；路径被阻挡时停在最近安全点。
8. 遮挡进入较快收缩，解除较慢恢复，避免细柱/树枝边缘抖动。
9. 所有射线缓冲、Renderer 映射和临时材质列表预分配/缓存，避免常规 GC。

树冠/叶片没有对应 Collider 时，沿用上一 Change 已验证的最小 Renderer Bounds 检测和运行时材质克隆：

- 只处理正式视觉源中的 `Tree*`、Leaf、Canopy 候选与 Camera→头部/躯干线段相交的大尺寸 Renderer。
- 使用运行时 URP Lit 材质实例，不改第三方源材质。
- 所有 affected Renderer MUST 恢复原始 `sharedMaterials`、RenderQueue、ShadowCastingMode、alpha 与透明关键字。
- 禁用、过渡 abort、组件禁用和场景卸载时立即释放全部运行时材质。

未采用删除或永久透明化建筑/树木：会改变正式美术和后续可交互世界，且不能解决任意 Camera 轨迹。

### D6：观察模式围绕 Pivot 计算，移动与俯仰解耦

观察模式状态为 `ObserverPose`：`pivot`、`yaw`、`pitch`、`distance`。

- 每帧归一化 WASD 输入；`forward = Quaternion.Euler(0,yaw,0) * Vector3.forward`，`right = Quaternion.Euler(0,yaw,0) * Vector3.right`，因此俯仰不进入移动方向。
- `Boost` 只改变 Pivot 平面速度倍率。
- 右键按住时读取 Mouse Delta：yaw 不限制，pitch clamp 到批准范围。
- 滚轮原始值按标准 `120` 单位归一化为缩放步进，再以指数目标距离和独立平滑阻尼靠近，distance clamp 到 `min/max`；单次滚轮不得直接跳到极限。不使用 FOV 缩放来伪装距离，避免破坏居民 FOV 与碰撞参数。
- Pivot X/Z clamp 到由正式地面 Collider 和可通行范围测得的矩形。初始实测地面范围约 X `[-97.0,96.5]`、Z `[-110.6,74.3]`，Apply 中减去安全 inset 后写入配置；不使用 `AuthorLayout/Visual/FullScene` 总包围盒，也不沿用 `80 × 80 m`。
- Pivot Y 使用地面探针或批准最小观察高度建立；探针失败时保持上一个有效高度，不落入水域/悬崖。
- Camera position = pivot - viewRotation * forward * distance。最终位置再做地面/建筑碰撞 SphereCast。
- 最大距离必须由实际 Game View 调参，使村庄主要可玩区域可覆盖；Far Clip 若不足则只调整批准的主 Camera Far Clip 并记录，不添加第二相机。

未采用相机自身自由飞行：Pivot 分离能让 WASD 方向始终水平、缩放和旋转共享同一观察目标，并更容易做地图边界。

### D7：观察初始位姿与会话记忆

- 首次进入：使用配置中的 `observerOverviewPivot/Yaw/Pitch/Distance`。当前 `VillageCamera` 的静态 pos/rot/FOV只作为总览初始参考，Apply 中必须以实际全村庄 Game View 校准并记录最终预设。
- 同一场景会话离开观察模式时保存最后一次有效的 Pivot/Yaw/Pitch/Distance；再次进入优先恢复该会话位姿。
- 场景卸载/重新加载清空静态之外的所有会话状态，下一次进入重新使用总览。
- 恢复位姿在应用前再次 clamp pitch/distance/pivot bounds，避免未来场景边界变化后恢复非法位置。

### D8：双向过渡使用缩放时间、安全路径与阶段锁

- 单 Camera 在 `LateUpdate` 中应用位置与 rotation 插值。
- `Resident -> EnteringObserver`：起点为当前 Camera 位姿；终点为总览或会话恢复位姿，并先经过碰撞安全调整。
- `Observer -> ReturningResident`：终点按玩家当前实际位置重新计算安全居民位姿；玩家在过渡中保持控制禁用且不主动移动。
- 每帧重新计算碰撞安全目标和最终 Camera 路径；实际运动不得穿过障碍。
- 过渡使用 `Time.unscaledDeltaTime`，配置目标时长约在 `0.6–1.2 s` 区间内实测选择；暂停和 `10x` 下时长相同。
- 过渡开始/结束若 Camera 已在安全目标容差内，允许短路径完成，但不得为满足固定时长强制穿模或瞬移。
- 若持续阻挡使正常目标不可达，在限定真实时间内平滑收束或中止并返回来源模式的安全位姿；不得无限卡住，也不得以禁用碰撞换速度。
- 场景禁用/卸载时状态机 abort，Camera 回到场景静态安全基线，释放输入、UI 和遮挡材质。

### D9：World Runtime 集成保持单向只读

摄像机组不引用 `WorldBootstrap.Session`，不调用 `SetPaused`/`SetTimeScale`，不建立第二时间源，不读取事件总线。

- 模式切换不主动暂停、恢复、重置或修改 WorldClock。
- 世界暂停时，经过的真实时间不得推进权威日历时间；Camera 仍按 unscaled client frame time 正常移动、旋转、缩放和过渡。
- 世界运行时，权威日历时间继续按原倍率推进。切换前后的 paused/scale 状态保持一致，但总日历时间应在真实经过时间后继续增长。
- 运行态时间验收使用 `ΔTotalGameSeconds ≈ elapsedUnscaledRealSeconds × GameSecondsPerRealSecond × ScaleMultiplier`（含合理帧量化容差），不得无条件断言切换前后总时间相等。
- Player 控制继续由 `PlayerController` 消费 `WorldRuntimeSession.LastSimulationDeltaSeconds`；观察模式只调用既有 `SetControlEnabled(false)`。
- 不使用 `Time.timeScale=0` 实现观察、输入锁或过渡。

### D10：Runtime UI 使用独立轻量适配器

在 `Village/DebugCanvas` 下增加 `ModePanel`，由 `RuntimeModeUI` 驱动。现有 `RuntimeDebugUI` 所有权和时间/预览按钮保持不变。

- ModePanel 显示：`Resident`/`Observer`/`Switching` 状态、V 提示、当前模式操作说明、切换按钮。
- 按钮调用与 V 相同的 `RequestToggle()`。
- 文本只在模式/过渡状态变化时更新。
- Button listener 在 OnEnable/Initialize 中成对订阅，OnDisable/Shutdown 中移除。
- EventSystem 继续保持 `InputSystemUIInputModule`；输入模块的 DefaultInputActions 与 Gameplay/Observer/ModeControl maps 分离。
- 文本输入或指针上下文通过项目自有的小 `CameraInputContext` 检查，不扩展为完整 UI 权限框架。

### D11：场景与策略演进

- 保留 `Village/Camera/VillageCamera` 为唯一主 Camera 与 AudioListener。
- 在 `Village/Camera` 添加 `CameraSystemController` 与 `CameraInputReader`；在 `VillageCamera` 添加 `CameraRigController` 及必要的受限遮挡职责。
- 对 `PlayerController` 做最小初始化控制权握手修订，使 `SetControlEnabled(bool)` 的预初始化请求不会被 `TryInitialize()` 覆盖；不改变玩家时间契约。
- 从场景移除 `TemporaryPlayerFollowCamera` 组件并删除/退役其源码与 `.meta`；上一 Change 的测试和策略改为检查正式 Camera System。
- `RuntimeScenePolicy` 精确允许新增类型及路径，不放开任意 MonoBehaviour、任意 Camera 或任意 UI。
- 场景 Validator 检查唯一 Camera/AudioListener/EventSystem/WorldBootstrap/Player、旧组件不存在、UI EventSystem 类型、场景 GUID/Build Settings 与配置引用。
- 场景添加 ModePanel 只使用批准 UGUI/TMP；不导入新字体或 Examples & Extras。
- 不修改第三方美术、Prefab 源、Packages、ProjectSettings 或正式 Spec。

### D12：配置和失败策略

`CameraSystemConfig` 至少包含：

- Resident：follow height、yaw、pitch、distance、min distance、follow smoothing、collision radius/padding/recovery time、obstacle path policy、fallback pose。
- Observer：min/max pitch、min/max distance、move speed、boost multiplier、rotate degrees per pixel、zoom step、pivot bounds X/Z、min height、collision radius/padding。
- Transition：duration、arrival tolerance、blocked transition hard limit、blocked settle/abort policy。
- Overview preset：pivot/yaw/pitch/distance。
- Tree canopy fade：enable/alpha/duration/release delay/max ray distance。

所有数值必须有限，pitch 在 `0..89`，distance min < max，duration >0，blocked hard limit 有限且不低于正常 duration，边界 min < max。配置缺失或非法时：

- CameraSystemController 记录带对象路径/字段的诊断并停止主动控制。
- 通过初始化握手请求 Player Gameplay 禁用；ObserverCamera 与 ModeControl 保持禁用。
- 不创建部分输入订阅、UI listener、过渡或透明材质。
- World Runtime 不被暂停/重置；失败不等待或冻结世界。
- Camera 使用静态安全基线或最后有效安全位姿，不进入障碍。
- 有效配置在场景重载或显式重新初始化后可恢复默认居民权限；输入与材料生命周期重新建立，无旧 callback。

## Risks / Trade-offs

- [正式地图可活动地面与视觉山体范围差异大] → 边界只用 Collider/可通行范围实测，Apply 中在四个边缘实际 Game View 检查；绝不使用 FullScene Renderer 总包围盒直接 clamp。
- [最大观察距离可能被 Far Clip/建筑遮挡限制] → 在正式 Game View 校准 overview 与最大 zoom；Far Clip 仅在批准主 Camera 上调整并记录，不新增第二 Camera。
- [弹簧臂收缩、初始重叠或 NonAlloc 缓冲区饱和] → 遍历未饱和结果选最近有效障碍；饱和或初始重叠回退到最后安全位姿/保守锚点；安全距离优先，路径逐帧验证，并在建筑、树、桥、悬崖附近 PlayMode 验收。
- [树冠淡化影响第三方材质或残留透明] → 只克隆运行时材质，缓存 Renderer，恢复 shared materials/RenderQueue/Shadows；场景卸载和过渡 abort 强制释放。
- [输入互斥在初始化顺序、按住键或失去焦点时失效] → Player/Camera Reader 单一 Map 所有权、预初始化控制权请求、关闭 map/清缓存/重采样、V 释放锁存，并有 PlayMode 初始化顺序/held-key/focus 测试。
- [观察模式画面速度受 WorldClock 倍数影响] → Camera/Transition 只使用 unscaled frame time，测试 pause/10x 下相同真实时长行为；WorldClock 日历推进另按真实时间与 active scale 单独验证。
- [过渡被障碍持续阻挡] → 安全目标每帧夹紧并验证路径；超过 blocked hard limit 时平滑收束/中止来源模式，不强制穿模或瞬移。
- [UI 按钮与键盘双入口产生竞态] → 两个入口只调用同一请求方法；过渡中请求被忽略，不排队。
- [时间验收错误地要求切换前后总时间相等] → 运行态使用真实经过时间/倍率比例验证；只有暂停态断言日历时间不变，Camera 自身绝不冻结 WorldClock。
- [当前工作树包含未归档阶段改动] → 将 `phase1-player-controller` 的 Archive/Git 授权作为独立前置治理事项报告；Camera Apply 前保留该基线并记录文件哈希/Git 状态，避免误把旧 HEAD 场景作为回滚点。
- [场景/Prefab YAML 与 `.meta` 手工修改风险] → 所有场景组件、引用、UI 和资源修改优先通过 Unity Editor/MCP 完成，文件层只编辑自研 C#、配置文本和 OpenSpec。

## Migration Plan

1. 用户审核本 Proposal/Design/Specs/Tasks 并批准有限 Apply 范围。
2. 独立处理上一 Change 的 Archive 与 Git 授权；若用户选择继续在当前未提交基线实现，先记录实际工作树哈希、场景 GUID 和回滚边界。
3. 以 Editor 为场景修改入口，备份当前 `Village.unity`、Input Actions 相关 `.meta`、PlayerController 控制权握手基线与临时 Camera 行为证据，生成静态场景/配置基线。
4. 实现纯数学/状态机与配置，完成 EditMode 测试。
5. 实现 Input Reader/Mode Controller/Camera Rig/UI，通过 Editor 替换临时 Camera 组件并增加 ModePanel。
6. 运行定向 EditMode/PlayMode，迭代碰撞、边界、输入交接和新模式 UI；读取 Console。
7. 进入 Play Mode 完成居民/观察、暂停/倍率、焦点/UI、重载、树冠/建筑遮挡和连续切换证据。
8. 运行全量 EditMode/PlayMode、Validator、OpenSpec strict、YAML/GUID/`.meta` 检查。
9. 对齐批准参数后执行当前工作树 Windows Development 构建，启动构建产物并记录日志、截图/哈希和冒烟结果。
10. 汇总修改文件、实际验证、未验证项、风险和下一步；停止等待人工审核，不自行 Archive、commit 或 push。

回滚：

- 恢复备份的 Village 场景与 Input Actions 版本，清除新增 Camera System 场景引用/UI。
- 恢复/重挂上一 Change 的 `TemporaryPlayerFollowCamera` 作为临时基线，确保玩家仍可运行。
- 删除本 Change 新增自研脚本/配置/测试及 `.meta`，不改第三方资源。
- 回滚时同步恢复 `RuntimeScenePolicy` 与 Validator 测试，不触碰正式 Specs 或历史归档。

## Open Questions

- 居民最终俯仰/距离/FOV、观察最小/最大缩放、过渡时长和地图 inset 需要在 Apply 的实际 Game View/物理环境中定稿；这些是可安全延后的调参数值，不改变本设计的架构或验收契约。
