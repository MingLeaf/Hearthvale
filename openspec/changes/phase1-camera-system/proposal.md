# Proposal

## Why

正式 Village、World Runtime 与玩家控制器已经具备可运行基线，但 `VillageCamera` 仍由 `phase1-player-controller` 的临时固定偏移跟随组件驱动，工程尚不能进入观察模式，也不能在不销毁玩家、不改变现有 WorldClock 控制语义的前提下把输入控制权完整交接给独立摄像机。现在需要补齐 Phase 1 退出条件中的居民/观察双模式，同时移除临时组件，避免其成为后续 NPC Runtime 的隐含长期接口。

`phase1-player-controller` 当前为 59/59 任务完成、自动测试与用户人工验收 PASS，但仍未 Archive，也未获得 Git 提交/推送授权；本 Change 以该实际工作树为基线，不把 HEAD 中较旧的状态当作当前实现。

## What Changes

- 增加居民模式正式摄像机：固定斜俯视角度、玩家位置平滑跟随、摄像机碰撞拉近/恢复、稳定水平移动基；玩家转向不驱动摄像机旋转。
- 增加观察模式：WASD 平面移动、Left Shift 加速、按住右键并移动鼠标旋转、滚轮缩放、俯仰/距离/地图范围限制，以及可覆盖正式村庄的全局观察能力。
- 增加轻量 `CameraSystemController`：唯一管理 Resident/Observer 状态、输入权限交接及过渡；`PlayerInputReader` 独立拥有 Gameplay Map，`CameraInputReader` 独立拥有 ObserverCamera/ModeControl Maps，任何 Map 不由两个组件同时管理；通过既有 `PlayerController.SetControlEnabled(bool)` 建立与初始化顺序无关的控制权握手。
- 增加双向平滑摄像机过渡：首次进入观察模式使用村庄总览预设，同一场景会话后续进入恢复上次观察位置；场景重载重置为总览预设。
- 在同一项目自有 Input System Action Asset 中保留 `Gameplay`，新增 `ObserverCamera` 与 `ModeControl`；三个 Map 的所有权分别固定在 Player/Camera Input Reader，`CameraSystemController` 只协调当前权限。`ModeControl` 提供 `V` 切换。继续使用 Input System `1.14.2`，不引入 Cinemachine 或其他依赖。
- 移除 `TemporaryPlayerFollowCamera` 的正式场景职责，替换为窄范围正式摄像机组件；主遮挡策略采用弹簧臂碰撞距离调整，并对初始重叠、查询缓冲区饱和、最近有效障碍、最终相机路径和树冠无 Collider 情况给出安全策略。保留上一阶段已验收建筑/树木/道具遮挡体验，但允许由更稳妥的正式方案替换旧算法。
- 在现有 `DebugCanvas` 下增加最小模式 UI：当前模式、切换提示、各模式操作说明和与键盘共享同一入口的切换按钮；现有时间/预览 UI 保持不变。
- 保持同一持续世界、唯一 `WorldClock`、现有暂停和 `1x/2x/4x/10x` 倍率。模式切换不得主动暂停、恢复、重置或修改 WorldClock：暂停时权威日历时间保持不变，运行时继续按当前倍率推进；摄像机移动、旋转、缩放和过渡仅使用独立于模拟倍率的 unscaled client frame time。
- 精确扩展 `RuntimeScenePolicy`、场景 Validator、EditMode/PlayMode 测试和 Windows 构建验收；保持正式场景路径、GUID、Build Settings 首位、唯一 Camera/AudioListener/EventSystem/WorldBootstrap。

明确不做：

- 不实现 NPC Runtime、AI Navigation、NavMesh、Utility AI、Behavior Tree、对话、交易、委托、LLM、记忆或持久化。
- 不实现 NPC 自动跟随、NPC 点击选择、路径显示、社会关系可视化、小地图、完整居民 HUD 或商业级 UI。
- 不实现自由环绕、电影镜头、Timeline、复杂缩放、摄像机状态机框架或通用摄像机中间件。
- 不重建村庄、不调整整体美术布局、不修改第三方资源、不升级 Unity/URP/Input System。
- 不修改正式 Specs 或历史归档；不在未获人工批准前进入 Apply。

涉及场景、Prefab/资源与依赖的变化：

- `Village.unity` 将仅做本 Change 批准范围内的摄像机组件替换、配置引用和最小模式 UI 集成，保留场景 GUID 与引用完整性。
- 预计新增 Camera System 配置资产、项目自有脚本/测试与必要的 `.meta`；不新增第三方包、存档格式或 ProjectSettings 依赖。
- 回滚边界为恢复当前 `Village.unity`、保留/重挂 `TemporaryPlayerFollowCamera` 临时实现与移除新增摄像机组件的场景引用；回滚不得改写第三方资源或正式 Specs。

## Capabilities

### New Capabilities

- `camera-system`: 定义居民/观察双模式、输入控制权互斥、摄像机位姿与碰撞约束、平滑切换、观察范围限制、模式 UI、World Runtime 独立性和场景生命周期。

### Modified Capabilities

- `village-greybox`: 将“主摄像机不得包含输入、跟随、切换或控制逻辑”的旧边界演进为唯一正式主摄像机可由批准的项目自有双模式摄像机组件按精确路径驱动，并移除临时跟随组件的正式场景职责。
- `runtime-debug-ui`: 扩展最小运行时 UI，要求当前模式、操作帮助和模式切换按钮通过真实 UI/Input System 事件路径工作，并与现有时间/预览 UI、订阅和场景重载生命周期保持一致。

## Impact

- 代码：新增 `Presentation/Camera` 摄像职责与纯 C# 数学；扩展输入读取、模式状态、运行时 UI 和场景策略；对 `PlayerController` 做最小初始化控制权握手修订；移除或退役 `TemporaryPlayerFollowCamera`。
- 输入：扩展 `Assets/_Project/Input/HearthvaleGameplay.inputactions` 的 Action Maps 和绑定；继续使用 Input System `1.14.2`。
- 场景/资源：修改正式 `Village.unity` 的摄像机与 DebugCanvas 子树，新增 ScriptableObject 配置和 `.meta`；不修改第三方源资源。
- 测试：新增纯数学/状态 EditMode 测试，以及输入互斥、模式过渡、碰撞、UI 按钮、世界时间保持、重载和唯一对象 PlayMode 测试。
- 验证：执行全量 EditMode/PlayMode、Unity Console、Game View 人工检查，以及一次当前工作树的 Windows Development 构建和启动冒烟验证。
- 版本控制：不涉及 Git add/commit/push、Archive 或正式 Specs 同步。
