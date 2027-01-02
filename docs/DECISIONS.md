# Hearthvale 设计决策记录 V1.0

- 文档状态：长期设计决策记录；当前实施进度与阶段顺序见 `docs/ROADMAP.md`
- 技术基线：Unity 2022.3.62f3c1 LTS + URP 14.0.12 + Input System 1.14.2
- 最后更新：2026-12-21
- 记录规则：重要架构决策必须先获得人工批准；本文只记录已明确或本轮用于消除计划歧义的决定。

## D-001 使用 Unity 2022.3 Windows 单机技术基线

- 状态：已确定
- 决策：目标平台为 Windows PC 单机游戏，Unity 版本固定为 `2022.3.62f3c1 LTS`。
- 原因：满足客户端作品集定位，技术栈稳定，便于聚焦 NPC 与系统架构。
- 影响：所有依赖、插件、构建和测试必须以 Unity 2022.3 兼容性为前提。

## D-002 采用纯 C# 业务架构

- 状态：已确定
- 决策：不引入 Python 后端、LangChain 或独立向量数据库；模型、Embedding 和存储通过 C# 接口接入。
- 原因：保持单机交付、调试路径和客户端工程闭环；避免多进程部署与跨语言复杂度。
- 影响：RAG、SQLite、Provider 和异步调度在 Unity/C# 内实现；必要原生库必须验证平台兼容性。

## D-003 采用模块化分层架构

- 状态：已确定
- 决策：按 Presentation、Gameplay、Agent Runtime、Cognition、Infrastructure 分层，并使用 Core、World、Agents、Cognition、LLM、Economy、Quests、Persistence、UI、Debugging 等模块逐步组织。
- 原因：降低 Unity 表现与业务规则耦合，便于测试、调试和后续扩展。
- 影响：依赖方向指向抽象；核心业务尽量为纯 C#；Assembly Definition 在真实边界稳定后引入。

## D-004 LLM 只能提出意图，不能修改权威世界

- 状态：已确定
- 决策：所有 LLM 输出先转换为结构化提案，经过解析、合法性、前置条件、版本和权限校验，再由 `IActionExecutor` 执行。
- 原因：保证确定性、公平性、可调试性和存档一致性，防止错误模型输出破坏世界状态。
- 影响：需要明确动作协议、失败结果、过期检测和执行审计；非法 LLM 输出不得执行。

## D-005 采用 Utility AI + Behavior Tree + LLM 混合决策

- 状态：已确定
- 决策：Utility AI 负责需求与目标优先级，Behavior Tree 负责执行/中断/恢复，LLM 负责语言理解、复杂推理、反思和高层规划。
- 原因：兼顾实时性、确定性、可解释性和自然语言能力。
- 影响：普通日常行为不依赖远端模型；非每帧调用 LLM；决策链路需要调试器展示评分与状态。

## D-006 采用事件驱动与分频调度

- 状态：已确定
- 决策：模块通过强类型 EventBus 通信，模拟系统按事件或不同频率调度。
- 原因：避免跨层直接引用、每帧轮询和主线程热点。
- 影响：事件契约、订阅生命周期、线程边界和异常处理必须明确；不能用事件静默掩盖失败。

## D-007 模型不可用时基础行为继续运行

- 状态：已确定
- 决策：LLM/Embedding 服务失败时，Utility AI、Behavior Tree 和本地规则仍能驱动基础日常行为。
- 原因：保证离线开发、测试稳定性和实际可玩性。
- 影响：需要 Mock Provider、清晰降级策略和可观察的降级状态。

## D-008 使用统一 SQLite 数据库进行逻辑隔离

- 状态：已确定
- 决策：计划使用一个 SQLite 数据库，通过 SaveId、NpcId 和访问权限隔离世界、NPC 认知与会话数据。
- 原因：减少单机项目存储复杂度，同时支持事务、查询、证据链和版本迁移。
- 影响：每次私人认知查询必须携带隔离键；数据库操作异步化；具体 SQLite 实现待兼容性提案确认。

## D-009 认知必须区分事实、观察、转述与信念

- 状态：已确定
- 决策：NPC 不允许拥有上帝视角。认知记录保留来源、证据引用、时间戳和重要性，主观信念不与权威事实混同。
- 原因：可信自主行为依赖有限信息和个人视角；证据链也便于调试和防止重复传闻污染。
- 影响：需要访问控制、来源传播链和重复来源识别；调试读取不得进入 NPC 私有知识。

## D-010 记忆检索使用时近性、重要性和语义相关性

- 状态：已确定
- 决策：检索综合时近性、重要性和语义相关性，并使用 Top-K 与 Token 预算裁剪上下文。
- 原因：避免发送全部历史，控制模型成本、上下文长度和隐私暴露。
- 影响：检索器需要可测试评分、过滤和预算逻辑；Embedding 模型与维度必须记录。

## D-011 运行时数据存放在 Assets 之外并禁止提交

- 状态：已确定
- 决策：运行时 SQLite、WAL/SHM 和存档放置在 `Application.persistentDataPath` 下；`.gitignore` 排除相关文件。
- 原因：避免 Unity 导入数据库、版本库污染、存档冲突和意外泄露。
- 影响：持久化 Change 必须定义目录、文件命名、备份和清理策略；测试使用隔离临时目录。

## D-012 采用 OpenSpec 规范驱动开发

- 状态：已确定
- 决策：功能流程为需求讨论 -> Proposal -> Design -> Specs -> Tasks -> 人工批准 -> Apply -> 测试验收 -> Archive -> Git 提交。
- 原因：使需求、技术方案、验收和实现保持可追踪一致。
- 影响：未获人工批准不得 Apply；只有实际验收通过的功能才能归档；OpenSpec 自动生成工作流文件不得擅自修改。

## D-013 GDD、TDD 与 OpenSpec 分工

- 状态：已确定
- 决策：GDD 管理游戏需求，TDD 管理整体技术设计，OpenSpec 管理具体功能规格与变更。
- 原因：避免所有信息集中在单一文档，也避免功能实施绕开可验证规格。
- 影响：文档冲突时先报告；具体参数和接口由对应 Change 细化，但不得违背已批准基线。

## D-014 资源目录和第三方隔离

- 状态：已确定
- 决策：自研资源位于 `Assets/_Project/`，第三方资源位于 `Assets/ThirdParty/`；保留必要 `.meta` 和 GUID。
- 原因：隔离来源、降低升级冲突，并保持 Unity 引用稳定。
- 影响：不修改第三方源码；不在 Phase 0 生成大量空目录或空 Assembly Definition。

## D-015 依赖版本在功能 Change 中验证后确定

- 状态：已确定
- 决策：URP、Input System、AI Navigation、Newtonsoft.Json、SQLite 等依赖的具体版本不在 Phase 0 盲目锁定或安装。
- 原因：需要基于 Unity 2022.3 兼容性、许可证、原生库和实际功能需求验证。
- 影响：URP 与 Input System 的版本和工程基线已由 D-019 确定；AI Navigation、Newtonsoft.Json、SQLite 等依赖仍由后续对应 Change 验证并记录。

## D-016 纵向里程碑优先，完整存档仍属 Phase 7

- 状态：已确定
- 决策：首个 VS-1 闭环优先于横向完成所有系统，并允许包含证明“交互 -> 行为 -> 记忆 -> 重载恢复”的最小持久化切片；Phase 7 指完整存档、迁移、恢复和健壮性。
- 原因：同时满足首个纵向目标与后续完整系统建设，不将最小闭环拖延到全部模块完成之后。
- 影响：VS-1 的存档范围必须在 Change 中明确限制，不能以最小切片代替最终 MVP 存档验收。

## D-017 密钥和敏感数据不得进入仓库或日志

- 状态：已确定
- 决策：API Key 从环境变量或被忽略的本地配置读取，禁止硬编码、提交和记录；私人认知原文不作为默认日志内容。
- 原因：保护个人凭据、NPC 数据和发布包安全。
- 影响：需要配置示例、日志脱敏和发布构建检查；`.gitignore` 排除 `.env`、本地密钥和运行时数据库。

## D-018 调试器读取内部状态不等于 NPC 获得公共知识

- 状态：已确定
- 决策：可视化调试器可以展示开发者视角的数据，但不能把该全局视图写回 NPC 的可见知识。
- 原因：保持认知隔离和 NPC 有限视角，防止调试功能改变模拟真实性。
- 影响：查询接口需要区分开发者诊断访问与 NPC 上下文访问；UI 不得直接访问私有存储。

## D-019 Phase 1 工程基础锁定 URP 与 Input System

- 状态：已确定
- 决策：渲染基线迁移到 Universal Render Pipeline `14.0.12`，使用单一 Forward Universal Renderer；输入基线切换到 Input System `1.14.2`，采用 Input System only。
- 保留依赖：UGUI `1.0.0`、TextMeshPro `3.0.7` 和 Test Framework `1.1.33` 继续保留；AI Navigation、SQLite、Newtonsoft.Json 不在本阶段安装。
- 工程配置：Graphics 与全部 Quality Level 引用同一 URP Asset；Village 是唯一 Build Settings 场景；Force Text、Visible Meta Files 和必要 `.meta` 保持有效。
- 回滚：版本解析或兼容性失败时停止并报告，不自动替换版本；回滚时恢复本 Change 记录的 Packages、ProjectSettings 和渲染资产，再重新验证 Built-in/旧输入处理模式。
- 原因：固定后续 Phase 1 功能的渲染与输入基线，避免依赖漂移和不一致配置。

## D-020 治理文档与阶段进度分离，并调整 Phase 1 Change 顺序

- 状态：已确定
- 决策：当前开发阶段、阶段顺序、完成状态和下一里程碑统一由 `docs/ROADMAP.md` 管理；长期规范、GDD、TDD 与决策记录只保存长期约束、需求和已决事项，不固化临时阶段限制。
- 顺序：`phase1-project-foundation` 与 `phase1-village-art-integration` 已完成，下一阶段为 `phase1-world-runtime`。
- 原因：先在已验收灰盒基础上完成正式美术导入、场景替换和资源管线验证，再建设世界运行时，可减少灰盒资产替换造成的返工，并尽早暴露第三方资源、材质、碰撞和工程重开问题。
- 影响：阶段切换时更新 ROADMAP 及必要的概览摘要，不要求在 `AGENTS.md` 或 OpenSpec 项目配置中写入当前阶段限制；任何功能仍须通过独立、经人工批准的 OpenSpec Change 实施。
- 资源边界：`download/` 继续由 Git 忽略；四套第三方美术资源在 `phase1-village-art-integration` 获得人工批准并进入 Apply 前不得解压、导入、删除或修改。

