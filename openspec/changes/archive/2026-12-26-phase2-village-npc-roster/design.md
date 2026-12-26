# Design

## Context

当前基线 `main @ a4604f6` 只有一名可行动 NPC `npc.farmer.mira`（米拉），采用 `NpcRuntimeAgent + NpcMotor + NpcAnimationDriver + NpcNavigationRuntime + NpcRoutineDriver`，由 `NpcSimulationCoordinator` 统一消费权威模拟时间。正式 Village 有 19 个 Transform-only 锚点、一个 `LocationRegistryScene`、一个 `NavMeshSurface`/`VillageNavMeshLoader`，以及位于 `Village/DebugCanvas/NpcNavigationPanel` 的开发调试面板。默认 TMP 字体 `LiberationSans SDF` 不含 CJK 字形。

本 Change 只把村庄人口与玩家查看体验补齐为可验证的静态基线：五名 NPC 存在、四名不行动、两名新增酒馆驻留锚点、五人中文 NPC 面板与头像、旧开发面板对玩家隐藏。四名新 NPC 不接 Needs/Utility/日程/占座/移动，也不接 LLM 或真实对话。

## Goals / Non-Goals

- 目标：GDD §5 的五名初始职业与中文身份在正式 Village 中可见；21 锚点全部室外可达且 Transform-only；玩家能用中文面板查看每名 NPC 的只读状态（米拉真实需求/活动，四名静态居民显示配置初值并标注 STATIC）；米拉既有行为与 21 锚点调试路线不回归；旧调试面板不再干扰玩家但不破坏现有自动化。
- 目标（D11 范围修订）：在观察模式（StableObserver）下点击 NPC 头像/条目，一次性把观察相机对焦到该 NPC，取景复用 Resident 相机的 yaw/俯仰/距离/目标高度参数；只对焦一次、不跟随、不因目标移动而移动，Resident 点击只展开详情不动相机，过渡期间点击忽略。
- 非目标：LLM、真实对话/对话行为、四名新 NPC 的 Needs/Utility/日程/移动、存档、设置页、玩家 HUD 重做、经济/委托、新活动类型、通用多 NPC 调度器、跨骨架 retarget、静态居民碰撞/NavMesh 参与、NavMesh 重烘焙（除非 21 锚点验证证明必须，且必须先停下报告）。

## Decisions

### D1. 五名 NPC 的身份、职业与初始锚点

`NpcOccupation` 扩展为五个英文枚举值：`Farmer = 0`、`Blacksmith = 1`、`Merchant = 2`、`TavernKeeper = 3`、`Woodcutter = 4`；`NpcDefinition` 仅接受这五个已定义值。`NpcId` 继续使用 `npc.<occupation>.<name>` 小写稳定格式，中文显示名仅用于 UI。

| NpcId | 中文名 | 职业 | 初始锚点 | 运行形态 |
|---|---|---|---|---|
| `npc.farmer.mira` | 米拉 | 农夫 | `anchor.farm.field_work` | 唯一模拟 agent（既有 Needs/Utility 行为，保持） |
| `npc.blacksmith.bran` | 布兰 | 铁匠 | `anchor.smithy.anvil_work` | 轻量静态居民（STATIC / NOT ACTIVE） |
| `npc.merchant.sela` | 塞拉 | 商人 | `anchor.market.stall_02` | 轻量静态居民（STATIC / NOT ACTIVE） |
| `npc.tavernkeeper.owen` | 欧文 | 酒馆老板 | `anchor.tavern.keeper_post` | 轻量静态居民（STATIC / NOT ACTIVE） |
| `npc.woodcutter.tomas` | 托马斯 | 樵夫 | `anchor.woodland.edge_work` | 轻量静态居民（STATIC / NOT ACTIVE） |

锚点分配理由：铁匠站 `anchor.smithy.anvil_work`（现有铁砧作业位，面向工具面）；商人站 `anchor.market.stall_02`（四个摊位中 02 位于集市西侧、面向主路且与 01/03/04 不重叠，避开米拉酒馆/农场常用路线）；酒馆老板站新增 `anchor.tavern.keeper_post`（酒馆入口外侧、面向入口的上班位）；樵夫站 `anchor.woodland.edge_work`（现有林地边缘作业位，室外可达且不占用桥面）。

