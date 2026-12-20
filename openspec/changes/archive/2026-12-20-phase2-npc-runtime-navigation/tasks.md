# Tasks

## 1. Approved Baseline, Dependency and Navigation Settings

- [x] 1.1 记录用户 2026-12-15 批准事项与本轮补充约束，并确认 Proposal/Design/Specs/Tasks 已同步且 strict validation 通过。验证：`openspec validate phase2-npc-runtime-navigation --type change --strict` 和 `openspec validate --all --strict` 通过；未提前写正式 Specs/历史归档。
- [x] 1.2 记录 Apply 基线：HEAD `20fbcecc3c734e213464c07a6675a31a5c99e86e`、Git status、既有脏文件 `docs/evidence/phase1-village-art-integration/VILLAGE_VALIDATION_REPORT.md`、Phase 1 EditMode/PlayMode/Validator 基线、Village 路径/GUID/SHA-256、Build Settings、Packages/ProjectSettings 及回滚边界。验证：基线记录与实际仓库状态一致，既有脏文件未被触碰或暂存。
- [x] 1.3 在本地安装 `com.unity.ai.navigation` `1.1.7` 并让 UPM 解析 `Packages/manifest.json`/`packages-lock.json`；确认依赖仅需既有 `com.unity.modules.ai 1.0.0`、许可可追溯、Unity 编译/Console 无阻断错误。验证：manifest/lock diff 与批准范围一致并保存版本/回滚证据。
- [x] 1.4 通过 Unity/Navigation 设置将 Agent Type 0（Humanoid）调整为批准起点：radius `0.40`、height `1.80`、slope `45°`、climb `0.30`、cell `0.125`、tile `128`、min region `2`，保留其他 Area/Agent 定义。验证：EditMode 配置测试读取值一致，`ProjectSettings/NavMeshAreas.asset` diff 最小。
- [x] 1.5 记录 AI Navigation/ProjectSettings 回滚与重装步骤，并验证包缺失、版本错误、Agent 0 参数缺失或配置非法时能返回明确诊断。验证：回滚/失败记录可执行；不修改第三方源或正式 Specs。

## 2. Pure Agents Domain and Location Registry Model

- [x] 2.1 新增 `Hearthvale.Agents.asmdef`（`noEngineReferences: true`，仅依赖 `Hearthvale.Core`）及真实被使用的 ID/枚举/定义类型；所有新文件有 `.meta`。验证：Unity 编译零错误，反射/测试确认无 UnityEngine 引用。
- [x] 2.2 实现大小写敏感的 `NpcId`、`LocationId`、`AnchorId` 校验与稳定 `NpcDefinition`，建立 `npc.farmer.mira`/“米拉”/Farmer/`anchor.farm.field_work` 静态定义；静态配置不保存路径、位置、状态、计时器或失败原因。验证：EditMode 覆盖空值、大小写、非法字符、InstanceID/显示名误用和静态/运行状态分离。
- [x] 2.3 实现纯 C# `LocationRegistry`：六类地点、`AnchorKind`、位置/朝向快照、Location→Anchor 关联、只读查询与重复/悬空引用诊断，不暴露 Transform/层级遍历。验证：EditMode 覆盖重复 Location/Anchor、缺失/重复节点、未知所属地点、无效枚举、零锚点和查询结果。
- [x] 2.4 实现纯 C# 导航状态/结果/失败枚举与 `NpcSimulationTimePolicy`：`Idle/PathPending/Moving/Arrived/Failed/Cancelled`、Revision、失败原因、0.05 s 子步、5.0 s 单帧上限、1x/2x/4x/10x、暂停 0 delta、非有限/负值拒绝与沿路径有效进展模型。验证：EditMode 覆盖全部合法/非法转移、过期 Revision、替换/取消、共享重算预算、超限/非法输入和重复 frame。
- [x] 2.5 为纯领域与模拟策略运行定向 EditMode 测试并修复首个失败。验证：定向测试实际通过并保存结果摘要；无法通过时记录具体阻塞而非跳过。
- [x] 2.6 将已验证的身份、Location/Anchor 分离、失败契约和模拟消费规则最小同步到 `docs/TDD.md`/`docs/DECISIONS.md`。验证：只记录已执行验证的事实与批准参数，不改正式 Specs。

## 3. Farmer Character, Animation and Prefab