## D-021 Village 正式美术集成与静态安全边界

- 状态：历史已确定并完成人工视觉验收 `PASS`。下列 Quaternius 选择、80 × 80 米地图、旧 Prefab 内部结构与四段安全边界已被 `phase1-village-scene-replacement` 取代，保留为历史决策；当前正式约束以该 Change 的 Delta Specs 与证据为准。
- 资源策略：从 Quaternius CC0 资源中选择性导入 57 个 FBX、13 张 PNG 和 3 份许可证；`Assets/ThirdParty/` 只保留场景实际使用或已审计的白名单资源，原始 `download/` ZIP 保持 Git ignored 且未修改。
- 角色策略：Ultimate Animated Character Pack 本轮只调查，不正式导入；玩家与 NPC 角色、动画及动画状态机由后续 Change 处理。
- Prefab 契约：建筑与主要交互场所统一采用根对象下的 `Visual`、`Collision`、`Anchors` 分离结构。Renderer 位于 `Visual`，基础 Collider 位于 `Collision`，17 个入口/工作/交互锚点为普通 `Transform`，不承载运行时注册或交互逻辑。
- 空间约束：保留 80 × 80 米地图、既有区域布局、PlayerSpawn、Village 场景 GUID 与 Build Settings；主路净宽至少 4 米、支路至少 3 米、建筑与大型障碍至少 2 米净距。道路和净距按实际 Collider 验证，Visual Bounds 仅用于悬浮、穿插和视觉遮挡检查。
- 安全边界：`Village/Environment/SafetyBoundary` 由四段启用的非 Trigger `BoxCollider` 闭合组成，内表面对齐 80 × 80 米 Ground Collider 外缘，四角重叠；无 Renderer、Rigidbody、MonoBehaviour 或材质，不启用 `NavigationStatic`，不侵入道路、PlayerSpawn、入口或锚点净空。
- 构建策略：使用有限范围的 Unity Editor 工具完成导入设置、材质适配、Prefab 构建、场景摆放和验证；连续执行必须复用既有工具所有权对象，不覆盖手工修改或删除未知对象，不手工拼接 Unity YAML。
- 版本控制：未启用 Git LFS；当前最大导入文件为 4,384,496 字节，未达到单文件 100 MiB 阻断阈值。Character Pack 未纳入 Git。
- 冻结范围：本轮接受当前地图边缘、地面表现和全局镜头下建筑尺度等非阻断限制，不再进行非必要美术优化。
- 未验证边界：FPS、Draw Call、GPU Frame Time 未测量；NavMesh 烘焙、寻路和玩家 CharacterController 运行时碰撞未验证。
- 当前演进：正式场景继续使用原路径和 GUID，视觉布局改为单次实例化的 OccaSoftware 作者完整场景；六类功能区域、PlayerSpawn、17 个普通 Transform 锚点、项目 Collider 代理和四段安全边界已建立。固定光向、暖橙黄白天、深蓝午夜、`1x/2x/4x/10x`、编辑态无全屏雾和 Shutdown 基线恢复已通过定向 EditMode/PlayMode 验证；此前完整 EditMode 结果仅作为历史证据，最终全量回归仍需复跑。Runtime 安装器已切换到新 NightSockets，旧 Builder 在 replacement 所有权检查后、任何写入前失败关闭。本条历史 80 × 80 米参数仅记录旧地图阶段，不是当前地图约束；实际角色移动和 NPC 寻路仍未验收。

## D-022 统一权威游戏时间、逐边界事件与单场景生命周期

- 状态：已确定；World Runtime Change 人工架构审核批准。
- 时间模型：`WorldClock` 是唯一权威时间来源，以一个 `double` 总游戏秒和 Kahan 补偿累计保存时间；批准倍率固定为 1x、2x、4x、10x。Day 范围 `1..1,000,000`，单次推进最多 7 个游戏日，非法或超范围请求必须在状态修改和事件发布前拒绝。
- 推进规则：正常 Village 仅由唯一 `WorldBootstrap` 使用 unscaled real time 推进。每次推进先提交最终状态，再按单调分钟索引生成边界；每个 Minute、Hour、Day 边界携带自身不可变快照，共享边界顺序固定为 Minute -> Hour -> Day。
- 故障语义：回调期间禁止重入 Advance、暂停、倍率或任何权威时间修改。发布失败不回滚最终状态、不自动重放；所有边界各尝试一次后聚合报告。暂停时真实增量不消费。
- 生命周期：每次 OnEnable 从配置创建全新会话；OnDisable 和场景卸载释放时钟推进、EventBus、订阅、UI 监听与昼夜表现所有权。重复 Bootstrap 仅有一个确定性 owner，未授权的 additive 组合在推进前失败。
- 范围：仅支持单个独立 Village 场景卸载/重载，不提前建设通用多场景框架。居民移动、玩家角色和观察模式摄像机由后续独立 Change 负责。

## D-023 EventBus 与三程序集运行边界

- 状态：已确定；World Runtime Change 人工架构审核批准。
- 程序集：`Hearthvale.Core` 不引用 Unity；`Hearthvale.World` 依赖 Core 与 Unity；`Hearthvale.Presentation` 依赖 Core、World、UGUI、TextMeshPro 与 Input System。依赖方向固定为 `Presentation -> World -> Core`，运行时不反向引用 Editor。
- EventBus：实例所有、owner 主线程校验、强类型、同步 depth-first 重入分发、不可变订阅快照。同类型相同 delegate 重复订阅被拒绝；发布期间新增仅下一次生效，取消不改变当前快照。Bus 或句柄 Dispose 幂等。
- 异常隔离：单监听器异常不阻断其余监听器，经 `IEventErrorReporter` 报告；reporter 自身失败也必须可见并计入聚合异常。
- UI 兼容：Debug UI 只通过显式生命周期握手和受控命令访问运行时；按钮使用 `Button.onClick`，EventSystem 使用 `InputSystemUIInputModule`，禁止旧输入 API。TMP 资源仅允许官方 `3.0.7` Essential Resources 的必要范围。

## D-024 Replacement Village 所有权、碰撞代理与光色驱动昼夜

- 状态：已确定；`phase1-village-scene-replacement` 架构审核批准。
- 场景所有权：正式 `Assets/_Project/Scenes/Village.unity` 保留原路径和 GUID；作者源 Demo Scene 保持只读参考，项目只通过 `Village/AuthorLayout/Visual/FullScene` 单次实例化作者布局。项目自有区域、锚点、碰撞、灯光、Runtime、UI 与 EventSystem 位于正式场景的自研层级。
- 旧工具边界：旧 `Build Art Village` 在检测到 Replacement Scene 后、执行任何场景写入前失败关闭；作者视觉源、Demo Scene、FBX、材质和纹理不被项目工具改写。
- 碰撞所有权：作者 FBX 自动 Collider 保留在实例层并全部禁用；正式玩法使用项目自有 `Environment/Collision`、`Landmarks/<Area>/Collision`、`Woodland/Collision` 和 `Environment/SafetyBoundary`。地面、道路、桥梁、悬崖与建筑采用贴合静态网格代理；树木和大型障碍优先使用简化代理；安全边界按实际可达范围闭合。
- 验收边界：静态 Physics、支撑面、站立半径与净空检查不代表 CharacterController 移动、跳跃或 NavMesh/NPC 寻路验收；本轮不安装 AI Navigation、不实现玩家或摄像机控制。
- 昼夜表现：主方向光在所有视觉样本与运行状态下保持固定世界朝向；昼夜变化由光色、强度与 Trilight 环境光驱动，白天偏暖橙黄、午夜为深蓝并保留基本环境可见度。编辑态保存无全屏雾；Runtime 开始表现后使用环境色、`0.001` 密度雾并在 Shutdown 恢复完整 Fog 基线。Debug UI 固定倍率为 `1x/2x/4x/10x`。NightFill 保持固定补光方向，Bonfire 与 Lantern 只映射到正式 NightSockets 和批准局部灯位置。
- 资源与版本控制：OccaSoftware 资源适用 Standard Unity Asset Store EULA，免费获取不等于公开再分发许可；受限原始资源与含实际资产数据的派生文件保持本地导入和精确 Git ignore，未启用 LFS，未获得另行授权不暂存、提交或推送。
## D-025 玩家 CharacterController、Gameplay Input 与临时相机边界

- 状态：已确定并完成验收；`phase1-player-controller` 人工架构审核批准，自动化实现、全量回归和用户全区域人工通行验收均已完成。
- 角色资源：使用 Quaternius CC0 `Worker_Male.fbx`，Generic Avatar、23 骨骼、17 个源动画；正式使用 Idle/Walk/Run 循环副本。仅导入一个 FBX 与许可证，不导入其他角色或 Blend/OBJ/glTF。
- 视觉与碰撞：WorldRuntimeSession 统一将日历增量除以日历压缩率，提供实体模拟秒，玩家只消费该步长。Player 根保持单位缩放，模型使用 Visual 子层 `0.53` 缩放和 `0.04 m` 脚底偏移；实测 Prefab 高度 `1.797187 m`、Bounds 最小 Y `0.000034 m`。CharacterController 初始高度 `1.8 m`、半径 `0.32 m`、中心 Y `0.9 m`、Step Offset `0.3 m`、Slope Limit `45°`、Skin Width `0.03 m`，所有值集中于 `PlayerMovementConfig` 并保留人工场景复核。
- 职责：`PlayerInputReader` 只拥有输入生命周期；纯计算负责摄像机平面基、输入归一化、加减速和转向；`PlayerMotor` 是 CharacterController 位移/重力/碰撞权威；`PlayerAnimationDriver` 只消费实际水平位移；`PlayerController` 编排控制权，不拥有 WorldClock。
- 输入：项目自有 `HearthvaleGameplay.inputactions`，`Gameplay` Map 仅含 Move（WASD）与 Sprint（Left Shift）。禁用时清除缓存、关闭 map 并撤销 callbacks；按住键恢复时以当前设备状态建立新意图，不重放旧状态。Debug UI 输入与 Gameplay Map 分离。
- 时间：玩家帧级移动、重力、转向、碰撞推进和动画从 WorldClock 的暂停状态与 `1x/2x/4x/10x` 倍率派生；暂停冻结玩家，倍率同步缩放上述行为，不建立第二玩家时钟或改写全局 Time.timeScale。未来观察模式通过 `SetControlEnabled(false)` 保留玩家实体。
- 动画：1D Speed Blend Tree 阈值对应 walk/sprint 实际米每秒；Apply Root Motion 关闭。Idle/Walk/Run 初始化、重置、阻挡和场景重载不得残留满速状态。
- 相机：`TemporaryPlayerFollowCamera` 仅为本 Change 临时测试组件，固定在 `Village/Camera/VillageCamera`，保持原 rotation/FOV，以固定世界 offset 跟随。它可对玩家头部/躯干做遮挡射线，将命中的建筑、树木、道具、桥和大障碍代理映射到可视 Renderer；树冠无碰撞几何时使用 `Tree*` Renderer Bounds 补充检测，并用运行时 URP Lit 材质实例平滑淡出/恢复；不修改第三方源材质、不读取相机控制输入。North、South、East、West 四段 SafetyBoundary 采用用户手动拟合并验收的四组 Position/Y rotation/BoxCollider Size；四墙均高 `40 m`，South/East 带拟合旋转，生成入口和回归测试固定这组值。闭合验证按实际墙体四角配对重叠判断，不再强制轴对齐 Ground AABB 矩形。下一 Camera System Change 必须替换或移除；不得扩展为本轮正式相机。
- 校验：RuntimeScenePolicy 仅按精确路径允许玩家职责和临时跟随。自动化覆盖输入、数学、资源、Prefab、场景、出生、移动、walk/sprint、禁用/恢复、代表障碍、时间倍率和重载；用户已于 2026-12-14 确认两桥、建筑/树/道具、水域/悬崖/SafetyBoundary、六区和 17 锚点等全部人工验收通过。
## D-026 Camera System Mode Ownership、输入交接与安全跟随

