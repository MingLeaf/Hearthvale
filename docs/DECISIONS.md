# Hearthvale 设计决策记录 V1.0

- 文档状态：长期设计决策记录；当前实施进度与阶段顺序见 `docs/ROADMAP.md`
- 技术基线：Unity 2022.3.62f3c1 LTS + URP 14.0.12 + Input System 1.14.2
- 最后更新：2026-12-06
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

- 状态：已确定；人工视觉验收 `PASS`，场景美术冻结。
- 资源策略：从 Quaternius CC0 资源中选择性导入 57 个 FBX、13 张 PNG 和 3 份许可证；`Assets/ThirdParty/` 只保留场景实际使用或已审计的白名单资源，原始 `download/` ZIP 保持 Git ignored 且未修改。
- 角色策略：Ultimate Animated Character Pack 本轮只调查，不正式导入；玩家与 NPC 角色、动画及动画状态机由后续 Change 处理。
- Prefab 契约：建筑与主要交互场所统一采用根对象下的 `Visual`、`Collision`、`Anchors` 分离结构。Renderer 位于 `Visual`，基础 Collider 位于 `Collision`，17 个入口/工作/交互锚点为普通 `Transform`，不承载运行时注册或交互逻辑。
- 空间约束：保留 80 × 80 米地图、既有区域布局、PlayerSpawn、Village 场景 GUID 与 Build Settings；主路净宽至少 4 米、支路至少 3 米、建筑与大型障碍至少 2 米净距。道路和净距按实际 Collider 验证，Visual Bounds 仅用于悬浮、穿插和视觉遮挡检查。
- 安全边界：`Village/Environment/SafetyBoundary` 由四段启用的非 Trigger `BoxCollider` 闭合组成，内表面对齐 80 × 80 米 Ground Collider 外缘，四角重叠；无 Renderer、Rigidbody、MonoBehaviour 或材质，不启用 `NavigationStatic`，不侵入道路、PlayerSpawn、入口或锚点净空。
- 构建策略：使用有限范围的 Unity Editor 工具完成导入设置、材质适配、Prefab 构建、场景摆放和验证；连续执行必须复用既有工具所有权对象，不覆盖手工修改或删除未知对象，不手工拼接 Unity YAML。
- 版本控制：未启用 Git LFS；当前最大导入文件为 4,384,496 字节，未达到单文件 100 MiB 阻断阈值。Character Pack 未纳入 Git。
- 冻结范围：本轮接受当前地图边缘、地面表现和全局镜头下建筑尺度等非阻断限制，不再进行非必要美术优化。
- 未验证边界：FPS、Draw Call、GPU Frame Time 未测量；NavMesh 烘焙、寻路和玩家 CharacterController 运行时碰撞未验证。

## 待决问题

以下问题尚未形成已决架构，需由后续 OpenSpec Change 经人工审核：

1. SQLite 具体实现、线程模型、加密与完整性策略。
2. AI Navigation 包版本、NavMesh 烘焙与存档方式。
3. DeepSeek/Ollama 端点、模型、Embedding 维度、Token 预算和重试策略。
4. EventBus 的最小实现、事件作用域和取消订阅生命周期。
5. Utility 评分、需求衰减、经济配方和委托模板的具体参数。
6. 五名 NPC 的身份、性格、初始关系、日程和村庄布局。
7. 性能测试硬件、地图规模和最终性能预算。