- [x] 3.1 通过 Unity Editor 最小导入 `Assets/ThirdParty/Quaternius/UltimateAnimatedCharacterPack/Models/Worker_Female.fbx` 与有效 `.meta`，不改其他角色、Blend/OBJ/glTF 或 CC0 许可证源。验证：来源/许可/字节/哈希记录和 asset contract 一致。
- [x] 3.2 在 Unity 中实测 Worker_Female 的 Bounds、Pivot、正面、骨架、Generic Avatar、`isValid/isHuman`、源 clip、材质槽、URP 兼容性、GenerationSource/朝向及与玩家的视觉区分；不假定与 Worker_Male Avatar/clip 兼容。验证：测量记录含实际数值、源状态和结论；不满足则报告。
- [x] 3.3 创建项目自有 URP Lit NPC 材质与至少 Idle/Walk（Run 可选，不得因缺 Run 阻断）循环 clip/最小 Speed Blend Tree Controller；设置 `AnimatorUpdateMode.Normal`、`AnimatorCullingMode.AlwaysAnimate`、`applyRootMotion=false`。验证：资产合同检查非空材质/Shader/参数/更新模式；PlayMode 检查无畸形、脚滑或原地持续 Walk。
- [x] 3.4 实现 `NpcAnimationDriver`：Moving 用实际水平位移/实际消费模拟秒驱动 Speed；Idle/Arrived/Blocked/Cancelled 立即 Speed=0 且未暂停时正常播放 Idle；Pause playback=0 保持姿态；恢复不补播；超限/初始化失败不残留移动动画；playback 按实际消费模拟秒/unscaled 帧时间计算。验证：定向 EditMode/PlayMode 状态测试与实际观察一致。
- [x] 3.5 通过 Unity Editor 创建 `Npc_Farmer_Mira.prefab`：root 单位缩放，`CharacterController`/`NpcMotor`/`NpcRuntimeAgent`、独立 `Visual` 与 `NpcAnimationDriver`；无 NavMeshAgent、Rigidbody、Gameplay Input、PlayerController、Camera 依赖。验证：Prefab 合同/实际组件/初始落地和玩家区分度通过，保存校准记录。
- [x] 3.6 保存角色源/许可/尺寸/Avatar/clip/材质/动画/脚底偏移与复用结论到 `docs/evidence/phase2-npc-runtime-navigation/CHARACTER_AND_PREFAB.md`，只把已确认事实同步到 `docs/THIRD_PARTY_ASSETS.md`/TDD。验证：证据与真实文件/diff/截图一致，无虚构测量。

## 4. Location Scene Binding and Static Anchor Checks

- [x] 4.1 通过 Unity Editor 创建 `Village/Navigation` 与唯一 `LocationRegistryScene`，为原 17 个锚点绑定批准的 `LocationId`/`AnchorId`/类别/语义与 Transform；保持原 17 个普通 Transform 不新增组件。验证：测试确认 17 个旧映射精确、稳定、无重复/缺失，无任意层级查询 API。
- [x] 4.2 通过 Unity Editor 在 Farm/Woodland 既有合法室外区域添加 `FarmFieldWork` 与 `WoodlandEdgeWork` 两个仅含普通 Transform 的校正锚点，记录实际坐标/朝向/承载面。验证：总数 19，原 17 名称/语义不变；新点不在建筑/屋顶/树体/水/悬崖/地图外。
- [x] 4.3 对 19 个锚点执行**静态**位置、1 m 站立半径、2 m 障碍净空、建筑/水域/屋顶/边界排除和朝向检查；不在此任务声称 NavMesh/真实可达，若发现明显不合理点只按批准范围局部调整室外 Transform 并记录前后值。验证：静态审计表每项 PASS/FAIL 和原因。
- [x] 4.4 实现 `LocationRegistryScene` 运行时捕获、重载重建、禁用释放、重复/缺失诊断和不可变查询；失效/禁用 Registry 暴露 `IsValid=false`，Coordinator 不得消费。验证：EditMode 覆盖无效绑定；PlayMode 覆盖 unload/reload 与禁用后旧对象不可用。
- [x] 4.5 扩展 idempotent 场景安装/验证入口，只管理本 Change 自有 NPC/Navigation/两个新锚点，不复制对象、不覆盖作者美术/原 17 锚点人工值。验证：连续执行两次安装/验证，对象数量/Transform/GUID/锚点集合与 diff 稳定。
- [x] 4.6 核查本 Change 不实现未来抽象室内状态：不包含回家/睡眠、隐藏表现、关闭 NPC 碰撞、室内场景、门或入口传送；三个住宅入口仍仅为室外安全握手点。验证：场景/组件/状态合同负向测试通过，Debug/文档不声称已实现室内。
- [x] 4.7 将 19 个锚点静态映射/坐标/朝向/语义/静态结果保存到 `docs/evidence/phase2-npc-runtime-navigation/ANCHOR_STATIC_AUDIT.tsv` 与说明，并明确后续 NavMesh 可达性审计将在第 5 组完成。验证：与场景实读值一致，不把静态检查写成真实导航通过。

