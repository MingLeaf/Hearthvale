# Hearthvale 开发路线与里程碑 V1.1

- 文档状态：当前开发阶段、阶段顺序、完成状态、下一里程碑与阶段退出条件的唯一来源
- 最后更新：2027-01-02
- 已完成：`phase1-project-foundation`（2026-12-05）、`phase1-village-art-integration`（2026-12-06）、`phase1-world-runtime`（2026-12-09，已归档，carryover 已由 2026-12-15 补充验收覆盖）、`phase1-engineering-regression-guards`（2026-12-09）、`phase1-village-scene-replacement`（2026-12-13，已归档，人工验收通过）、`phase1-player-controller`（2026-12-14，已归档，自动化与人工验收通过）、`phase1-camera-system`（2026-12-15，已归档，自动化、Windows 构建与人工验收通过）、`phase2-npc-runtime-navigation`（2026-12-20，已归档并 push 至 `231cee1`，人工验收通过）、`phase2-observer-camera-collision-fix`（2026-12-20，已归档并 push 至 `231cee1`，人工验收通过）、`phase2-npc-daily-routine`（2026-12-21，已归档，人工验收通过）、`phase2-npc-needs-utility`（2026-12-25，已归档，人工验收通过）、`phase2-village-npc-roster`（2026-12-26，已归档，人工验收通过）、`phase2-npc-roster-behavior`（2026-12-28，已归档，人工验收通过）、`phase3-llm-provider-dialogue`（2026-12-28，已归档，人工验收通过）、`phase3-dialogue-input-approach`（2026-12-30，已归档，人工复验通过）、`phase3-camera-occlusion-pass-through`（2026-12-30，已归档，人工验收通过）、`phase3-npc-social-conversation`（2026-12-31，已归档，人工验收通过）、`phase3-real-llm-provider`（2027-01-01，已归档，人工验收通过）、`phase3-npc-request-execution`（2027-01-02，已归档，Mock 与 DeepSeek 人工验收通过）、`phase3-npc-persona-affinity`（2027-01-02，已归档，负责人验收通过）
- 当前 Change：无；Phase 1 已结项，Phase 2 的运行时/作息/需求/名册/五名完整 agent 行为已结项，Phase 3 进行中（`phase3-llm-provider-dialogue` 于 2026-12-28 结项，`phase3-dialogue-input-approach` 于 2026-12-30 结项，`phase3-npc-social-conversation` 于 2026-12-31 结项，`phase3-real-llm-provider` 于 2027-01-01 验收并归档，`phase3-npc-request-execution` 于 2027-01-02 验收并归档，`phase3-npc-persona-affinity` 于 2027-01-02 验收并归档）
- 下一里程碑：推进窗口 20 的最小记忆与存档/读档，独立提案获批后实施。窗口 19 已由 `phase3-npc-persona-affinity` 完成，Phase 3 是否结项由负责人另行判定，本文件保持 Phase 3 进行中。
- 目标：以可玩纵向闭环为主线推进，逐步扩展至完整 MVP。

## 1. 执行原则

- 每个阶段不是要求横向完成全部系统后再前进。
- 优先打通首个纵向闭环，再扩展 NPC 数量与系统深度。
- 所有功能开发先创建 OpenSpec Change，获得人工批准后进入 Apply。
- 阶段退出条件必须通过实际行为、测试或构建检查证明。
- 未实际验证的内容不能因任务勾选或文档存在而视为完成。
- 当前阶段和 Change 顺序只在本文件维护；长期规范文档可引用本文件，但不得复制临时阶段限制。
- README 等概览文档只同步摘要，发生差异时以本文件为准。

## 2. OpenSpec 验收闸门

每个功能 Change 进入 Archive 前必须满足：

1. 对应需求得到人工确认，批准范围明确。
2. Specs 中的 Requirements 和 Scenarios 可验证。
3. 实现和文档没有未报告的越界修改。
4. 适用自动测试通过；需要人工观察的行为已在 Unity Editor 或构建中检查。
5. 不存在密钥泄漏、主线程阻塞或静默失败等阻断问题。
6. 验收结果明确区分已验证、未验证和已知限制。

## 3. 阶段计划

### Phase 0：工程初始化、文档、Git、OpenSpec

**状态：已完成**

- Unity 工程基线、Git 忽略规则、长期开发规范、核心文档和 OpenSpec 项目配置已建立。
- OpenSpec CLI、项目根目录和 Codex 工作流已完成验证。
- Phase 0 的临时业务限制不延续到后续阶段；当前进度和阶段顺序由本文件管理。

### Phase 1：工程基础、正式美术与世界运行时

本阶段按以下 Change 顺序推进。Change 名称只表示路线位置，不表示 Change 已创建、批准或进入 Apply。

#### 1.1 `phase1-project-foundation`：已完成

