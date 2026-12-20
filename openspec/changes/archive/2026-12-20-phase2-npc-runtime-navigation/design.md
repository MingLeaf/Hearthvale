# Design

## Context

本设计基于 2026-12-15 对当前工作树、正式 `Village` 场景、运行时代码、OpenSpec 和 Phase 1 证据的只读调查；`proposal.md` 说明动机，本文件说明最小可靠实现方案。

### 当前工作树与治理基线

- Git：分支 `main`，HEAD `20fbcec`（`feat: complete phase1 camera system`），本地领先 `origin/main` 5 个提交。
- 本轮开始前无 active OpenSpec Change；正式 Specs 共 9 个；`docs/ROADMAP.md` 明确记录 Phase 1 已于 2026-12-15 正式关闭，下一里程碑是另建 Phase 2 Proposal。
- 开始前工作树已有一个与本次规划无关的用户改动：`docs/evidence/phase1-village-art-integration/VILLAGE_VALIDATION_REPORT.md`。本 Change 不修改、不回滚、不暂存该文件。
- 当前记录而非本轮重新执行的 Phase 1 Camera 结项证据：EditMode `166 total / 140 passed / 0 failed / 26 ignored`，PlayMode `32 total / 31 passed / 0 failed / 1 Explicit`，Village Validator `0 errors`，OpenSpec strict `9/9`，Windows Development Build 生成并启动成功。证据见 `docs/evidence/phase1-camera-system/CAMERA_SYSTEM_APPLY_REPORT.md`。

### 现有运行时代码接入点

| 现有对象 | 当前行为 | 对本设计的影响 |
| --- | --- | --- |
| `Hearthvale.World.WorldBootstrap` | `OnEnable` 初始化唯一 `WorldRuntimeSession`；`Update` 调用 `_session.Advance(Time.unscaledDeltaTime)` | 保持唯一时钟推进者和默认先于 NPC 的执行顺序，不重写 |
| `WorldRuntimeSession` | `LastSimulationDeltaSeconds` 为经过日历压缩率还原后的实体模拟秒；`SimulationFrameIndex` 每次 Advance 在 `finally` 递增，暂停帧也可递增且 delta 为 0 | NPC 以 `(session, SimulationFrameIndex)` 去重，只消费 `LastSimulationDeltaSeconds`，不自行乘倍率或日历压缩率 |
| `Hearthvale.Core.TypedEventBus` | 同步、强类型、owner 主线程事件总线 | NPC 本轮不新增总线事件或订阅，避免无必要的生命周期耦合；调试 UI 直接读取只读快照 |
| `PlayerController`（执行顺序 100） | 通过 session 与 `SimulationFrameIndex` 每帧最多消费一次模拟步长；独立于 NPC | NPC 不引用 `PlayerController`、Gameplay Input 或玩家相机；玩家只作为 `CharacterController` 物理障碍存在 |
| `CameraSystemController`（-20） | 只控制摄像机、输入权限与玩家控制权，切换不修改 WorldClock | NPC 不订阅摄像机模式，也不因离屏暂停；PlayMode 验证模式切换前后同一 NPC 状态不变 |
| `RuntimeDebugUI` | `Village/DebugCanvas` 下管理权威时间、倍率、昼夜预览和事件生命周期 | 通过新子面板组件复用 DebugCanvas；保留现有时间/预览控件和生命周期 |
| `RuntimeScenePolicy` | 只允许精确类型的精确场景路径；其余 `MonoBehaviour` 默认拒绝 | 只增加本 Change 批准的确切类型/路径；新增任何类型都需要正反测试 |
| `Hearthvale.Presentation.asmdef` | 已引用 Core、World、Physics、Animation、UI、Input 等 | 添加 `Hearthvale.Agents` 与 `UnityEngine.AIModule`；不删除现有依赖 |


只读源码结论（不依赖旧快照）：

- `WorldClock` 保存唯一 `double` 总游戏秒/Kahan 补偿、暂停和 `1x/2x/4x/10x`；`WorldTimeController` 先提交状态再按 `Minute -> Hour -> Day` 发布不可变边界并发布控制变化；`TypedEventBus` 是场景/owner 生命周期内同步强类型总线；`WorldRuntimeSession` 是 Unity 适配层，唯一对外提供当前快照、受控命令、订阅及广播给 NPC/Player 的模拟 delta/frame index。
- 玩家现有 `PlayerInputReader -> PlayerController(100) -> PlayerMotor(CharacterController, 0.05 s 子步) -> PlayerAnimationDriver`；`PlayerController` 读取 Gameplay Input 和相机水平基，NPC 不引用这条链，也不把 `PlayerController` 改造成 NPC。
- 摄像机现有 `CameraSystemController(-20)` 独占模式状态并用 `RequestToggle` 协调 `PlayerController.SetControlEnabled`；`PlayerInputReader` 独占 Gameplay，`CameraInputReader` 独占 Observer/Mode，遮挡使用 unscaled client time。NPC 只把玩家视为物理碰撞体，不读取任何 Camera/Input 状态。
- `phase1-world-runtime` 的历史 carryover（最终光照截图与按钮事件证据）已由 2026-12-15 Camera System 人工验收覆盖；`phase1-camera-system` 已完成人工验收、Windows Development Build、归档并纳入正式规格，当前没有已知 Phase 1 阻断项。

### 正式地图、碰撞与锚点事实

- 正式场景为 `Assets/_Project/Scenes/Village.unity`，GUID `48d50c9e36743b5478872439d8aacf31`，Build Settings 首位、单场景运行。
- 正式游戏碰撞由 734 个项目自有代理（Phase 1 后续统计含 737 个 collision-root 对象）承担；作者 FBX 的 1173 个 Collider 在实例层保持禁用。地形、道路、两桥、水、岸、悬崖、树、大型障碍、建筑和 38 个道具代理均按精确路径存在。
- 当前实测 Ground collision bounds 为 min `(-97.03,-7.19,-110.63)`、max `(96.47,0.00,74.31)`；四段闭合 SafetyBoundary 约覆盖 X `-94.5..94.0`、Z `-108.1..71.8`。旧 `80 × 80 m` 不是当前约束，NavMesh bounds 必须从这些实际碰撞代理计算。
- 两座项目自有桥代理中心分别为 `(-8.277,0.109,-43.260)` 与 `(-8.315,0.096,-0.832)`，世界 bounds 约 `12.37 × 2.63 × 4.24 m`；水域由 1 水面、9 岸段、1 河床代理组成，另有 66 个悬崖代理。它们必须参与合法/禁止区域验证，不能只靠 Renderer 视野判断。
- 当前 17 个业务锚点全部是普通 `Transform`，分布在项目 Ground/Paths 等室外承载面，静态验证为 1 m 站立半径、2 m 障碍净空、0.15 m 贴地误差，现有证据未发现目标是建筑内部/屋顶；这些测量不代表 NPC NavMesh、真实角色移动或所有锚点一定可达。
- `PlayerSpawn` 位于 `(0.507, 0.091, -43.260)`，只属于玩家；不得被用作 NPC 默认初始地点、NPC 的 `AnchorId` 或隐式兜底目标。
- 当前 17 个锚点的完整坐标与朝向见 `docs/evidence/phase1-village-scene-replacement/COLLISION_ANCHOR_MEASUREMENTS.tsv`；下表的审计基于该现状，最终可达性仍须在 Apply 中通过真实 NavMesh 和 Play Mode 重新验证。
- 当前 17 个锚点中没有任何 `Woodland` 锚点，`Farm` 只有房屋/马厩入口而没有独立室外工作点。为避免把入口误作工作点或让 Woodland 无导航目标，本设计保留原 17 个锚点并提议新增两个 Transform-only 室外锚点；这是等待人工批准的范围决定。
- 正式村庄所有建筑均无可用室内空间。NavMesh、移动、到达和所有工作/休闲语义必须停留在合法室外区域；不得通过删除/禁用建筑 Collider、削弱建筑代理或增加不合理 `NavMeshLink` 进入建筑。

## Goals / Non-Goals

**Goals:**