## 5. Local NavMesh Bake, Loader, Recovery and Reachability Audit

- [x] 5.1 实现 `VillageNavMeshBaker` 的精确来源过滤：仅项目自有 Ground/Paths/Bridges 为 Walkable，Trees/LargeObstacles/Props/Cliffs/Water/SafetyBoundary 与 Landmark Buildings/Props 为 blocker；拒绝 AuthorLayout/ThirdParty/Player/Npcs/Renderer/Trigger/disabled collider；统一 Agent Type 0/Walkable Area Mask。验证：烘焙日志列出各来源根与对象数，测试能识别非法来源/Area Mask。
- [x] 5.2 为建筑/水域/悬崖按项目代理局部 bounds 生成 `ModifierBox` 排除体，并检查与双桥桥面的高度关系：水域排除体不误伤桥面、河床不可走、建筑内部/屋顶不可走；不生成 NavMeshLink/Jump；将批准 BuildSettings 烘焙到本地忽略路径 `Assets/_Project/Navigation/Generated/Resources/Navigation/VillageNavMesh.asset` 与本地 manifest。验证：Git/场景中无生成资产引用，构建数据非空，规范 hash/来源指纹已记录。
- [x] 5.3 实现 `VillageNavMeshLoader`：场景 `NavMeshSurface.navMeshData` 在序列化文件中保持 null，初始化从稳定 Resources 路径加载本地数据并赋给 Surface；缺失/过期/损坏时安全失败并暴露恢复原因，Unload/Disable 正确解除数据。验证：无场景 Missing Reference；EditMode/PlayMode 正负测试覆盖本地存在/缺失/过期与重复加载/卸载。
- [x] 5.4 运行正式地图本地烘焙并验证 19 个锚点的合法采样（查询半径 0.30 m、水平偏差 <=0.15 m、高度 <=0.20 m、真实承载面）、1 m 站立/2 m 净空与 Complete 路径；验证两座桥**各自**相邻两岸正反方向 Complete 且路径实际穿过本桥走廊，不用另一桥绕行替代；验证建筑内部/屋顶、水域/河床、悬崖、地图外、作者禁用 Collider 不可走。验证：报告逐项记录实际结果/失败区，静态 NavMesh 结论不冒充 PlayMode。
- [x] 5.5 执行两次相同输入的烘焙可复现性检查：比较来源/配置指纹和规范几何哈希（顶点/三角形/区域/连通），并解释 Unity 序列化差异。验证：两次实际烘焙成功且规范哈希一致。
- [x] 5.6 修改 `CommandLineBuild`/Validator 增加构建前本地 NavMesh 检查：文件存在/非空、Agent Type 0/Walkable Mask/配置匹配、manifest 来源指纹未过期；缺失/过期时失败并输出明确 Editor 烘焙命令。补充 `docs/LOCAL_NAVIGATION_REBUILD.md`（或批准文档位置）的本地重建/恢复说明，模拟删除本地数据后重建。验证：正/负向检查实际执行，重建后 Loader 正常绑定，文档步骤可复现。
- [x] 5.7 审计本地生成的 NavMeshData/manifest：来源只含项目自有代理/排除体，无第三方 GUID/源 FBX 路径/材质/纹理；确认 `Assets/_Project/Navigation/Generated/` 被精确 `.gitignore` 排除、未进入 tracked diff；执行授权审计但不把“无第三方 GUID”表述为公开分发许可。验证：扫描记录/忽略状态/批准策略一致。
- [x] 5.8 运行 NavMesh/Loader/双桥/锚点/排除区/可复现/过期检查定向 EditMode 与 Validator 测试，覆盖缺数据、空数据、错误 Agent/Mask/重复 Surface/Loader、禁止区可走、建筑/屋顶/河床、桥面误挖和非法来源。验证：正向通过、负向给出对象/字段原因，结果路径记录。