- 完成日期：2026-12-05。
- Git 提交：`33c4a41`（`feat: establish Unity project foundation and village greybox`）。
- 归档位置：`openspec/changes/archive/2026-12-05-phase1-project-foundation/`。
- 结果：Unity `2022.3.62f3c1` 工程可正常打开；URP `14.0.12`、Input System `1.14.2` 和保留依赖成功解析；Village 灰盒场景、URP 材质、灯光、临时斜俯视摄像机与自动测试完成；人工视觉和 Play Mode 验收结果为 PASS。
- 正式规格：`unity-project-foundation` 与 `village-greybox` 已同步。

#### 1.2 `phase1-village-art-integration`：已完成

- 目标：在已验收灰盒基础上完成第三方美术资源导入、村庄场景替换和 URP 兼容性验证，为后续世界运行时提供稳定的正式场景基础。
- 资源范围：
  - Medieval Village Pack
  - Stylized Nature MegaKit
  - Fantasy Props MegaKit
  - Ultimate Animated Character Pack（仅调查和角色选型，本轮未导入）
- 实施结果：选择性导入 57 个 FBX、13 张纹理和 3 份 License；Village 已替换为统一 Low Poly 正式场景，保留 80 × 80 米地图、既有区域、PlayerSpawn、场景 GUID 和 Build Settings。
- 安全边界：地面外缘已设置四段不可见的非 Trigger BoxCollider，闭合且不侵入道路、出生点、入口或空间锚点净空；不代表已进行 NavMesh 或运行时寻路验证。
- 自动化结果：Unity 编译通过；EditMode 44 / 44、PlayMode 1 / 1 通过；Build 二次执行无重复对象且场景 SHA-256 稳定；静态 Validator 无错误。
- 人工结果：七张实际 Unity 场景截图已于 2026-12-06 通过人工视觉验收。
- 归档位置：`openspec/changes/archive/2026-12-06-phase1-village-art-integration/`。
- 顺序：必须先于 `phase1-world-runtime` 完成。
- 历史边界：当时 `download/` 中四套原始归档保持 Git ignored 且未被修改，未导入 Character Pack，也未提前实现玩家、NPC、NavMesh 或其他后续玩法系统；Character Pack 的 `Worker_Male` 由后续 `phase1-player-controller` 最小导入。
- 场景状态：正式美术已冻结；FPS、Draw Call、GPU Frame Time 未测量，NavMesh 与玩家运行时碰撞尚未验证。

#### 1.3 `phase1-world-runtime`：已完成并归档（人工验收 carryover）

- 完成日期：2026-12-09。
- 归档位置：`openspec/changes/archive/2026-12-09-phase1-world-runtime/`。
- 依赖：`phase1-village-art-integration` 已完成并通过人工验收。
- 结果：已实现唯一权威游戏时钟、逐边界时间事件、强类型同步 EventBus、暂停/恢复/加速、四灯昼夜表现、生命周期安全和最小 Debug UI；正式规格 `world-time-runtime`、`runtime-debug-ui` 已同步，`village-greybox` Delta 已完成演进。
- 自动化结果：Unity 编译通过；EditMode 117 / 117、PlayMode 7 / 7 通过；Village Validator 无错误；Builder 回归与两次场景 SHA-256 幂等检查通过。
- 范围边界：本 Change 不包含居民移动、玩家角色或观察模式摄像机；这些能力按后续独立 Change 推进。
- 后续顺序：`phase1-player-controller` 已完成并归档；`phase1-camera-system` 已完成 Proposal/Design/Specs/Tasks 审核、Apply 主体实现、自动化回归和 Windows Development Build；并于 2026-12-15 通过用户人工验收，任务 `45/45`。
- 历史 carryover：最终光照截图与按钮事件证据已自动采集，并于 2026-12-15 随 Camera System 用户人工验收通过。
- 原因：先稳定正式美术资源、场景引用和碰撞基础，再建设可独立验收的世界运行时，减少灰盒替换和后续输入/摄像机耦合导致的返工。

#### 1.4 `phase1-player-controller`：已完成并归档

