# Tasks

## 1. 批准、基线与回滚

- [x] 1.1 在 Apply 开始前复核 `docs/ROADMAP.md` 将 `phase1-player-controller` 列为当前 Change，并确认用户已明确批准本 Proposal、Delta Specs、Design 与 Tasks；若不满足则停止，不以本任务清单代替人工批准。验证：记录批准来源、日期、范围与 `docs/ROADMAP.md` 当前 Change 行。
- [x] 1.2 记录 Apply 基线：Git HEAD、`git status --short --branch`、唯一无关脏文件、Unity `2022.3.62f3c1`、URP `14.0.12`、Input System `1.14.2`、场景 GUID、Build Settings、World Runtime/Camera/EventSystem/PlayerSpawn 路径、第三方 ZIP/FBX/license SHA-256；写入 `docs/evidence/phase1-player-controller/BASELINE.md` 并逐项复核。验证：基线文档值与只读命令输出一致，且未修改基线调查对象。
- [x] 1.3 备份 `Assets/_Project/Scenes/Village.unity` 与 `.meta` 到 Change 证据目录的非 `.unity` 扩展名文件，记录 SHA-256、大小、Git HEAD 与 Runtime 绑定摘要；同时记录 Player Prefab/Material/Animator/Input 目标路径在 Apply 前的存在状态。验证：备份哈希与源文件一致，Unity 未将备份导入为场景。
- [x] 1.4 编写 `docs/evidence/phase1-player-controller/ROLLBACK.md`，列出玩家资源、输入资产、Prefab、场景实例、Policy 和测试的撤销顺序及场景/World Runtime 恢复方法。验证：按文档逐项检查回滚目标存在或明确标记为计划新增，范围不超过本 Change。
- [x] 1.5 审计 Apply 前的 `Packages/`、`ProjectSettings/`、OccaSoftware 源资源、正式 Specs、历史归档和用户无关脏文件，建立不得修改清单；写入基线证据。验证：`git status` 与文件哈希对比只显示预期范围。

## 2. 角色资源、Avatar、材质与动画资源

- [x] 2.1 从现有 `download/Ultimate Animated Character Pack.zip` 仅提取 `FBX/Worker_Male.fbx` 与 `License.txt` 到 `Assets/ThirdParty/Quaternius/UltimateAnimatedCharacterPack/` 的规定路径，使用 Unity Editor 生成/保留必要 `.meta`；不导入其他模型、Blend、OBJ、glTF 或 Preview。验证：目标目录只含批准文件与 `.meta`，FBX SHA-256 为 `66319EBF1151FFADA21B43F59896B962133F823BB9F4DFF647DBD1A644DB6A34`，许可文本仍为 CC0 1.0。
- [x] 2.2 配置所选 FBX 为 Generic Avatar、`CreateFromThisModel`，保留 17 个项目内可用 clip 但正式 Animator 只引用 Idle/Walk/Run；将三个正式 clip 显式设为 Loop Time，Animator Apply Root Motion 关闭。验证：Unity 中 Avatar `isValid=true`、`isHuman=false`，clip 名/长度与设计证据一致，三个 clip `isLooping=true`，Root Motion 不贡献位移。
- [x] 2.3 在 Unity 中实测所选模型的最终 Bounds、Pivot、脚底最小 Y、正面方向和原始 3.39 m 高度；保持 Player 根单位缩放和 CharacterController 独立，在 Prefab Visual 子层确定单一均匀缩放、脚底 Y 偏移和朝向校正，使视觉身高约 `1.75–1.85 m` 且与门洞/箱笼比例合理。验证：把实测值写入资源证据，并在 Idle/Walk/Run 三种状态检查脚底，Play Mode 中不悬空/穿地、不产生明显状态间偏移并面向移动方向。
- [x] 2.4 为 `Vest/Skin/Pants/Shirt/Hat/Face` 建立项目自有 URP Lit 材质，保留原材质槽顺序并使用实测批准色；不得留下 Built-in Standard、空材质槽或粉色材质。验证：测试遍历玩家 Renderer，所有 shader 为 URP Lit，材质非空且无未批准纹理引用。
- [x] 2.5 建立 `Assets/_Project/Prefabs/Player/Player.prefab` 和 `Assets/_Project/Animations/Player/PlayerLocomotion.controller`：Prefab 内唯一 Animator、一个 SkinnedMeshRenderer、无 Rigidbody/额外 Camera/Light/业务脚本，Controller 使用 Idle/Walk/Run 1D Blend Tree。验证：EditMode Prefab 契约测试通过，Material/Animator/clip/avatar 引用无缺失，重复打开工程不重建或丢失 GUID。
- [x] 2.6 更新 `docs/THIRD_PARTY_ASSETS.md`，记录资源显示名/作者/CC0/来源 ZIP、FBX/license SHA-256、文件大小、导入白名单、Generic Avatar、17 clip 清单与正式使用的 3 clip、Git 策略和不修改源文件规则。验证：文档中的路径、哈希和计数与 Unity/文件系统实测一致，且没有把未导入资源写成已导入。