## 6. Navigation Execution, Local Safety and CharacterController Movement

- [x] 6.1 实现 `NpcNavigationRuntime` 命令边界：`MoveTo(AnchorId)`/Cancel/Retry，验证 Registry/NavMesh/session、Agent Type/Walkable Mask、起点/目标有限采样、水平/高度/承载面、`NavMeshPathStatus.Complete`；区分 MissingAnchor/RegistryUnavailable/NavMeshUnavailable/WorldRuntimeUnavailable/OffNavMesh/InvalidStandingSurface/PartialPath/InvalidPath，并维护单调 Revision。验证：EditMode/PlayMode 失败原因测试通过，旧 Revision/结果不能覆盖新命令。
- [x] 6.2 实现 `NpcMotor` 逐角点跟随：角点切换容差 `0.05 m` 起点、单子步水平距离不超过当前角点剩余距离，不能直接朝终点切角；CharacterController 是唯一位置/水平碰撞写入者，0.05 s 子步/2.1 m/s 起点，处理转角、接地/朝向/停止；禁止 transform.position 传送、Warp、NavMeshAgent 自动写入。验证：EditMode/PlayMode 覆盖角点不越过、多角点路径和实际位移。
- [x] 6.3 实现每个候选落点的局部安全校验与 Move 后检查：`SamplePosition` 查询半径 0.30 m、水平偏差 <=0.15 m、高度 <=0.20 m、区分实际承载面（Ground/Paths/Bridges）；用 `NavMesh.Raycast` 阻止切边/非 Walkable；Move 后检查真实位移与位置合法性，异常立即停止，若当前位置合法仅按共享预算最多一次重算，否则明确 Failed，不吸附/传送/改位置。验证：EditMode 数值参数/失效路径测试与桥边、河岸、建筑转角真实 PlayMode 测试通过。
- [x] 6.4 实现 Player/世界障碍阻挡与有效路径进展：用真实 CharacterController 碰撞不穿过/不推挤 Player；以沿路径弧长/下一角点剩余距离的累计进展判断卡住（原地滑动不算前进），1.0 模拟秒窗口+最多一次共享自动重算，预算耗尽 Failed(BlockedByPlayer/BlockedByObstacle/Stuck/PathDeviation/NavMeshBlocked)。验证：PlayMode 用真实 Player/Collider 阻挡、滑动、重算和失败路径记录；不实现自研 A*/ORCA/steering/动态 NavMesh。
- [x] 6.5 实现到达/最终朝向/取消/替换：到目标采样位置水平 <=0.15 m、高度/承载合法、yaw 与锚点 <=8° 后 Arrived；到点后 Speed=0 且 Idle 正常播放；取消/替换立即清除旧路径/Revision，不改变位置、不残留 Walk。验证：EditMode/PlayMode 覆盖已到达、暂停中命令、恢复路径解析、Cancel/Replace 与零旧结果。
- [x] 6.6 在正式 Village PlayMode 执行真实 NPC 纵切：从 `anchor.farm.field_work` 出发/返回，逐段到达全部 19 个批准锚点并真实经过两座桥；记录每段命令/位移/耗时/最终状态/失败原因，并分别记录两座桥各自双向的实际穿越（不能互借结果）。验证：必要路段全部通过；失败保留证据并修复，不以静态结果替代。
- [x] 6.7 运行路径安全/负向 PlayMode 测试：桥边、河岸、建筑转角、实际碰撞造成偏离/射线阻挡/承载面不一致；未知/空 Anchor、Off-NavMesh、InvalidStandingSurface、Partial/Invalid、无 NavMesh/Registry/session、目标替换、取消与有界重试。验证：NPC 停止安全、原因可见、无穿模/吸附/瞬移/无限重试。
- [x] 6.8 将导航命令/角点/局部采样/承载面/Raycast/实际进展/失败原因与路径证据写入 `docs/evidence/phase2-npc-runtime-navigation/NAVIGATION_EXECUTION.md`，同步确定契约到 TDD/DECISIONS。验证：文档与代码/PlayMode 证据一致，明确未验证项。

## 7. Simulation Coordinator, Animation Timing and Lifecycle Rebinding