四名新 NPC 是**轻量静态居民**：Prefab 仅含 `Visual`（Animator 循环 Idle 片段）+ `NpcStaticResident`（持 `NpcDefinitionAsset` 与初始疲劳/社交初值）；**不含** `CharacterController`、`NpcMotor`、`NpcAnimationDriver`、`NpcRuntimeAgent`、`NpcNavigationRuntime`、`NpcRoutineDriver`。它们不注册进 `NpcSimulationCoordinator`，不参与锚点占用/模拟时间/Needs/Utility/日程/移动，不接收导航命令。应用安装器按初始锚点 Transform 的位置与朝向把它们放到 `Village/Npcs/<Name>`，此后位置/朝向不再写入、不随时间变化。窗口 11 接行为时再升级为完整 agent。

### D2. 静态居民实现、动画与暂停策略

- 静态居民不进入导航与模拟，因此不存在阻挡米拉路线或玩家通行的问题：它们没有 `CharacterController`/影响导航的 Collider，不会产生 `BlockedByObstacle`。
- `NpcStaticResident`（`Hearthvale.Presentation.Npc`）只读 session 暂停态（现有世界时间控制的暂停标志），据此设置 `Animator.speed`：暂停时 = 0（Idle 冻结），运行时 = 1（Idle 按 Animator 自身时钟循环播放）。它**不建时钟、不消费模拟 delta、不写 Transform、不读/改任何世界状态**。
- 因此静态居民的 Idle 是纯装饰展示，不参与权威模拟时间；暂停/恢复仅切换 `Animator.speed`，恢复后从当前姿态继续而不补播。这是与“只摆放不接行为”一致的刻意取舍。
- 静态居民无碰撞、玩家可穿过——本 Change 明确不做实体碰撞；需要时可随窗口 11 把它们升级为完整 agent 时再统一设计。米拉不受影响，仍走原 `NpcRoutineDriver`/`NpcNavigationRuntime` 路径。

### D3. 模型选择、导入与 Prefab

从 `download/Ultimate Animated Character Pack.zip`（52 FBX，CC0 1.0）选择四个与现有 `Worker_Male`（玩家）和 `Worker_Female`（米拉）区分明显的角色；Apply 时在 Unity 中看外观确认，若不合适按替代清单替换并记录原因。

| NPC | 选用 FBX | 选择理由 | 替代 |
|---|---|---|---|
| 布兰（铁匠） | `Viking_Male.fbx` | 粗犷体态、长发/胡须感与深色厚重装束，最接近铁匠气质；与 Worker_Male/Female 轮廓差异大 | `Soldier_Male`（更硬朗但偏军装）；`OldClassy_Male`（帽装偏商人） |
| 塞拉（商人） | `OldClassy_Female.fbx` | 有帽装与衬衫/裤装组合，整洁商人气质；与米拉和三名男性 NPC 形成轮廓/配色差异 | `OldClassy_Male`（若希望全男性阵容）；`Cowboy_Female`；`Suit_Female` |
| 欧文（酒馆老板） | `Chef_Male.fbx` | 厨师/酒馆经营者装束辨识度高，颜色与轮廓均不同于其他角色 | `Chef_Female`（若希望性别多样）；`Casual2_Male`（更日常） |
| 托马斯（樵夫） | `Casual2_Male.fbx` | 朴素日常衬衫/裤装，适合户外劳动者，与玩家 `Worker_Male` 和米拉 `Worker_Female` 都不同模；配色可调为土褐/苔绿 | `Worker_Male`（已导入但会与玩家同模）；`Casual3_Male`；`Cowboy_Male` |

