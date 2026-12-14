# Tasks

## 1. Approved Baseline and Configuration

- [ ] 1.1 在人工批准本 Change 前保持只读，复核 `phase1-player-controller` 59/59、最近 EditMode `146/120/0/26`、PlayMode `19/18/0/1`、HEAD `dc6fd14`、场景 GUID、OpenSpec 状态与工作树范围。验证：`openspec status`、`openspec validate --all --strict`、`git status --short` 和基线记录一致；未修改 Assets。
- [ ] 1.2 Apply 启动时保存 `Village.unity`、`HearthvaleGameplay.inputactions`、Camera/Player/RuntimeScenePolicy 相关 `.meta`、场景 SHA-256 与 Unity 实查结果。验证：证据包含 HEAD/status、GUID、Camera 参数、地图 Collider 范围、唯一对象计数、回滚步骤，且可从记录复现。
- [ ] 1.3 新增 `Assets/_Project/Scripts/Presentation/Camera/CameraSystemConfig.cs` 与 `Assets/_Project/Configs/CameraSystemConfig.asset`，校验居民、观察、过渡、总览、blocked transition、fallback pose 和树冠淡化字段。验证：配置 EditMode 测试覆盖合法值、NaN/Infinity、反向距离、非法俯仰/边界、非法 duration/hard limit，并全部通过。
- [ ] 1.4 将当前正式地图 Collider 范围、建筑/树高、Player 高度、Camera FOV/Near/Far 和 Mode UI 布局写成 Apply 测量记录。验证：记录含对象路径、Bounds、采样方法；边界不来自旧 `80 × 80 m` 或 FullScene Renderer 总包围盒，配置与记录一致。
- [ ] 1.5 核对 Player Controller 当前时间契约、`APPROVAL.md` 的 supersession、`FINAL_ACCEPTANCE.md` 与最新自动测试，确保 Camera Apply 以 WorldClock 实体模拟秒为玩家基线。验证：Proposal/Design/Spec/测试记录均明确 LastSimulationDeltaSeconds、暂停冻结、倍率缩放、日历压缩率不直接乘入速度、全局 Time.timeScale 不变。

## 2. Pure Camera State and Mathematics

- [ ] 2.1 新增 `CameraModeStateMachine.cs`，只实现 `Resident`、`EnteringObserver`、`Observer`、`ReturningResident`、blocked settle/abort 与稳定模式切换完成。验证：EditMode 测试覆盖正常双向切换、过渡中重复请求忽略、不排队、反向切换拒绝、blocked abort 和清理后重初始化。
- [ ] 2.2 新增 `ObserverCameraMath.cs`，计算 yaw-only 平面移动基、归一化移动、俯仰/距离/地图边界 clamp 与 Pivot/Camera pose。验证：EditMode 测试覆盖 pitch 不改变水平方向、边界/zoom/pitch clamp、非有限输入拒绝、安全候选 pose。
- [ ] 2.3 扩展居民弹簧臂与 Camera 安全计算，覆盖最近有效障碍、安全距离优先、初始重叠 fallback、缓冲区饱和标记和最终路径验证。验证：EditMode 测试证明 NonAlloc 结果顺序不影响最近选择、饱和触发保守 fallback、障碍距离可低于 min distance、无 NaN/Infinity。
- [ ] 2.4 为新增 Camera 目录与脚本生成/保留有效 `.meta`，通过主程序集编译。验证：Unity Console 无新增编译错误，`dotnet build Hearthvale.Presentation.csproj --no-restore` 为 0 错误。

## 3. Input Maps, Ownership and Initialization Handshake