- 在正式 Village 中提供一名真实可移动、有身份、有动画、有明确失败的农夫 NPC。
- 以最小、可测试的纯 C# 数据契约建立 ID、地点注册、导航状态和模拟时间消费规则。
- 让 Unity NavMesh 只表达合法室外空间，真实证明两桥双向连通和全部批准锚点可达。
- 让导航执行成为未来 Behavior Tree / 校验后 LLM 动作都可以调用的同一边界，而不在本轮实现这些决策系统。
- 保持 Phase 1 World Runtime、Player、Camera、UI、资源和构建边界稳定。

**Non-Goals:**

- 不实现抽象室内状态、回家、睡眠、每日计划、Needs、Utility AI、Behavior Tree、LLM、对话、委托、经济、认知、记忆、SQLite 或持久化。
- 不实现五名正式 NPC、完整 NPC 状态面板、社交可视化、ECS、通用任务调度器或复杂地点容量/库存系统。
- 不新增建筑内部、门、室内场景、场景传送、建筑模型或其他大型美术资源。
- 不改写 `WorldClock`/`WorldBootstrap` 的权威时间模型，不改变 PlayerController/CameraSystem 的职责，不引入第二条输入或摄像机链路。
- 不把 `PlayerSpawn` 当作 NPC 默认出生点，不向未来 LLM 暴露完整场景层级。

## Decisions

### D1. 首个 NPC 采用单一、可观测的 MVP 切片

只引入一名农夫 `NpcId = "npc.farmer.mira"`、显示名“米拉”、职业 `Farmer`、初始室外锚点 `anchor.farm.field_work`。身份、地点、导航与实体模拟在一个纵向切片中实现，其他 NPC/需求/决策系统以后另立 Change。这样可以先证明“实体能注册、能真实走到目标、失败可见、暂停/倍率一致”，而不是先建设没有行为的 AI 框架。

### D2. 身份和可变状态分离

- 纯 C# 值类型 `NpcId`、`LocationId`、`AnchorId` 只接受非空、稳定、大小写敏感的规范字符串；枚举和校验不允许 `InstanceID`、对象名、显示名或空白 ID 充当身份。
- `NpcDefinition` 是静态数据（`NpcId`、显示名、职业、初始 `AnchorId`）；ScriptableObject 或场景配置只保存静态定义和引用，不保存当前位置、路径、状态、计时器或失败原因。
- `NpcRuntimeState` 在场景运行时组件/协调器内创建，随 `OnDisable`/卸载销毁；本轮不序列化权威运行时状态，不伪造存档恢复。
- 重复 `NpcId`、空 ID、重复初始锚点或无定义实例使本次初始化整体失败并报告路径/字段，不允许“先注册一部分”。

### D3. 程序集与依赖方向

新增一个有实际职责的纯 C# 程序集 `Hearthvale.Agents`，不创建空程序集或空接口：

| 程序集 | 引用 | 职责 |
| --- | --- | --- |
| `Hearthvale.Agents`（新增，`noEngineReferences: true`） | `Hearthvale.Core` | `NpcId`/`LocationId`/`AnchorId`、静态定义、`LocationRegistry`、`NpcNavigationState`/结果/失败枚举、纯 C# 导航状态机和模拟步长策略 |
| `Hearthvale.World`（保持） | `Core`、Unity CoreModule | `WorldClock`、`WorldRuntimeSession`、`WorldBootstrap`、昼夜；本轮不加入 NPC/导航类 |
| `Hearthvale.Presentation`（扩展依赖） | `Core`、`World`、`Agents`、Unity AI/Physics/Animation/UI 等 | Scene binder、`NpcSimulationCoordinator`、`NpcRuntimeAgent`、`NpcMotor`、`NpcAnimationDriver`、NavMesh 路径适配器、`NpcNavigationDebugView` |
| Editor / Tests | 上述、`Unity.AI.Navigation`、`UnityEngine.AIModule` | 烘焙、场景安装、Validator、EditMode/PlayMode 测试；不进入运行时代码依赖方向 |

依赖固定为 `Presentation -> World -> Core` 与 `Presentation -> Agents -> Core`；`Agents` 不引用 Unity、Presentation、World 或 Editor。`PlayerController` 不依赖 `Agents`，NPC 也不依赖 Player/Input/Camera。

### D4. 角色美术选型与动画边界

- 当前已导入的 Quaternius CC0 角色只有 `Worker_Male.fbx`，且被玩家占用。忽略的 `download/Ultimate Animated Character Pack.zip` 中包含 `Worker_Female.fbx`、`Casual_*`、`Chef_*` 等候选，没有名为 `Farmer` 的专用模型。
- 已批准 `Worker_Female.fbx` 作为首选 CC0 候选。Apply 中必须实测其 Bounds、Pivot、正面、骨架、Generic Avatar、源 clip、材质槽、URP 兼容性和与 `Worker_Male` 的视觉区分度；若不能明确区分或导入失败，停止相关实现并报告，不静默换成未授权或不协调资源。
- 最小导入 `Assets/ThirdParty/Quaternius/UltimateAnimatedCharacterPack/Models/Worker_Female.fbx`（许可证已存在，不重复导入整包、Blend、OBJ、glTF 或其他角色）。项目自有 URP Lit 材质放 `Assets/_Project/Materials/Npc/`，不修改源 FBX。
- 不要求 `Worker_Female` 无条件复用 `Worker_Male` 的 Generic Avatar、骨架或动画。只有 Unity 实测 `Avatar.isValid`、`isHuman=false`、骨架路径/绑定姿态兼容，并经 PlayMode 视觉检查无畸形/脚滑/指尖漂移后，才可复用项目自有 clip/Controller；否则为 `Worker_Female` 建立独立的项目自有 Idle/Walk（以及可选 Run）循环 clip 和最小 1D Blend Tree Controller。若缺少非必要 Run 动画，**不得阻断仅需要 Idle/Walk 的 MVP**。
- 根节点保持单位缩放；模型缩放、脚底偏移和朝向修正只放在 `Visual` 子层。目标身高约 `1.80 m`，与 NPC `CharacterController` 尺寸一致；实际缩放/偏移以 Apply 实测为准并记录，不用任意缩放掩盖 Pivot 问题。
- **动画状态契约**：`NpcAnimationDriver` 使用 `AnimatorUpdateMode.Normal`、`applyRootMotion=false`、`AnimatorCullingMode.AlwaysAnimate`，使用 `Speed` 浮点参数驱动最小 Idle/Walk Blend Tree。
  - `Moving` 且世界未暂停：`Speed` 必须由 `NpcMotor` 的真实水平位移/实际消费模拟秒计算，禁止按期望速度或输入意图直接播放走路动画。
  - `Idle`、`Arrived`、`Blocked`、`Cancelled` 或其他停止移动状态：立即把移动 `Speed` 归零并让 Animator 继续正常播放 Idle 动画（世界未暂停时），不得把进入 Arrived 当成暂停而冻结在 Walk 姿态。
  - 世界 `Pause`：把 Animator playback 设为 0，保持当前姿态，不修改 `Speed` 来假装移动，不产生动画推进；恢复后按新的模拟帧继续，不补播暂停期间动画。
  - 超限 `SimulationDeltaExceeded`、初始化失败、session/Registry/NavMesh 失效或其他安全停止：`Speed` 归零并进入安全 Idle/停止态，不得残留旧移动动画；初始化失败时可禁用动态播放但必须显示稳定 Idle 姿态。
  - **倍率口径**：Animator 处于 `Normal` 更新模式，`animator.speed = actualConsumedSimulationSeconds / unscaledFrameDeltaSeconds`（暂停、失效或输入非法时为 0）。这样 Unity 自己的 Animator 在本次渲染帧推进的动画时间等于本帧实际消费的实体模拟秒；不额外乘 `snapshot.ScaleMultiplier`，不读取 `Time.timeScale`。普通 `1x/2x/4x/10x` 下该比值对应 1/2/4/10，暂停时严格为 0；当 `unscaledFrameDeltaSeconds` 非正或任一输入非有限时 playback 安全归零并报告/保持停止态。
  - 到达、阻挡、取消后即使无新导航帧，Animator 也必须继续播放 Idle；暂停时 Idle 同样冻结。测试必须覆盖“到达后不再是 Walk 姿态”和“暂停保持当前姿态、恢复不补播”。
### D5. Location Registry 与 Anchor 身份