- 每个新 FBX 以独立 `ModelImporter` 配置：`animationType = Generic`、`avatarSetup = CreateFromThisModel`、`materialImportMode = None`、`importAnimation = true`、`importCameras = false`、`importLights = false`；不假设跨角色 Generic Avatar 或 clip 兼容。
- 每个角色生成项目自有循环 Idle 动画（从该 FBX 的 `|Idle` 片段复制，命名为 `<Role>_Idle.anim`）与一个最小 `AnimatorController`（仅 Idle 状态循环，不使用移动 Blend Tree、不依赖 `NpcAnimationDriver` 的 `Speed` 参数）；`Animator.speed` 由 `NpcStaticResident` 在暂停时置 0。
- 每个角色生成约 7 个左右项目自有 URP Lit 材质（路径 `Assets/_Project/Materials/Npc/<Role>_*.mat`，颜色与米拉/玩家区分），挂到 Prefab `Visual` 子节点。静态居民 Prefab 结构为根 `NpcStaticResident` + `Visual` 子节点（含模型/材质 + `Animator` 循环 Idle）；根节点不含 `CharacterController`/`NpcMotor`/`NpcAnimationDriver`/`NpcNavigationRuntime`/`NpcRuntimeAgent`/`NpcRoutineDriver`；`Visual` 局部旋转按模型轴校准并记录。
- 四个 `NpcDefinitionAsset` 放 `Assets/_Project/Configs/Npcs/Npc_<Occupation>_<Name>.asset`，含 `NpcId`、中文名、职业、初始锚点与既有 `NpcDefinition` 字段，并新增只读字段 `InitialFatigue`/`InitialSocial`（静态居民默认 `10.00`/`60.00`；米拉忽略该字段，改用真实 `NpcRoutineDriver`）。四个静态居民 Prefab 放 `Assets/_Project/Prefabs/Npcs/Npc_<Occupation>_<Name>.prefab`；场景实例位于 `Village/Npcs/<Name>`。所有新增文件保留 Unity 生成 `.meta`，GUID 不复用/不手改。

### D4. 两个新锚点

新增两个仅 Transform 的室外锚点，保持现有 19 个锚点与 `SmithyAnvilWork` 修正不变：

| AnchorId | Transform 路径 | 所属地点 | 类型 | 用途 |
|---|---|---|---|---|
| `anchor.tavern.keeper_post` | `Village/Landmarks/Tavern/Anchors/TavernKeeperPost` | `location.tavern` | `WorkPoint` | 酒馆老板上班位 |
| `anchor.tavern.keeper_door` | `Village/Landmarks/Tavern/Anchors/TavernKeeperDoor` | `location.tavern` | `Entrance` | 酒馆老板住处门口 |

- 位置在 Apply 时基于正式场景酒馆入口与建筑外轮廓标定：必须在建筑外、室外可达、NavMesh 合法站立、至少 1 m 站立半径与 2 m 障碍净空，不与 `TavernEntrance`/两个 seating 锚点或建筑 Collider 重叠；朝向面向入口/通行方向。建议 `keeper_post` 位于酒馆入口外侧靠墙、`keeper_door` 位于酒馆侧后方住宅门口外侧；具体坐标在 Apply 由 Validator 实测并记录，不在 Planning 中虚构精确坐标。
- 新增锚点加入 `VillageNpcInstaller.AnchorSpecs`、`LocationRegistryScene.anchors`、`NpcNavigationDebugView.TestRouteAnchorIds`，锚点总数 21；不新增建筑、模型、Collider、NavMeshLink 或室内结构。若 21 锚点导致必须重烘焙 NavMesh，Apply 先停下报告，不自行烘焙。

### D5. 头像生成方案

- 新增 Editor 工具 `NpcPortraitRenderer`（`Assets/_Project/Editor/Npcs/`）：在隔离的临时场景或隐藏层中实例化每个 NPC Prefab，使用统一相机（正交/固定 FOV、统一距离、固定朝向、统一背景与两盏方向光/环境光）、固定分辨率 `512×512`，渲染到临时 `RenderTexture`，再 `ReadPixels` 编码 PNG 写入 `Assets/_Project/UI/Portraits/portrait_<npcId>.png`（例如 `portrait_farmer_mira.png`）。
- 统一取景：角色完整头部与上半身居中、相同留白比例、相同背景色；不在运行时动态截取，不依赖 Game View/窗口尺寸。生成工具幂等，重跑覆盖同名 PNG 并保留 `.meta` GUID（首次创建后不重建）。
- 五张 PNG 入库并保留 `.meta`；`docs/THIRD_PARTY_ASSETS.md` 记录“由 Quaternius CC0 模型渲染的项目自有头像”，不把头像声称为第三方原始文件。
- Apply 时在 Unity 中实际打开五张头像确认：无缺失材质、无裁切、五人外观可区分；若外观不可接受，调整模型/取景后重渲染并记录。