- [ ] 3.1 扩展 `Assets/_Project/Input/HearthvaleGameplay.inputactions`：Gameplay 保留 Move/Sprint，新增 ObserverCamera Move/Boost/Rotate/RotateModifier/Zoom 与 ModeControl ToggleObserver(V)。验证：EditMode 契约测试检查 Map/Action 名称、类型、绑定和资源 GUID 不变，并明确每个 Map 的唯一 Reader owner。
- [ ] 3.2 新增 `CameraInputReader.cs`，独占 ObserverCamera 与 ModeControl，管理回调、右键旋转状态、UI pointer、文本焦点、失焦清理和 held-V 释放锁存。验证：InputTestFixture 覆盖禁用清缓存、重启用当前设备一次采样、UI/text focus 隔离、失焦停止，不直接管理 Gameplay。
- [ ] 3.3 新增 `CameraSystemController.cs`，通过单一 `RequestToggle()` 接收 V/UI 按钮请求，协调 PlayerController.SetControlEnabled 与 CameraInputReader 权限，不直接操作 Action Map。验证：PlayMode 证明居民只有 Gameplay、观察只有 ObserverCamera、过渡两者均禁用，Map 所有权无交叉。
- [ ] 3.4 对 `PlayerController.cs` 做最小初始化握手修订：未初始化时 SetControlEnabled 记录权威请求；TryInitialize 应用该请求而非无条件 `_controlEnabled=true`/启用 Gameplay。验证：EditMode/PlayMode 覆盖 SetControlEnabled(false/true) 在初始化前调用，初始化后输入状态与请求一致。
- [ ] 3.5 验证 Player/Camera 初始化顺序：Player 先初始化、Camera 先初始化、配置失败请求禁用后 Player 后初始化。验证：三种顺序均得到同一默认居民权限；失败请求不会被 Player 初始化覆盖，也不出现临时 Gameplay 泄漏。
- [ ] 3.6 验证 W+Shift 持续按住的双向切换、单一输入源变化和 V 锁存：过渡期间均不主动移动，稳定后只按当前设备状态建立新意图；Move 与 Sprint 独立更新，按住 V 不重复切换。验证：PlayMode held-input 测试覆盖 Resident→Observer→Resident、W/Shift 单源变化、快速重复 V/按钮。
- [ ] 3.7 验证窗口失焦/恢复、文本输入焦点、鼠标滚轮/右键 UI 隔离和组件禁用清理。验证：PlayMode 证明失焦清除移动/旋转/缩放，恢复不重放，TMP InputField 中 WASD/V/滚轮不驱动游戏，pointer-over UI 不缩放，禁用后无 callback 残留。
- [ ] 3.8 实现 Camera 配置无效时的 fail-closed 控制降级与恢复：Gameplay/ObserverCamera/ModeControl 主动操作禁用，静态 Camera 安全，无部分订阅；有效重初始化后恢复默认居民权限。验证：PlayMode 覆盖无效配置、部分初始化失败、有效重初始化与输入恢复，WorldClock 不受影响。

## 4. Resident Camera and Formal-Village Occlusion

- [ ] 4.1 新增 `CameraRigController.cs`，在 LateUpdate 用 `Time.unscaledDeltaTime` 实现居民固定朝向平滑跟随、稳定 Camera 水平基和场景重载安全居民位姿。验证：PlayMode 测试玩家 walk/run/stop 时 Camera 位置连续、rotation 固定、`Camera.main == VillageCamera`、移动方向与 Camera 基一致。
- [ ] 4.2 实现固定容量 `SphereCastNonAlloc`/重叠查询弹簧臂，路径白名单排除 Player/Trigger/Water/Paths/SafetyBoundary；遍历有效命中选最近距离，初始重叠和缓冲区饱和回退到最后安全位姿。验证：PlayMode 覆盖建筑/树干/悬崖/桥、非有序命中、饱和 fallback、初始重叠恢复、无关 Collider 不触发、安全距离优先于 min distance。
- [ ] 4.3 迁移必要的 `Tree*`/Leaf/Canopy Renderer Bounds 遮挡检测和运行时材质克隆，记录所有原始 shared materials、RenderQueue、ShadowCastingMode、alpha/keywords。验证：正式 Village 树冠无 Collider PlayMode 测试通过，遮挡解除、切换 abort、组件禁用和场景卸载后全部 Renderer 完整恢复，无残留实例。
- [ ] 4.4 验证居民 Camera 最终运动路径：从上一安全位置到期望/实际位置进行碰撞检查，跟随、障碍消除恢复和物理合理的相机运动均不穿模。验证：PlayMode 在建筑、树林、桥与悬崖旁记录路径和最终位置，路径不清晰时停在最近安全点。
- [ ] 4.5 通过 Unity Editor 在 `Village/Camera` 与 `Village/Camera/VillageCamera` 配置正式 Camera System 引用、Player 目标、配置资产和碰撞参数。验证：场景未 DIRTY、无 Missing Reference；Camera 组件/路径正确；PlayerController.movementCamera 仍指向唯一 VillageCamera。
- [ ] 4.6 在正式 Camera Rig 定向测试通过后移除 `TemporaryPlayerFollowCamera` 场景组件并删除/退役脚本与 `.meta`，更新所有引用测试。验证：旧类型不存在、场景和 PlayMode 不再引用，当前玩家与摄像机组唯一。