- 状态：已于 2026-12-15 通过自动化与用户人工验收；Camera Archive 尚未执行。本决策不授权提前进入 Phase 2。
- 实现边界：使用 Unity 原生 Camera、项目自有 CameraSystemController/CameraRigController/ObserverCameraMath 和 ScriptableObject 配置；不引入 Cinemachine 或通用摄像机框架。
- 模式：Resident 为默认稳定态；Observer 使用独立 Pivot；EnteringObserver/ReturningResident 由轻量状态机驱动，过渡中忽略重复切换且不排队。最后有效 Observer Pose 只在当前场景生命周期内保留，场景重载恢复首次总览。
- 输入：`PlayerInputReader` 独占 Gameplay；`CameraInputReader` 独占 ObserverCamera 与 ModeControl；两者各自实例化运行时 Input Action Asset。`CameraSystemController.RequestToggle()` 是 V 键和 ModePanel Button 的唯一切换入口，并统一协调 `PlayerController.SetControlEnabled(bool)`。
- 初始化握手：Player 未初始化时，`SetControlEnabled(bool)` 记录权威请求；`TryInitialize()` 只应用该请求，不覆盖 Camera 的控制权决定。Player 控制禁用仅停止主动水平意图并清缓存，仍按 WorldClock 契约处理重力和碰撞。
- 输入清理：失焦、文本焦点、pointer-over UI、模式切换和组件禁用均清理移动、Sprint、旋转、滚轮与 V 锁存；V 仅在重新释放后可再次触发。窗口失去焦点不保留移动或旋转状态。
- 居民镜头：CameraRigController 在 LateUpdate 消费 `Time.unscaledDeltaTime`；居民跟随保持固定 yaw/pitch。SphereCastNonAlloc/OverlapSphereNonAlloc 仅接受批准环境代理，排除 Player、Trigger、水域和无关 Collider；遍历有效命中取最近距离，查询饱和时保守回退。
- 观察镜头：WASD 按当前 yaw 的平面基移动，Shift 加速；右键 Mouse Delta 旋转，滚轮指数缩放。Pivot、俯仰和距离均 clamp，地面探针与最终 Camera 运动路径防止进入地形或建筑；最远距离基于正式地图而非旧 `80 × 80 m` 约束。
- 观察碰撞响应（2026-12-20，`phase2-observer-camera-collision-fix`，**其“越顶抬升”当前行为已由 D-035 取代：建筑类穿透、不抬升**）：用户选择“保留不穿模，但撞墙不原地卡死”。`TickObserver` 不再复用 Resident 的弹簧臂视线收缩；按“直接安全候选 → 水平切向滑动 → 配置上限内自动抬升越过顶部 → 保留下安全位姿”解析。新增配置 `observerCollisionLiftMaxHeight=24m`（1..60）与 `observerCollisionLiftSmoothTime=0.14s`；抬升是独立临时偏移，不修改请求位姿，退出/重载清零。2026-12-20 实测 EditMode 193（167 passed/26 ignored）、PlayMode 58（57 passed/1 Explicit skipped），真实 Farm 建筑与合成夹具回归通过，Windows 构建/启动 smoke 通过。
- 遮挡透明（已由 D-035 扩展为全模式多目标虚化）：建筑、树、道具、桥和大障碍代理可映射到可视 Renderer；运行时克隆材质调整透明与阴影，不改第三方源材质，并在遮挡解除、模式退出、组件禁用及卸载时恢复所有原始状态。
- 时间：Camera 模式切换不得主动暂停、恢复、重置或修改 WorldClock。切换保留 paused 与 `1x/2x/4x/10x`；运行态权威日历继续推进，暂停态保持不变。Camera 操作与过渡只使用 unscaled client frame time，不修改全局 `Time.timeScale`。
- 生命周期：正式 Village 路径与 GUID 不变，只允许一个实际 Camera、AudioListener、EventSystem、WorldBootstrap、Player 和 Mode UI。`TemporaryPlayerFollowCamera` 已退役，不得恢复为并行 Camera 驱动者。

## D-027 NPC Runtime & Navigation：CalculatePath + CharacterController、地点/锚点分离与本地 NavMesh

- 状态：2026-12-16 Apply 实现与自动化验收完成（EditMode `185 total / 159 passed / 0 failed / 26 ignored`；PlayMode `45 total / 44 passed / 0 failed / 1 Explicit skipped`；Village Navigation Validator `errors=0; anchors=19; bridges=2`；Windows Development Build 构建并实际启动成功）；**等待用户人工 Play Mode 验收**；未 Archive、未执行 Git add/commit/push。
- 首个 NPC / 程序集：`npc.farmer.mira`（显示名“米拉”，`NpcOccupation.Farmer`，初始锚点 `anchor.farm.field_work`）；新增纯 C# `Hearthvale.Agents`（`noEngineReferences: true`，仅依赖 `Hearthvale.Core`）承载 `NpcId/LocationId/AnchorId`、`LocationRegistry`、导航状态/失败契约、`NpcSimulationPolicy`；MonoBehaviour/CharacterController/Animator/Debug UI 位于 `Hearthvale.Presentation`。
- 导航与移动：`NavMesh.CalculatePath` + `CharacterController.Move` 单一位移权威；不使用 `NavMeshAgent`；不直接写 Transform 跑路径/传送/吸附；逐角点（0.05 m 切换容差；单子步 ≤0.05 s、最大 0.105 m 且不超过目标角点）；子步与线段有限采样（0.30 m 采样，水平 ≤0.15 m，高度 ≤0.20 m）+ `Ground/Paths/Bridges` 向下承载面探针（坡度 ≤45.5°，高差 ≤0.20 m；石桥板间台阶经 0.08 m 环向探针 + stepOffset 0.30 m 规则接受）；`CharacterController.Move` 后复核真实位置与沿路径有效进展（停滞窗 1.0 s，碰撞滑动不计进展）；异常立即停止，当前位置合法时最多自动重算一次，否则进入 `Failed` 并给出明确失败原因；不吸附/不传送/无限重试；不做自研 A*、ORCA/RVO、复杂 steering 或动态 NavMesh。
- 地点/锚点：`LocationId`（业务地点：market/farm/smithy/tavern/residence east_a/east_b/east_c/woodland）与 `AnchorId`（实际室外导航目标 Transform）分离；保留原 17 锚点并新增 `FarmFieldWork`、`WoodlandEdgeWork`，共 19；全部 Transform-only 且室外可达；`SmithyAnvilWork` 局部修正约 0.784 m 至 `(6.875, 0.029, -9.724)`；建筑保留原碰撞且不可进入，不新增室内/门/场景传送/不合理 NavMeshLink。后续回家、睡眠使用抽象室内状态（先抵达入口，再隐藏表现并停止导航与实体碰撞，保留身份/运行时状态/模拟生命周期；离开从安全入口恢复）**不在本 Change 实现**。
- 模拟时间：`NpcSimulationCoordinator`（ExecutionOrder 110，在 `WorldBootstrap` 之后）按 `(WorldRuntimeSession, SimulationFrameIndex)` 每实体每帧至多消费一次；最大子步 0.05 s、walkSpeed 2.1 m/s、单帧上限 5.0 模拟秒，超限/非法 delta fail-fast（首个子步前，不积压/不补偿/不传送）；Paused 冻结且非错误；1x/2x/4x/10x；组件禁用重启用、session 重建/失效、NavMesh 失效/恢复时停止消费旧状态并重新绑定；不改 `WorldClock`/`WorldRuntimeSession`/`PlayerController`/Camera 权威契约。
- 动画：Worker_Female 采用 Generic Avatar（valid，非 Humanoid）+ 项目自有 7 个 URP Lit 材质与 Idle/Walk/Run clips + 1D Speed Blend Tree；Animator `updateMode=Normal`、`cullingMode=AlwaysAnimate`、`applyRootMotion=false`；Moving 的 Speed 由实际位移/模拟秒驱动；停止移动状态 Speed=0 且正常 Idle（不冻结在行走姿态）；Pause 冻结 playback 保持姿态、恢复不补播；超限/失败清移动动画；Debug UI 状态行使用 ASCII 标识（避免默认 TMP 字体缺 CJK 字形警告）。
- NavMesh 与版本控制：`com.unity.ai.navigation` `1.1.7`（Unity Companion License，依赖 `com.unity.modules.ai 1.0.0`）；Agent Type 0：radius 0.40 / height 1.80 / slope 45 / climb 0.30 / cell 0.125 / tile 128 / minRegion 2，buildHeightMesh=true（HeightMesh 精确高度），Walkable mask=1；Walkable=Ground/Paths/Bridges 5 个碰撞代理，Blockers=794，ModifierBox=96（Buildings + water/water-bed → Not Walkable）；作者 1173 个禁用 Collider 保持禁用；本地生成 `VillageNavMesh.asset` + manifest 位于 `Assets/_Project/Navigation/`（Git ignored），场景 `NavMeshSurface.navMeshData = null`，运行时经 Resources 加载；Editor 烘焙命令 + 来源/几何指纹 + Validator（19 锚点 Complete、双桥各自双向、禁止区）+ 构建前缺失/过期检查；重建流程见 `docs/evidence/phase2-npc-runtime-navigation/LOCAL_NAVIGATION_REBUILD.md`；2026-12-18 为修复桥边高度近似导致的 `InvalidStandingSurface` 启用 HeightMesh（未放宽容差）。
- 范围：本 Change 仅处理 NPC 实体、地点注册、室外导航及模拟时间接入；不实现 Needs、Utility AI、Behavior Tree、LLM、对话、经济、记忆、持久化、回家/睡眠/抽象室内状态。
## D-028 NPC Daily Routine：纯 C# 日程、意图边界驱动与一次性上下文补发

