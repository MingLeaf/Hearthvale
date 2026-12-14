# Design

## Context

See `proposal.md` for motivation. The implementation baseline is Git commit `dc6fd14` with `phase1-village-scene-replacement` archived as `openspec/changes/archive/2026-12-13-phase1-village-scene-replacement/`; its `44/44` tasks and verification report are complete. The current worktree contains only the tracked historical `docs/evidence/phase1-village-art-integration/VILLAGE_VALIDATION_REPORT.md` modification that the archived Change explicitly excluded from its scope. This Change must leave that unrelated dirty file untouched.

当前可复用事实：

- Unity `2022.3.62f3c1`、URP `14.0.12`、Input System `1.14.2` 已锁定；正式场景是 `Assets/_Project/Scenes/Village.unity`，GUID `48d50c9e36743b5478872439d8aacf31`，Build Settings 首位。
- 正式场景只有一个 `Village` 根、一个 `Village/Camera/VillageCamera` 主摄像机、一个 `Village/WorldRuntime`、一个 `Village/DebugCanvas` 和一个使用 `InputSystemUIInputModule` 的 `Village/EventSystem`。
- `Village/Spawn/PlayerSpawn` 位于 `(0.507, 0.091, -43.260)`，世界 Y 朝向 `19.290°`，当前只有普通 Transform。
- 当前 `RuntimeScenePolicy` 只精确允许 World Runtime、DayNightCycle、RuntimeDebugUI 和批准的 UGUI/EventSystem 类型；Player 与临时相机组件必须通过新增精确路径白名单接入。
- 项目碰撞由 734 个启用项目代理组成；作者 1173 个 Collider 全部禁用。双桥、水面、66 个悬崖、527 个树干、20 栋建筑、38 个大型道具和 4 段闭合 SafetyBoundary 已通过静态验证，但没有真实 CharacterController 通行结果。
- 现有 `RuntimeDebugUI` 的嵌入式 `DefaultInputActions` 只服务 UI。项目尚无独立 Gameplay Action Map、玩家 Prefab、Animator Controller、玩家脚本或玩家控制测试。

### Asset investigation performed for this proposal

`download/Ultimate Animated Character Pack.zip` 已存在：76,506,651 bytes，SHA-256 `A110049B6ADE0EDC5E155F76ED720126097E8CB834FF8AE44E2085D0A845E3D6`。包内 `License.txt` 明确为 CC0 1.0 Universal；包内 264 个条目包含 52 个 Blend、52 个 FBX、52 个 glTF、106 个 OBJ 和一个 Preview。正式村庄视觉使用 OccaSoftware 低多边形体系；本 Change 仍只选择一个 Quaternius 中世纪居民，不混入 Orient/现代角色。

本次在仓库外临时 Unity 工程中实际导入候选 `Worker_Male.fbx` 调查，未修改 Hearthvale 工程：

- 源文件 2,259,980 bytes，SHA-256 `66319EBF1151FFADA21B43F59896B962133F823BB9F4DFF647DBD1A644DB6A34`。
- 骨架为 1 个 SkinnedMeshRenderer、23 个骨骼，包含 `CharacterArmature/Bone` 及 Foot/Hips/Torso 等层级。
- Generic Avatar 可生成且 `isValid=true`；强制 Humanoid 时虽然 Avatar 对象可生成，但 `isHuman=false`，且动画导入不稳定。故选择 Generic Avatar 与同一骨架自带动画，不做跨角色 Humanoid retarget。
- Unity 原始导入 Bounds 为 size `(1.784779, 3.390919, 1.388595)`，center `(0.005757, 1.620053, 0.188710)`，说明源模型约 3.39 m 高且脚底相对 Pivot 有少量偏移，必须在 Prefab Visual 层缩放、落地校准，不能直接放入村庄。
- 17 个动画均成功导入。所需片段：`CharacterArmature|Idle` 4.167 s、`CharacterArmature|Walk` 1.25 s、`CharacterArmature|Run` 0.875 s；三者默认 `isLooping=false`，必须在 Animator 中显式设为循环。
- glTF 通道检查显示 Idle/Walk/Run 的根 `Bone` 与 `Hips` 平移变化为零；Unity Animator 仍关闭 Apply Root Motion，以保证 CharacterController 是唯一水平位移来源。
- 默认 FBX 生成 6 个材质槽 `Vest/Skin/Pants/Shirt/Hat/Face`，全部使用 Built-in `Standard` Shader 且无纹理。直接用于 URP 不可接受，必须重映射到项目自有 URP Lit 材质。