### D6. 中文字体资产方案

- 字体：Noto Sans SC Regular，来源为官方 Noto CJK 仓库 `Sans/SubsetOTF/SC/NotoSansSC-Regular.otf`（已核实可获取，HTTP 200，约 8.33 MB；Planning 不下载入库）。许可：SIL Open Font License 1.1，随字体放入官方 OFL 许可证文本。
- 入库路径：`Assets/_Project/Fonts/NotoSansSC-Regular.otf`（或 `.ttf`，按实际下载格式）、`Assets/_Project/Fonts/OFL.txt`（或 `NotoSansSC-OFL.txt`）及 `.meta`；`docs/THIRD_PARTY_ASSETS.md` 记录字体名称、版本/来源 URL、许可、SHA-256 与文件大小。
- TMP 资产：在 Unity 2022.3 + TMP 3.0.7 中创建动态 SDF Font Asset（`Assets/_Project/Fonts/NotoSansSC-Regular SDF.asset`，Dynamic atlas、Atlas Population Mode = Dynamic、默认字符集包含 ASCII 与常用中文，渲染模式与面板一致），赋给 NPC 面板所有 TMP 文本；可同时登记为 `TMP Settings.m_fallbackFontAssets` 的 fallback（仅追加，不移除 LiberationSans）。不修改 TMP 包源码。
- 若字体无法下载或校验失败：Apply 停止并报告，不静默回退到不含 CJK 的字体，也不把豆腐块当作验收通过。

### D7. NPC 面板布局与交互（UGUI + TMP，中文）

- 新增 `Village/DebugCanvas/NpcRosterPanel`（或独立 `NpcRosterCanvas`，优先放在现有 DebugCanvas 下的批准 UI 子树以复用 Canvas/EventSystem；最终路径在 Apply 记录并同步 Validator）。组件 `NpcRosterView`（`Hearthvale.Presentation.Npc`）只读：米拉来自 `NpcSimulationCoordinator.Agents`（唯一 agent）、`NpcRoutineDriver` 与 `NpcNavigationRuntime`；四名静态居民来自各自 `NpcStaticResident` + `NpcDefinitionAsset`（身份、初始疲劳/社交初值）及其 Transform。面板不新增可变业务状态源，不直接写 Transform，不伪造行为。
- 可见性：面板在正式 Village **默认可见**，提供中文“村民”按钮切换显隐；`RuntimeDebugUI` 保留不变；旧 `NpcNavigationPanel` 保持 CanvasGroup 隐藏（见 D8）。
- 布局：左侧/顶部为五条 NPC 条目（头像 + 中文名 + 中文职业），点击条目或头像选中；右侧/详情区显示：
  - 身份：中文名、中文职业、`NpcId`。
  - 位置与状态：世界坐标（保留两位小数）、当前锚点/目标、导航状态；米拉显示真实状态，其余四人显示 `IDLE`、`NOT ACTIVE`、`STATIC`（不伪造 Moving/Arrived）。
  - NEEDS：五人统一显示 `FATIGUE` 与 `SOCIAL` 两栏，范围 0–100、两位小数。米拉读取真实 `NpcRoutineDriver.CurrentNeeds`；四名静态居民显示其 `NpcDefinitionAsset` 配置初值（默认 `10.00` / `60.00`）并明确标注 `STATIC`（不随时间变化、非模拟值），**不使用 `N/A`/`--`**。
  - ACTIVITY：米拉显示真实当前活动、阶段、目标锚点、失败/OK 状态（复用现有只读字段）；其余四人显示 `IDLE / NOT ACTIVE / STATIC`。
  - 对话选项：中文按钮“打招呼 / 闲聊 / 询问 / 告别”，仅按钮占位，不调用 LLM、不产生行为、不写状态；可禁用或点击无副作用（Design 选择禁用并标注“对话尚未接入”）。
  - 对话历史：只读区域，本轮空状态“暂无对话记录”；可建最小内存对话历史模型（仅保存显示条目，不持久化），初始为空，不塞假数据。