`LocationDefinition` 持有稳定 `LocationId`、`LocationCategory` 和该地点的 `AnchorId` 集合；`AnchorDefinition` 持有稳定 `AnchorId`、所属 `LocationId`、`AnchorKind`（Entrance/WorkPoint/InteractionPoint）与一个从场景捕获的不可变世界位置/朝向快照。

- `LocationId` 表示业务地点，示例 `location.farm`、`location.residence.east_a`；`AnchorId` 表示实际室外导航站立目标，示例 `anchor.farm.field_work`、`anchor.residence.east_a.entrance`。导航命令只接受 `AnchorId`，不接受 GameObject 名称、层级路径或原始坐标。
- 场景侧 `LocationRegistryScene` 只保存有序的 `{LocationId, category, AnchorId, kind, Transform}` 绑定，在 `OnEnable` 时提取世界坐标/前向，随后运行时只暴露只读记录和查询方法；不提供任意 `Transform`、父子关系或全层级遍历。
- 重复 `LocationId`、重复 `AnchorId`、缺失/重复 Transform、未知所属地点、无效 Enum、零地点/零锚点或阻断配置都使初始化失败并报告精确条目。场景重载重建一个全新 Registry，旧快照与旧引用不可用。
- 地点的存在不代表 NPC 拥有该地点的私人知识；本轮 Registry 是世界级开发/导航注册，不是认知数据，也不连接未来 LLM。
- **未来抽象室内边界（本轮不实现）**：`anchor.residence.east_a.entrance`、`east_b`、`east_c` 是室外入口握手点。未来回家/睡眠的独立 Change 可在 NPC 真实抵达入口后切换为抽象室内状态（隐藏表现、停止导航/实体碰撞，但保留 NpcId、运行时状态和模拟生命周期），离开时从安全入口位置恢复；本轮只保证入口室外可达/稳定，不加入隐藏、碰撞关闭、室内场景、门、传送或睡眠逻辑。

#### 现有 17 个锚点及两个提议校正锚点映射

| 原场景节点 | 提议 `LocationId` | 提议 `AnchorId` | 类型 | 当前已知世界位置/朝向（现有锚点） | 备注 |
| --- | --- | --- | --- | --- | --- |
| `FarmHouseEntrance` | `location.farm` | `anchor.farm.house_entrance` | Entrance | `(-28.708,0,-34.507)` / 318.727° | 仅室外入口；后续抽象室内仅可复用此入口，本轮不实现 |
| `FarmStableEntrance` | `location.farm` | `anchor.farm.stable_entrance` | Entrance | `(-33.901,0,-51.667)` / 225° | 马厩朝向草地的室外入口，不作为工作点 |
| 新增 `FarmFieldWork` | `location.farm` | `anchor.farm.field_work` | WorkPoint | Apply 中在农场既有室外田院/草地选择并测量 | 补足农场室外工作；不得在建筑内/围栏/水体中 |
| `MarketBonfire` | `location.market` | `anchor.market.bonfire` | InteractionPoint | `(8.590,0,32.067)` / 96.310° | 开放广场集会点 |
| `MarketStall01` | `location.market` | `anchor.market.stall_01` | WorkPoint | `(8.847,0,21.302)` / 50.386° | 现有箱笼展示点，不新增摊位模型 |
| `MarketStall02` | `location.market` | `anchor.market.stall_02` | WorkPoint | `(14.044,0,39.325)` / 172.488° | 现有箱笼展示点 |
| `MarketStall03` | `location.market` | `anchor.market.stall_03` | WorkPoint | `(33.498,0,18.305)` / 160.135° | 现有箱笼展示点 |
| `MarketStall04` | `location.market` | `anchor.market.stall_04` | WorkPoint | `(40.073,0,37.844)` / 180.161° | 现有长椅/开放地面 |
| `MarketWell` | `location.market` | `anchor.market.well` | InteractionPoint | `(14.000,0.091,10.000)` / 216.414° | 河东取水停留点；必须远离水/岸障碍并实际导航验证 |
| `ResidenceEntranceA` | `location.residence.east_a` | `anchor.residence.east_a.entrance` | Entrance | `(36.667,0,-76.186)` / 28.817° | 独立住宅入口，未来可承载回家入口而不等于室内状态 |
| `ResidenceEntranceB` | `location.residence.east_b` | `anchor.residence.east_b.entrance` | Entrance | `(59.450,0,-4.153)` / 148.039° | 同上 |
| `ResidenceEntranceC` | `location.residence.east_c` | `anchor.residence.east_c.entrance` | Entrance | `(61.822,0.091,15.262)` / 274.928° | 同上 |
| `SmithyAnvilWork` | `location.smithy` | `anchor.smithy.anvil_work` | WorkPoint | `(7.659,0,-9.725)` / 170.037° | 现有室外箱笼作业区，无专用铁砧模型 |
| `SmithyEntrance` | `location.smithy` | `anchor.smithy.entrance` | Entrance | `(3.456,0.091,-34.395)` / 89.469° | 手工业建筑室外入口 |
| `SmithyWorkbenchWork` | `location.smithy` | `anchor.smithy.workbench_work` | WorkPoint | `(5.041,0,-15.647)` / 80.037° | 现有室外箱笼备料点 |
| `TavernEntrance` | `location.tavern` | `anchor.tavern.entrance` | Entrance | `(3.352,0,2.133)` / 92.641° | 公共建筑室外入口 |
| `TavernTable01` | `location.tavern` | `anchor.tavern.seating_01` | InteractionPoint | `(5.144,0,-9.600)` / 258.487° | 现有室外长椅，不是室内桌面 |
| `TavernTable02` | `location.tavern` | `anchor.tavern.seating_02` | InteractionPoint | `(4.518,0,-3.386)` / 22.500° | 现有室外长椅 |
| 新增 `WoodlandEdgeWork` | `location.woodland` | `anchor.woodland.edge_work` | WorkPoint | Apply 中在河西林地合法室外边缘/现有空路选择并测量 | 补足 Woodland 类别；不进入农场建筑、树体或地图外 |

**字段/模板约束**：Location Registry 的 `LocationId` 与 `AnchorId` 是两套不同命名空间，协议中不互相替代；`location.market` 可拥有多个 `anchor.market.*`，而 `location.residence.east_a` 只拥有自己的入口。所有实际坐标在 Apply 由 Unity Editor 读取并保存到证据表，不在业务代码硬编码。

#### 现有锚点核查与局部修正策略

- Apply 的审计必须逐项记录：是否在建筑 Collider/屋顶/水域/悬崖/边界内、NavMesh 采样距离、2 m 净空、从 NPC 连通区域到目标的 `Complete` 路径、到达朝向和真实 PlayMode 通过/失败。
- 重点复查：`TavernTable01/02`、`SmithyAnvilWork/WorkbenchWork` 在中东部室外箱笼/长椅集群中距离较近；`MarketWell` 紧邻河岸；`TavernEntrance`/`SmithyEntrance` 紧邻建筑与桥头；三个住宅入口紧邻大型建筑。
- 如果审计发现某个锚点是室内、落入碰撞体、离 NavMesh 超容差或无完整路径，只允许修改**该锚点 Transform 的室外站立位/朝向**（包围场地内局部移动，不动建筑 Collider、不改建筑、不删障碍、不加不合理 Link）。记录修改前后坐标、理由和复验结果。新增 `FarmFieldWork`/`WoodlandEdgeWork` 只创建普通 Transform，不创建模型或碰撞。
- 如果局部移动仍无法解决，停止该锚点并报告为阻断，不以目标点吸附到 NavMesh、传送或进入建筑来“修复”。

### D6. AI Navigation 版本、烘焙与数据策略

**包选择（已批准）**

- 使用 Unity 官方 `com.unity.ai.navigation` `1.1.7`。包注册表/包内容核对：要求 Unity `2022.3`，唯一依赖为 `com.unity.modules.ai` `1.0.0`（当前 manifest 已有），license 为 Unity Companion License（包内 `LICENSE.md`）；不引入其他包、原生库或第三方源码。
- `Packages/manifest.json` 只新增 `"com.unity.ai.navigation": "1.1.7"`；`Packages/packages-lock.json` 由 UPM 解析生成。`ProjectSettings/NavMeshAreas.asset` 允许最小调整 Agent Type 0（Humanoid）到下节批准参数；不修改其他 Agent Type/Area 定义。
- 回滚：恢复备份的 manifest/lock/ProjectSettings、场景/配置与 `.meta`，移除 navmesh 引用；不触碰第三方源或正式 Specs。