- 依赖：`phase1-village-scene-replacement` 已归档且 44/44 完成。
- 批准范围：Proposal、Design、`player-controller` Spec Delta、`village-greybox` Delta、原 54 项 Tasks 以及用户后续批准的 3 项玩家遮挡透明修订。
- 实现结果：Quaternius CC0 `Worker_Male` 最小导入，Generic Avatar、17 源 clip；项目自有 URP Lit 材质、Idle/Walk/Run 循环副本与 1D Speed Blend Tree；`Village/Player` Prefab，单位根缩放、Visual `0.53` 缩放/`0.04 m` 脚底偏移；项目自有 Gameplay Input Actions；CharacterController 移动/重力/碰撞；实际位移驱动动画；临时固定 offset VillageCamera 跟随及建筑/树木（含树冠 Renderer Bounds 补充检测）/道具/桥遮挡透明；四段 SafetyBoundary 已按用户手动拟合的最终旋转、位置与尺寸固定，并完成边界验收；RuntimeScenePolicy 精确白名单。
- 自动化结果：树冠与最终四边边界固定后完整 EditMode `120 passed / 0 failed / 26 ignored`；完整 PlayMode `18 passed / 0 failed / 1 explicit evidence skip`；正式 Village 树冠与边界定向测试均 PASS；用户确认边界人工验收通过；OpenSpec strict 已通过。
- 实测资源结果：Prefab 高度约 `1.797 m`，Bounds 最小 Y `0.000034 m`；Walk/Run 最大实际速度 `2.1074 / 4.8096 m/s`，最终 Stop `0 m/s`。
- 时间实测：Pause 冻结玩家；统一步长修正后 1x 匀速实测走路 2.1 m/s、跑步 4.8 m/s（见 `docs/evidence/phase1-player-controller/GAIT.md`）。`PlayerMotor` 使用 `0.05 s` 子步降低高倍率穿透风险。
- 任务进度：`59/59`（100%）；自动化与人工验收全部完成。
- 证据：`docs/evidence/phase1-player-controller/`，包括校准、测试结果、运行帧、GIF、河岸修复、遮挡透明前后截图、OpenSpec strict 结果和人工验收脚本。
- 用户反馈房屋区域受阻且可入河。已重建 74 段河岸空气墙，并完成房屋、桥梁、水域、四边边界、树冠遮挡、六区与 17 锚点人工复测，记录见 `docs/evidence/phase1-player-controller/FINAL_ACCEPTANCE.md`。
- Archive：2026-12-14 已完成。
- 下一顺序：Camera System Apply、自动与人工验收、Windows 构建和 Phase 1 退出验收。
- 归档位置：`openspec/changes/archive/2026-12-14-phase1-player-controller/`。

**Phase 1 退出条件**

- 工程与正式村庄场景可在 Unity Editor 和 Windows 构建中正常进入。
- 时间暂停、恢复和加速行为可观察，顺序可测试。
- 居民/观察模式切换保持同一持续世界。
- 事件不会造成不受控状态修改或主线程阻塞。
- 场景、材质、碰撞及必要 `.meta` 在资源替换和工程重开后保持有效。

**结项状态：Phase 1 已于 2026-12-15 全部验收通过并正式关闭。**

### Phase 2：NPC 需求、Utility AI、行为树、导航及基础自主行为

**目标**

- 实现 NPC 需求、感知、Utility 目标选择和 Behavior Tree 执行。
- 配置 NavMesh、动画与基础地点交互。
- 让至少一名 NPC 在无 LLM 时自主完成吃饭、休息、移动或工作等日常行为。
- 建立统一动作校验和结构化结果。

**退出条件**

- 需求变化可观察并可测试。
- NPC 可处理目标完成、失败、中断和恢复。
- 模型服务完全不可用时，基础自主行为仍运行。
- 非法动作不能修改权威世界状态。

### Phase 3：LLM Provider、异步调度、结构化动作协议和自然语言交互

**目标**

- 实现 `ILLMProvider`、Mock Provider 和至少一个真实 Provider。
- 建立优先级队列、并发限制、超时、取消、过期结果检测、异常降级和主线程安全回调。
- 定义结构化意图/动作协议及解析校验。
- 让玩家自然语言输入产生经过规则校验的真实行为。

**退出条件**

- Mock Provider 覆盖成功、超时、取消、限流、非法输出和过期结果。
- 真实 Provider 的集成结果按实际情况记录，不用 Mock 代替。
- LLM 不可直接修改世界，非法或过期结果不可执行。
- 至少一条自然语言请求触发可观察的合法游戏行为。

**当前进展（2027-01-02）**：`phase3-llm-provider-dialogue`（2026-12-28）与 `phase3-dialogue-input-approach`（2026-12-30）已完成并归档。前者落地纯 C# `Hearthvale.LLM`、确定性 Mock Provider、有界异步调度、严格结构化校验与一次修复、每 NPC 内存历史与四按钮 Mock 对话；后者新增中文自由输入（TMP InputField + 回车/发送）、模型按文本判意图（continue/leave）、四个快捷短语、独立历史面板（上限 128）、居民模式限定与 `PlayerApproachController` 自动接近后提交（SprintSpeed 4.8、XZ 2.5 m、拐角越过/前瞻/净进展停滞、有界失败、最多一次重算、暂停/倍率约束）、IME 两条已接受限制、RuntimeScenePolicy TMP 窄豁免、模式原因走 placeholder。NPC↔NPC 社交对话已由 `phase3-npc-social-conversation`（2026-12-31 归档，人工验收通过）落地：纯 C# 确定性 director（选择层/台词层 seam）、候选需 Doing 非休息/距离 ≤4m/冷却/社交门槛、邀请 10s 超时与接受拒绝、1.5s/句 4–6 句 ≤20s 的模拟时间节拍、最小 hold 与释放后 Needs 补算、双向镜像历史（OtherNpc/NpcConversation/对方标注）、玩家接近前与到达时双重拒绝、Mock 台词避开最近自身台词与 NPC 失败中性文案。