推荐角色为 `Worker_Male`：其短上衣、背心、裤装和帽形最接近当前中世纪居民用途，轮廓与 Low Poly 村庄可协调。具体视觉高度、朝向、脚底偏移、材质色和动画脚滑仍以 Apply 的 Unity 实测为准。

## Goals / Non-Goals

**Goals:**

- 建立一个可实际游玩、可测试、可回滚的居民角色最小闭环。
- 让输入、移动意图、CharacterController 碰撞、实际位移和动画表现有单一清晰的数据流。
- 让玩家能在正式 Village 中完成连续桥面通行、障碍阻挡与各功能区接近验证。
- 保持现有 Village、World Runtime、EventSystem、MainCamera、GUID、Build Settings 和正式 Specs 的稳定边界，只做本 Change 必需的窄改。

**Non-Goals:**

- 不定义正式摄像机取景、旋转、缩放、双模式或 Cinemachine 架构。
- 不建立居民/观察模式管理器、NPC Runtime、NavMesh、交互、存档或通用角色框架。
- 不将 `PlayerSpawn`、WorldClock 或 EventBus 改造成第二套系统。
- 不把源模型缩放、Generic Avatar 或临时相机适配包装成下一阶段的长期接口。

## Decisions

### D-PC-001: 使用一个 Thin Player Slice，复用现有 Presentation 程序集

玩家代码放在 `Assets/_Project/Scripts/Presentation/Player/`，继续属于现有 `Hearthvale.Presentation` 程序集。现有程序集已引用 Unity、Input System、URP 和 UGUI，且 TDD 已将玩家控制归入 Presentation；本轮没有稳定到需要独立运行时程序集的新模块边界，因此不新增 `Hearthvale.Player` 程序集，避免产生空抽象和额外依赖管理。

职责边界：

- `PlayerInputReader`：拥有 Gameplay Input Actions、输入启用/禁用和状态清理；不计算世界移动。
- `PlayerLocomotionMath`：纯计算，负责输入 magnitude clamp、摄像机平面基向量、目标速度、加减速、转向和有界结果；不访问场景或输入设备。
- `PlayerMotor`：拥有 CharacterController、水平速度、垂直速度、重力、贴地和实际位移采样；不读取输入。
- `PlayerAnimationDriver`：只读实际运动状态驱动 Animator；不使用期望输入冒充运动。
- `PlayerController`：场景生命周期与编排者，连接输入、计算、motor、animation 和 spawn；不拥有权威游戏时间。
- `TemporaryPlayerFollowCamera`：仅调整现有主摄像机位置的临时测试适配器；不读取输入或改变相机朝向。它可读取玩家 Transform 做头部/躯干遮挡射线，并把命中的场景碰撞代理映射到可视 Renderer 进行临时透明淡出/恢复。
- `PlayerMovementConfig`：ScriptableObject 静态参数，保存经实测的最终控制数值；不保存运行时可变权威状态。

依赖方向仅在本 Change 内保持 `PlayerController -> InputReader/Motor/AnimationDriver/MovementConfig` 和 `TemporaryPlayerFollowCamera -> Player transform + scene collider/visual renderer lookup`；遮挡表现不得反向修改玩家位置、输入或世界权威状态。玩家只读 WorldRuntimeSession 的模拟步长与快照，不引用 Agent/Cognition，也不被 NPC Runtime 设计盗用。

替代方案：把所有逻辑塞入一个大型 `PlayerController`。这会降低可测试性和职责清晰度，且未来对话/控制权门控会继续膨胀。拆成大量接口或新程序集则超出当前 MVP，故不采用。

### D-PC-002: 固定稳定场景路径与 RuntimeScenePolicy allowlist

正式玩家 Prefab 根实例路径为 `Village/Player`，其根挂载 CharacterController、输入、控制、motor、animation 适配；唯一 `Animator` 位于 `Village/Player/Visual`，其下为模型/骨架。临时跟随组件只允许位于 `Village/Camera/VillageCamera`。Prefab 源为 `Assets/_Project/Prefabs/Player/Player.prefab`。