## 3. Gameplay Input System

- [x] 3.1 创建 `Assets/_Project/Input/HearthvaleGameplay.inputactions`，包含 `Gameplay` Action Map、`Move` Vector2 WASD 与 `Sprint` Button Left Shift；不创建 Interact、对话或占位 action。验证：Input Action Asset 可由 Unity 打开，Action/Binding 名称和类型符合表，EventSystem 的 UI 输入资产保持独立。
- [x] 3.2 实现 Player Input Reader：序列化 Gameplay Action Asset、缓存 `Move`/`Sprint`、显式 `SetInputEnabled(bool)`、`OnEnable`/`OnDisable`/`OnDestroy` 对称订阅与释放，并在禁用时清除缓存值和所有 callback。恢复时以当前设备键态建立新意图，不重放旧缓存。验证：EditMode/PlayMode 测试覆盖缺失 asset、重复 enable/disable、按住键禁用后仍按住恢复、callback 数量和无旧方向/旧 sprint 状态。
- [x] 3.3 在 `PlayerController` 实现幂等控制权边界，控制禁用时拒绝 stale input、停止主动水平移动但允许 motor 继续保持重力/贴地；恢复时使用当前设备值建立新意图。验证：PlayMode 按住 W+Shift 禁用/恢复测试中，禁用后无残余位移，恢复后无旧 sprint 状态。
- [x] 3.4 增加 Input System 契约测试：没有 legacy `Input.GetAxis`/`Input.GetKey`/Input Manager 调用，Gameplay map 只含批准 action，禁用状态与 EventSystem/UI 输入互不重复。验证：目标 EditMode 测试通过，并扫描 `Assets/_Project/Scripts/Presentation/Player/` 无旧 API。
- [x] 3.5 在 `docs/TDD.md` 与 `docs/DECISIONS.md` 记录已批准的输入、控制权、UI focus 预留和玩家/WorldClock 时间分层；不把未来对话或模式管理器写成已实现。验证：文档与实际 action/lifecycle 实现一致，并明确 `Interact`/UI focus 留给后续 Change。

## 4. 移动计算、CharacterController 与动画驱动