- [x] 7.1 实现唯一 `NpcSimulationCoordinator`（执行顺序 110）：在 WorldBootstrap 之后以 `(session, SimulationFrameIndex)` 每 NPC 每帧最多消费一次 `LastSimulationDeltaSeconds`，不建独立时钟、不改 `Time.timeScale`；所有新 frame 在第一个导航子步前检查 `>5.0`、负值、NaN/Infinity、缺失 session；超限/非法不部分移动并进入明确失败/停止态，普通 Pause 0 delta 合法处理。验证：EditMode/PlayMode 覆盖重复 frame、多 NPC、Pause、超限/非法/正常长帧，测量无部分位移。
- [x] 7.2 接入完整动画口径：Normal/AlwaysAnimate、playback = 实际消费模拟秒/unscaled 帧时间（暂停/失效为 0），Moving 按实际位移，Idle/Arrived/Blocked/Cancelled Speed=0 正常 Idle，Pause 冻结姿态，恢复不补播，超限/失败/初始化失败不残留 Walk；不因缺 Run 阻断。验证：PlayMode 视觉/参数观测和定向测试通过，包括到达后不冻结 Walk。
- [x] 7.3 实现 Coordinator/Registry/NavMesh/session 生命周期重绑定，不依赖只执行一次的 Start：OnEnable/OnDisable、禁用后再启用、WorldBootstrap session 失效/重建均重新检查绑定并清理旧路径/旧 frame 标记；失效 Registry/NavMesh/session 不得被消费；重新启用停当前合法位置 Idle，重建后消费新 session。验证：PlayMode 禁用/启用/session 失效/重建/场景卸载重载测试实际通过。
- [x] 7.4 验证离屏与 Camera/Input 独立：NPC 不引用 Gameplay Input、PlayerController、CameraSystem；NPC 离屏、Resident/Observer 切换不重置身份/目标/状态/位置；Camera 切换不改变 WorldClock；Animator 始终逻辑一致。验证：PlayMode 对同一 NPC 前后状态比较和观察记录。
- [x] 7.5 验证倍率/暂停/长帧实测口径：相同真实时间在 1x/2x/4x/10x 产生相应模拟推进；相同模拟时间在无阻挡、未提前到达、条件一致时产生一致位移；Pause 冻结位置/朝向/Animator 姿态/计时；10x 下 0.4–0.5 s 真实长帧（4–5 模拟秒）按子步执行；>5 秒在首子步前失败。验证：PlayMode 记录实际位移/模拟秒/Animator 参数/耗时，区分“模拟口径通过”和“屏幕帧可见性”。
- [x] 7.6 将模拟时间、超限、动画、禁用/重建和离屏证据保存到 `docs/evidence/phase2-npc-runtime-navigation/SIMULATION_TIME.md`，同步批准事实到 TDD/DECISIONS/ROADMAP/AI 文档。验证：只记录实际执行结果/计数/路径/参数，不改正式 Specs。

## 8. Minimal Debug UI and Scene Policy

- [x] 8.1 在 `Village/DebugCanvas` 下创建最小 `NpcNavigationPanel` 与 `NpcNavigationDebugView`，显示 NPC ID、职业、世界位置、目标 Location/Anchor、导航状态、失败/不可用原因、Revision 和 `[DEBUG TEST ROUTE]` 标记；文本有界更新。验证：EditMode UI 合同/状态更新测试与 PlayMode 实读一致，不显示场景层级或私人认知。
- [x] 8.2 添加受限有效锚点选择、Move、Cancel、Reset Test Route 等实际 UGUI 控件，按钮通过 `Button.onClick` 调用同一导航命令边界；测试路线清晰标注为开发调试，不伪装 Needs/Utility/Behavior Tree/LLM。验证：PlayMode 通过实际 onClick 验证移动/取消/替换/失败/测试路线，UI 不直接写 Transform。
- [x] 8.3 精确扩展 `RuntimeScenePolicy`：只允许批准新类型在 `Village/Npcs`、NPC 精确路径、`Village/Navigation`（LocationRegistryScene/NavMeshSurface/VillageNavMeshLoader）与 `Village/DebugCanvas/NpcNavigationPanel`；继续拒绝第二 NPC/Coordinator/NavMeshSurface/Loader、NavMeshLink、Rigidbody、Input/Camera 依赖及任意额外 MonoBehaviour。验证：正负向 EditMode 测试全部通过，错误含类型/路径。
- [x] 8.4 扩展 `VillageArtVillageValidator`：检查唯一 NPC/Coordinator/Registry/NavMeshSurface/Loader、19 锚点 Transform-only、原 17 保留、建筑 Collider 未删除/禁用、无室内/不合理 Link、Surface 序列化数据为空、面板引用与场景唯一对象；验证正式 Village Validator 0 errors，并新增负向用例覆盖重复/错误路径/缺碰撞/额外 Link/锚点缺失/错误本地数据引用。
- [x] 8.5 在 PlayMode 验证 Pause/倍率、Resident/Observer、失效 session/NavMesh 与 Debug UI 共存，按钮和旧 UI listener 在禁用/重载后失效并重新绑定；采集实际 Game View 调试面板与 NPC 状态截图。验证：交互/生命周期测试与截图均记录，UI 变更无无说明缺图。