**烘焙策略**

- 场景中仅有一个 `Unity.AI.Navigation.NavMeshSurface`，位于 `Village/Navigation`。Editor 端 `VillageNavMeshBaker` 是实际构建入口，使用官方 `NavMeshBuilder.BuildNavMeshData` 精确收集来源，不依赖 Surface 的默认“全场景收集”。
- 来源只允许项目自有、启用、非 Trigger 碰撞代理：
  - Walkable：`Village/Environment/Collision/Ground`、`Paths`、`Bridges`。
  - Blocking / Not Walkable：`Trees`、`LargeObstacles`、`Props`、`Cliffs`、`Water`、`SafetyBoundary` 及各 `Landmarks/*/Collision/Buildings`、`Props`。
  - 明确排除：`Village/AuthorLayout/Visual/FullScene`（作者 1173 个 Collider 保持禁用）、`Village/Player`、`Village/Npcs`、Renderer、Trigger、任何第三方 FBX/材质/纹理。
- 不新增专用 Unity Layer；按精确路径收集。**统一使用 Agent Type 0（Humanoid）和合法 Area Mask（仅 Walkable bit `1 << 0`）**；不把 Jump/NotWalkable 作为移动允许区，也不为不同查询混用 Agent Type。
- 除把 blocker 网格源标记为 `NotWalkable` 外，烘焙器为建筑、水域、悬崖等生成与其项目代理局部 bounds 对应的 `ModifierBox` 排除体；建筑用完整外部包围体积排除内部/屋顶，不依赖内部或屋顶可走。生成排除体时必须检查与两桥桥面的高度关系：**水域排除体不得误挖合法桥面，同时河床不得成为可通行区域**。允许按桥面标高分段/抬高/避开桥面，但禁止用 Link 掩盖误挖。
- 不生成 `NavMeshLink`、Jump、OffMesh Link 或跨河/穿建筑捷径。每座桥必须由自身连续桥面生成原生连通多边形；验证“每桥各自双向”：在每座桥的西/东端各选紧邻桥头的合法起点做 `CalculatePath`，路径必须实际穿过本桥的走廊且为 Complete，不能用绕行另一座桥的 Complete Path 代替。对两桥分别保留正向/反向证据。
- 烘焙参数（作为 Apply 起点，不是最终实测结论）：

| 参数 | 批准起点 | 依据 |
| --- | ---: | --- |
| Agent Type | `0 / Humanoid` | 统一构建与查询类型 |
| Agent Radius | `0.40 m` | 大于 NPC CharacterController `0.32 m`，保留安全余量 |
| Agent Height | `1.80 m` | 与 NPC/Player CharacterController 及角色身高一致 |
| Step Height | `0.30 m` | 与 CharacterController Step Offset 一致 |
| Max Slope | `45°` | 与现有 Player CharacterController 基线一致 |
| Voxel/Cell Size | `0.125 m`（override） | 表达桥面、岸边和 0.4 m 半径；Apply 测量成本 |
| Tile Size | `128` cells | 控制本地 NavMesh 规模 |
| Min Region Area | `2 m²` | 排除小碎片孤岛 |
| Height Mesh / Links | off / 无 | 本轮没有跳跃、门或室内连接 |

- 烘焙后验证：`NavMesh` 存在且非空；19 个锚点都能在同 Agent Type/Walkable Mask 下采样并取得 Complete 路径；两桥各自真实双向；建筑内部/屋顶、水域/河床、悬崖、地图外与作者禁用 Collider 采样不得得到可走目标/路径；Validator 确认场景只有 1 个实际激活的 NavMesh 数据实例。静态 NavMesh 结论不替代 PlayMode 行为。
- 可复现性：烘焙器保存精确来源路径清单、配置指纹和规范几何哈希（顶点/三角形/区域/连通信息）；相同输入连续烘焙两次规范哈希相同。烘焙日志/证据不得依赖不可靠的整文件二进制 hash。

**NavMeshData 本地生成与版本控制（已批准）**

- **不批准把生成的 `VillageNavMesh.asset` 或其 `.meta` 提交到 Git。** 生成的本地文件放 `Assets/_Project/Navigation/Generated/Resources/Navigation/VillageNavMesh.asset`，整个 `Assets/_Project/Navigation/Generated/` 由精确 `.gitignore` 排除；本地烘焙 manifest（来源/配置/规范哈希）写入同一忽略目录。场景不序列化对忽略 `.asset` 的引用，避免干净 checkout 长期出现 Missing Reference。
- 稳定场景 `Village/Navigation` 上的 `NavMeshSurface` 序列化 `navMeshData = null`，并由批准的项目自有加载适配器在初始化时调用 `Resources.Load<NavMeshData>("Navigation/VillageNavMesh")`，成功后赋给 `NavMeshSurface.navMeshData`（触发 AddData）。缺失/过期/损坏时安全失败并给出恢复命令，不创建移动；场景、Prefab 与脚本 GUID/meta 保持稳定。
- 恢复流程：重新获取仓库及必要第三方资源后，执行同一个 Editor 烘焙命令；它重建 `Navigation/Generated`、本地 NavMeshData 与 manifest，运行时加载适配器按稳定 Resources 路径绑定，不需要改场景 YAML。若已有旧 data，命令以来源/配置指纹判断过期并重建；**Windows 构建前**由 `CommandLineBuild`/Validator 检查本地 NavMeshData 存在、Agent Type 0/Walkable Mask 匹配、manifest 指纹与当前来源一致，缺失或过期则构建失败并输出明确恢复命令。不得通过提交生成资产或长期保留 Missing Reference 绕过。
- Apply 仍审计本地生成数据的引用（无第三方 GUID、无源 FBX/材质/纹理），但“无第三方 GUID”不等于已证明可公开分发；由于本策略不提交生成数据，不把本地审计结果表述为再分发许可。
### D7. 导航执行、局部安全与唯一位移所有权

- 采用“官方 NavMesh 查询 + 项目自有 `CharacterController` 位移”的混合方案，不在 NPC Prefab 上放会自动更新 Transform 的 `NavMeshAgent`：
  1. `NpcNavigationRuntime` 只在批准的模拟步内调用 `NavMesh.CalculatePath`（同一 Agent Type 0，`areaMask = 1 << Walkable`，只有 `Complete` 才接受），并用 `NavMesh.SamplePosition` 对起点/目标/候选位置做有限距离验证。
  2. `NpcMotor` 按**逐角点**方式沿路径推进：`currentCornerIndex` 从 1 开始；当前子步的最大水平距离取 `min(speed * step, remainingToCurrentCorner)`，**单子步不得越过当前目标角点**。角点切换容差提议 `0.05 m`（同时必须通过 `NavMesh.Raycast`/站立合法性检查），仅在进入该容差后才切换到下一角点；禁止直接朝终点走直线跳过中间角点。角点容差、采样距离作为 Apply 起点并实测校准。
  3. 每个移动子步的候选站立位置都要通过局部 NavMesh/承载面检查后再提交 `CharacterController.Move`；运动后立即检查实际位移和位置合法性。`CharacterController` 是 NPC 唯一位置/水平碰撞写入者；`NpcAnimationDriver` 只写 Animator 状态/速度。初始化之外不得直接写 `transform.position`、`Warp`、瞬移或把位置吸附到 NavMesh。