- [x] 4.1 实现可测试的 Player Locomotion Math：输入 `ClampMagnitude(1)`、主摄像机 forward/right 的每帧单一平面基向量投影与归一化、目标速度、加减速、平滑转向和 degenerate camera 安全结果；不访问 Unity 场景/输入设备。验证：EditMode 覆盖单方向、斜向、模拟量、两种相机 yaw、稳定平面基、零投影、NaN/Infinity 防护和速度上限。
- [x] 4.2 实现 Player Motor：唯一 CharacterController.Move 路径、水平速度、重力、贴地、碰撞前后位移采样和 `actualHorizontalSpeed`；不得以 Transform 直接推进水平位置或挂 Rigidbody。验证：EditMode/PlayMode 测试与静态扫描证明无绕过路径，贴地/重力/阻挡状态可观察。
- [x] 4.3 创建 `PlayerMovementConfig` 静态参数资产，包含 walk/sprint speed、accel/decel、turn rate、gravity、grounded stick、CharacterController 尺寸/step/slope/skin 和 Animator damping；字段有合法性校验。验证：EditMode 非法/缺失/边界参数测试通过，运行时无效配置可见失败而不静默使用默认值。
- [x] 4.4 实现 Player Controller 的每帧顺序：读取输入 → 摄像机相对计算 → motor 更新 → actual speed → animation；输入禁用只影响控制意图，不重置 World Runtime 或 Animator 全局状态。验证：PlayMode 中角色移动路径、速度和动画参数与同一帧的 motor 状态一致。
- [x] 4.5 实现 Player Animation Driver：Animator 参数 `Speed` 只取 actualHorizontalSpeed，使用 config damping 平滑；运动为零显示 Idle，walk/sprint 分别映射，阻挡时不得保持满速 Run。初始化、出生重置和场景重载显式从零/当前实际速度初始化，禁止旧 Animator 值造成速度尖峰。验证：PlayMode 观察加 Animator 参数断言覆盖 Idle→Walk→Run→阻挡/停止、重置首帧以及步频/脚滑/循环接缝记录。
- [x] 4.6 为 locomotion math、config、motor 状态和 animation state 增加 EditMode 测试，并在同一组内记录目标玩具矩阵结果。验证：目标测试全部通过，失败信息包含输入值、相机方向、期望/实际速度或状态。
- [x] 4.7 在 `docs/TDD.md` 与 `docs/DECISIONS.md` 记录最终采用的 Generic Avatar/Root Motion 关闭、actual-speed 动画、CharacterController 单一权威和验证边界；只写入已实测值。验证：文档数值与 `PlayerMovementConfig` 和证据中的实测值一致。

## 5. Prefab 与正式 Village 场景集成

- [x] 5.1 完成 `Player.prefab` 场景契约：根路径 `Village/Player`，根含 CharacterController 与批准的控制/输入/motor/animation 适配，`Visual` 子节点含唯一 Animator；所有引用与 `PlayerSpawn` 可序列化。验证：EditMode 场景/Prefab 完整性测试通过，无 Missing Script/Reference。
- [x] 5.2 在 `Assets/_Project/Scenes/Village.unity` 增加唯一 Player Prefab 实例，引用 `Village/Spawn/PlayerSpawn`，保持场景 GUID `48d50c9e36743b5478872439d8aacf31`、Build Settings 首位、正式场景路径和既有 World Runtime/Camera/EventSystem 唯一性。验证：场景/构建设置测试通过，场景根和批准对象计数不变。
- [x] 5.3 实现 Player Spawn 初始化：运行时读取 PlayerSpawn 的位置/Y 朝向，清理速度，在有限向上偏移与重力路径下降至可站立承载面；无法找到承载面或出生在几何体内时失败并报告路径/碰撞体。验证：PlayMode 从正式场景加载测试确认唯一玩家、贴地、朝向正确，不依赖手工场景位置漂移。
- [x] 5.4 扩展 `RuntimeScenePolicy` 的精确 allowlist，只允许 `Village/Player`、`Village/Player/Visual` 和 `Village/Camera/VillageCamera` 的本 Change 批准组件；不把整个 Player/Camera 子树或任意 Animator 放行。验证：正向场景 Policy 测试通过，第二玩家、错误路径玩家组件、Player 下 NPC/Rigidbody/未批准相机控制和非玩家 Animator 的负向测试失败并含路径。
- [x] 5.5 若固定取景不足以完成真实通行检查，在 `Village/Camera/VillageCamera` 添加 `TemporaryPlayerFollowCamera`：仅按固定世界 offset 在 LateUpdate 移动位置，保持现有 rotation/FOV，禁用时恢复基线；不读取输入/不旋转/不缩放/不切换模式/不使用 Cinemachine。若现有 rotation/FOV 加固定 offset 仍无法提供基本取景，记录实测参数并报告阻塞，不扩展为正式 Camera System。验证：PlayMode 中玩家保持可见，相机旋转/FOV 不变，禁用恢复 Transform，政策负向测试拒绝输入/旋转/缩放控制器。
- [x] 5.6 增加 EditMode Village/Player 场景完整性测试：Spawn 引用、唯一玩家/主相机/EventSystem/Bootstrap/DayNight/Debug UI、无重复 Player/AudioListener/Camera、World Runtime 引用不变、场景开关重复打开仍完整。验证：目标测试和全量 EditMode 回归通过，失败包含对象路径。
- [x] 5.7 复核场景、Prefab、Animator、Input、Material 的所有 `.meta`/GUID，确保没有意外重写作者资源或删除用户 `.meta`；更新 `docs/TDD.md` 中 Player 层级和临时相机边界。验证：GUID/引用完整性测试通过，Git diff 只包含批准文件与预期场景改动，第三方 FBX/license 未改内容。