## 9. Regression, Windows Build and Acceptance Evidence

- [x] 9.1 运行完整 EditMode 套件并记录真实总数/通过/失败/跳过/耗时/XML 路径；覆盖新增 Agents/Location/NavMesh/Validator/Asset/Policy/Animation/Simulation 用例，不削弱原断言。验证：结果可复现，失败为 0；既有 Ignored 保留并说明理由。
- [x] 9.2 运行完整 PlayMode 套件并记录真实总数/通过/失败/跳过/耗时/XML 路径；覆盖 NPC 外观/19 锚点/双桥各自双向/路径安全/Player 阻挡/Pause/四倍率/长帧/离屏/摄像机模式/重载/Debug UI。验证：结果可复现，失败为 0；显式跳过图形采集注明原因。
- [x] 9.3 运行 Village Validator、OpenSpec strict（本 Change+全量）及 `scripts/ai/check-repository.ps1`；确认无 Missing Script/Reference、无未批准 Link/室内/禁用作者 Collider。验证：退出码/原始输出实际记录，失败修复或明确报告。
- [x] 9.4 审计资源/GUID/`.meta`/Packages/ProjectSettings/Git diff：所有新增自研 tracked 资源有唯一 `.meta`；正式 Village 路径/GUID/Build Settings 不变；OccaSoftware 受限源仍 ignored；Worker_Female CC0 来源清晰；本地生成 `Assets/_Project/Navigation/Generated/` 未进入 tracked diff 且场景无其引用；不混入既有脏文件。验证：清单与真实 `git status --short`/diff 完全一致。
- [x] 9.5 通过 `scripts/ai/unity.ps1 build-windows` 生成当前工作树最新 Windows Development Build；确认构建前本地 NavMesh 可用/不过期，启动构建产物记录进程/日志/画面，确认 Village、NPC、NavMesh 初始化与基本导航无阻断异常。验证：构建成功，记录输出/大小/哈希/时间/启动结果，不沿用旧 Phase 1 构建。
- [x] 9.6 执行正式人工 Play Mode 验收脚本并保存实际截图/视频/测量：农夫外观/落地/Idle-Walk（Run 可选）、19 锚点、两桥各自双向、桥边/河岸/建筑转角路径安全、建筑/水/悬崖/边界/Player 阻挡、Cancel/Replace/Retry、PathDeviation、Pause/1x/2x/4x/10x、10x 长帧与异常超限、离屏/模式切换/重载、Debug UI 按钮。验证：用户/审核者逐项记录，未执行项绝不标为通过；提供必要耗时测量和截图/视频。
- [x] 9.7 填写本地 NavMesh 重建/版本控制与角色校准/测试结果证据，更新 `docs/TDD.md`、`docs/DECISIONS.md`、`docs/ROADMAP.md`、`docs/AI/*`、`docs/THIRD_PARTY_ASSETS.md` 和 `docs/evidence/phase2-npc-runtime-navigation/`（不修改正式 Specs/历史归档）。验证：文档只记录真实已执行结果，包含结果路径、任务计数与未验证项。
- [x] 9.8 核对最终 diff/文件清单与任务勾选：只包含已批准范围，无第三方源/正式 Specs/秘密/运行时数据库/日志进入 Git；不执行 Archive、Git add/commit/push。生成 Apply 最终报告并停止等待用户人工验收，报告修改文件、实际验证、19 锚点/双桥结果、运行时偏离/失败、正常/10x/异常长帧实际表现与耗时、Worker_Female 校准、本地重建策略、未验证项、风险与下一步。验证：报告不声称未执行事项通过，任务仅在真实验证后勾选。

## Workflow follow-up