- **局部 NavMesh 安全约束（Apply 起点，有限数值）**：
  - 对当前站立点、每个候选子步落点执行 `NavMesh.SamplePosition`，查询半径 `0.30 m`；导航站立的水平偏差必须 `<= 0.15 m`，高度偏差必须 `<= 0.20 m`，并且必须与实际承载面一致；**只靠 `SamplePosition` 返回 true 不足以判定合法**，不能接受屋顶、建筑内部、水体或其他非行走表面。
  - 使用批准的承载面校验（例如从候选点上方对 `Village/Environment/Collision/Ground`、`Paths`、`Bridges` 做有限向下 probe），要求相邻支撑面高度与候选点/Agent 采样高度一致且不在禁止 Volume/建筑内；实际承载面与 NavMesh 高度不一致时判定 `InvalidStandingSurface`/`OffNavMesh`。 对石桥石板间的可攀爬小台阶（约 3 cm 立面），当中心 probe 命中陡面且该陡面位于 NavMesh 高度容差内时，允许在 NavMesh 点周围 `0.08 m` 环向探针上找到坡度合法、高度在容差内且与陡面高差 `<= stepOffset (0.30 m)` 的真实承载面，按可攀爬台阶接受；无此类承载面仍判 `InvalidStandingSurface`。
  - 每个子步用 `NavMesh.Raycast(current, candidate, out hit, WalkableAreaMask)`（或等价的同 Agent Type/Mask 检查）确认线段不切过悬崖/水边/建筑角/非 Walkable 区域；若 `hit` 在到达候选前发生，则不执行该子步，按路径偏离处理。仅在 Candidate 与路径走廊均合法后调用 `CharacterController.Move`。
  - `CharacterController.Move` 后计算真实水平位移和实际沿路径进展，重采样/校验新位置的水平偏差、高度偏差、承载面与导航合法性。若位置或路径不合法：立即停止移动，禁止吸附/回写位置/传送；如果当前位置仍通过合法性检查，则可使用同一命令唯一一次自动重算从当前位置重新规划；如果当前位置也不合法或重算后仍偏离，则进入 `Failed` 并给出可区分的 `OffNavMesh`、`PathDeviation`、`InvalidStandingSurface` 或 `NavMeshBlocked` 等原因。
- **Player/动态阻挡 MVP 边界**：玩家和 NPC 均为 `CharacterController`，无 Rigidbody；Player 在顺序 100、NPC 协调器在 110 执行。Player 阻挡时由真实 `CharacterController.Move` 碰撞保证不穿透、不推挤 Player，NPC 不写入 Player 位置。接受“物理阻挡 + 同命令最多一次自动重算 + 明确失败”的 MVP 边界，**不实现自研 A*、ORCA/RVO、复杂 steering、动态 NavMesh 或主动轨迹绕行**；动态 Player 导致无法前进时，最终可明确失败，不把其伪装为绕行成功。
- **实际路径进展与卡住**：卡住检测使用沿当前路径弧长/下一角点剩余距离的实际进展，而不是仅看角色是否发生任何水平位移——原地碰撞滑动、绕圈或沿墙滑行都不算正常前进。若连续 `1.0` 模拟秒的累计沿路径有效进展低于阈值/没有接近下一角点，则视为卡住；同一命令最多自动重算 `1` 次（重算预算在卡住与异常路径偏离之间共享），仍失败则进入 `Failed(BlockedByPlayer/BlockedByObstacle/Stuck/PathDeviation)`；只有新 `MoveTo` 或显式 `Retry` 才建立新预算。
- **路径状态**：只有 `Complete` 可进入 `Moving`；`Partial` 直接失败，不移动到最近点；`Invalid`/无路径为 `InvalidPath`；未知锚点、Off-NavMesh、无 Registry/NavMesh、承载面无效等分别给出失败原因，失败均不移动。
- **同步查询频率**：主线程 `NavMesh.CalculatePath` 只在命令由 `PathPending` 解析时执行；同一命令正常情况下 1 次，最多再有 1 次自动重算（共享预算），不是每帧调用。显式 `Retry`/新命令开启新预算。Pause 期间不查询、不执行子步；恢复后的首个非零模拟帧才解析/前进。无后台路径线程、无跨帧异步结果、无自定义全局寻路调度器。
- **到达**：移动至目标采样位置水平 `<= 0.15 m`、高度合法且最终 yaw 与锚点前向夹角 `<= 8°` 后进入 `Arrived`。剩余朝向只在模拟步中按受控角速度转动；不 snap 朝向，不冻结 Animator（停止移动后 Speed=0，世界未暂停时继续 Idle）。
- 替代方案仍被拒绝：原生 `NavMeshAgent` 自动更新无法统一证明 Pause/倍率/长帧/物理碰撞，和 CharacterController 并行会形成第二写入者；只沿折线直接写 Transform 会绕过物理障碍。上述局部约束只补充安全校验，不改成自研寻路或复杂 steering。
### D8. 模拟时间调度、动画口径与重绑定

本 Change **不修改** `WorldClock`、`WorldRuntimeSession`、`WorldTimeController`、`WorldBootstrap`、`PlayerController`、`PlayerMotor`、`PlayerAnimationDriver` 或 Camera 核心契约。新增唯一 `NpcSimulationCoordinator`（`[DefaultExecutionOrder(110)]`），放在 `Village/Npcs`，不创建独立时钟或第二 EventBus。执行顺序：

| 顺序 | 所有者 | 职责 |
| ---: | --- | --- |
| -20 | CameraSystemController | 客户端摄像机/输入/模式过渡；无关 NPC 调度 |
| 0 | WorldBootstrap.Update | 唯一推进 `WorldRuntimeSession`，提交快照/模拟 delta/frame index |
| 100 | PlayerController.Update | 玩家消费同一 session 的模拟步长 |
| 105 | LocationRegistryScene | 捕获/校验当前场景锚点快照 |
| 110 | NpcSimulationCoordinator.Update | 绑定/重绑定 session、Registry、NavMesh，读取新 frame 一次并驱动 NPC |
| 115 | NpcNavigationDebugView.Update | 只读显示最新 NPC 快照并经命令边界发起请求 |

- **权威时间消费**：Coordinator 在 `WorldBootstrap` 之后读取 `WorldRuntimeSession`，以 `(session 引用, SimulationFrameIndex)` 去重；同一 Unity 帧内重复调用或多 NPC 共享协调器时，每个 NPC 对同一 frame 最多消费一次 `LastSimulationDeltaSeconds`。正常帧只消费该值，不读取 `GameSecondsPerRealSecond` 再乘一次、不读取 `Time.timeScale`、不维护独立累计时钟。
- **生命周期与重绑定（不得只依赖一次性 Start）**：`OnEnable`/`OnDisable` 建立/释放自有引用；Coordinator 在每次 `Update` 开头检查 `WorldBootstrap.IsInitialized`、`Session` 是否非空/未释放且引用未变化、`LocationRegistryScene` 是否有效、`NavMeshSurface` 数据与 `VillageNavMeshLoader` 是否可用。组件禁用后重新启用时取消旧路径并按现有合法位置回到 Idle、重新捕获当前 session/frame 和 Registry/NavMesh，不消费禁用期间的旧 delta；WorldBootstrap 被禁用、session 失效/重建时立即停止消费、停止导航推进并安全失败，新 session 出现后自动重新绑定并建立新消费帧。失效的 Registry/NavMesh/session 引用不得继续被 `MoveTo`、卡住计时或动画推进使用。
- **Pause/恢复**：暂停时 `WorldClock.Advance` 无时间变化，但 `SimulationFrameIndex` 仍可自增且 `LastSimulationDeltaSeconds == 0`。Coordinator 将新 frame + 0 delta 视为合法暂停：不移动、不转向、不做路径解析、不累计卡住/重试计时，Animator playback 设为 0 保持当前姿态；恢复后的首个非零模拟帧继续，不补播暂停期间动画、不产生累计位移跳跃。普通暂停绝不作为错误/失败。
- **批准的移动/时间起点**：最大移动子步 `0.05` 模拟秒，基础 walk `2.1 m/s`，单帧上限 `5.0` 模拟秒。`5.0 / 0.05 = 100` 个子步，10x 下相当于最多 0.5 真实秒的单帧；数值是 Apply 起点，需实测校准，不可冒充已验证性能参数。单子步水平最大距离为 `2.1 × 0.05 = 0.105 m`，且不得越过当前角点剩余距离。
- **超限与非法输入**：
  - 对每个新 frame，先在执行任何导航子步/位移之前检查 `LastSimulationDeltaSeconds`：若 `> 5.0`、`< 0`、`NaN`/`Infinity`、或 session/snapshot 不可用，则**不执行任何子步**，取消/当前命令进入 `Failed(SimulationDeltaExceeded)` 或 `InvalidSimulationDelta`，停止动画移动态（Speed=0，安全 Idle）。不得先移动部分距离再报告超限。
  - 超限 fail-fast 不积压、不补偿、不传送、不静默截断为 5.0；后续帧只消费新的权威 delta，不会建立越来越长的追赶债务。该命令的位移缺口必须作为失败状态可见，调用者需发起新命令从当前位置重算。
  - 若 session/Registry/NavMesh 已失效，不消费该帧、不让 NPC 继续移动；失败原因与恢复路径显示在 Debug UI。