- 交互：点击头像或条目展开该 NPC 详情；再次点击或切换条目切换选中；面板默认可见，中文“村民”按钮切换面板显隐（不重做玩家 HUD）。所有文本来自只读快照，稳定帧缓存避免逐帧格式化/分配；不可用时显示 `不可用` 与原因，不显示伪造数据。
- 现有 DebugCanvas 的 `RuntimeDebugUI`/`RuntimeModeUI` 职责不变；新面板与旧 NpcNavigationPanel 并列但旧面板隐藏。

### D8. 旧调试面板隐藏方案

- 选择 CanvasGroup 方案：在 `Village/DebugCanvas/NpcNavigationPanel` 上添加 `CanvasGroup`，`alpha = 0`、`interactable = false`、`blocksRaycasts = false`；保持 GameObject 激活与 `NpcNavigationDebugView` 启用。这样不改变对象层级、按钮引用、`NpcNavigationDebugView` 的内部状态与现有 PlayMode 测试通过 `Button.onClick.Invoke()`/组件直接调用的路径。
- 在 `NpcNavigationDebugView.OnEnable`/Editor 安装器中确保 CanvasGroup 配置幂等；不删除面板、不改 `RuntimeScenePolicy` 的批准路径、不移动节点。玩家在 Game View 看不到也点不到旧面板；开发测试仍可驱动它。
- 影响与后续：`RuntimeDebugUI` 仍显示时间控制（这是现有调试 UI 的一部分，不在本 Change 重做）；旧面板后续迁移到设置页由独立 Change 设计。若隐藏后某个 PlayMode 测试依赖 `raycastTarget`/CanvasGroup 可见性，Apply 时更新该测试并记录，不得删测试掩盖回归。

### D9. Validator 与测试从 19→21 的影响清单

| 文件/位置 | 现状 | 变更 |
|---|---|---|
| `VillageNpcInstaller.AnchorSpecs` | 19 项 | 增加 `TavernKeeperPost`、`TavernKeeperDoor` 两项；日志/菜单文案 19→21 |
| `VillageNpcInstaller.EnsureNpcsRoot/CreateOrUpdateNpcPrefab` | 只安装 `FarmerMira`，`agents.arraySize=1` | 保留 Mira 为唯一 `NpcRuntimeAgent` 装入 coordinator（`npcAgents` 仍仅 Mira 一项）；另按清单安装四名静态居民为 `Village/Npcs/<Name>` 下的 `Visual + NpcStaticResident` 对象（不进入 coordinator）；重复执行幂等 |
| `VillageNpcInstaller.LocationSpecs` | 8 地点 | 不新增地点（两锚点均属 `location.tavern`） |
| `LocationRegistryScene` 序列化 anchors | 19 项 | 21 项，校验唯一 ID/路径/Transform-only |
| `VillageNavigationValidator` | 菜单/报告 `19 Anchors`、`anchors=19` | 菜单与报告改 21；新增两锚点 standing/clearance/Complete 路径检查 |
| `VillageArtVillageValidator.ValidateReplacementAnchors` | 硬编码 17 原锚点 + 19 总数 | 保留原 17 校验，新增 2 锚点计入批准清单，总数 21；`originalCount` 仍 17 |
| `VillageArtVillageValidator.IsApprovedNpcController/Animator` | 仅 `FarmerMira` | `NpcRuntimeAgent` 仍唯一（Mira）；新增批准 4 条 `NpcStaticResident` 路径（各带 `Visual`/`Animator`、无 `NpcRoutineDriver`） |
| `VillageArtVillageValidator.ValidateReplacementNpcNavigation` | `ValidateSingleReplacementComponent<NpcRuntimeAgent>` 仅 FarmerMira；只校验旧面板引用 | `NpcRuntimeAgent` 仍仅 Mira 唯一；逐条校验 4 条 `NpcStaticResident` 路径（定义/Prefab/初始疲劳社交/Visual）；新增 NpcRosterPanel 引用校验；旧面板 CanvasGroup 校验 |
| `RuntimeScenePolicy` | `Dictionary<Type,string>` 每类型只允许一个路径；仅 `FarmerMira`；DebugCanvas 下标准 UI 允许 | 改为“类型→批准路径集合”，使用精确路径、无通配：`NpcRuntimeAgent/NpcMotor/NpcAnimationDriver/NpcNavigationRuntime/NpcRoutineDriver` 仍仅允许 `FarmerMira`；支持 4 条 `NpcStaticResident` 精确路径与 1 条 `NpcRosterView` 精确路径；负向测试覆盖错路径/第 6 名 NPC/未批准类型 |
| `NpcNavigationDebugView.TestRouteAnchorIds` | 19 项 | 21 项（加入两新锚点，保持测试路线覆盖全部锚点） |
| `NpcNavigationPlayModeTests.FullDebugTestRouteReachesNineteenAnchorsAndBothBridges` | 断言 19、45 s 超时 | 改名/断言 21，并保留两桥真实跨越断言；按 21 锚点实测路线耗时调整超时（只允许为实测服务，不得跳过测试） |
| `VillageNavigationTests.LocalNavMeshValidatesNineteenAnchorsAndBothBridges` | 名称/断言 19 | 21 断言 |
| `VillageLayoutTests.ExactlyNineteenApprovedAnchorsUseStablePaths` | 路径数组 19 | 加两新锚点，总数 21 |
| `VillageArtToolingTests` | 断言 19 锚点、NpcRuntimeAgent 唯一 | 21 锚点；`NpcRuntimeAgent` 仍唯一 Mira，另批准 4 条 `NpcStaticResident` 路径，重复/未批准 NPC 仍失败 |
| `NpcAssetContractTests` | 仅米拉资源合同、`NpcRuntimeAgent` 唯一 | `NpcRuntimeAgent` 仍唯一 Mira；新增 4 条 `NpcStaticResident` 合同（定义/初始疲劳社交/Visual/Idle/Animator、无 CharacterController/NpcMotor/NpcNavigationRuntime/NpcRoutineDriver） |
| 新 `NpcRosterUiTests`（EditMode/PlayMode） | 无 | 五头像、五中文条目、详情切换、NEEDS/ACTIVITY（米拉真实、静态居民初值+STATIC）、空历史、按钮无副作用、面板默认可见与“村民”切换、旧面板 CanvasGroup 隐藏、中文渲染 |
| `NpcRuntimeAgent` 记录与 `PrimaryAgent` | `npcAgents[0]` 为 Mira；`PrimaryAgent` 供 Debug UI 使用 | `npcAgents` 仍仅 Mira 一项、`PrimaryAgent` 仍指 Mira；四名静态居民不进入 coordinator，避免破坏现有 Debug/测试 |