`RuntimeScenePolicy` 仍保持“未知 MonoBehaviour 一律失败”，只增加上述路径与职责的精确条目，不改为“任意 Player 标签”或“任意 Animator 放行”。新增负向测试保证第二玩家、错路径 Animator/Rigidbody、额外摄像机控制器和非玩家 Animator 被拒绝。

替代方案：从 Policy 中排除整个 Player 子树。这样会允许 NPC 脚本、摄像机控制或未批准状态机藏入 Player 下，违反当前工程失败关闭原则，故不采用。

### D-PC-003: Gameplay Input Actions 是独立项目资产

新增 `Assets/_Project/Input/HearthvaleGameplay.inputactions`，Action Map 名为 `Gameplay`：

| Action | Type | Binding | Consumers |
| --- | --- | --- | --- |
| `Move` | Vector2 | WASD | Player movement |
| `Sprint` | Button | Left Shift | Walk/Run selection |

未来 `Interact`、对话文本和 UI focus 只预留控制权边界，不创建未使用 action。现有 EventSystem 的 UI 输入保持独立；调试 UI 的按钮不会生成 Move/Sprint。

Input Reader 在 `OnEnable` 和显式控制权启用时激活 Gameplay map；在 `OnDisable`、`OnDestroy` 和显式禁用时先关闭 map、清除缓存值并撤销 action callbacks。PlayerController 的控制禁用幂等，禁用期间不接受旧值。恢复时以当前物理设备状态建立新的输入意图，不重放禁用前的缓存；若 W/A/S/D 或 Left Shift 在恢复时仍被按住，允许在 map 启用后的下一输入更新按当前键态重新开始移动或 sprint，但不得保留旧 callback、旧方向或旧 sprint 标志。对应测试必须覆盖“按住键禁用，再按住恢复”的路径。

替代方案：轮询键盘静态 API。该方案绕过 Action Map、未来 rebinding 和 UI/模式切换，不可采用。使用生成式 C# wrapper 也可行，但当前两个 action 的边界很小，序列化 Action Asset 加显式配置校验更少生成文件；若实现中发现运行时字符串查找错误不可在编辑期暴露，则优先改为生成的强类型 wrapper，而不是放宽失败关闭。

### D-PC-004: Camera-relative locomotion 使用可测试纯计算和 CharacterController

每帧输入流：

1. `PlayerInputReader` 提供 `Move` 与 `Sprint`。
2. `PlayerController` 将输入与主摄像机世界 forward/right 传入 `PlayerLocomotionMath`。
3. forward/right 先投影到水平面并在可容忍范围内归一化；输入 `Vector2.ClampMagnitude(1)` 后组合。
4. 目标速度为 `walkSpeed` 或 `sprintSpeed`；水平速度用 `MoveTowards` 加速/减速。
5. 朝向只在非零方向时用有界 `RotateTowards`/Slerp 平滑转向。
6. `PlayerMotor` 把水平速度与重力组合，每个子步调用一次 `CharacterController.Move`。
7. 实际位移由 Move 前后位置差投影到水平面并除以 `deltaTime`，作为动画速度依据。

Camera projection 近零时，计算返回本帧零移动并记录一次可诊断警告，不产生 NaN。摄像机 forward/right 基向量每帧只求解一次并供方向、转向和速度计算共同使用，单帧内不得重复得到不一致的平面坐标基。斜向键盘输入必须 clamp 到单位长度；模拟量输入可小于 1。

CharacterController 不挂 Rigidbody；不通过 Transform 直接推进水平位置。重力初始值约 `-25..-30 m/s²`，贴地时保留小向下速度帮助 `isGrounded` 稳定。无跳跃、攀爬、游泳或空中控制设计。

最终生产参数必须在 Apply 中测量并写入证据：