- **倍率与动画**：`WorldRuntimeSession.LastSimulationDeltaSeconds` 已是实体模拟秒（日历压缩率已还原）；1x/2x/4x/10x 使相同真实时间得到 1/2/4/10 的模拟推进量。动画按 D4 的 `Normal` 更新模式、`animator.speed = actualConsumedSimulationSeconds / unscaledFrameDeltaSeconds`（暂停/失效为 0）与实际位移驱动 `Speed`；停止移动但未暂停时 Speed=0 且正常播放 Idle，只有世界暂停才冻结 Animator 姿态；超限/初始化失败不得残留移动动画。
- **测试口径**：相同真实时间 → 对应倍率的模拟推进量和位移；相同模拟时间 → 在无阻挡、未提前到达、路径/初始条件可比较时产生一致的移动结果。不可把“相同真实时间在 10x 与 1x 位移相同”作为正确断言。重复 frame 不重复消费；Pause 冻结全部计时/动画；5.0 s 以内长帧按 0.05 s 子步；>5.0 s fail-fast 且第一子步前判定；禁用/启用、session 失效/重建/卸载重载均重新绑定。
### D9. 导航状态与失败契约

领域枚举（纯 C#，值稳定以便调试/测试；具体类名可保持最小并在 Apply 中实现）：

- `NpcNavigationState`: `Idle`, `PathPending`, `Moving`, `Arrived`, `Failed`, `Cancelled`。
- `NavigationCommand`: `MoveTo(AnchorId)`, `Cancel`, `Retry`；`MoveTo` 通过 `LocationRegistry` 检查目标；不提供原始坐标/Transform 命令。
- 结果快照：`NpcId`, `AnchorId?`, `LocationId?`, `NpcNavigationState`, `FailureReason`, `RequestRevision`, `CurrentPosition`, `CurrentTarget`（只读快照）。`RequestRevision` 单调递增用于拒绝过期/替换的结果；未来 Behavior Tree 只调用同一命令入口。
- 失败原因至少包含：`None`, `MissingAnchor`, `RegistryUnavailable`, `NavMeshUnavailable`, `WorldRuntimeUnavailable`, `OriginOffNavMesh`, `TargetOffNavMesh`, `InvalidStandingSurface`, `PartialPath`, `InvalidPath`, `PathDeviation`, `NavMeshBlocked`, `BlockedByPlayer`, `BlockedByObstacle`, `Stuck`, `SimulationDeltaExceeded`, `InvalidSimulationDelta`, `SceneUnloading`, `InvalidConfiguration`。错误必须可区分且进入 Debug UI；普通 Pause 不是失败，不靠异常消息或静默 Idle 冒充成功。

### D10. 场景装配、生命周期握手与本地 NavMesh 数据

正式层级新增/使用：

- `Village/Npcs`：唯一 `NpcSimulationCoordinator`、唯一 NPC Prefab 实例 `FarmerMira`（根上 `NpcRuntimeAgent`、`CharacterController`、`NpcMotor`，`Visual` 子层含 `NpcAnimationDriver`）。
- `Village/Navigation`：唯一 `LocationRegistryScene`（绑定 19 个 Transform-only 锚点）、唯一 `NavMeshSurface`（序列化数据为空，避免依赖被忽略的本地资产）与唯一 `VillageNavMeshLoader`（在运行时从稳定 Resources 路径加载本地生成 NavMeshData 并赋给 Surface）。不添加 `NavMeshModifier` 运行时组件；精确来源过滤在 Editor 烘焙器中完成。
- `Village/DebugCanvas/NpcNavigationPanel`：唯一最小 `NpcNavigationDebugView` 与标准 UGUI/TMP 控件；沿用现有 EventSystem/InputSystemUIInputModule。
- 正式 Village 路径、GUID、Build Settings、唯一 Camera/AudioListener/EventSystem/WorldBootstrap/Player 保持不变；不新增第二相机、输入、场景或 Light。

初始化、重绑定与失败：

1. `WorldBootstrap.OnEnable` 创建权威 session；`LocationRegistryScene.OnEnable` 捕获并校验 19 个锚点。`NavMeshSurface.OnEnable` 初始无数据，`VillageNavMeshLoader` 尝试 `Resources.Load<NavMeshData>("Navigation/VillageNavMesh")`，只在数据有效时赋给 Surface。
2. Coordinator 不依赖只执行一次的 `Start` 绑定：它在每次 `Update` 开头尝试确保已绑定有效的 WorldBootstrap/session、Registry、NavMesh Loader/Surface 与唯一 NPC；首次成功 Token 初始化时只在未注册阶段落到 `anchor.farm.field_work` 的合法室外站立面（不经过 `MoveTo`，不使用 PlayerSpawn）。
3. `Start` 可触发首次绑定尝试，但组件 `OnEnable`/session 引用变化/失效恢复都必须重新执行同一绑定逻辑。组件禁用后重新启用时取消/清理旧路径和旧 frame 消费标记、停在现有合法位置进入 Idle，再绑定当前对象；WorldBootstrap session 被重建后不继续消费旧 session，重新建立新消费帧。
4. 任一配置/重复/注册/NavMesh 缺失或过期/唯一数组件的错误：释放本次部分绑定，NPC 保持安全 Idle/不可移动，Animator 不残留移动姿态，Debug UI 显示原因；不破坏已初始化 Phase 1 系统。失效的 Registry/NavMesh/session 引用不得被后续命令/计时/动画使用。
5. `OnDisable`/`OnDestroy`/场景卸载：先取消所有命令并停移动/动画，再释放 Registry/NavMesh/Debug 引用与按钮监听；重新启用创建新状态/新 revision，不保留旧路径或旧 Transform。
6. 本地 NavMeshData 缺失或过期时场景仍保持可加载（Surface 数据为空、无场景 Missing Reference），运行时/构建前检查输出恢复命令：执行批准的 Editor `VillageNavMeshBaker` 重建 `Assets/_Project/Navigation/Generated/...`，重新打开/初始化后由 Loader 按稳定路径绑定。
### D11. 最小开发调试入口

- 复用 `Village/DebugCanvas` 下新面板，不另建 UI Canvas/EventSystem。显示：`NpcId`、职业、当前世界位置（X/Y/Z，按需格式）、目标 `LocationId/AnchorId`、导航状态、失败原因、当前 Revision、是否测试路线；保留现有 Authoritative time、Pause/scale 与 preview 控件。
- 控件：上一个/下一个已注册有效锚点（或等价的受限选择器）、`Move`、`Cancel`、`Reset Test Route`。所有按钮通过 `Button.onClick`，只调用同一 `NpcNavigationRuntime.MoveTo/Cancel/Retry` 与测试路线调度；不直接改 Transform、不跳过 Registry/NavMesh、不切 Camera。
- 提供一条明确标记 `[DEBUG TEST ROUTE]` 的固定锚点序列：从 `anchor.farm.field_work` 出发/返回，按经过 NavMesh 验证的可行顺序覆盖全部 19 个批准锚点并真实经过两座桥；由开发 UI/测试调度逐段调用 `MoveTo`，不伪装成 Utility AI/Behavior Tree/LLM 自主决策。
- 文本只在快照或控制状态变化时更新；UI 禁用/场景重载取消按钮监听。UI 不显示 Transform 层级、不把世界级 Registry 当成 NPC 私人知识。

### D12. 测试与验收设计

**EditMode**