## 6. 参数标定与自动化行为验证

- [x] 6.1 在正式 Village 对比最终角色视觉尺寸、门洞、箱笼、长椅、道路、桥梁、台阶和坡面，标定 CharacterController Height/Radius/Center/Skin Width/Step Offset/Slope Limit 及 walk/sprint/accel/decel/turn/gravity/animation damping，并写入 `docs/evidence/phase1-player-controller/CALIBRATION.md`。验证：参数与 `PlayerMovementConfig` 一致，实际观感无明显悬空、穿地、脚滑或不可通行台阶，失败候选不标记完成。
- [x] 6.2 实现 PlayMode 出生/重力测试：玩家从 Spawn 的有限偏移下落并稳定贴地，不穿地/不悬空，场景中始终只有一个玩家。验证：PlayMode 结果和断言记录包含位置、承载 Collider、玩家 Component 数量。
- [x] 6.3 实现 PlayMode 输入/movement 测试：通过 Input System 注入/实际设备路径覆盖 WASD、Shift、斜向归一化、walk/sprint 实测速度、加减速、转向和禁用/恢复；记录 actual displacement 与 Animator `Speed`。验证：所有断言通过，斜向速度不超过同 gait 单方向速度，禁用后无残余主动位移。
- [x] 6.4 实现 PlayMode 碰撞测试：选择正式 Village 中的地面/道路、一座桥、建筑、树、箱笼/长椅、水面/悬崖/SafetyBoundary 代表对象，验证 CharacterController 不穿过且不产生 NaN/瞬移；若静态 Collider 缝隙被发现，先记录失败再进入 7.7。验证：PlayMode 结果和失败诊断保留对象路径、预/后位置、穿透/阻挡结论。
- [x] 6.5 实现统一 SimulationDelta 时间测试：WorldRuntimeSession.Advance 产出唯一 SimulationDelta；PlayerController 消费该值，不再自行计算 `unscaledDeltaTime × scale`。暂停时玩家位置、转向、重力、碰撞推进和 Animator 播放冻结，倍率时实际位移/播放速率按倍率变化；Debug UI 点击不产生 Move/Sprint。验证：EditMode 断言 Session delta 的暂停/倍率语义，PlayMode 记录 snapshot、Session delta、玩家位置、实际位移和动画播放倍率，覆盖 Pause/Resume 与四种倍率。
- [x] 6.6 实现场景重载测试：加载正式 Village、移动/启用输入、卸载/重载后确认旧 Input callbacks/事件不再触发、无重复 Player/Camera/Animator/事件订阅，新玩家从 Spawn 初始化。验证：PlayMode 日志/断言、Console 无 Missing/重复对象错误。
- [x] 6.7 将自动化测试结果、命令/Unity Test Runner 信息、XML/日志路径和失败分类汇总到 `docs/evidence/phase1-player-controller/TEST_RESULTS.md`。验证：每个适用 Requirement/Scenario 有可复核证据或明确未验证标签，EditMode/PlayMode 计数与原始结果一致。

## 7. 真实角色通行、动画与碰撞人工验收