- Visual 目标身高约 `1.75–1.85 m`，由原始 3.39 m Bounds 缩放并对照门洞/道具复核。
- CharacterController Height、Radius、Center、Skin Width、Step Offset、Slope Limit 以模型包围体、桥面和实际台阶/坡面调校。
- Walk/Sprint 速度优先匹配动画步幅以减少脚滑，再按村庄尺度微调；不直接采用 Unity 默认值。
- 初始候选只用于标定：约 `1.8 m` Height、`0.30–0.36 m` Radius、`0.90 m Center`、`0.25–0.35 m Step Offset`、约 `45°` Slope Limit、`0.02–0.04 m` Skin Width、Walk `1.7–2.4 m/s`、Sprint `4.0–5.8 m/s`；实测后记录单一批准值。

替代方案：Rigidbody + CapsuleCollider。该方案增加连续碰撞、物理材质和外部力生命周期，未提供本切片需要的能力，故不采用。

### D-PC-005: 动画由实际位移驱动，Root Motion 关闭

`Assets/_Project/Animations/Player/PlayerLocomotion.controller` 使用一个 1D Locomotion Blend Tree，参数为 `Speed`（m/s）：

- `0` → Idle。
- 实测 `walkSpeed` → Walk。
- 实测 `sprintSpeed` → Run。

Idle/Walk/Run 三个导入子片段均显式 Loop Time；Animator 的 Apply Root Motion 关闭。`PlayerAnimationDriver` 每帧只接收 `actualHorizontalSpeed`、是否 grounded 和 deltaTime，使用有阻尼的 `Animator.SetFloat` 保持平滑；不使用 raw input 直接切换 Run，因此被建筑阻挡时实际速度下降，动画也随之下落。

若源码 clip 的循环接缝仍被实测判定不合格，才允许在项目内制作必要的循环后处理副本；不擅自修改第三方 FBX。Animator Speed 在初始化、出生重置和场景重载时必须显式归零或从实际速度重新采样，禁止保留上一会话值造成首帧满速 Run/速度尖峰。禁止 IK、fight clips 和复杂 action state machine。

替代方案：按输入直接切换 Idle/Walk/Run。该方案会在角色被阻挡或滑行减速时错误地显示奔跑，不可采用。

### D-PC-006: 采用一个市民候选并进行受控缩放/材质重映射

正式导入范围：

- `Assets/ThirdParty/Quaternius/UltimateAnimatedCharacterPack/Models/Worker_Male.fbx`
- `Assets/ThirdParty/Quaternius/UltimateAnimatedCharacterPack/License.txt`
- 必要目录和 `.meta`

不导入其他 51 个角色、Blend、OBJ、glTF、Preview 或示例资产。第三方 FBX 保持原样。其临时导入实测存在 `+Z/-Z` 朝向和 Pivot 偏差、3.39 m 原始高度以及 Built-in Standard 材质，均只在项目 Prefab/材质层修正。

Player 根节点保持单位缩放，CharacterController 与模型表现分离。Prefab Visual 子节点集中承担全部模型缩放、朝向修正和脚底 Y 偏移（初始参考约 `0.53`，最终以 Unity 实测为准）；Player 根、CharacterController、Animator 参数和运动单位保持世界米制。Idle、Walk、Run 三种状态均需检查脚底接触、脚滑、循环接缝和过渡。六个材质槽建立项目自有 URP Lit 材质，采样当前角色色彩；没有纹理，不把不存在或错误的纹理接到 URP 通道。

若 Unity 的 `materialImportMode=None` 能保留六个槽位，则优先完全不生成 Standard 材质；否则仅允许生成被 Prefab 立即替换且不进入正式运行的临时派生材质，并记录清理/忽略策略。任何粉色材质、缺失 slot 或 Built-in Shader 均阻塞验收。

替代方案：直接使用 FBX 自动材质或重新导出源资源。前者不兼容 URP，后者修改第三方源且引入不必要格式转换，故不采用。

### D-PC-007: Spawn、生命周期和场景重载由玩家实例自身管理

正式 `Village/Player` 是一个 Prefab 实例。PlayerController 序列化引用 `Village/Spawn/PlayerSpawn`，并在初始化时：

1. 校验 Spawn 路径和唯一性。
2. 将玩家根位置/朝向对齐 Spawn。
3. 用胶囊/射线贴地校正，允许小量向上偏移后由重力落地。
4. 清空水平/垂直速度，初始化输入和 Animator。