### D10. 测试与验收设计

- EditMode：`NpcOccupation` 五值、五定义唯一性/锚点存在、21 锚点清单/Transform-only/无重复、Validator 19→21 正向与“缺少/重复/非批准锚点”负向、米拉既有合同 + 4 条 `NpcStaticResident` 合同（定义/初始疲劳社交/Visual/Idle/Animator、无 CC/Motor/NavRuntime/Routine）、`RuntimeScenePolicy` 精确路径集合正向与“错路径/第 6 个 NPC/未批准类型”负向、头像 PNG 存在且 512×512、字体/OFL/TMP 动态 SDF 资产存在、旧面板 CanvasGroup 配置。
- PlayMode：正式 Village 启动后 `NpcSimulationCoordinator.Agents` 仅含 1 名米拉、场景存在 4 名 `NpcStaticResident` 且位于各自锚点、位置/朝向在多个时间点不变、无 CharacterController/NpcMotor/NpcNavigationRuntime/无 Routine/无占用、`Animator.speed` 随暂停 0/1、旧面板不可见不可点但按钮仍可驱动、新面板默认可见并可由“村民”切换、显示五条目与详情、米拉 NEEDS/ACTIVITY 真实变化、四名显示配置初值（默认 10.00/60.00）+ STATIC/NOT ACTIVE、对话按钮点击后无状态变化且历史保持“暂无对话记录”、中文文本无 TMP 缺字警告。
- 人工 Game View：五名 NPC 外观区分、21 锚点可达、旧面板不可见、新面板默认可见且中文/头像/详情/空历史可读、米拉行为不回归；截图或明确说明无法截图原因。

### D11. 观察模式一次性对焦（范围修订）