## 5. Observer Camera, Transitions and Time Contract

- [ ] 5.1 实现观察 Pivot 平面移动、Shift 加速、右键 Mouse Delta 旋转、滚轮缩放、Pivot/距离/俯仰 clamp、地面探针和最终 Camera 碰撞路径。验证：PlayMode 证明玩家主动水平移动为 0、pitch 不改变方向、zoom/map 边界正确、建筑/地形旁不穿模。
- [ ] 5.2 配置首次观察总览并实现同场景会话最后有效观察位姿记忆；场景重载清空记忆。验证：PlayMode 覆盖首次总览、退出再进入恢复、reload 重回首总览、非法存储位姿被安全 clamp。
- [ ] 5.3 实现双向 Camera 位置/rotation 平滑过渡、碰撞安全目标、路径验证、arrival tolerance、blocked hard limit 与 abort/settle。验证：PlayMode 证明连续无穿模；持续阻挡在限定真实时间内收束/中止，不无限卡住、不强制穿模、不瞬移。
- [ ] 5.4 验证正确 World Runtime 时间契约：运行态经过真实时间后 `ΔTotalGameSeconds ≈ elapsedUnscaledRealSeconds × GameSecondsPerRealSecond × ScaleMultiplier`；暂停态 Δ 为 0。验证：PlayMode 在 1x/2x/4x/10x 与 Pause 下记录切换前后快照，paused/scale 不被 Camera 改成其他值，运行时日历继续推进，停止时不冻结世界。
- [ ] 5.5 验证 Camera 移动/旋转/缩放/过渡仅使用 unscaled client frame time，不写 `Time.timeScale`。验证：Pause 与 10x 相同真实时长下的 Camera 操作距离/过渡持续时间在容差内一致，WorldClock 推进独立符合 5.4。
- [ ] 5.6 验证过渡期间场景卸载、组件禁用、初始重叠与持久阻挡清理：不遗留输入、事件、过渡、透明材质或旧 Camera 驱动者。验证：PlayMode unload/disable/interrupt tests PASS；重新加载恢复居民模式与单一对象。
- [ ] 5.7 用正式 Game View 校准并记录居民俯仰/距离/FOV、观察 min/max zoom、总览 pivot/yaw/pitch/distance、Pivot bounds、过渡时长/hard limit、初始安全 fallback 和 Far Clip。验证：截图覆盖居民出生/行走与观察局部/全局，主村庄与功能区可辨认，配置最终值与证据一致。

## 6. Minimal Mode UI and Time-UI Preservation

- [ ] 6.1 新增 `RuntimeModeUI.cs`，在 `Village/DebugCanvas/ModePanel` 显示模式、切换提示、居民/观察操作说明和切换按钮；文本只在模式/过渡状态变化时更新。验证：EditMode 引用契约与 PlayMode 文本测试通过，现有时间/倍率/预览 UI 无重复或布局冲突。
- [ ] 6.2 将 ModePanel Button 的 `onClick` 接到与 V 相同 `RequestToggle()`；过渡期间按钮不可交互，配置失败显示不可用。验证：PlayMode 实际 `Button.onClick` 路径完成双向切换，快速重复点击不排队，不直接修改 Camera Transform 或模式字段。
- [ ] 6.3 保持 EventSystem 使用 `InputSystemUIInputModule`，现有 RuntimeDebugUI 时间/预览按钮继续通过实际事件路径工作；模式 UI 不在文本焦点/pointer-over 时泄漏滚轮/右键。验证：原有 UI PlayMode 回归 PASS，新增焦点/pointer/失败 UI 测试 PASS，TMP 资源范围不变。
- [ ] 6.4 保存居民、观察、切换中、配置失败、局部、全局和关键 UI 截图/帧元数据，并记录 Game View 分辨率与 Camera/UI 状态。验证：证据均为实际 PlayMode 画面，不是合成图；原时间/预览界面可辨认。

## 7. Scene Policy, Validator and Lifecycle Integration