- 纯 C#：ID 格式/大小写/空值、重复 Location/Anchor/NPC、地点类别/引用与不可变快照；导航状态/Revision/替换/取消/到达；失败原因；`0.05 s` 子步、`5.0 s` 单帧上限、`1x/2x/4x/10x` 输入、非有限/负值拒绝、重复 frame 去重、Pause 为合法零 delta；沿路径有效进展的卡住判定、角点容差 `0.05 m` 和共享的一次自动重算预算。
- 资产/场景合同：Worker_Female FBX/许可证、Generic Avatar 是否有效、项目 URP Lit 材质、至少可用 Idle/Walk（Run 可选）、Prefab 无 NavMeshAgent/Rigidbody/Input/Camera 依赖；Animator Normal/AlwaysAnimate、root motion off、停止移动 Speed=0 且仍可 Idle；`RuntimeScenePolicy` 正负路径/类型；Village Validator 发现重复 NPC/Coordinator/Registry/NavMeshSurface/Loader、错误组件、禁用建筑 Collider、缺失锚点/室内目标/额外 Link、场景 Surface 错存非空本地数据引用。
- NavMesh：有效非空、唯一活动数据、Agent Type 0/Walkable Mask；19 个锚点 Transform-only、室外、有限采样/水平高度/承载面验证及完整路径；**两座桥分别用两桥各自的相邻两岸起点验证 Complete 且实际穿过对应桥走廊**，不能用另一桥绕行替代；建筑内部/屋顶、水域/河床、悬崖、地图外与作者禁用 Collider 不可走；水域排除不误伤桥面；输入不变时连续两次烘焙规范哈希相同；站点/来源缺失或过期时预构建检查失败。静态 NavMesh 结论不冒充 PlayMode 行为。

**PlayMode**

- 正式 Village 实际启动：唯一农夫在 `FarmFieldWork` 而非 PlayerSpawn 初始化；外观与玩家可区分、脚底落地、URP 材质正常、初始 Idle；固定 `[DEBUG TEST ROUTE]` 逐段调用真实导航命令，真实经过两座桥并到达 19 个批准锚点，记录每段结果/失败原因。
- 运行时路径安全：在桥边、河岸、建筑转角和真实碰撞造成候选位置/路径偏离时，验证有限采样、水平/高度偏差、实际承载面、`NavMesh.Raycast` 与 `CharacterController.Move` 后位置检查生效；异常位置停止导航、最多一次有界重算后明确失败，不吸附/不改 Transform/不传送；静止碰撞滑动不被判定为有效路径进展。Artifact/测试必须包含必要的桥边/河岸/建筑转角场景。
- 命令与物理：未知/空锚点、无效/部分路径、无 Registry/NavMesh、无效承载面、Off-NavMesh 起点/目标均安全失败；Cancel、目标替换、Retry、Player 实体阻挡、最多一次自动重算与预算耗尽失败可见；无穿模/推挤 Player。
- 时间与动画：Pause 冻结位置/朝向/Animator 姿态/所有计时，恢复无跳跃/不补播；`1x/2x/4x/10x` 验证相同真实时间对应模拟推进量、相同模拟时间在可比较条件下移动一致；重复 Unity 帧/重复 tick 不双消费；5.0 s 内长帧按子步（在 10x 重点实测 0.4–0.5 s 真实帧）正确，>5.0 s 在第一导航子步前 `SimulationDeltaExceeded` 且不部分移动；非法/非有限 delta 安全失败；普通 Pause 不报错。
- 动画状态：Idle/Arrived/Blocked/Cancelled 时 Speed=0 且未暂停时正常播放 Idle（到达后不冻结在 Walk）；Pause 冻结姿态；初始失败/超限不残留旧移动动画；离屏 Animator 保持逻辑一致。
- 生命周期：Coordinator 禁用后重新启用会重新绑定；WorldBootstrap session 禁用/失效/重建后停止消费旧引用并在新 session 上重绑；Registry/NavMesh 失效时不执行命令/推进；场景 unload/reload 无旧对象/路径/监听；Resident/Observer 切换与离屏不改变同一 NPC 导航。
- UI：实际 `Button.onClick` 路径验证锚点选择、Move、Cancel、Reset Test Route、失败原因和禁用状态；现有 Pause/scale/Preview/Mode UI 回归不注入 NPC 移动；捕获正式 Game View 截图/视频，覆盖 NPC 外观/移动/双桥/碰撞/Pause/倍率/长帧/调试 UI。

**回归/构建/人工**

- Phase 1 Apply 基线记录为 HEAD `20fbcecc3c734e213464c07a6675a31a5c99e86e`，已记录 EditMode `140 passed / 0 failed / 26 ignored`、PlayMode `31 passed / 0 failed / 1 Explicit skipped`、Village Validator `0 errors`；Apply 完成后必须实际运行当前完整 EditMode/PlayMode/Validator 并记录真实总数/通过/失败/跳过/耗时/XML 路径，不能沿用旧数字或虚构新数字。
- 生成当前工作树 Windows Development Build 并实际启动，验证 Village、NPC、本地重建后的 NavMesh 与基本导航；检查缺失/过期 NavMesh 的构建前阻断。
- 人工 PlayMode 验收：外观/落地、19 锚点、两桥各自双向、建筑/水域/悬崖/边界阻挡、Player 接触、Cancel/Replace/Retry、PathDeviation/失败、Pause/1x/2x/4x/10x/异常长帧、离屏/模式切换、重载、Debug UI。证据保存到 `docs/evidence/phase2-npc-runtime-navigation/`，UI/可见行为无截图时报告原因。
## Expected Change Surface

以下为已批准的 Apply 范围；最终 Files 清单必须与真实 diff/status 一致：

- **新增纯领域程序集**：`Assets/_Project/Scripts/Agents/Hearthvale.Agents.asmdef`（`noEngineReferences: true`）及真实使用的 ID、定义、Location Registry、导航状态/失败/模拟策略类型；不创建空目录或占位扩展。
- **新增运行适配**：`Assets/_Project/Scripts/Presentation/Npc/`（`NpcRuntimeAgent`、`NpcMotor`、`NpcAnimationDriver`）、`Assets/_Project/Scripts/Presentation/Navigation/`（`LocationRegistryScene`、`NpcSimulationCoordinator`、`NpcNavigationRuntime`、`VillageNavMeshLoader`、`NpcNavigationDebugView`、必要配置/校验类型）。
- **新增项目自有资源**：`Assets/_Project/Configs/Npcs/Npc_Farmer_Mira.asset`、`Assets/_Project/Configs/NpcNavigationConfig.asset`、`Assets/_Project/Prefabs/Npcs/Npc_Farmer_Mira.prefab`、`Assets/_Project/Materials/Npc/*`、`Assets/_Project/Animations/Npc/*` 及相应 `.meta`。
- **新增角色源（CC0）**：`Assets/ThirdParty/Quaternius/UltimateAnimatedCharacterPack/Models/Worker_Female.fbx` 与 `.meta`；许可证沿用既有 `License.txt`，不改其他角色/源资源。
- **本地生成 NavMesh（不纳入 Git）**：`Assets/_Project/Navigation/Generated/Resources/Navigation/VillageNavMesh.asset` 与本地 manifest（由精确 `.gitignore` 排除，不出现在 tracked diff）；不提交生成的 `.asset`/`.meta`，场景不序列化对其引用。
- **新增 Editor 工具**：`Assets/_Project/Editor/Navigation/VillageNavMeshBaker.cs`、`VillageNpcSceneInstaller.cs`、`VillageNavigationValidator.cs`、必要的证据/检查工具；修改 `CommandLineBuild.cs` 以在构建前检查本地 NavMesh 缺失/过期。
- **修改现有工程**：`.gitignore`（仅忽略生成的本地 Navigation 目录）、`Packages/manifest.json`、`Packages/packages-lock.json`、`ProjectSettings/NavMeshAreas.asset`（仅 Agent 0 批准参数）、`Hearthvale.Presentation.asmdef`、`Hearthvale.ProjectFoundation.Editor.asmdef`、EditMode/PlayMode Tests `.asmdef`、`RuntimeScenePolicy.cs`、`VillageArtVillageValidator.cs`、`RuntimeDebugUI.cs`（仅子面板握手最小修改，如确需）、`Village.unity`。
- **新增测试**：Agents/Location 纯逻辑、导航状态/角点/模拟时间、资产/Prefab/Animator、NavMesh/双桥/锚点/排除/本地重建与过期检查、PlayMode 路径偏离/阻挡/时间/动画/UI/生命周期/重载测试；可扩展既有测试但不得削弱原断言。
- **Apply 完成后同步文档**：`docs/TDD.md`、`docs/DECISIONS.md`、`docs/ROADMAP.md`、`docs/AI/*`、`docs/THIRD_PARTY_ASSETS.md`、`docs/evidence/phase2-npc-runtime-navigation/`。不修改正式 Specs 或历史归档。
## Risks / Trade-offs