- **触发范围**：仅当相机系统 `CurrentMode==CameraMode.Observer` 且 `Phase==CameraTransitionPhase.StableObserver` 时生效。`NpcRosterView` 在点击条目/头像（现有选中入口 `Select(index)` 的按钮回调）时，先刷新详情，再检查相机模式；只有 Observer Stable 才向相机系统发出对焦命令。`Resident` 下点击只展开详情、不触碰相机；`EnteringObserver`/`ReturningResident` 过渡期间点击被忽略（相机系统 `TryRequestObserverFocus` 在非 StableObserver 时返回失败且不改变位姿，UI 不显示误导信息）。
- **一次性取景（复用 Resident 参数，不新造）**：`ObserverCameraMath.TryCreateFocusPose(Vector3 worldPoint, CameraSystemConfig config, out ObserverCameraPose pose)` 是纯数学函数：`pivot = worldPoint + Vector3.up * config.ResidentFollowHeight`（居民相机目标高度），`yaw = WrapYaw(config.ResidentYaw)`，`pitch = ClampPitch(config.ResidentPitch, ObserverMinPitch, ObserverMaxPitch)`，`distance = ClampDistance(config.ResidentDistance, ObserverMinDistance, ObserverMaxDistance)`，并将 pivot 的 X/Z clamp 到地图边界（`ObserverPivotMinX/MaxX/MinZ/MaxZ`），保留目标高度 y。这样得到的位姿其 `CameraPosition - Pivot` 等于 `config.ResidentWorldOffset`，即观察相机与 Resident 相机对同一目标点使用完全相同的 yaw/俯仰/距离取景。对焦把点击时刻的 NPC 位置作为一次性 Pivot，因此不跟随：目标（米拉）此后移动时相机仍停在该 Pivot。
- **安全求解（复用现有观察路径）**：`CameraRigController.TryFocusObserver(ObserverCameraPose requestedPose, out string failureReason)` 仅在 `StableObserver` 下工作：先用现有 `ResolveObserverPivot` 做地图边界 + 地面高度夹取（与逐帧观察一致，最终 pivot 落到地面以上合法高度；观察模式本身要求 `pivot.y >= ObserverMinHeight`，故取景中心不会低于该安全高度，yaw/俯仰/距离仍与 Resident 一致）；随后复用最终位姿碰撞校验（`IsCameraPositionClear`，与 `ClampCameraMotion` 同一判定）验证候选相机位置，必要时在 `ObserverCollisionLiftMaxHeight` 内按步抬升找到清晰位置并把抬升量记入 `_observerLift`。不存在安全解时 `TryFocusObserver` 返回 false 且**保持最后安全位姿**（不改 `_observerPose`/不移动相机）并给出失败原因。真实逐帧 tick 的 `RecoverObserverLift` 会在无遮挡时把抬升平滑回落、有遮挡时保持，与现有观察行为一致。全程使用 `Time.unscaledDeltaTime`，不触碰 `WorldClock`、Resident 相机、玩家或 NPC 行为。
- **显式命令接线与依赖方向**：`CameraSystemController.TryRequestObserverFocus(Vector3 worldPoint, out string reason)` 校验初始化/模式/相位后调用 `ObserverCameraMath.TryCreateFocusPose` 与 `CameraRigController.TryFocusObserver`，成功时把 `_lastObserverPose = cameraRig.CurrentObserverPose`。相机系统只接收世界坐标，不反向依赖 `Hearthvale.Presentation.Npc`，也不引用任何 NPC 类型；由 UI 层（`NpcRosterView`，新增 `[SerializeField] CameraSystemController cameraSystem`）把选中 NPC 的世界位置（米拉 `coordinator.PrimaryAgent.transform.position`；静态居民 `staticResidents[i].transform.position`）传入。
- **恢复语义（D-026 一致）**：对焦成功后 `_lastObserverPose` 更新为该聚焦位姿；切回 Resident 再进入 Observer 时，`RequestToggle` 用 `_lastObserverPose ?? CreateOverviewPose()` 作为进入目标，从而恢复最后聚焦位姿（抬升量在重新进入时按 tick 重新求解）。
- **UI 反馈（不新增大按钮）**：`NpcRosterView` 新增小字 `focusStatusText`（详情区脚注），显示“观察聚焦：已对焦 <中文名>”或“观察聚焦失败：<原因>”；Resident/过渡期间不显示误导性失败。详情其它内容与只读来源保持不变。旧 `NpcNavigationPanel` 仍保持 CanvasGroup 隐藏，`RuntimeDebugUI` 保留。
- **测试**：EditMode 覆盖 `TryCreateFocusPose` 的参数复用（`CameraPosition-Pivot == ResidentWorldOffset`）、地图边界 clamp、null/非有限输入失败；PlayMode 覆盖 Observer 点击切换（相机 Pivot 落到点击 NPC 的 XZ）、Resident 点击只展开不改相机、过渡中点击忽略、聚焦后不跟随（静态居民位置/相机在连续帧内不变）、退出再进入恢复聚焦位姿、聚焦相机位置不穿模（`OverlapSphere` 无批准障碍）。