[`phase3-real-llm-provider`](../openspec/changes/archive/2027-01-01-phase3-real-llm-provider/) 于 2027-01-01 完成并归档。负责人在 Windows Development Build 完成 [5.4/5.5 人工联调](evidence/phase3-real-llm-provider/MANUAL_VERIFICATION.md)，确认 DeepSeek 和 Ollama 中文对话、自动回退、双失败、恢复、缺模型提示与 Mock 回滚通过，已知限制包括 3b 台词偶尔出戏和连续告别触发重复校验。Phase 3 仍在进行。

[`phase3-npc-request-execution`](../openspec/changes/archive/2027-01-02-phase3-npc-request-execution/) 于 2027-01-02 验收通过并归档。玩家可向当前村民提出公开地点赴约；模拟时间参数为等待宽限／到点停留／行走上限 5／30／90 秒。最远实测代表路线为塞拉前往农场马厩入口，行走约 59 模拟秒，距上限约余 31 秒。Mock 只识别酒馆和水井的有限词表；本 Change 已联调 DeepSeek `deepseek-flash`，未联调 Ollama；真实模型自行婉拒私人地点，非法结构化候选由离线用例覆盖。见[人工验收](evidence/phase3-npc-request-execution/MANUAL_VERIFICATION.md)。Phase 3 保持进行中。

[`phase3-npc-persona-affinity`](../openspec/changes/archive/2027-01-02-phase3-npc-persona-affinity/) 于 2027-01-02 负责人验收通过并归档，任务 38/38，正式规格已同步。关键结论：五份角色卡与定稿有向矩阵落地（定稿优先于标签通式，布兰→米拉为 50），账本/意愿/摸鱼调度与 `talk()` 位于纯 C# `Hearthvale.Agents`；当前轮提示包含角色与本人→对象好感档位，逐轮意愿骰按好感 0.4%/点、疲劳 0.3%/点、上班 10% 相加并封顶 45%；`leave` 结束并冷却 15 模拟秒，两次 15 秒补话加 15 秒回应期，再找窗 15+60 秒最多 −4；真实会话结束后仅以最近至多 12 条裁剪消息独立评估 ±2，规则始终受会话 ±6、每 NPC 每日 ±15 与 0–100 约束，审计仅开发区只读可见。独立 `Slacking` 保留工作期需求速率，摸鱼按错相周期及 `clamp(F/200,5%,50%)` 以 65% 聊天、35% 原地休息分流；聊天经全村 `ln(max(1,A))` 加权选人后复用导航走近至 4 米发邀，上限 90 模拟秒，普通配对仍4米最近优先，NPC 间冷却 5 秒、对奖60秒，12 米方案已取消。最终离线 EditMode 550/524/0/26、PlayMode 167/166/0/1，正式 Village 默认一天 10x 普通35次发邀/开聊、摸鱼3次出发/3次开聊、赶路失败0，详见 [WAVE2.md](evidence/phase3-npc-persona-affinity/WAVE2.md)。7.3 经负责人批准由 Editor MCP Automation Driven Smoke 真实验证，DeepSeek 普通问候、伤人话负向实变、普通轮不生成赴约、告别冷却重开全过；Ollama `qwen2.5:3b` 冷启动超时、固定告别重复校验及评估未产生负实变作为已知本地模型能力限制接受，建议预热或超时设60秒，完整体验用 DeepSeek/auto；`auto` 真实未跑由假 HTTP 回退覆盖，独立 Player 未跑真实服务，详见 [7.3.md](evidence/phase3-npc-persona-affinity/7.3.md)。全部关系、审计和会话仅场景内存，不持久化。Phase 3 保持进行中，结项不由本 Change 判定。

### Phase 4：独立知识库、历史会话、长期记忆、RAG

**目标**

- 实现 `IEmbeddingProvider`、`IMemoryRepository`、`IMemoryRetriever`。
- 保存每个 NPC 的知识、历史会话和长期记忆。
- 实现时近性、重要性、语义相关性的检索与 Top-K/Token 预算。
- 建立证据来源和访问隔离。

**退出条件**

- 不同 NPC 的私人记忆不可交叉读取。
- 历史原文持久化但上下文只发送裁剪后的内容。
- 重复来源不作为独立证据重复加权。
- 给定情境下检索结果可观察、可测试和可解释。

### 首个纵向里程碑 VS-1

VS-1 从 Phase 1-4 抽取闭环所需能力，并包含 Phase 7 的最小持久化切片：

`玩家与一名自主 NPC 交谈 -> 提出委托 -> NPC 理解并校验 -> 接受/拒绝 -> 实际执行 -> 玩家观察 -> 保存并退出 -> 重新加载 -> NPC 记得交互`

**退出条件**

- 不只生成对白，必须触发真实行为。
- 行为经过动作合法性校验。
- 交互和结果形成该 NPC 可检索的独立记忆。
- 重新加载后，记忆可影响后续交互或行为。
- 有一条可重复的人工验收脚本和对应自动测试。

### Phase 5：反思、信念、动态社会关系和 NPC 自主交互

**目标**