- [Worker_Female 尚未在 Unity 实测] → Apply 先导入并记录 Bounds/Pivot/正面/骨架/Avatar/clip/材质/尺度/落地；若与玩家不能区分或导入失败则报告并停止相关变更；不强制复用 Worker_Male 的 Generic Avatar，Run 非必要时以 Idle/Walk 完成 MVP。
- [路径跟随在转角可能切角/偏离 NavMesh] → Agent Radius 0.40 大于 CC 0.32，逐角点切换容差 0.05 m，单子步不越过当前角点；候选/实际位置有限采样并检查水平/高度/真实承载面，`NavMesh.Raycast` 防切边，Move 后复验；异常即停止、最多一次有界重算或明确失败，绝不吸附/传送。
- [玩家阻挡/碰撞滑动被误判为前进] → 使用沿路径有效进展而非任意水平位移判定卡住；Player 阻挡接受物理阻挡+一次自动重算+明确失败，不做动态 steering；PlayMode 真实测试。
- [水域排除体误伤桥面或河床误成可走] → 按桥面高度检查/调整 ModifierBox，分别对每座桥用相邻两岸起点做真实双向路径并确认穿过本桥走廊，不能以另一桥绕行替代；负向检查建筑/水/悬崖/屋顶/河床。
- [长帧/高倍率导致积压或动画/位移不一致] → 0.05 s 子步、5.0 模拟秒/帧上限、第一子步前 fail-fast；不积压/补偿/传送；Pause 冻结姿态，停止移动 Idle 正常播放，超限/失效清 Speed；以 10x 和长帧实测校准。
- [组件/session 重建后消费旧引用] → 每帧绑定检查，禁用再启用/session 失效重建自动重绑新 session/Registry/NavMesh；旧路径/frame 标记清理；失效对象不消费。
- [本地 NavMesh 不纳入 Git 导致克隆后缺失] → 场景不保存对忽略资产的引用，使用稳定 Resources 路径 Loader；Editor 可重复烘焙命令重建本地文件/manifest，CommandLineBuild 在构建前检查缺失/过期并明确失败；不临时提交生成数据掩盖。
- [NavMeshData 派生数据授权] → 只从项目自有碰撞代理生成，审计第三方引用；本地不提交，不把“无第三方 GUID”当成公开分发授权。
- [自研路径跟随复杂度] → 仅实现当前 NPC 需要的角点跟随、有限局部校验、卡住/重算/失败，不建 ECS、A*、ORCA/RVO、复杂 steering 或动态 NavMesh；若三次修复仍不通过则报告阻塞。

## Migration Plan

1. **已批准基线**：用户已于 2026-12-15 批准本 Change；记录 HEAD `20fbcecc3c734e213464c07a6675a31a5c99e86e`、Phase 1 测试基线、Village GUID/SHA、Packages/ProjectSettings/`.meta` 备份；记录既有脏文件 `VILLAGE_VALIDATION_REPORT.md`，不触碰/不混入。
2. **依赖与 Agent 配置**：Apply 安装/验证 `com.unity.ai.navigation` `1.1.7`，调整 Agent Type 0 批准参数，保存 UPM/Console/回滚证据。
3. **角色优先**：通过 Unity Editor 导入 Worker_Female，实测 Bounds/Pivot/骨架/Avatar/动画/材质/尺度/朝向，建立项目自有材质与最小 Idle/Walk（Run 可选）动画、静态配置和 NPC Prefab。
4. **纯领域与地点注册**：新增 Hearthvale.Agents、ID/静态定义/LocationRegistry、导航状态/模拟策略及 EditMode 测试；通过 Editor 添加 17+2 Transform 锚点并先做静态位置/净空检查（暂不声称可达）。
5. **实际 NavMesh 与可达性**：实现/执行 Editor 本地烘焙器、本地 Loader 与 prebuild 检查；先烘焙、检查排除体与双桥高度关系，再对 19 锚点执行有限采样/完整路径/承载面审计；两桥各自双向和禁止区负向测试通过。
6. **导航/碰撞/动画/时间**：实现 CharacterController 唯一写入、逐角点跟随、局部 NavMesh 校验、卡住/重算/失败、集中 Coordinator、禁用/重建重绑定、Animator Normal/AlwaysAnimate 与 D4/D8 契约；逐项 EditMode/PlayMode。
7. **最小 Debug UI 与场景合同**：实现 NpcNavigationDebugView/测试路线；精确扩展 RuntimeScenePolicy、Village Validator、标识/引用与场景重载测试。
8. **全量回归/证据/构建**：运行定向和完整 EditMode/PlayMode、Validator、OpenSpec strict、GUID/`.meta`/本地重建/依赖审计；执行人工 PlayMode 验收脚本并保存实际截图/视频；生成并启动最新 Windows Development Build。
9. **报告停止**：记录实际修改文件、真实测试计数/路径/耗时、19 锚点与双桥结果、运行时偏离/失败、时间/倍率/长帧实测、角色/材质/动画校准、本地 NavMesh 重建策略、未验证项和风险；停止等待用户人工验收，不 Archive、不修改正式 Specs、不 git add/commit/push。

**回滚**：恢复备份的 Village/ProjectSettings/`.gitignore`/manifest/lock 和 asmdef/Validator/测试；移除新增 NPC Prefab、Agents、Presentation NPC/Navigation、Materials/Animations/Configs 与 `.meta`；删除本机生成的局部 `Assets/_Project/Navigation/Generated/` 与 manifest；确保原 17 锚点/项目 Collider/1173 禁用作者 Collider、场景 GUID/Build Settings 和 Phase 1 四灯/单 Camera/World Runtime/Player/Camera 基线不变。回滚不修改第三方源或正式 Specs。

## Approved Scope and Apply Baseline

用户在 2026-12-15 明确批准：

- 首名 NPC `npc.farmer.mira`（农夫米拉），`Worker_Female` 作为首选 CC0 候选并在 Apply 实测校准；不无条件复用 Worker_Male Avatar，缺少非必要 Run 不阻断仅需 Idle/Walk 的 MVP。
- 新增有真实职责的纯 C# `Hearthvale.Agents` 程序集；`LocationId` 与 `AnchorId` 分离；原 17 锚点保留并新增 `FarmFieldWork`、`WoodlandEdgeWork`（19 个）。
- `Unity AI Navigation 1.1.7`、`NavMeshAreas.asset` 最小参数调整、项目自有碰撞代理烘焙方案；`CalculatePath + CharacterController` 单一位移权威；集中 `NpcSimulationCoordinator`、最小 Debug UI/测试路线。
- 时间起点：0.05 模拟秒子步、2.1 m/s walk、5.0 模拟秒/帧 fail-fast、第一子步前超限检查；保留 WorldRuntimeSession 权威契约且不修改 WorldClock/WorldRuntimeSession/PlayerController/Camera 核心契约。
- 运行时局部 NavMesh 安全约束、逐角点容差/不越角点、有限采样+水平/高度/承载面区分、NavMesh.Raycast、Move 后校验、有界重算/失败；不做自研 A*/ORCA/RVO/复杂 steering/动态 NavMesh；Player 阻挡 MVP 边界为物理阻挡+最多一次自动重算+明确失败。
- 动画停止移动与暂停区分：停止移动 Speed=0 并正常 Idle；Pause 冻结姿态；恢复不补播；超限/初始化失败不残留移动动画；倍率按实际消费模拟秒和 Normal Animator 口径。
- 生成 NavMeshData **仅本地生成，不提交 Git**；可重复烘焙、精确来源/指纹、规范几何验证、稳定场景引用恢复、本地重建文档与构建前缺失/过期检查。
- 保留 Phase 1 基线并要求完整回归、Windows Development Build、实际 NPC/双桥/碰撞/暂停/倍率/Debug UI 证据；不提前实现 Needs/Utility AI/Behavior Tree/LLM/室内/对话/经济/记忆/持久化；不修改正式 Specs/历史归档，不 Archive/commit/push。