- 状态：2026-12-21 Apply、自动化验证、用户人工 Game View 验收、正式 Specs 同步与 Archive 均完成。
- 决策边界：米拉的日常作息是确定性本地规则，不引入 Needs 数值、Utility 评分框架、Behavior Tree 库或 LLM。日程决策位于 `Hearthvale.Agents` 纯 C# 层（`noEngineReferences`），输入仅为权威时间快照，输出为当前意图类型与可选目标锚点。
- 作息：08:00（含）至 17:00（不含）意图为停留在 `anchor.farm.field_work`；17:00（含）至次日 08:00（不含）意图为前往并停留在 `anchor.farm.house_entrance`；次日 08:00 返回工作点。配置为小型 ScriptableObject 时段表，启动前校验时段与锚点存在，非法配置可见失败，不静默回退。
- 驱动：`NpcRoutineDriver` 位于 `Village/Npcs/FarmerMira`，绑定现有 `WorldRuntimeSession` 并订阅 `GameHourChanged`，不创建第二时钟、不修改 `WorldClock`/`WorldRuntimeSession`/Player/Camera 契约。驱动只在意图变化时调用现有 `NpcNavigationRuntime.TryMoveTo`；上下文未就绪且命令尚未提交时，恢复后的首个 Update 最多补发一次，补发失败不再重复；路径/阻挡类失败等待下一个意图边界。回调异常由驱动内部捕获并转为 ROUTINE 可见失败，不抛回时间发布链。
- 调试：现有 NPC Navigation 面板增加只读 ROUTINE 行，显示当前时段、意图、目标锚点与最近失败原因；沿用有界刷新，不提供日程命令按钮，也不把固定日程显示为 Needs/Utility/Behavior Tree/LLM 决策。
- 验收：最终 EditMode `216 total / 190 passed / 0 failed / 26 ignored`；PlayMode `69 total / 68 passed / 0 failed / 1 Explicit skipped`；OpenSpec strict `11 passed / 0 failed`；最终代码 Windows Development Build `147034821 bytes` 构建并启动 smoke 成功。2026-12-21 老大人工 Game View 验收通过，无人工截图/视频，验收记录见 `docs/evidence/phase2-npc-daily-routine/APPLY_REPORT.md`。
- 非范围：Needs、Utility AI、Behavior Tree、LLM、对话、委托、经济、存档、认知、进屋隐藏/碰撞关闭/抽象室内、酒馆活动、其余四名 NPC、新动画资源、NavMesh 重烘焙与场景重排。
## D-029 NPC Needs & Utility：双需求、四活动、内存占用与导航鲁棒性修订

- 状态：2026-12-25 Apply、自动化验证、老大人工 Game View 验收、正式 Specs 同步与 Archive 均完成（`phase2-npc-needs-utility`，归档位置：`openspec/changes/archive/2026-12-25-phase2-npc-needs-utility/`）。
- 需求与活动：仅实现疲劳/社交 2 项需求（`0..100`，配置速率，暂停冻结，不持久化）与 Work/TavernSocial/HomeRest/LeaveRest 4 类活动；Utility 默认权重 `60/-20/-10`、`20/0/100`、HomeRest `25/15/0`（HomeRest weight fatigue=15：疲劳 ≥15 时在家休息优于酒馆）、LeaveRest `25/100/0`；LeaveRest 阈值 `80/40/4h`（enter=80、return=40、最坏上午请假 ≤4 小时）；固定 tie-break 顺序 Work→TavernSocial→HomeRest→LeaveRest（与配置列表顺序无关）。
- 占用与 approach：`AnchorOccupancy` 为纯内存互斥占用（同锚点重复 claim 失败、非 owner 释放失败、释放/取消/失败/切换路径均释放）；TavernSocial 声明 `approachAnchorId=anchor.tavern.entrance` 两腿导航（座位占用在第一腿前取得，满座回退入口单腿直达，不排队不预约），approach/座位腿失败按 Blocked 规则（每决策点最多一次重提）。
- 导航鲁棒性（D11/D12）：停滞判定改为 1.0 模拟秒窗口累计 `effectiveProgress / requestedDistance`，ratio < 0.1 才判 Stuck，转向/零请求帧不计入窗口；窗口在新命令/重算/取消/重试/Shutdown/失败时清零，每命令保留一次自动重算预算。段预检从 NPC 实际 NavMesh 位置在当前路径段上的正交投影起算（clamp t∈[0,1]），保持 0.20 m 采样、2.0 m `NavMesh.SamplePosition`、0.15 m 水平容差与 `TryEvaluateStanding(transform.position)` 不变；修复高帧率 1x Stuck 误报与 `seating_01→house_entrance` 7 拐角 `NavMeshBlocked` 误报（诊断见 `docs/evidence/phase2-npc-needs-utility/NAVIGATION_PATH_ISSUE.md`）。
- 调试 UI：旧 ROUTINE 行替换为只读 NEEDS/ACTIVITY 两行（含 VIA approach 锚点），不提供需求/活动命令按钮。
- 明确不引入：LLM、Behavior Tree 库、持久化、经济、对话、委托、其余四名 NPC。
- 验收：EditMode `230 / 204 passed / 0 failed / 26 skipped`；PlayMode `73 / 72 passed / 0 failed / 1 skipped`；OpenSpec strict `13 passed / 0 failed`；Windows Development Build + smoke 通过。2026-12-25 老大人工 Game View 验收通过（无人工截图，验收为人工 Game View 观察）。
## D-030 Phase 2 五名 NPC 名册、21 锚点与静态居民（已被 D-032 取代）

- 决策：正式 Village 一次性接入五名 NPC。米拉（`npc.farmer.mira`/Farmer）为唯一模拟 agent（`NpcRuntimeAgent` + Needs/Utility/日程/移动）；布兰（Blacksmith/`anchor.smithy.anvil_work`）、塞拉（Merchant/`anchor.market.stall_02`）、欧文（TavernKeeper/`anchor.tavern.keeper_post`）、托马斯（Woodcutter/`anchor.woodland.edge_work`）为轻量静态居民 `NpcStaticResident`——仅 `Visual`（Animator 循环 Idle）+ `NpcDefinitionAsset`（身份、初始疲劳/社交初值）；**无 CharacterController/Motor/AnimationDriver/NavRuntime/Routine，不进入 Coordinator、不参与模拟/Needs/Utility/日程/占座/移动，不写 Transform，只读 session 暂停态设 `Animator.speed` 0/1**。四名新 NPC 的行为留待后续窗口升级为完整 agent。
- 锚点：在既有 19 锚点基础上新增 `anchor.tavern.keeper_post`（酒馆老板上班位）与 `anchor.tavern.keeper_door`（住处门口）两个仅 Transform 的室外锚点，总数 21；Validator `errors=0; anchors=21; bridges=2`；未重烘焙 NavMesh。
- 中文 UI：玩家可见 `NpcRosterView`（UGUI+TMP，默认可见、"村民"按钮切换）只读展示五名 NPC 头像/中文名/职业与详情（身份、位置与状态、统一 `FATIGUE`/`SOCIAL` 0–100 两位小数、ACTIVITY）；四名静态居民显示定义资产初值 `10.00`/`60.00` 并标注 `STATIC`（不显示 N/A/--），米拉显示真实 `NpcRoutineDriver` 值；对话按钮为禁用占位（不接 LLM、不产生行为），历史空状态"暂无对话记录"不持久化。数据只读现有来源（Coordinator/Driver/NavigationRuntime/静态定义），不新增第二可变业务状态源。
- 字体与头像：Noto Sans SC Regular（SIL OFL 1.1）入库并生成 TMP 3.0.7 动态 SDF 字体资产（可作 fallback）；Editor `NpcPortraitRenderer` 隔离渲染五张统一 512×512 头像（`Assets/_Project/UI/Portraits/`，保留 `.meta`）。
- 旧面板：`NpcNavigationPanel` 以 `CanvasGroup`（alpha=0/interactable=false/blocksRaycasts=false）隐藏并保持 GameObject 激活，以免破坏既有 PlayMode 测试；后续设置页再迁移。
- 策略：`RuntimeScenePolicy` 使用精确批准路径集合（无通配）——米拉运行时组件仅 `Village/Npcs/FarmerMira`；4 条 `NpcStaticResident` 精确路径；`NpcRosterView` 仅 `Village/DebugCanvas/NpcRosterPanel`；负向覆盖错路径/第 6 个 NPC/未批准类型。
- 理由：以最小可达成本形成"五名 NPC 可被玩家查看"的村庄人口可玩性，同时不把四名新 NPC 引入行为/模拟/占用/碰撞复杂度；静态居民无 CC/Collider 因此不阻断米拉 21 锚点路线。

## D-031 观察模式一次性相机对焦（NPC 名册范围修订）

- 决策：在 `phase2-village-npc-roster` 内增加“观察模式点击 NPC 头像/条目一次性对焦”能力，不新建 Change。仅当 `CameraMode.Observer` 且 `Phase==StableObserver` 时生效；点击现有选中入口（`NpcRosterView` 条目/头像按钮）时，把该 NPC 世界位置 + 居民相机目标高度（`ResidentFollowHeight`）作为观察 Pivot，复用现有 `CameraSystemConfig`/`CameraRigController` 的 Resident yaw/pitch/distance 参数生成观察位姿，不新增相机参数、不新增相机模式状态机分支。
- 一次性语义：对焦只在点击时快照一次，不跟随目标；目标（如米拉）此后移动时镜头保持不动。
- 安全求解：`ObserverCameraMath.TryCreateFocusPose`（纯数学、EditMode 可测）先按地图边界 clamp X/Z 并保留目标高度；`CameraRigController.TryFocusObserver` 复用 `ResolveObserverPivot`（地图边界 + 地面高度）与最终位置碰撞校验，必要时在 `ObserverCollisionLiftMaxHeight` 内抬升找清晰位置；不存在安全解则保持最后安全位姿并返回失败原因（面板小字显示）。
- 接线与依赖方向：`CameraSystemController.TryRequestObserverFocus(Vector3 worldPoint, out reason)` 为显式命令，相机系统只接收世界坐标、不反向依赖 `Hearthvale.Presentation.Npc`；`NpcRosterView` 新增 `CameraSystemController` 引用并在点击时按模式调用。Resident 点击只展开详情不改相机；进入/返回过渡期间点击忽略。
- 恢复语义：聚焦位姿成功后成为“最后观察位姿”，退出观察再进入时恢复（与 D-026 一致）；全程 `Time.unscaledDeltaTime`，不触碰 `WorldClock`、Resident 相机、玩家或 NPC 行为；旧 `NpcNavigationPanel` 保持 CanvasGroup 隐藏、`RuntimeDebugUI` 保留。
- 理由：在不引入新业务状态源、LLM 或 NPC 行为的前提下，让玩家在观察模式快速定位到单个 NPC，复用既有相机安全与恢复机制，保持依赖方向单向（UI→相机系统）与最小改动。