运行时不在 WorldBootstrap 中创建玩家，也不新增第二 Bootstrap。World Runtime 和玩家是并列的单场景 owner。场景卸载时 PlayerController/Reader 的 `OnDisable`/`OnDestroy` 释放 action callbacks、停止输入并清空所有缓存；不保留静态玩家实例或跨场景委托。

控制权 API 只供未来模式/UI 调用，不包含模式状态机。实体保留但控制禁用时，水平和输入停止，重力仍可保持有效贴地；未来观察模式可复用这一行为。

替代方案：把 Player 的创建/销毁塞入 WorldBootstrap。这样会让权威时间 owner 承担玩法对象生命周期，违反单一职责，不可采用。

### D-PC-008: WorldClock 是玩家帧模拟时间来源

玩家不建立第二份时钟。`WorldRuntimeSession.Advance(unscaledRealDelta)` 在一次权威推进中将本次已提交的日历秒增量除以会话初始化时的 GameSecondsPerRealSecond，得到实体模拟秒。1x 下 1 真实秒对应 1 实体模拟秒、当前配置的 60 日历秒。实体只随选定倍率加速；暂停时为 0。`PlayerController` 只读取该 `LastSimulationDeltaSeconds` 与快照倍率，不再次组合 real delta 和 scale。WorldClock 的 pause/scale 不写入全局 `Time.timeScale`。

因此：

- 暂停模拟时，玩家水平移动、重力、转向、碰撞推进和 Animator 播放全部冻结；恢复后从当前输入重新推进。
- `2x/4x/10x`同时缩放玩家位移、重力、转向、加减速与动画播放速率；不建立第二份玩家时钟。
- `PlayerMotor` 对放大后的 delta 使用有上限的运动子步，降低 `10x` 下穿透薄碰撞体的风险。
- Debug UI 按钮路径与 Gameplay Action Map 完全分离。
- 未来居民/观察模式切换调用控制权门控；观察模式仍可保留玩家实体但禁用输入。
- 未来对话/UI focus 必须在对应 Change 中显式禁用 Gameplay map；本 Change 只提供接口和生命周期测试，不抢先实现 UI focus 管理器。

替代方案：继续让玩家使用独立 real-time delta，或全局修改 `Time.timeScale`。前者与当前游戏时间控制语义冲突；后者会影响无关渲染/引擎系统并形成第二套时间耦合。两者均不采用。

### D-PC-009: 临时相机跟随是最小观测试配，不是下一阶段架构

现有主摄像机保持路径 `Village/Camera/VillageCamera`。Apply 可添加 `TemporaryPlayerFollowCamera`，仅执行：

- 在 LateUpdate 以固定世界空间 offset 跟随玩家位置。
- 保持 Apply 记录的固定世界旋转与 FOV。
- 不读取输入、不做缩放/旋转/碰撞推进/模式切换。
- 从摄像机向玩家头部和躯干执行有限距离射线，只接受建筑、树木、道具、桥和大障碍的碰撞代理。
- 通过名称与 world bounds 邻近距离把碰撞代理映射到 `AuthorLayout/Visual/FullScene` 对应 Renderer；对没有树冠碰撞几何的 `Tree*` 可视 Renderer，用摄像机到头部/躯干线段的 Bounds 相交作为补充检测。仅运行时克隆 URP Lit 材质做平滑透明，离开遮挡后恢复原材质、RenderQueue 与阴影。
- 禁用或销毁时恢复保存的相机 Transform，并还原全部临时透明材质。
- 若原 VillageCamera rotation/FOV 与固定 offset 仍无法提供基本可用取景，停止该临时方案并报告参数问题，不擅自扩展成自由旋转、缩放或正式 Camera System。

若固定 offset 取景仍不足以检查玩家，可加一个仅在 Scene View 使用的调试 Gizmo，不扩展为可操作摄像机。下一 Camera System Change 必须明确替换/删除临时组件，也不得从它继承接口承诺。

替代方案：安装 Cinemachine 或实现 orbit/follow controller。超出本轮范围且引入包依赖，不可采用。

### D-PC-010: 验证分为纯计算、场景契约、运行集成和人工通行四层