- 从事件和记忆中产生有来源的反思。
- 区分客观事实、观察、转述和主观信念。
- 实现关系变化与动态社会交互。
- 支持 NPC 合作、拒绝、竞争和冲突的最小表现。

**退出条件**

- 反思不覆盖原始证据，决策可追溯。
- 重复传闻不会自动升级为独立事实。
- 关系变化具有来源、时间和可观察后果。
- 至少一组 NPC 自主交互可形成持续影响。

### Phase 6：职业生产、经济交易、动态委托、事件干预

**目标**

- 完善五名初始职业的生产与资源循环。
- 实现库存、消耗、交易和财富变化。
- 实现动态委托、信息传播、合作与冲突。
- 实现观察模式环境事件投放。

**退出条件**

- 至少一条完整生产链和交易链可运行。
- 委托从提出到执行、反馈和记忆形成完整闭环。
- 玩家事件干预产生符合规则的后果。
- 经济与委托状态可保存和恢复。

### Phase 7：完整存档、可视化调试器、性能优化

**目标**

- 补全世界、NPC、认知、经济、委托和关系的完整存档与迁移。
- 完善 NPC 可视化调试器。
- 建立代表性场景性能基准并优化。
- 处理退出、损坏存档、数据库异常和版本升级。

**退出条件**

- 保存、退出、重新加载恢复全部约定状态。
- 存档 Schema 版本和迁移路径可验证。
- 调试器可定位需求、目标、行为、请求、记忆和拒绝原因。
- 性能数据来自实际 Profiler 测量，不使用虚构指标。

### Phase 8：游戏体验打磨、演示视频、项目文档与简历材料

**目标**

- 完成可演示的 MVP 体验、UI 和视觉打磨。
- 准备稳定演示流程、视频、截图与技术说明。
- 完善 README、架构图和可复现构建说明。

**退出条件**

- Windows 构建可重复启动。
- 演示脚本无阻断错误。
- 功能、测试和性能陈述与实际产物一致。
- MVP 人工验收完成，相关 Change 已按规格归档。

## 4. 下一项工作

**`phase1-village-scene-replacement`** 已于 2026-12-13 完成并归档：作者完整场景、六类功能区域、PlayerSpawn、17 个锚点、静态碰撞、安全边界、固定方向光色昼夜、Market Bonfire 与已修正的 Tavern 挂墙 Lantern 均完成。任务 `44/44` 全部勾选；完整 EditMode `98/0/26`、PlayMode `7/0`、Validator PASS、OpenSpec strict validation、最终 Game View/Scene View 与人工查看均通过。按用户指令，8.4 不生成新截图。归档位置：`openspec/changes/archive/2026-12-13-phase1-village-scene-replacement/`。

**`phase1-player-controller`** 已于 2026-12-14 完成、人工验收并归档（任务 `59/59`）。**`phase1-camera-system`** 已于 2026-12-15 完成实现、自动化回归、真实 Windows 构建、用户人工验收和归档（任务 `45/45`），归档位置：`openspec/changes/archive/2026-12-15-phase1-camera-system/`。Phase 1 至此正式结束，未提前进入 Phase 2。

`phase1-camera-system` 实现了 Resident/Observer 模式、互斥输入所有权、Player 初始化握手、观察 Pivot/边界、滚轮归一化与平滑阻尼、SphereCast 遮挡与透明恢复、LateUpdate unscaled 过渡及最小 Mode UI；`TemporaryPlayerFollowCamera` 已退役。结项自动化基线为 EditMode `166 / 140 passed / 0 failed / 26 ignored`、PlayMode `32 / 31 passed / 0 failed / 1 Explicit`、Village Validator `0 errors`、OpenSpec strict `9/9`。最新 Windows Development Build 已生成并成功启动，Player log 确认 Resident Camera 初始化。Camera 最终实现已纳入提交历史，并随 `main` 推送至 `231cee1`。