## D-032 五名完整 NPC 行为：先到先得共享大厅、有界绕行、1m 净空统一与 BoxCollider 代理

- 状态：`phase2-npc-roster-behavior` 已实现、自动化与老大 2026-12-28 人工 Game View 验收通过并归档（`openspec/changes/archive/2026-12-28-phase2-npc-roster-behavior/`）。本决策取代 D-030 中“四名静态居民无行为”与“锚点 2m 障碍净空”的旧表述。
- 五名完整 agent：布兰（铁匠）、塞拉（商人）、欧文（酒馆老板）、托马斯（樵夫）升级为完整 agent（`CharacterController` + `NpcRuntimeAgent` + `NpcMotor` + `NpcAnimationDriver` + `NpcNavigationRuntime` + `NpcRoutineDriver`）；`NpcStaticResident` 及引用删除；`Village/Npcs` 顺序固定为米拉、布兰、塞拉、欧文、托马斯；每人独立 `NpcRoutineConfigAsset`；5 个家锚点互不重复（`farm.house_entrance`/`residence.east_a`/`east_b`/`east_c`/`tavern.keeper_door`）。
- 欧文班次：Work `16:00–02:30`/`anchor.tavern.keeper_post`，HomeRest `02:30–16:00`/`anchor.tavern.keeper_door`，`TavernSocial.enabled=false`（配置级禁用，避免上班时段被抢）；活动窗口支持分钟精度（`startMinute`/`endMinute`），`ValidateActivitySemantics` 要求 24 个整点每个至少一个 enabled 基础候选且 `LeaveRest ⊆ enabled Work`。已知限制：欧文 social 长期为 0 且无恢复途径，本轮无行为后果。
- 酒馆先到先得 + 共享大厅：两座（`seating_01`/`seating_02`）各仅一个 owner，但只在**实际抵达时** `TryAcquire`，出发/提交导航前不预占；多个客人可同时把同一座位作为目标，先到者成功，其余在下一帧实时改选（座位被占/释放/路线类失败时不等整点）；`anchor.tavern.entrance` 是共享大厅，不登记 owner，可同时容纳多名 TavernSocial 客人；入口也失败则重新评分其他活动。不新增队列、预约、等待状态或容量配置。安全类失败（`SimulationDeltaExceeded`、非法 delta、上下文/Player 阻挡）保持 Blocked 不即时重发。`NpcRosterView` 5 条目统一显示真实 `NpcRoutineDriver` NEEDS/ACTIVITY（无 STATIC 分支），保留头像/中文/禁用对话占位/空历史/观察对焦；旧面板隐藏。
- 有界 NPC 绕行（方案 A）：仅正式 Routine 命令启用；只绕其他活跃 `NpcRuntimeAgent` 的 CharacterController；左右候选点须通过 `TryEvaluateStanding` 与三段 `TryCheckSegment`；每命令最多 3 次，同一 blocker 不连续重复，每次绕行重置 stuck window；不绕过 Player/建筑/水域，不关 Collider、不写 Transform、不传送、不重烘焙、不改锚点；调试与 21 锚点路线不启用。共享到达圈 `SharedArrivalRadiusMeters = 2.50 m` 仅用于共享 `tavern.entrance` 目标；实测需先绕守岗欧文再绕座位旁 Tomas，故上限为 3 而非 1。
- 锚点净空统一为 `1 m` 站立净空：Entrance/InteractionPoint 不要求 2 m 障碍净空，WorkPoint 保留 2 m 障碍净空（由 `VillageNavigationValidator` 与 `VillageArtVillageValidator` 共用同一套按 Kind 判断）；建筑/道路 2 m 间距与 PlayerSpawn 2 m 不变。人工复核建筑使用启用非 Trigger BoxCollider 代理替换旧 MeshCollider（AuthorLayout 1173 Collider 保持禁用）；agentRadius 保持 0.40，不调整 radius、不重烘焙 NavMesh（锚点经最小挪出满足 1 m 站立净空后在现有 NavMesh 上）。
- 动画：4 名新 NPC 各自 Idle/Walk/Run Locomotion Blend Tree，Speed 与真实水平速度驱动，不滑步；暂停冻结姿态。
- 证据：EditMode 251/225/0/26、PlayMode 87/86/0/1、Navigation Validator `errors=0; anchors=21; bridges=2`、Art Validator PASS/0、Windows Build + smoke、`check-repository` PASS、OpenSpec strict 全绿；详见 `docs/evidence/phase2-npc-roster-behavior/`。
## D-033 Hearthvale.LLM 纯 C# 边界、确定性 Mock 对话与异步调度

- 状态：`phase3-llm-provider-dialogue` 已于 2026-12-28 实现、自动化验证、负责人人工 Game View 验收通过并归档（`openspec/changes/archive/2026-12-28-phase3-llm-provider-dialogue/`）。本决策替代 D-032 中名册面板“禁用对话占位/空历史”的当前行为描述；历史实现记录保留。
- 程序集与依赖：新增 `Hearthvale.LLM`，`noEngineReferences=true` 且仅引用 `Hearthvale.Core`；不引用 Unity、Presentation、Agents、网络 SDK、JSON/SQLite 第三方包。`Hearthvale.Presentation` 与测试程序集单向引用 LLM；LLM 层承载 Provider 契约、确定性 `MockLLMProvider`、请求/结果/历史 DTO、结构化校验、调度器与内存对话运行时，不承载 MonoBehaviour。
- 调度参数与生命周期：默认并发上限 `2`、排队上限 `8`、自请求接受起算 `5` 秒总超时（含排队与最多两次 Provider 调用）、非法输出最多自动修复 `1` 次；FIFO，超时/取消/Provider 完成竞争时首个终态获胜。Provider 在工作线程执行，后台仅写线程安全完成队列；所有者线程每帧最多排空 `4` 条，稳定帧不调用 Provider、不格式化。Dispose 幂等、取消未完成请求并丢弃迟到结果；不协作取消的 Provider 在 Task 真正退出前保留并发槽。
- 结构化校验与修复：响应必须是仅含 `text` 与 `intent("continue"|"leave")` 的平面 JSON；原始上限 4,096 字符，清理后台词 1–200 个 Unicode 文本元素；仅清除一个匹配当前 NPC 名的 ASCII/全角冒号前缀；拒绝控制/换行、ASCII/中文括号、星号动作与最近 3 条同 NPC 成功台词的规范化完全重复。仅解析/校验失败允许一次修复重试；最终失败显示明确系统失败，不发布非法台词、不伪装正常模型回复，也不使用固定兜底冒充成功。
- 来源与历史：Mock 结果的来源类型与 `MockLLMProvider` 标识必须在历史/UI 原样标注，外部 Provider 显示 `PROVIDER`，不得冒充真实 LLM。每稳定 `NpcId` 一份内存历史，默认最多 `64` 条，记录说话者、文本、意图、来源/Provider、权威时间快照与失败原因；UI 最多显示最近 3 个显示位置并提示更早条数；历史不持久化、不进入 Provider 上下文，不参与 Needs/Utility/日程/导航或认知状态。
- 过期与并发隔离：请求携带会话实例 ID、NpcId、会话修订号与唯一请求 ID；完成仅在所有者线程且全部匹配当前 pending 时提交。同 NPC 连点 latest-wins 并记录可见取消；切 NPC 不重定向结果；重复/旧场景/旧修订完成丢弃，不写错 NPC。
- Unity 接线与策略：`NpcDialoguePanelController` 挂载于 `Village/DebugCanvas/NpcRosterPanel`，由 `OnEnable` 负责初始“暂无对话记录”与四按钮 `interactable`，`NpcRosterView` 不再写历史或控制按钮；`RuntimeScenePolicy` 仅批准该精确路径。对话链路不改 `WorldClock`、`WorldRuntimeSession`、Player、Camera、Needs/Utility、日程、导航或 Transform；场景卸载 Dispose 并清空历史。
- 验收：最终 EditMode `285 / 259 passed / 0 failed / 26 skipped`、PlayMode `94 / 93 passed / 0 failed / 1 skipped`、Navigation Validator `errors=0; anchors=21; bridges=2`、Art Validator PASS/0、Windows Development Build + smoke、`check-repository` PASS、OpenSpec strict `15 passed / 0 failed`（归档前）/`14 passed / 0 failed`（归档后 14 specs）。人工验收：负责人 2026-12-28 Game View 通过（四按钮可点、Mock 来源/意图、按 NPC 隔离、连点最新优先、不干扰 NPC、中文正常、旧面板隐藏；无人工截图，验收为人工 Game View 观察）；自动截图标注非人工验收。
- 明确非范围：真实 DeepSeek/Ollama 或任意网络/API Key、自由文本输入、记忆/RAG/反思、好感度、委托/动作执行、存档、语音、Player HUD 重做、NPC 间对话与 Behavior Tree；上述内容须由后续独立 Change 设计。

## D-034 对话自由输入、意图判定、历史面板与靠近才能对话