1. **EditMode 纯计算**：输入 clamp、摄像机 orientation、斜向速度、速度/加速度、转向、退化投影、动画状态映射。
2. **EditMode 场景/资源契约**：场景 GUID、Build Settings、唯一对象、玩家 Prefab/路径、角色 FBX/license、Generic Avatar、三个 clip 循环、URP Lit 材质、Input Actions 名称、无旧输入 API、RuntimeScenePolicy 正反例、World Runtime 引用不变。
3. **PlayMode 集成**：真实场景加载、出生/贴地、键盘或 Input System 注入移动、碰撞阻挡、横向速度/动画一致性、暂停/倍率联动、场景重载、监听器清理。
4. **人工通行验收**：实际操作真实玩家并录屏/记录关键测量；自动测试不能替代连续桥面、建筑阻挡、水域/悬崖边界与全区域体验。

人工脚本必须覆盖：出生 Idle；WASD 八方向；Walk；Sprint；转向；正常道路；两座桥双向连续通行；建筑/树/箱笼/长椅阻挡；水域/悬崖/SafetyBoundary 不可穿越；六个功能区；17 锚点接近；Debug UI Pause/Resume 和倍率；场景重载。截图只作空间/视觉辅助，连续动作要有实际 Play Mode 运行记录。开始 Apply 时还要审计上一阶段 26 个 Ignored 测试的名称与原因；不得无依据新增 Ignore、删除有效测试或改变既有测试断言来制造通过。

### D-PC-011: 静态碰撞暴露的问题只做局部修复

现有碰撞是项目自有代理，但静态穿行/站立检查不等同于 CharacterController。运行验证若发现以下问题，按最小改动处理：

- 桥/路/地面接缝有间隙：扩展或重叠局部 MeshCollider 顶点/代理，不重建视觉。
- Step Offset 被装饰物或阈值阻挡：修正错误 CloseBy/Blocking Proxy 或调整 Player 参数，不直接穿墙。
- 水面或 SafetyBoundary 有缝：补一个与现有边界/岸线重叠的 Collider 段。
- 建筑或树干代理过度侵入道路：缩小局部代理到实际 Collider，不动作者 FBX/视觉。

所有修复都要记录 object path、修改前后 bounds、Player radius/height 和复测结果；若需要大范围重做布局或修改第三方资产，停止并另提 Change。

### D-PC-012: 预期文件范围

新增：

- `Assets/ThirdParty/Quaternius/UltimateAnimatedCharacterPack/`：一个 FBX、License 和元数据。
- `Assets/_Project/Input/HearthvaleGameplay.inputactions`。
- `Assets/_Project/Configs/PlayerMovementConfig.asset`。
- `Assets/_Project/Scripts/Presentation/Player/`：输入、计算、motor、animation、controller、临时相机和配置类。
- `Assets/_Project/Prefabs/Player/Player.prefab`。
- `Assets/_Project/Materials/Player/*.mat` 与目录元数据。
- `Assets/_Project/Animations/Player/PlayerLocomotion.controller` 与目录元数据。
- 新的 EditMode/PlayMode 测试与测试资源，或对既有测试文件的窄改。
- `docs/evidence/phase1-player-controller/` 中的基线、资源审计、自动结果、运行脚本、碰撞发现、截图/录屏索引和验证报告。

修改：

- `Assets/_Project/Scenes/Village.unity`：增加唯一玩家实例和临时相机适配组件；不改场景 GUID/Build Settings。
- `Assets/_Project/Scripts/Presentation/RuntimeScenePolicy.cs`：精确白名单。
- `Assets/_Project/Tests/EditMode/Hearthvale.ProjectFoundation.EditModeTests.asmdef` 与 `Assets/_Project/Tests/PlayMode/Hearthvale.ProjectFoundation.PlayModeTests.asmdef`：仅在编译所需时增加既有 Input System/测试引用；不升级包。
- `docs/THIRD_PARTY_ASSETS.md`、`docs/TDD.md`、`docs/DECISIONS.md`、`docs/ROADMAP.md` 与必要的 Current Change 摘要/证据索引：在 Apply 实测后同步实际结果。

不修改：

- `Packages/`、`ProjectSettings/`、OccaSoftware 源资源、正式 Specs、历史归档、用户无关脏文件。
- 现有 WorldClock/EventBus/WorldBootstrap 的时间契约，除非运行验证发现与本 Change 明确冲突；若冲突先停止并报告。

## Risks / Trade-offs