**`phase2-npc-runtime-navigation`**（Phase 2 首个 Change）截至 2026-12-20 **Apply、自动化验证与用户人工 Play Mode 验收均完成**（Task 9.6 与剩余 `1.5 / 4.5 / 5.6 / 5.8 / 7.5 / 8.4` 均已补齐，**59/59 tasks**；正式 Specs 已同步，归档位置：`openspec/changes/archive/2026-12-20-phase2-npc-runtime-navigation/`，已 push 至 `origin/main` `231cee1`）。本轮仅实现 NPC 实体、地点注册、室外导航与模拟时间接入，不包含 Needs、Utility AI、Behavior Tree、LLM、对话、回家/睡眠/抽象室内状态、经济、记忆或持久化。已落地的结果：首名 NPC `npc.farmer.mira`（米拉 / Farmer / 初始锚点 `anchor.farm.field_work`）；原 17 锚点保留 + `FarmFieldWork`、`WoodlandEdgeWork` 共 19 个 Transform-only 室外锚点（`SmithyAnvilWork` 局部修正约 0.784 m 成为合法站立点）；新增纯 C# `Hearthvale.Agents`；`NavMesh.CalculatePath + CharacterController` 逐角点/子步导航、承载面与台阶校验、玩家阻挡有界失败；`NpcSimulationCoordinator` 按 `(session, SimulationFrameIndex)` 消费权威模拟时间（0.05 s 子步、2.1 m/s、5.0 模拟秒/帧 fail-fast，Pause/1x/2x/4x/10x）；`com.unity.ai.navigation` 1.1.7 本地生成 NavMesh（Git ignored，Editor 烘焙命令 + Validator + 构建前检查 + 重建文档）；最小 Debug UI 与 11 张 PlayMode 证据截图 + 1 张 Windows 构建启动截图（`docs/evidence/phase2-npc-runtime-navigation/`）。自动验收：EditMode `185 total / 159 passed / 0 failed / 26 ignored`、PlayMode `45 total / 44 passed / 0 failed / 1 Explicit skipped`、Validator `errors=0; anchors=19; bridges=2`（19 锚点 Complete；`bridge`/`bridge2` 各自 W→E/E→W Complete 且通过本桥）、OpenSpec strict `10 passed / 0 failed`、Windows Development Build 构建并实际启动成功。2026-12-20 Apply 收尾补齐依赖诊断、安装器幂等、删除重建、负向矩阵、10x 长帧数值口径与 VillageArtValidator 装配检查：最终 EditMode `210 total / 184 passed / 0 failed / 26 ignored`、PlayMode `62 total / 61 passed / 0 failed / 1 Explicit skipped`、正式 Navigation Validator `errors=0; anchors=19; bridges=2`、VillageArt Validator `errors=0`，证据见 `docs/evidence/phase2-npc-runtime-navigation/REMAINING_TASKS_VERIFICATION.md`。正式 Specs 已同步并完成 Archive；`231cee1` 为验收后的调试面板稳定帧字符串缓存微调，由新增 PlayMode 测试覆盖，已 push 至 `origin/main`。
**`phase2-observer-camera-collision-fix`**（2026-12-20，用户人工 Play Mode 复验通过，正式 Specs 已同步，归档位置：`openspec/changes/archive/2026-12-20-phase2-observer-camera-collision-fix/`，已随 `main` push 至 `231cee1`）：观察模式保留不进入地面/建筑的安全约束，新增切向滑墙与配置上限内临时自动抬升（`observerCollisionLiftMaxHeight=24m`、`observerCollisionLiftSmoothTime=0.14s`），抬升不写回用户观察位姿，障碍解除/退出模式后回落清零；Resident 碰撞与模式过渡契约不变。实测 EditMode `193 total / 167 passed / 0 failed / 26 ignored`、PlayMode `59 total / 58 passed / 0 failed / 1 Explicit skipped`、OpenSpec strict `11 passed / 0 failed`、Windows Development Build 成功及 40 帧证据采集。正式 Specs 已同步、Change 已 Archive，并随 `main` push 至 `231cee1`。