- 状态：`phase3-dialogue-input-approach` 已于 2026-12-30 人工复验通过（含两处修订）并归档（`openspec/changes/archive/2026-12-30-phase3-dialogue-input-approach/`）。本决策替代 D-033 中每 NPC 历史上限 64 与“无自由文本输入”的当前行为描述；其余 D-033 决策保留。
- 自由输入与意图：NPC 面板新增中文 `TMP_InputField`（支持中文输入法）+ 发送按钮 + 回车提交，保留“打招呼/闲聊/询问/告别”四个快捷短语（点击直接发送固定台词 + 可选 `QuickOptionHint`，不覆盖输入框草稿）。`DialoguePlayerInputValidator` 做 Trim、非空、`StringInfo` 文本元素 ≤ 100、拒绝 C0/DEL/C1 控制字符与中文原因；非法输入可见且不提交/不写历史。`intent`（`continue`/`leave`）只由模型响应决定，UI 控件不得写死；默认 `MockLLMProvider` 按玩家输入文本是否含批准告别词（再见/拜拜/告辞/回头见/先走了/下次见/晚安，`OrdinalIgnoreCase`）确定性判定，模板只按解析后意图选择、不按 hint；`leave` 仅记录，不执行行为。
- 历史：每 NPC 内存历史上限由 64 提升到 `128`，主面板保留最近 3 个显示位置 + “… 更早 N 条”；新增“历史”按钮与独立 UGUI 历史面板（背景 + `ScrollRect` + TMP 文本 + 关闭按钮，默认隐藏），显示当前选中 NPC 完整历史，新消息刷新、切换选中跟随、滚轮/右键不驱动观察相机；历史不持久化、不进入 Provider 上下文。
- 靠近才能对话与自动接近：仅居民稳定态且玩家控制可用可发起对话；观察稳定态禁用，原因经输入框 placeholder 显示（“观察模式不能对话”），过渡“相机切换中，暂时不能对话”、控制不可用“玩家控制当前不可用”，三者均不写状态行（状态行只保留校验失败/正在接近/取消/失败原因）；禁用时暂存草稿、恢复时还原；`DialogueStatus` 关闭自动换行。居民模式下 XZ 距离 ≤ `2.5 m`（仅平面距离，隔墙/隔栏仍可对话）立即提交；否则 `PlayerApproachController` 经 `NavMesh.CalculatePath` + 既有站立/段校验选停靠点，`CharacterController` 以 `PlayerMovementConfig.SprintSpeed` 4.8 m/s 自动走近（不传送、不穿模、受 WorldClock 暂停/倍率约束），到达后提交一次。状态机 `Idle → Approaching → Replanning → Arrived | Cancelled | Failed`；拐角推进“到达容差或越过拐角平面即推进”，沿剩余折线约 1.2 m 前瞻点转向（直道速度仍=SprintSpeed），停滞按窗口内剩余折线长度净进展判定（1 s 窗口内 `Blocked`，绕圈/摆动不累计），有界失败（`Blocked`/`Timeout`/`NoDockingPoint`/`PathIncomplete`/`TargetMoved`），目标移动最多重算一次；手动输入/切观察模式/切选中/新请求中断并显示原因；接近开始需先观察到一帧未抑制零意图帧才武装（输入框聚焦抑制不武装；暂停中按移动键仍取消且不移动）。
- IME 已接受限制（负责人 2026-12-28 确认）：(a) 组合文本走普通文本路径（无下划线预览），只从 `onSubmit`/发送按钮提交，不加组合检测/禁发防护；(b) 候选确认回车可能触发 `onSubmit` 并失焦，不做 IME 适配。Editor 与 Windows Development Build 均经人工门验证中文可用。
- RuntimeScenePolicy：`StandardUiTypes` 只加已批准 4 类型（`TMP_InputField`、`ScrollRect`、`RectMask2D`、`ContentSizeFitter`）；新增窄豁免——仅对带 `HideFlags.DontSave` 且同对象存在 `TMP_SubMeshUI`/`TMP_SelectionCaret` 的 TMP 运行时辅助对象（`TMP_SubMeshUI`/`TMP_SelectionCaret`/`LayoutElement`）放行，序列化同类型与孤立 `LayoutElement` 仍拒绝。场景改动仅经 Unity Editor/MCP，保留 GUID；`PlayerApproachController` 仅批准 `Village/Player`。
- 验收：最终 EditMode `370 / 344 passed / 0 failed / 26 skipped`（`editmode-final-archive.xml`）、PlayMode `123 / 122 passed / 0 failed / 1 skipped`（`playmode-revision.xml`）；`VillageNavigationValidator errors=0; anchors=21; bridges=2`、`VillageArtVillageValidator PASS/0`、`check-repository PASS`、OpenSpec strict `16 passed / 0 failed`（归档前）/`15 passed / 0 failed`（归档后）。人工：6.6 Windows 构建 IME 门通过、7.x 验收与两处修订复验通过（观察提示移入输入框 + 树旁打转修复）。
- 明确非范围：真实 Provider/API Key、NPC↔NPC 对话与会话模型、记忆/RAG、好感度、委托/动作执行、存档、自由镜头/HUD 重做、Behavior Tree。

## D-035 相机穿透建筑与可虚化遮挡物、观察对焦简化与全模式多目标遮挡虚化

- 背景/需求：负责人 2026-12-30 明确相机（居民弹簧臂、观察移动/旋转/缩放、观察对焦）不再与 Trees/Buildings/Props/LargeObstacles/Bridges 碰撞、可直接穿过，仅 Ground/Cliffs/地图边界与观察枢轴/高度安全约束保留；遮挡虚化常态化并覆盖所有模式下玩家 + 全部 5 名 NPC。
- 状态：`phase3-camera-occlusion-pass-through` 已归档，人工验收通过（2026-12-30，归档位置 `openspec/changes/archive/2026-12-30-phase3-camera-occlusion-pass-through/`）。本决策取代 `phase2-observer-camera-collision-fix` 的“观察越顶抬升”当前行为（`observerCollisionLiftMaxHeight/SmoothTime` 保留校验但钝化，`CurrentObserverLift` 恒 0），并扩展“遮挡透明”为全模式多目标。
- 实现：`CameraRigController.IsObstacleCollider` 仅保留 Ground/Cliffs；`TryFocusObserver` 仅地图边界 clamp + 地面高度、不抬升/不因建筑失败；`CameraOcclusionFade` 多目标（玩家+5 NPC）从头部/躯干→相机探射线、视锥/前方门控、并集共享一次、角色自身 Renderer 排除、缓存 Collider 类别以消除稳态 `GetPath` 字符串分配；`CameraSystemController` 经可选 `NpcSimulationCoordinator` 引用取 `Agents` 的 Transform（缺失降级仅玩家）。
- 已知限制：未来角色处于建筑 Collider 内部（室内状态）时，角色→相机射线起点在 Collider 内、不会命中该建筑，待室内状态实现时再处理；当前玩家与 5 名 NPC 均在室外。
- 风险：相机穿入建筑的近裁剪/内壁观感、6 角色×2 探针开销与 Bounds 射线成本、动态材质恢复与泄漏、旧测试迁移量大；均由自动化与人工 Game View 观感验收把关。

## D-036 NPC↔NPC 社交对话：确定性选择层/台词层 seam、最小 hold、双向镜像历史与玩家双重拒绝

- 背景/需求：负责人 2026-12-30 确认“玩家只是村里一员、不是任务中心；不接入真实大模型、不做任务/委托系统；村落在玩家不参与（含观察/上帝模式）时必须照常运转，NPC 自己会去找人聊天”。本 Change V1 交付 NPC↔NPC 成对短对话（2 人），选择层与台词层均为确定性离线 Mock，真实模型以后只替换这两层。
- 状态：`phase3-npc-social-conversation` 已于 2026-12-31 人工 Game View 验收通过（功能 + 状态行/历史不重叠 UI 复验）并归档（`openspec/changes/archive/2026-12-31-phase3-npc-social-conversation/`）。
- 选择层：纯 C# `NpcSocialConversationDirector`（无 UnityEngine）确定性选择——双方 `Doing` 且排除 `HomeRest`/`LeaveRest`、都不在对话、冷却已过、水平 XZ 距离 ≤4m、至少一方 `CurrentNeeds.Social ≤ SocialSeekThreshold`（默认 70）；距离升序 + `NpcId` tie-break；发起者单低由低者、双低取较小 `NpcId`；低频（5 模拟秒/抵达 Doing 事件）评估而非每帧轮询；不修改 Needs/Utility 速率、占用或 Transform。
- 邀请/会话节拍：邀请后原地等待，10 模拟秒超时取消（拒绝/超时无副作用）；接受后 2 人 `Active`，按权威模拟时间 1.5 秒/句、4–6 句或 ≤20 模拟秒或 `leave` 结束；暂停冻结、1x/2x/4x/10x 由模拟 delta 缩放、无第二时钟；结束进入 60 模拟秒冷却。
- 台词层：`Hearthvale.LLM` 的同步 `INpcConversationLineSource` + `MockNpcConversationLineSource`（离线确定性、复用 `DialogueResponseValidator` 的 4,096/1–200/括号/动作/控制/最近自身台词去重）；从 `(speaker,listener,turn)` 哈希起点顺序尝试模板，仅当失败为重复最近自身台词时试下一条，其它校验错误如实失败，全部模板重复时如实失败不伪造；同输入同输出、无随机/时钟/网络。**未来真实 LLM 必须把该 seam 扩展为异步**（或包装 `LLMDialogueScheduler`），director 节拍/世界规则不变，不是即插即用替换。
- 最小 hold：`NpcRoutineDriver.BeginConversationHold()`（仅 bound `Doing` 且非休息生效）在 hold 期间跳过 `Update`/`HandleHourChanged`；`EndConversationHold()` 后下一次 `Update` 由既有 `TryAdvanceTo` 补算 Needs 并重决策；`Unbind/RecordUnavailable/Shutdown/ForceRebind` 清除 hold；不改 Needs/Utility/占用/Transform。`NpcSimulationCoordinator` 拥有单一共享 `DialogueRuntime`，在非暂停真实帧推进 director 并映射 hold/历史事件（单一所有者 Dispose、重载不残留）。
- 历史契约扩展：`DialogueSpeaker` 追加 `OtherNpc`、`DialogueSourceKind` 追加 `NpcConversation`、`DialogueMessage` 追加可选 `CounterpartNpcId`/`CounterpartDisplayName`；每句双向镜像（说话者 `Npc`/对方 `OtherNpc`、对方标识/显示名），每 NPC 仍隔离、上限 128、仅内存、场景重载清空、不进入 Needs/Utility/认知。NPC↔NPC 系统失败记录使用中性文案（如“NPC 对话中断：台词校验失败（原因）”），不复用玩家“可再次点击快捷短语或发送消息重试”提示；`village-npc-roster-ui` 历史区/独立历史面板只读展示这些记录（对方、来源“NPC 对话”、意图、时间）。
- 玩家接入限制：玩家提交在启动自动接近前检查目标是否 `Active`/`Inviting`，到达回调再二次校验；忙碌时显示可见原因（如“{name}正在和{other}交谈，稍后再试”），保留草稿、不写历史、不提交、不打断该 NPC↔NPC 对话；NPC 仍不主动向玩家发起对话，玩家不自动被邀请/加入。**V1 不新增名册详情“交谈中”标签**（最小 UI），NPC↔NPC 状态只通过历史记录体现。
- UI：`DialogueStatus` 与 `History` 不得重叠——状态行 Top 对齐/单行/Ellipsis、`History` Top 对齐/Ellipsis 且高度容纳约 3 条双行记录；场景仅经 Unity Editor/MCP 调整 RectTransform/TMP 属性，保留 GUID、不新增对象/组件、`RuntimeScenePolicy` 不变。
- 明确非范围：真实 LLM/网络/API Key、记忆/反思持久化、好感度/关系数值、任务/委托系统、玩家被邀请或加入、>2 人多会话、为碰面新增寻路/锚点、经济/存档。
## D-037 玩家对话可显式接入 DeepSeek 与 Ollama