- [ ] 7.1 演进 `RuntimeScenePolicy.cs` 与测试，只允许批准 Camera 类型在 `Village/Camera`/`Village/Camera/VillageCamera` 及 Mode UI 在批准 DebugCanvas 子树，继续拒绝第二 Camera/驱动者和临时跟随。验证：精确路径正/负向测试 PASS，错误类型与对象路径可定位。
- [ ] 7.2 演进 `VillageArtVillageValidator.cs` 与测试，检查唯一 Camera/AudioListener/EventSystem/WorldBootstrap/Player、正式 Camera 引用、Mode UI、旧临时组件不存在、输入配置和现有灯光/美术/边界约束。验证：正式 Village Validator 0 errors；负向测试对重复 Camera、错误路径、旧组件和无效 Camera 配置给出具体诊断。
- [ ] 7.3 更新场景/Player 完整性测试，保持场景路径、GUID、Build Settings 首位、PlayerSpawn、Camera 组件、UI、Input Action、PlayerController 控制权握手和初始化顺序一致。验证：重新打开、PlayMode load/unload/reload 后只有一套 Player/Camera/EventSystem/WorldBootstrap/Mode UI，无 Missing Script/Reference。
- [ ] 7.4 同步当前 Change 实际实施的长期技术边界到 `docs/TDD.md`、`docs/DECISIONS.md` 与 `docs/ROADMAP.md`，只记录批准且已验证事实；Camera 时间契约必须写入运行态推进/暂停态保持区别。验证：文档无未验收参数或虚假测试数字，与代码/Specs/证据一致，不改正式 Specs/历史归档。

## 8. Full Verification, Acceptance and Build

- [ ] 8.1 运行全量 EditMode suite，记录总数/通过/失败/跳过/耗时/XML hash；重点覆盖 state/math/config/init handshake/policy/validator/UI contract。验证：退出码 0，结构化结果与报告一致，既有 26 个 Ignored 理由仍有效且无新增无依据 Ignore。
- [ ] 8.2 运行全量 PlayMode suite，记录总数/通过/失败/跳过/耗时/XML hash；覆盖双模式、Map ownership、初始化顺序、held input、焦点、碰撞 fallback、材质恢复、真实时间推进、UI/reload/unload。验证：退出码 0，1 个 Explicit 图形采集保持明确豁免，Game View 采集另在实际 Editor 执行。
- [ ] 8.3 执行人工 PlayMode 验收脚本：居民 walk/run/follow，建筑/树林/桥/悬崖遮挡，局部/全局观察，连续切换，暂停/加速操作，UI/窗口焦点，有效/无效配置与重载。验证：用户或审核者逐项记录实际结果与截图；未执行项明确标为未验证，不以任务勾选代替人工验收。
- [ ] 8.4 重新生成当前工作树 Windows Development 构建，不得使用早于最终场景修改的旧 EXE 作为证据；启动构建产物完成 Village 加载、居民移动、观察切换/操作和 Console/Player log 冒烟。验证：构建成功、输出存在、EXE/Build hash/大小/时间记录、进程响应、无阻断异常。
- [ ] 8.5 执行资源/GUID/`.meta`/场景 hash、Input Actions、Build Settings、Packages/ProjectSettings 与 Git 范围审计；确认 OccaSoftware 受限资产仍 ignored/untracked。验证：场景 GUID 与首位不变，无新增包/ProjectSettings/第三方源/正式 Specs 修改，所有自研资源有唯一 `.meta`。
- [ ] 8.6 运行 `openspec validate --change phase1-camera-system --strict` 及 `openspec validate --all --strict`，保存原始输出。验证：退出码 0，Requirements/Scenarios 可解析，Camera 时间契约与现有 Player/World Runtime 不冲突；不修改正式 Specs/历史归档。
- [ ] 8.7 生成最终 Apply 报告并停止等待人工审核，列出修改文件、实际/预测差异、测试计数与路径、PlayMode/截图/构建证据、未验证项、风险、回滚说明和下一步。验证：Files 清单与实际 git diff/status 一致，不执行 Archive/Git add/commit/push。

## Workflow follow-up

- 在 Camera Apply 前单独取得 `phase1-player-controller` 的 Archive 与 Git 处理授权；若用户选择先归档并提交，再以该结果作为 Camera System 正式基线。该治理动作不属于本 Change 的实现任务。
- 本轮仅允许修订 Camera Planning 文档；不修改 Assets、Packages、ProjectSettings、正式 Specs 或历史归档。
- Camera Change 获得人工批准后才能进入 Apply；未批准前不得修改场景、Prefab、Input Actions、PlayerController 或其他工程文件。
- Apply 完成、自动与人工验收通过后，另行请求 Camera Change Archive 授权；不得仅因任务全部勾选而自动归档。
- Git add、commit、push 必须获得用户单独明确授权；OccaSoftware 受限源资源及包含其实际资产数据的派生文件必须在提交前复核为 ignored/untracked。