- [源模型 3.39 m 高，代码/控制器若直接用原始单位会明显过大] → 在 Visual 子层做单一均匀缩放并在正式门洞/道具旁实测；CharacterController 参数按最终世界尺寸独立设置，保存视觉/物理 bounds 证据。
- [Generic Avatar 的自动 Humanoid 不可用] → 固定 Generic 与同骨架 clip，不承诺跨角色 retarget；测试 Avatar valid、clip 和 Animator 绑定，避免下一阶段误以为可共享 NPC 骨架。
- [相机跟随会掩盖真实输入或超出本 Change 边界] → 组件只允许固定 offset 位置跟随，禁止旋转/缩放/输入；使用精确 Policy allowlist 和移除测试。
- [CharacterController 在 734 个项目代理上可能被 MeshCollider 接缝、台阶或装饰物卡住] → 先跑标准化桥/道路/入口脚本，再做实际全图走查；只修复被证据定位的局部代理。
- [动画无 Root Motion 且速度与步幅不匹配] → 以实际位移驱动动画并标定 walk/sprint 速度，使用循环 clip 和阻尼；不通过提高播放倍率隐藏脚滑。
- [输入禁用后仍可能保留旧 callback/旧值] → Reader 与 Controller 双重状态清理，PlayMode 重载和按住键禁用测试，任何重复 callback 或残余运动均失败。
- [暂停/倍率契约容易与游戏暂停混淆] → 明确玩家模拟 delta 由 WorldClock 派生；暂停时断言玩家位置与动画播放冻结，倍率时断言实际位移和播放速率随倍率变化。
- [RuntimeScenePolicy 扩展过宽] → 只按稳定路径和职责加白名单，并增加未批准第二玩家/任意 Animator/相机输入控制器反例。
- [玩家可能被 Spawn 附近桥/道路接缝或水面代理卡住] → 启动时贴地、半径检查、短时重力沉降；失败关闭并报告具体承载 Collider，不静默传送过关。
- [真实移动证据容易退化为截图] → 记录连续 Play Mode 操作/录屏、速度与位置日志、重载与碰撞结果；截图必须标注辅助性质。
- [本次临时 Unity 调查文件位于仓库外，可能被误当正式导入] → 正式 Apply 重新按批准目录导入并生成 `.meta`，调查 JSON/临时工程不计入工程或 Git。

## Migration Plan

1. 记录 Apply 前 Git HEAD、status、场景/配置/第三方 GUID、Unity/Package 版本和用户无关脏文件；保存场景 `.meta` 与 Prefab 路径基线。
2. 更新 Proposal/Tasks 的人工批准状态后，仅在批准范围内执行。先通过 Unity 导入最小字符资源，验证 license、FBX hash、Generic Avatar、clip loop/root 行为、脚底和材质槽。
3. 建立 URP Lit 材质与 Player Prefab，实测并写入 Visual 缩放、脚底偏移、CharacterController 参数和输入配置。
4. 创建 Input Actions、玩家目录脚本与测试；先运行纯计算/契约测试，再接入场景。
5. 在 Village 增加唯一 `Village/Player` 实例、PlayerSpawn 引用和临时相机适配；扩展 RuntimeScenePolicy 精确 allowlist。
6. 运行 EditMode/PlayMode 全套、场景加载、重载、暂停/倍率、输入清理和 World Runtime 回归；修复被测试证实的窄缺陷。
7. 按人工脚本在 Unity Editor 实际操作并记录视频/日志，完成两桥、全区域、障碍、水域/悬崖/边界和 17 锚点接近验证。
8. 生成证据索引和验证报告，区分已验证、未验证、局部碰撞修复与遗留风险；更新长期文档中已实际验证的部分。
9. 停止并等待人工审核。未经新的明确指令不进入 Archive/Git 提交；回滚时移除玩家 Prefab/实例、临时相机适配、新增玩家输入/脚本/材质/动画/测试，并恢复 RuntimeScenePolicy 与 Village 场景基线。

## Open Questions

无会改变当前规格、方案或任务拆分的问题。最终缩放、朝向、脚底偏移、CharacterController 参数、walk/sprint 速度、相机 offset 和任何现场发现的局部碰撞修复属于 Apply 必须实测的数据，不在 Proposal 中虚构。