- 2026-12-31，负责人批准 `phase3-real-llm-provider`，指定默认云模型 `deepseek-flash`。真实中文对话须经负责人确认，之后才验收 Ollama 与故障回退。该次批准不表示联调通过。
- 2027-01-01 负责人批准本地文件与开源示例。按环境变量 > 用户目录 `llm.local.json` > 默认值逐项解析。明文依赖用户目录权限，示例无密钥。云端强制 HTTPS，仅字面 localhost/127.0.0.1 可用 HTTP，禁用户信息、查询、片段和重定向。按模型能力问题处理口语意图误判，Ollama 默认 `qwen2.5:3b`，仅补告别说明及示例，保留模型判意、结构校验与原修复上限。
- 演进 D-033/034 的玩家链路。未配置时保留离线 Mock 和 5 秒时限。`setx HEARTHVALE_LLM_PROVIDER deepseek` 配合本机安全设置的 `DEEPSEEK_API_KEY`，模型由 `DEEPSEEK_MODEL` 覆盖。`ollama` 使用 `OLLAMA_HOST` 和 `OLLAMA_MODEL`，按需 `ollama serve`、`ollama pull qwen2.5:3b`。完整默认值和端点见 TDD 7.1。修改后重启 Hub/Editor 或从新终端启动 Player，回滚选择 `mock`。
- 显式 `auto` 有 Key 时先 DeepSeek，缺 Key 直接 Ollama。为给第二个服务留时间，首段最多占出队余量的一半。真实总预算 `HEARTHVALE_LLM_TIMEOUT_SECONDS` 默认 30 秒，包含排队和修复。只允许一次向 Ollama 切换，传输故障不重发同服务，台词校验失败最多修复一次，合计最多三次 HTTP。总超时、取消、释放不再换服务。
- `Hearthvale.LLM` 继续只直接引用 Core，使用框架 HttpClient 和 JSON API，不新增包。运行时共享客户端，鉴权只加在单次 DeepSeek 请求，不跨服务转发。错误正文与原始异常不进入历史、日志、UI 或证据。历史以 `External` 和实际服务名记录结果，可见失败不转 Mock。
- D-036 的 NPC 间同步台词、共享历史与忙碌双检不变。测试使用注入环境与假传输，真实证据单列。模型不执行世界动作。
- 2027-01-01 负责人验收通过并归档（archive/2027-01-01-phase3-real-llm-provider），已知限制见 [MANUAL_VERIFICATION.md](evidence/phase3-real-llm-provider/MANUAL_VERIFICATION.md)。

## D-038 玩家赴约请求

- 状态：已批准；负责人于 2027-01-02 确认验收通过并批准归档。
- 仅当前玩家自由文本轮次可由 Provider 提议可选 `request: {type:"go_to", place:"..."}`。游戏独占公开地点目录：酒馆入口 `tavern`、集市水井 `market_well`、集市篝火 `market_bonfire`、铁匠铺入口 `smithy`、农场马厩入口 `farm_stable`；住宅和私人锚点不在目录内。
- 两阶段校验：后台校验结构与允许键；非法候选整条拒绝发布，沿用同一截止点及最多一次修复。所有者线程再检查原会话归属及绑定、休息状态、每 NPC 单条容量与可达性。游戏不受理时用中性 System 记录代替候选台词，不显示未受理的承诺。
- Waiting 在连续 5 模拟秒无玩家轮次 pending、无 NPC↔NPC 邀请或活跃后出发；面板绑定本身不影响出发，`leave` 不释放绑定。行走上限 90 模拟秒，到点停留 30 模拟秒，随后回归当前日常；暂停冻结行为计时。最长代表路线实测行走约 59 模拟秒，距上限约余 31 秒。
- 既有 NPC↔NPC 邀请与会话优先，赴约者不参与新配对；休息时拒绝或取消赴约。行走或停留中，对同一 NPC 成功提交新对话会在下一导航步之前取消赴约。结果复用每 NPC 内存历史的 System 记录，不新增控件或持久化。
- Mock 仅识别「去酒馆／去井边」搭配有限等待词；DeepSeek `deepseek-flash` 人工联调通过，Ollama 本 Change 未联调。真实模型自行婉拒私人地点，未产出非法候选，该路径由离线注入验证。见[验收记录](evidence/phase3-npc-request-execution/MANUAL_VERIFICATION.md)与[归档](../openspec/changes/archive/2027-01-02-phase3-npc-request-execution/)。


## D-039 NPC 人设、意愿、好感度与摸鱼社交

- 状态：负责人批准日期为 2027-01-02，分波 Apply、第一波检查点、第二波、摸鱼走近邀请和恢复四米开聊门槛均获确认。2027-01-02 负责人验收通过并批准归档，归档位置：`openspec/changes/archive/2027-01-02-phase3-npc-persona-affinity/`。正式规格为 [npc-persona-affinity](../openspec/specs/npc-persona-affinity/spec.md) 及同批同步的七份规格；离线回归与设计取舍见 [WAVE2.md](evidence/phase3-npc-persona-affinity/WAVE2.md)，真实服务结果见 [7.3.md](evidence/phase3-npc-persona-affinity/7.3.md)。

### 角色卡与有向好感

五人角色卡以稳定 `NpcId` 对应 `NpcDefinitionAsset`，追加 personality、speechStyle、likes、dislikes、traits、playerInitialAffinity。喜欢、讨厌、自身标签各 2–3 项；玩家初值 45–60 的整数。旧卡缺字段按身份补定稿，显式越界、重复或超量报字段名；不改原身份、锚点、初始 Needs 或 GUID。欧文 `anchor.tavern.keeper_post` 是工作点，`keeper_door` 是休息点。

| 村民与职业 | 性格 | 喜欢 | 讨厌 | 说话风格 | 自身标签 | 对玩家初值 |
|---|---|---|---|---|---|---:|
| 米拉 · 农夫 | 话不多、务实、见人先笑一下熟了才多说，被夸会不好意思 | 勤快、踏实、安静 | 爱吹牛、油滑 | 短句朴实，三句不离收成和天气，少客套 | 务实、安静、勤快 | 50 |
| 布兰 · 铁匠 | 嗓门大、脾气直、心肠热、认死理、护短 | 爽快、热心、勤快 | 斤斤计较、磨磨蹭蹭 | 直来直去，爱拿打铁打比方 | 直爽、固执、热心 | 55 |
| 塞拉 · 商人 | 精明、健谈、爱打听新鲜事，做事先算划不划算但讲信用 | 会说话、精明、勤快 | 固执不听劝、闷葫芦 | 话密、条理清，爱用买卖打比方 | 精明、健谈、勤快 | 55 |
| 欧文 · 酒馆老板 | 热心和气、见谁都招呼，见得多、嘴上打圆场心里有数 | 爱热闹、健谈、热心 | 闷不吭声、死脑筋 | 慢条斯理，爱说“先坐下歇歇，喝口热的”，会接话圆场 | 热心、健谈、爱热闹 | 60 |
| 托马斯 · 樵夫 | 安静慢热但直爽、不绕弯子、说话前先想一会儿 | 实在、直爽、安静 | 话多聒噪、爱算计 | 句子短、慢半拍，偶尔冒出一句大实话 | 安静、慢性子、直爽 | 45 |

纯 C# `Hearthvale.Agents` 的场景账本 `NpcAffinityLedger` 记录 5 个 NPC→玩家和 20 个 NPC→NPC 有向整数，范围 0–100，无自环、无自然衰减，重载恢复初值。通式 `clamp(50 + 12×喜欢命中数 − 12×讨厌命中数, 25, 75)` 按来源偏好对目标不同标签匹配。**五人直接采用定稿矩阵，定稿优先于标签通式**。例如布兰→米拉逐字命中“勤快”的通式结果为 62，定稿为 50；保留公式与差异测试，不改标签凑数。

| 来源 ↓ / 对象 → | 玩家 | 米拉 | 布兰 | 塞拉 | 欧文 | 托马斯 |
|---|---:|---:|---:|---:|---:|---:|
| 米拉 | 50 | — | 50 | 50 | 38 | 62 |
| 布兰 | 55 | 50 | — | 50 | 62 | 38 |
| 塞拉 | 55 | 50 | 38 | — | 62 | 26 |
| 欧文 | 60 | 38 | 50 | 62 | — | 26 |
| 托马斯 | 45 | 74 | 62 | 26 | 26 | — |

### 提示、意愿骰、补话与会话结束

- 好感只影响意愿骰、`talk` 权重和提示语气，不是赴约硬门槛。单人提示带当前角色卡、本人→当前对象的好感值 A 与档位、实际工作标志、疲劳档及命中时的拒绝原因。档位为 A ≥70 亲近、40–69 一般、20–39 冷淡、<20 厌烦；F ≤40 不累、40<F<80 疲倦、F ≥80 很累。提示不带定稿矩阵、其他 NPC、公式、概率、种子、Needs 原值、位置、记忆或旧输出。玩家从语气和是否愿意继续感知好感，数值与审计仅开发者可见。
- 每个逻辑回复轮前取一次一致快照。`p_aff = max(0, 50−A) × 0.4%`，`p_fatigue = max(0, F−40) × 0.3%`，`p_work = 10%` 或 0；仅实际 `Work/Doing` 且未摸鱼、休息、交谈时首轮取 10%。`p = min(45%, p_aff + p_fatigue + p_work)`。用 UTF-8 FNV-1a 及确定种子 `reply|speakerId|targetId|sessionOrdinal|turnIndex` 的域分流抽样，严格 `u < p` 命中，修复、回退与重复完成不重掷。命中时按忙、累、好感低取首个有贡献原因，要求拒绝或结束；真实模型仍可自行 `leave`，合法响应不被关键词强改。Mock 保留七个告别词与四变体并覆盖拒绝、补话和故障。保留 4,096 原始上限、拒绝动作/控制字符、名字前缀清理与最近三条去重；台词允许一至三句、清理后 1–300 个 Unicode 文本元素，整条共用一个意图、一项历史、一次计分和一个回合。玩家自由输入上限仍为 100。
- `intent=leave` 结束当前会话、写可见系统结束并释放绑定，不再只是记录意图。结束于 E 后同人冷却 `[E, E+15)`，界面提示“对方刚结束交谈，请稍后再聊。”；冷却后的再找窗为 `[E+15, E+75)`。仅启用赴约的玩家自由文本可返回互斥的 `request` 或 `requestDeclined:true`；单独婉拒或游戏状态拒绝于 R 立即开 `[R, R+60)`。仅窗口内成功的玩家提交触发再找，每次 −2、每个覆盖窗最多两笔共 −4；重叠窗共享已扣笔数且旧窗不续期，同轮拒绝并结束只取结束窗。冷却拦截、仅接近、失败、补话和拒绝轮自身不扣。
- 补话只在有效玩家会话内、自最近成功 NPC 台词起沉默满 15 模拟秒且无 pending 时触发，最多两次。第二次继续后再保留 15 模拟秒回应期，时间点为 0/15/30/45；第 45 秒仍沉默则系统结束并 −1。首次补话就主动告别不扣；玩家及时回应补话每会话至多 +1，不能逐帧重试，暂停冻结、倍率按权威模拟步长消费。