**`phase2-npc-daily-routine`**（2026-12-21，用户人工 Game View 验收通过，正式 Specs 已同步，归档位置：`openspec/changes/archive/2026-12-21-phase2-npc-daily-routine/`）：米拉获得确定性日常作息。08:00–17:00 意图为停留在 `anchor.farm.field_work`；17:00–次日 08:00 意图为前往并停留在 `anchor.farm.house_entrance`；次日 08:00 自动返回工作点。日程决策位于 `Hearthvale.Agents` 纯 C# 层，`NpcRoutineDriver` 位于 `Village/Npcs/FarmerMira` 并由 `GameHourChanged` 驱动，不创建第二时钟；只在意图变化时调用现有导航命令，上下文恢复后最多补发一次，路径/阻挡失败等待下一个意图边界。ROUTINE 调试行显示当前时段、意图、目标与失败原因。最终自动化验收：EditMode `216 total / 190 passed / 0 failed / 26 ignored`、PlayMode `69 total / 68 passed / 0 failed / 1 Explicit skipped`、OpenSpec strict `11 passed / 0 failed`、最终代码 Windows Development Build `147034821 bytes` 构建并启动 smoke 成功。人工验收无截图/视频，记录为老大 2026-12-21 的 Game View 观察。本 Change 不包含 Needs、Utility AI、Behavior Tree、LLM、对话、存档、进屋隐藏/抽象室内、酒馆活动或其余四名 NPC。
**`phase2-npc-needs-utility`**（2026-12-25，老大人工 Game View 验收通过，正式 Specs 已同步，归档位置：`openspec/changes/archive/2026-12-25-phase2-npc-needs-utility/`）：米拉获得疲劳/社交双需求、Utility 活动选择（Work/TavernSocial/HomeRest/LeaveRest）、内存 `AnchorOccupancy` 座位占用与满座回退、`approachAnchorId` 两腿导航（TavernSocial 先到 `anchor.tavern.entrance` 再到空闲座位）、NEEDS/ACTIVITY 调试行（含 VIA 显示）。默认权重 `Utility = base + fatigue·w_f + social·w_s`，HomeRest `25/15/0`（fatigue 15 以上在家休息优于酒馆）；LeaveRest 阈值 `80/40/4h`；固定 tie-break 顺序 Work→TavernSocial→HomeRest→LeaveRest；Needs 仅 2 项且不持久化。导航鲁棒性有界修订（D11/D12）：停滞判定改为 1.0 模拟秒窗口累计 `effectiveProgress / requestedDistance`（ratio < 0.1 才 Stuck，转向/零请求帧不计入），段预检改为从 NPC 实际位置在当前路径段上的投影起算（保持 0.20 m 采样 / 2.0 m SamplePosition / 0.15 m 容差 / `TryEvaluateStanding` 不变）。最终自动化验收：EditMode `230 / 204 passed / 0 failed / 26 skipped`（19.63 s）、PlayMode `73 / 72 passed / 0 failed / 1 skipped`（534.75 s）、OpenSpec strict `13 passed / 0 failed`、Windows Development Build + smoke 通过（`2022.3.62f3c1` + Direct3D 11.0）。人工验收：老大 2026-12-25 Game View 观察 08:00 Work、17:00 TavernSocial 经 `anchor.tavern.entrance` 到 `seating_01`、22:00 HomeRest、次日 08:00 回 Work、暂停冻结全部符合预期（无人工截图，验收为人工 Game View 观察）。本 Change 不引入 LLM、Behavior Tree、对话、委托、经济、存档或其余四名 NPC。
**`phase2-village-npc-roster`**（2026-12-26，老大人工 Game View 验收通过，正式 Specs 已同步，归档位置：`openspec/changes/archive/2026-12-26-phase2-village-npc-roster/`）：一次性接入五名 NPC——米拉为唯一模拟 agent（`npc.farmer.mira`，Needs/Utility/日程/移动真实），布兰（铁匠/`Viking_Male`）、塞拉（商人/`OldClassy_Female`）、欧文（酒馆老板/`Chef_Male`）、托马斯（樵夫/`Casual2_Male`）为轻量静态居民 `NpcStaticResident`（仅 Visual+Animator 循环 Idle，无 CC/Motor/NavRuntime/Routine，不接 Needs/Utility/日程/移动，位置不随时间变化）；锚点 19→21（新增 `anchor.tavern.keeper_post`、`anchor.tavern.keeper_door`，Navigation Validator `errors=0; anchors=21; bridges=2`，未重烘焙 NavMesh）；玩家可见中文 `NpcRosterView`（UGUI+TMP，默认可见、"村民"切换，五条目头像/中文名/职业 + 详情身份/位置状态/统一 NEEDS`FATIGUE-SOCIAL`/ACTIVITY，四名静态居民显示 `10.00/60.00`+STATIC、米拉真实值，禁用对话按钮与空历史"暂无对话记录"）；Noto Sans SC Regular（OFL 1.1）动态 SDF 字体 + 5 张 512×512 Editor 渲染头像；旧 `NpcNavigationPanel` 以 CanvasGroup 隐藏（保持激活）。最终自动化：全量 EditMode `237 / 211 passed / 0 failed / 26 skipped`、全量 PlayMode `79 / 78 passed / 0 failed / 1 skipped`、OpenSpec strict `13 passed / 0 failed`、Windows Development Build 成功并启动 smoke 通过。人工验收：老大 2026-12-26 Game View 观察通过（无人工截图，验收为人工 Game View 观察）。本 Change 不引入 LLM、真实对话/行为、四名新 NPC 的行为、存档、设置页、经济/委托、新活动或 NavMesh 重烘焙。
   - **2026-12-26 范围修订（D11，观察模式一次性对焦）**：在观察模式（StableObserver）点击 NPC 头像/条目，把观察相机一次性对焦到该 NPC（Pivot=NPC 位置+居民目标高度，复用现有 Resident yaw/pitch/distance 参数，不新造参数）；只对焦一次不跟随、Resident 点击只展开不改相机、过渡期间忽略、退出再进入恢复最后聚焦位姿；聚焦位姿复用现有观察安全求解，无安全解保持最后安全位姿并小字显示原因；纯数学位姿计算在 `ObserverCameraMath.TryCreateFocusPose`，经 `CameraSystemController.TryRequestObserverFocus` 显式命令接线（相机系统不反向依赖 NPC）。老大 2026-12-26 人工 Game View 复验通过（一次性对焦、视角同 Resident、不跟随、不穿模、Resident 不切、退出再进恢复；无人工截图）；CLI 最终全量 EditMode 240/214/0/26、PlayMode 84/83/0/1。