## Risks / Trade-offs

- [四名静态居民为纯视觉对象、无碰撞，玩家可穿过] → 本 Change 明确“只摆放不接行为”，碰撞交互不在范围；窗口 11 升级为完整 agent 时再统一引入实体碰撞与行为。
- [现有 Validator/测试大量硬编码 19 与唯一 NPC] → 已在 D9 列出影响清单，Apply 必须逐项更新并跑全量 EditMode/PlayMode；不能只改断言通过。
- [新模型 Avatar/Idle 不兼容或外观不佳] → 逐个 Generic Avatar + 独立 Idle，不跨骨架 retarget；Apply 在 Unity 实际查看并按替代清单替换，记录最终选型。
- [字体下载失败或 TMP 动态 SDF 生成失败] → 停止并报告，不用默认字体冒充中文；OFL 与 SHA-256 必须入库可复核。
- [头像渲染依赖 Editor 光照/相机，可能与场景外观不一致] → 固定隔离渲染参数与 512×512 输出，人工验收五张头像一致性；不把运行时截图当头像。
- [旧面板 CanvasGroup 隐藏可能影响依赖可见性的测试] → 保持 GameObject 激活与组件启用，优先用现有直接按钮/组件测试；若个别测试失败按 D8 更新并记录，不删测试。
- [新增静态居民/面板路径可能触发 RuntimeScenePolicy 的严格白名单] → 与 D9 同批改为精确路径集合与负向测试；不通过放宽任意 UI/MonoBehaviour 白名单来通过。
- [静态居民 Animator 不消费权威模拟时间，仅镜像暂停] → 明确为装饰性 Idle；暂停冻结/恢复不补播；不把它当作模拟行为或需求证据。
- [观察对焦取景与 Resident 高度略有差异] → 观察模式要求 `pivot.y >= ObserverMinHeight`，聚焦 pivot 会被地面/最小高度夹取到略高于 Resident 目标高度；yaw/俯仰/距离与 Resident 完全一致，人工验收以“视角方向一致”为准并在证据中说明该夹取。
- [NavMesh 若因 21 锚点不合法而需要重烘焙] → 先停下报告，不自行重烘焙；本 Change 默认不修改 NavMesh 数据。

## Migration Plan

1. 人工审核并批准本 Change 后才进入 Apply；Planning 阶段不修改场景/资产/源码。
2. Apply 顺序：先扩展 `NpcOccupation`/身份契约与测试，再导入四个模型/Avatar/Idle/材质/Prefab/定义资产（含初始疲劳社交），再把米拉作为唯一 agent 安装、把四名静态居民放到锚点，再新增两锚点并更新 Registry/Validator/路线断言，再实现 NPC 面板与字体/头像，最后隐藏旧面板并跑全量测试与 Game View 验收。
3. 若需回滚：删除四个静态居民的 FBX/材质/动画/Prefab/定义资产与场景实例、两个新锚点及面板/字体/头像文件，恢复 19 锚点断言与旧 Validator/Policy；米拉、时间、玩家、相机、导航位移算法与 NavMesh 不受影响。
4. 同步 `docs/THIRD_PARTY_ASSETS.md`（四模型名称/来源/许可、Noto Sans SC 字体/OFL + SHA-256、头像生成说明）与证据；不修改正式 Specs、不 Archive、不提交，直到 Apply 验收通过并获人工归档批准。