- Apply 完成、自动测试、Windows 构建与实际启动、人工 PlayMode 验收通过后，另行请求用户批准同步正式 Specs、Archive 本 Change 与 `docs/ROADMAP.md` 阶段状态；不得因任务全勾选自动归档。
- 不修改历史归档或正式 Specs，直到获得单独授权。
- Git add、commit、push 必须另行获得明确授权；提交前复核本地 NavMesh 数据 ignored/untracked、OccaSoftware 忽略状态和所有 `.meta`/GUID。

## Manual acceptance defect fix (2026-12-17)

- 用户人工 Play Mode 验收未通过，记录两项阻断缺陷：摄像机在 Player 与 NPC 间切换；NPC 实际移动方向与视觉面朝方向不一致。Task 9.6 保持未勾选。
- 已修复并重跑：`VillageNpcInstaller.VisualYawOffsetDegrees = 0`（Worker_Female 模型 +Z，撤销误设 180° 与不必要 Prefab 展开）；`NpcNavigationEvidenceCapture` 增加 Play Mode 提前停止时的采集状态守卫（防止残留采集状态让后续 Play 跟随 NPC）；新增/加强摄像机目标、Player+NPC 同时移动、场景重载、朝向拐点/暂停/倍率测试。
- 证据：`docs/evidence/phase2-npc-runtime-navigation/defect-fix/`（3 个 GIF + 连续 PNG 帧 + TSV manifest）、`APPLY_REPORT.md`、`TEST_RESULTS.md`、`CHARACTER_AND_PREFAB.md`。
- 缺陷修复轮自动化：EditMode 185 total / 159 passed / 0 failed / 26 ignored；PlayMode 52 total / 51 passed / 0 failed / 1 Explicit skipped；VillageNavigationValidator `errors=0; anchors=19; bridges=2`。仍等待用户重新人工 Play Mode 验收；未 Archive、未修改正式 Specs/历史归档、未执行 Git 写操作。

## Manual acceptance follow-up — bridge landing HeightMesh (2026-12-18)

- 用户补充人工验收反馈：整体正常，但地图上部分点位（如 `bridge2` 东端桥边）会卡住 NPC 并导致寻路失败，建议把地图烘焙成网格。Task 9.6 仍保持未勾选，等待用户复验。
- 根因：本地 NavMesh 已存在，但旧烘焙 `buildHeightMesh=false` 的近似高度在桥边点 `(-2.401, 0.060, 0.081)` 为 `y=0.2127`，与 `bridge2` 东端坡面实际支撑面（约 `0.012–0.013`）相差约 `0.200m`，略超过 `SupportHeightTolerance=0.20`，触发 `SupportHeightMismatch -> InvalidStandingSurface`。
- 修复：`VillageNavMeshBaker.BuildHeightMesh=true` + 烘焙设置 `buildHeightMesh=true` + manifest 字段与 `SettingsMatch` 校验；`VillageNpcInstaller` 与正式 `Village` 场景 `NavMeshSurface.m_BuildHeightMesh=1` 同步；重新烘焙本地 ignored NavMesh。未放宽容差、未修改运行时运动/寻路契约。
- 实测：MCP 查询已启用 HeightMesh，故障点采样 `y=0.0502`（与支撑面差约 `0.038m`）。新增 EditMode `PreciseHeightMeshKeepsBridge2EastLandingStandable` 与 PlayMode `FarmFieldWorkToMarketStall01ArrivesAcrossBridge2Landing` 均通过。EditMode 186 total / 160 passed / 0 failed / 26 ignored；PlayMode 53 total / 52 passed / 0 failed / 1 Explicit skipped；Validator `errors=0; anchors=19; bridges=2`；Windows Build 成功并启动存活 12 秒。证据见 `docs/evidence/phase2-npc-runtime-navigation/APPLY_REPORT.md` 0.8、`TEST_RESULTS.md` 00、`NAVIGATION_BAKE_AND_RECOVERY.md` 4。
- 仍未 Archive、未修改正式 Specs/历史归档、未执行 Git add/commit/push。

## Manual acceptance confirmation (2026-12-20)

- 用户确认 NPC 运行与桥边 HeightMesh 修复人工 Play Mode 验收通过；Task 9.6 已勾选，本 Change 为 53/59 tasks。
- 其余 6 项（1.5 / 4.5 / 5.6 / 5.8 / 7.5 / 8.4）仍为非人工验收的未单独验证项，保持未勾选。
- 本次仅完成验收标记与本地提交；未 Archive、未同步正式 Specs/历史归档、未 push。