- [x] 7.1 在实际 Unity Play Mode 操作真实玩家，用固定时长验证 Idle、Walk、Run、WASD 八方向、Shift、加减速和转向；记录运动状态、Animator 参数与视觉脚滑观察。验证：实际运行结果与自动化测量一致，未以静态截图或测试代码代替。
- [x] 7.2 从 PlayerSpawn 沿正式路线实际通过正常地面、道路、台阶/坡面和地形接缝，并记录每段起止位置、承载 Collider、通行/失败结果。验证：玩家没有穿地、永久卡死、瞬移或明显悬浮；若有问题，记录再进入 7.7。
- [x] 7.3 实际对两座桥执行双向连续通过，并验证桥两端接地、桥面宽度和转入道路；记录桥 Collider 路径、玩家半径/Height、方向、预/后位置与失败场景。验证：两桥均可在双向正常控制输入下连续通过，非仅静态 Collider 或截图。
- [x] 7.4 实际测试建筑、树、箱笼和长椅阻挡；记录碰撞前后位置、尝试方向与是否可以沿预期路径绕行。验证：玩家不能穿过对象，正确阻挡而不把全部相邻道路封锁。
- [x] 7.5 实际测试水域、悬崖和 `Village/Environment/SafetyBoundary`，尝试从可达边缘接近/越过；记录每个 blocker path 和结果。验证：玩家不能进入水中、跌出悬崖或越出安全边界，且不依赖不可见传送或静默重置。
- [x] 7.6 实际操作接近 Market、Farm、Smithy、Tavern、Residences、Woodland 与 17 个锚点，记录是否到达可用站立/交互面、是否存在卡点或不可达点；若锚点仅能静态接近但实际无法抵达，必须失败。验证：六区/17 锚点清单逐项通过或留下明确局部缺陷。
- [x] 7.7 对 7.2–7.6 暴露的每个问题，先记录失败对象/路径/请求方向/实际结果，再由人工确认是否属于上一阶段静态碰撞遗漏；仅允许在现有代理范围内做最小局部修复，并复跑对应场景与原问题脚本。验证：修复前后证据、修改文件、Collider bounds 和所有先前通过项回归均有记录；若需大范围重做则停止并报告新 Change。
- [x] 7.8 保存真实 Play Mode 验收证据：连续移动/桥/障碍/边界的可审计录屏或等价连续操作记录、关键 Game View 截图（标注辅助性质）、自动日志和时间/位置测量、场景/Unity 版本、控制脚本和失败清单。验证：其他人能根据证据路径复现操作与结论，不能把录屏只截静态帧或把截图冒充实际移动。
- [x] 7.9 由用户或授权验收者在实际 Unity Editor/构建产物中完成本 Change 的居民移动、跑步、阻挡、双桥、六区和动画人工检查；记录用户结果、日期、未通过项与任何例外。验证：人工验收明确 PASS/FAIL；未完成或仅自动测试通过时不得进入归档。
- [x] 7.10 根据实际结果更新 `docs/TDD.md`、`docs/DECISIONS.md`、`docs/ROADMAP.md` 的已验证/未验证内容、临时相机所有权和下一 Camera System 衔接，不把未执行的全区域或构建结论写成通过。验证：文档与 7.8/7.9 证据一致，所有未验证项显式保留。

## 8. 最终回归与验证收口

- [x] 8.1 审计上一阶段 26 个 Ignored 测试的名称和原因，确认没有无依据新增 Ignore、删除有效测试或弱化断言；运行完整 EditMode suite，保存结果总数/通过/失败/忽略/耗时、命令或 Test Runner 证据及日志；确认既有 Village/World Runtime/UI/第三方测试与新增 Player/Policy/Input/Math 测试全部通过。验证：Ignored 清单理由可复核，结构化结果与日志一致，任何失败未通过关闭日志或改写测试隐藏。
- [x] 8.2 运行完整 PlayMode suite，保存结果总数/通过/失败/忽略/耗时与实际场景/输入/移动/动画/暂停倍率/重载证据；确认无 Missing Script、Missing Reference、重复 Player/Camera、未清理 callback 或主线程异常。验证：结构化结果与日志一致，测试场景在结束时恢复。
- [x] 8.3 运行正式场景加载/重开 Unity 工程检查：Build Settings 首位和场景 GUID 不变，唯一 MainCamera/EventSystem/WorldBootstrap/DayNight/DebugUI/Player，PlayerSpawn 与 734 个既有项目 Collider 引用有效，URP/Input 版本不变。验证：Editor/Console/场景完整性测试与工程重开记录通过。
- [x] 8.4 运行 Village Validator、World Runtime 定向测试、场景 SHA/GUID/`.meta` 审计和 Git 范围审计：确认没有新增 Packages/ProjectSettings/第三方源改动、未暂存 Git、未提交/推送，用户无关脏文件保留。验证：报告列出实际命令、文件清单、哈希和每次 pass/fail。
- [x] 8.5 核对 `docs/THIRD_PARTY_ASSETS.md`、`docs/LOCAL_THIRD_PARTY_IMPORT.md`（若适用）、`docs/evidence/phase1-player-controller/` 和正式 Specs 追踪矩阵：源授权、FBX/license 哈希、导入白名单、Avatar/clip、场景、输入、移动、动画、碰撞与人工结果均能找到证据。验证：缺失路径/过期数值/未验证声称均修正或明确标为风险。
- [x] 8.6 运行 `openspec validate --change phase1-player-controller --strict` 及项目适用的 `openspec validate --all --strict`，保存原始输出；修复本 Change 文档内的格式/Requirement/Scenario 问题，不修改正式 Specs 或历史归档。验证：命令退出码 0 且输出 pass 计数与保存结果一致。
- [x] 8.7 汇总最终报告：任务完成度、修改文件、Player Prefab 结构、资源/Avatar/材质/动画、实测移动与碰撞参数、运行时/输入生命周期、全量测试、实际截图/可获取录屏/碰撞证据、未验证项、人工步骤、Git 状态和变更范围。验证：报告不虚构未执行结果或代替用户勾选人工验收，明确本轮仍不 Archive、不 commit、不 push，随后停止等待人工审核。