**`phase2-npc-roster-behavior`**（2026-12-28，老大人工 Game View 验收通过，正式 Specs 已同步，归档位置：`openspec/changes/archive/2026-12-28-phase2-npc-roster-behavior/`）：把布兰（铁匠）、塞拉（商人）、欧文（酒馆老板）、托马斯（樵夫）升级为完整可行动 agent，正式 Village 恰有 5 名完整 agent（米拉第 0 位，顺序米拉/布兰/塞拉/欧文/托马斯），每人独立 `NpcRoutineConfigAsset`；`NpcStaticResident` 及引用删除；5 个家锚点互不重复（`farm.house_entrance`/`residence.east_a`/`east_b`/`east_c`/`tavern.keeper_door`）；欧文 Work `16:00–02:30`/`keeper_post`、HomeRest `02:30–16:00`/`keeper_door`、`TavernSocial.enabled=false`；酒馆两座先到先得（实际抵达时抢占，不预占），`tavern.entrance` 为共享大厅不登记 owner，可多人聚集，目标在座位被占/释放/路线失败时实时更新，无队列/预约；正式 Routine 命令支持共享到达圈（2.50 m）与每命令最多 3 次有界 NPC 绕行（仅绕其他活跃 `NpcRuntimeAgent`，不绕过 Player/建筑/水域，不关 Collider、不传送、不改锚点/NavMesh）；1m 净空统一（Entrance/InteractionPoint 不要求 2m，WorkPoint 保留），建筑采用人工复核 BoxCollider 代理；4 名新 NPC 各自 Idle/Walk/Run Locomotion Blend Tree；`NpcRosterView` 5 条目统一真实 NEEDS/ACTIVITY，保留头像/中文/对话占位/空历史/观察对焦，旧面板隐藏。最终自动化：EditMode `251 total / 225 passed / 0 failed / 26 skipped`（`editmode-results-final.xml`，SHA `22a15bbc…`）、PlayMode `87 total / 86 passed / 0 failed / 1 skipped`（`playmode-results-final.xml`，SHA `26bd7354…`）、Navigation Validator `errors=0; anchors=21; bridges=2`、Art Validator PASS/0、Windows Development Build + smoke 通过、OpenSpec strict 全绿。人工验收：老大 2026-12-28 Game View 通过（5 人真实日常、酒馆先到先得/共享大厅/有界绕行、布兰与欧文班次、面板、观察对焦；无人工截图，验收为人工 Game View 观察）；锚点手工挪动后请老大快速目视确认。本 Change 不引入 LLM/对话/好感度/存档/经济/委托/新活动类型/新锚点/NavMesh 重烘焙/玩家 HUD 重做。

**`phase3-llm-provider-dialogue`**（2026-12-28，老大人工 Game View 验收通过，正式 Specs 已同步，归档位置：`openspec/changes/archive/2026-12-28-phase3-llm-provider-dialogue/`）：新增纯 C# `Hearthvale.LLM`（`noEngineReferences`，仅依赖 `Hearthvale.Core`），实现确定性 `MockLLMProvider` 与测试注入、默认并发 2/队列 8/5 秒总超时（含排队与修复）/最多两次调用且首终态获胜的异步调度、取消/异常/Dispose/版本与场景过期结果隔离、后台仅入完成队列且主线程每帧最多排空 4 条；实现严格平面 JSON `{text,intent}` 校验（4,096 原始上限、1–200 文本元素、单次名字前缀清理、括号/动作/控制字符拒绝、最近 3 条自身台词规范化完全重复拒绝）、非法输出最多一次修复、Provider failure/timeout/cancel 明确可见且无固定兜底、Mock 来源与意图标注；每 NPC 内存历史上限 64、UI 显示最近 3 个位置，切 NPC 不串话、连点最新优先、场景重载 Dispose 并丢弃迟到结果，不修改 Needs/Utility/日程/导航/时钟/相机。`NpcRosterView` 移除对话禁用与历史写入，`NpcDialoguePanelController.OnEnable` 独占初始空状态与按钮可交互性，`RuntimeScenePolicy` 仅批准 `Village/DebugCanvas/NpcRosterPanel` 精确路径。最终自动化：EditMode `285 total / 259 passed / 0 failed / 26 skipped`（SHA `dd7cb44a…`）、PlayMode `94 total / 93 passed / 0 failed / 1 skipped`（SHA `b9e4e341…`）、Navigation Validator `errors=0; anchors=21; bridges=2`、Art Validator PASS/0、Windows Development Build + smoke、`check-repository` PASS、OpenSpec strict 全绿。人工验收：老大 2026-12-28 Game View 通过（四按钮可点、Mock 回复含来源/意图、按 NPC 隔离、连点最新优先、不干扰 NPC、中文正常、旧面板仍隐藏；无人工截图，验收为人工 Game View 观察）；自动截图明确标注非人工验收。已知限制：无真实 API/网络、无自由输入、无记忆/RAG/好感度/委托执行/存档；5 秒超时固定、不协作取消占用并发槽、重复检测仅精确规范化。本 Change 不引入 Behavior Tree、真实 Provider、经济或持久化。

**下一步（尚无 active Change）**：窗口 19 的 `phase3-npc-persona-affinity` 已验收归档，窗口编号已纠正。窗口 20 接续最小记忆与存档/读档范围，先建立独立 Proposal、Design、Specs 与 Tasks，经人工批准后才进入 Apply；Phase 3 是否结项由负责人另行判定。