## Remaining verification closure (2026-12-20)

- 已补齐并实际验证 `1.5 / 4.5 / 5.6 / 5.8 / 7.5 / 8.4`，任务进度 **59/59**。
- `1.5`：新增只读依赖诊断脚本 `scripts/ai/check-navigation-dependencies.ps1`；真实项目与隔离 fixture 的合法、包缺失、版本错误、Agent 0 缺失、非法参数五组均给出明确诊断。回滚/重装/失败记录见 `docs/evidence/phase2-npc-runtime-navigation/REMAINING_TASKS_VERIFICATION.md`。
- `4.5`：修复安装器重复删除/重建 AnimatorController 的非幂等行为；连续执行两次后，30 个自有资产 SHA-256、场景 2188 Transform/6808 Component、GUID 与 19 个正式锚点快照及 git diff 完全稳定。
- `5.6`：真实移走本地 `Navigation/Generated` 后，`CommandLineBuild.BuildWindowsDevelopment` 在构建前以 `BuildFailedException` 和明确 Editor 烘焙命令失败；通过 Editor 烘焙重建，二次烘焙规范 manifest 完全一致，构建前检查恢复通过，Loader 在批处理 PlayMode 中正常绑定。
- `5.8`：新增缺数据、空数据、坏 manifest、错误 Agent/Mask/烘焙参数、来源/几何过期、重复 Surface/Loader/Registry/Coordinator/NPC、缺锚点、禁止区与边界、桥面连通缺失、Loader 非法状态等负向用例；正式 Village Navigation Validator `errors=0; anchors=19; bridges=2`，19 锚点 Complete，双桥四向均 Complete 且走本桥。
- `7.5`：批处理 PlayMode 实测 1x/2x/4x/10x 同真实时间模拟推进率约 1.001/2.001/4.001/10.006；同 0.5 模拟秒四倍率位移均 0.9450 m；Pause 冻结计时/位置/朝向/Animator；10x 下 0.41 s 真实长帧消费 4.1192 模拟秒并推进 7.282 m；>5 s 在首子步前失败。
- `8.4`：`VillageArtVillageValidator` 增加 NPC/导航装配检查并补齐重复、错路径、删除/禁用建筑 Collider、额外 Link、缺锚点、Surface 序列化本地数据引用、面板引用缺失等 temp-scene 负向用例；正式 Village Validator `errors=0`。
- 最终批处理回归：EditMode `210 total / 184 passed / 0 failed / 26 ignored`；PlayMode `61 total / 60 passed / 0 failed / 1 Explicit skipped`；证据与哈希见 `REMAINING_TASKS_VERIFICATION.md`、`TEST_RESULTS.md`。
- 本次仅补齐 Apply 收尾、勾选任务并本地提交；未 Archive、未同步正式 Specs 或历史归档、未 push。

## Formal specs sync and Scenario follow-up (2026-12-20)

- 获人工授权后同步正式 Specs：新建 `openspec/specs/npc-runtime-navigation/spec.md`，向 `runtime-debug-ui` 追加 3 个 Requirements，合并 `village-greybox` 的 1 个 MODIFIED + 1 个 ADDED Requirement；`openspec validate --all --strict` 为 **12 passed / 0 failed**。
- 同步后逐 Scenario 核对发现 `NpcNavigationDebugView` 仍会在稳定帧构造新字符串。已在 `RefreshView` 中缓存可用性/原因、身份、量化位置、导航状态/失败/Revision、目标/选择及调试路线快照，只在对应快照变化时格式化，并保留 `SetTextIfChanged` 有界写入。
- 新增 PlayMode `DebugViewSkipsStringFormattingWhileStableAndRefreshesOnChanges`，稳定空闲帧 12 帧状态/目标格式化计数不增加；选择变化只刷新目标；不可用/恢复只各格式化一次。
- 最终批处理回归：EditMode `210 total / 184 passed / 0 failed / 26 ignored`；PlayMode `62 total / 61 passed / 0 failed / 1 Explicit skipped`；Windows Development Build 成功。证据见 `docs/evidence/phase2-npc-runtime-navigation/REMAINING_TASKS_VERIFICATION.md` §7。
- 正式 Specs 已同步但尚未 Archive；未修改历史归档、未 push。