### 账本结算、评估隔离与审计

- 离线规则始终执行且按事件去重：赴约真实完成按请求 ID 给原会话 NPC→玩家 +2，受理/出发/抵达失败不奖；再找按提交 ID 最多 −2；补话规则按会话连续序列；正常 NPC 社交仅双方均成功发言且正常轮数/时长上限或有效 `leave` 结束，按无序对各 +1，独立 60 秒限奖，换向不绕过；明确拒绝含复检冷却只扣发起者→受邀者 −1，单方早退、失败、外部中断或超时不奖。
- 对玩家每次拟议变化先防御性夹至 `[max(−V, −6−S, −15−D), min(100−V, 6−S, 15−D)]`。`V` 为当前值，`S` 为原会话净变化且限 ±6，`D` 为当前 NPC 对玩家每权威游戏日净变化且限 ±15，值域 0–100；正负抵消可恢复额度，跨日只清 D。真实玩家会话结束且有已发布的外部回复时，向最后成功的实际服务发一次独立异步评估；评估是唯一额外外发，不带其他会话、NPC 间镜像、系统失败轮、记忆或账本，只取本会话按时间最近至多 12 条裁剪消息，玩家每条 ≤100、NPC 每条 ≤300 元素。输出只收 `{"delta":−2..2,"reason":"1–40 元素"}`，不重试、不回退、不由 Mock 评估、不占玩家 pending、不影响已结算规则；原文、原因和请求不进入玩家历史、日志或后续提示。真实评估失败只记安全分类并保留规则分。LLM 不能直接写账本、瞬移或发导航命令。
- 每次实变审计记录 `from/to`、`source=Rule|LLM`、实际 `delta`、受控 reason、权威时间、事件 ID；玩家界面不显示数值。`NpcNavigationDebugView` 保留默认隐藏的只读开发区，按当前名册选中显示该村民的五个有向值和选中方向审计，不覆盖 NEEDS、ACTIVITY 或导航错误。审计、补话、会话与封存令牌均为场景内存，不持久化。

### 摸鱼与两条 NPC 社交入口

- 仅真实 `Work/Doing`、持有本工作锚点且无玩家绑定/pending、社交、赴约、休息、临时间歇或导航冲突时消费摸鱼机会。触发概率 `p = clamp(F/200, 5%, 50%)`。五人的周期与相位为托马斯 118/10、米拉 115/32、欧文 116/54、塞拉 121/76、布兰 120/98，周期生成范围 115–125，相位为 10/32/54/76/98。机会按权威帧去重、首次绑定跳过历史桶、已错过不积攒、暂停冻结。每天约一次是期望值不是保底。
- 每次合格机会取领域分离的第二骰。`u < 0.65`（约 65%）只调用一次 `talk` 进入找人聊天分支，不套 30 秒原地休息；`u ≥ 0.65`（约 35%）进入独立 `Slacking` 原地休息至 `T+30`，名册显示休息/摸鱼，保持 `Work/Doing` 与占用，继续工作期需求速率，不额外加减疲劳、不重复补算。`Slacking` 在整点等例行边界、休息、下班、玩家成功提交或赴约受理时让路并恢复当前日常。
- `talk()` 在 `Hearthvale.Agents` 纯 C# 实现，输入包含自己好感为 0 的整行、候选状态/位置与可注入随机数。排除自己、非驻留、HomeRest/LeaveRest/睡眠、对话中、冷却、被赴约占用、玩家绑定/pending 和不合资格者。候选不限距离，按 NpcId 序数排序，权重 `ln(max(1, A))`，取首个累计权重超过抽样值者；全零权重在合格者中等概率抽取，空集返回 null。Coordinator 将唯一目标交给 Director，不能二次改选或重挑。
- 选中目标后走现有导航，不新增寻路系统。已在 4 米内立即邀请，否则从原地以窗口 18 同一套导航所有权、revision 保护、占用释放、中断/让路/恢复机制走向目标当前驻留点，上限 90 模拟秒。抵达判定为双方当前 XZ 距离 ≤4 米，抵达才进入既有发邀流程；等待应答独立 10 模拟秒，拒绝发起者→受邀者 −1，超时零分。赶路失败、路径不完整、目标变忙/休息/冷却/被对话或赴约占用、消失或卸载则放弃并恢复当前日常，不重邀、不瞬移、不伪造抵达、不重复积分；邀请被拒、超时或对话结束后按规则恢复双方。聊天分支不套 30 秒休息；目标在4米内移动时以当前坐标复核。
- 优先级为整点/活动边界、休息和下班优先于既有社交与玩家对话，随后按窗口 18 裁决赴约，最后才是摸鱼。赶路中玩家成功提交或赴约受理立即让路取消，仅接近或失败不取消。整点边界、暂停、倍率、长帧、重绑与导航 revision 均沿用窗口 18 契约。
- 普通 NPC 配对仍是低频（5 模拟秒/抵达事件）、至少一方 `Social ≤70`、XZ ≤4 米最近优先与 ID 平局。普通候选、普通发邀与复检、摸鱼抵达与发邀、赴约邀请接受复核统一使用当前 XZ ≤4 米。**本 Change 中途曾提出 12 米开聊，负责人最终恢复 4 米，12 米已取消且不是任何候选、发邀、抵达或复核条件。** 摸鱼预选不限距离，仅在抵达后以4米发邀。
- NPC 间 Active 每轮先取说话者→对方意愿骰，可提前 `leave`，同时保留第 5 轮默认告别、可注入提前告别、6 轮上限与 20 模拟秒硬截止。每句双向镜像、最近自身三条去重及中性失败可见保持；NPC 间始终离线 Mock，不向真实服务外发。任何 Active 结束（含失败）立即释放双方 hold 并冷却 5 模拟秒；60 秒只限同对奖励，与 5 秒冷却独立。

### 验证、已知限制与演进

- 最终离线回归 EditMode 550 总/524 通过/0 失败/26 跳过，PlayMode 167 总/166 通过/0 失败/1 跳过；正式 Village 默认一天 10x 实测普通 35 次发邀/35 次开聊、摸鱼出发3次/开聊3次/赶路失败0。证据见 `docs/evidence/phase3-npc-persona-affinity/`，既有断言迁移逐条见 [MIGRATIONS.md](evidence/phase3-npc-persona-affinity/MIGRATIONS.md)。
- 真实联调经负责人批准由 Editor MCP Automation Driven Smoke 完成。DeepSeek 的普通问候、伤人话负向实变、普通轮不生成赴约与告别冷却重开通过。Ollama `qwen2.5:3b` 首次冷启动可能超过默认 30 秒并触发 Timeout，本轮实测首请求 30.23 秒超时。建议先 `ollama run qwen2.5:3b` 预热，或为本地慢机设置 `HEARTHVALE_LLM_TIMEOUT_SECONDS=60`。预热后问候可用，但 3b 曾两次重复自身台词触发 `DuplicateOwnReply`，自由文本结束后的独立评估返回 `InvalidOutput`，未给出负向实变；负责人接受为已知模型能力限制，完整体验用 DeepSeek 或 `auto`。`auto` 真实联调本轮未执行，由既有假 HTTP 回退测试覆盖；独立 Windows Development Player 只验证过正常启动与 Mock 冒烟，未在 Player 内执行真实服务。默认提供方仍为离线 Mock，配置默认值未变。
- D-034 中“`leave` 仅记录、不执行行为”和“历史不进入 Provider 上下文”的绝对表述由本决策收紧范围后取代：`leave` 结束旧会话、释放绑定并进入冷却；当前轮允许携带本人角色卡与当前对象好感语气，结束后仅封存的本会话最近至多 12 条可作独立评估输入。旧 1–200 台词上限改为 1–300 并允许一至三句，玩家输入100、原始4096和其余校验保留。
- D-036 的普通最近优先、4 米与至少一方低 Social 保留；替代其固定无好感选人、拒绝无副作用、正常结束固定节拍和统一 60 秒冷却的当前行为。现在拒绝扣发起者 −1，回应/补话与结束逐轮受意愿骰影响，冷却 60→5 模拟秒，60 秒改为独立限奖；摸鱼入口可不要求低 Social，以加权不限距离 `talk` 选人后走近至4米发邀。NPC 间台词仍离线同步 Mock。
- D-038 的等待宽限 5 秒、行走 90 秒、到点停留 30 秒、公开地点白名单和受理/复用导航所有权不变。其“`leave` 不释放绑定”由本决策修改为结束并冷却；赴约婉拒/游戏拒绝统一开窗，补话不新建或取消赴约，玩家成功提交与赴约受理仍按原优先级即时抢占摸鱼。真实联调结论现以本决策和 `7.3.md` 为准。

## 待决问题

以下问题尚未形成已决架构，需由后续 OpenSpec Change 经人工审核：

1. SQLite 具体实现、线程模型、加密与完整性策略。
2. 多 NPC 规模的 NavMesh 数据版本、存档与迁移方式（单 NPC 的 AI Navigation 1.1.7、本地烘焙与运行时加载已由 D-027 决定；本 Change 未涉及存档）。
3. 未来 Embedding 端点、模型、维度与检索 Token 预算。
4. EventBus 的最小实现、事件作用域和取消订阅生命周期。
5. Utility 评分、需求衰减、经济配方和委托模板的具体参数。
6. 五名 NPC 的身份、性格、初始关系、日程和村庄布局。
7. 性能测试硬件、地图规模和最终性能预算。