## Workflow follow-up

- 人工批准 Proposal/Design/Specs/Tasks 后才能开始 Apply；未批准前不得修改 `Assets`、`Packages`、`ProjectSettings` 或正式 Specs。
- 只有 Apply 实际完成、自动与人工验收通过且无阻断风险后，才另行请求归档 `phase1-player-controller`；归档后同步正式 Specs 并复跑 strict validation。
- Git add、commit、push 必须获得用户单独明确授权；不得把临时 Unity 调查工程、download ZIP、运行时日志或截图录屏误纳入提交。
- 正式 Camera System、居民/观察模式、NPC Runtime、NavMesh、交互、存档与 LLM 由后续独立 Change 负责；本 Change 的临时跟随相机不得成为下一 Change 的隐含长期接口。

## 9. 玩家遮挡透明修订

- [x] 9.1 扩展 `TemporaryPlayerFollowCamera`，从摄像机向玩家头部与躯干执行有限距离射线；只接受建筑、树木、道具、桥和大障碍代理，并将碰撞代理按名称及 world bounds 映射到对应可视 Renderer，不修改玩家权威状态或相机 rotation/FOV。验证：正式场景树木遮挡 PlayMode 测试命中 `Tree2.003.153` 可视 Renderer。
- [x] 9.2 以运行时克隆 URP Lit 材质实现平滑透明，默认 alpha `0.24`、淡出 `0.18 s`、离开延迟 `0.12 s`；淡出时关闭阴影，结束或禁用/销毁时恢复原 shared materials、RenderQueue 和 ShadowCastingMode。验证：定向 PlayMode 测试验证材质切换、透明队列、alpha 与完整恢复。
- [x] 9.3 保存正式 Village 实际遮挡前后截图，运行完整 EditMode/PlayMode 回归和 strict validation，并同步本 Change Design/Spec/Tasks、TDD、DECISIONS、ROADMAP 与证据。验证：正式场景 Fade 前后截图存在，自动化无失败，文档与实际实现一致。
- [x] 9.4 补强树冠遮挡：树项目代理只有树干碰撞，新增仅针对 `Tree*`/Leaf/Canopy 可视 Renderer 的 Bounds 线段检测，并在正式 Village 中验证射线避开树干但仍穿过树冠时可淡出。验证：`CameraRaycastFadesVisualTreeCanopyWithoutPhysicsCollider` 与 `FormalVillageCanopyFadesWhenRayMissesTrunkCollider` 均 PASS。
- [x] 9.5 固定用户手动调整后的 North、South、East、West 四段 SafetyBoundary 最终 Position、Y rotation 和 BoxCollider Size；生成入口写入同一组批准值，闭合验证改为检查四角 Pairwise planar overlap，不再假定轴对齐的 Ground AABB 矩形。验证：`SafetyBoundaryMatchesApprovedManualMountainCover`、`StaticCollisionAndSafetyBoundaryValidationPasses` 与 gap 负向测试均 PASS；用户于 2026-12-14 确认实际边界验收通过。
