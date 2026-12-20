# Proposal

## Why

Phase 1 已于 2026-12-15 结项，正式 Village、权威世界时间、玩家控制器和 Resident/Observer 摄像机均已验收并归档，但工程尚无真实 NPC、地点注册或导航执行能力，Phase 2 无法开始首个可观察的自主行为纵向切片。

现在需要一个有限且可验证的 Phase 2 起点：在正式室外村庄中接入一名农夫 NPC、稳定地点/锚点身份、AI Navigation 地形数据和统一的实体模拟调度，为后续 Needs、Utility AI、Behavior Tree 与 LLM 动作提供可信执行基础，同时不提前建设完整 AI 框架。

## What Changes

- 在正式 Village 中接入唯一一名可移动、可观察的农夫 NPC：使用稳定 `NpcId`、独立静态定义与可变运行时状态，并具备初始化、注册、重复 ID 拒绝、注销和场景重载清理流程。
- 从 Quaternius CC0 角色资源中选择能够与玩家 `Worker_Male` 明确区分的角色候选；在 Apply 中实测模型、骨架、Avatar、动画、材质、缩放、脚底偏移和朝向，不修改第三方源文件，也不假设不同 Generic 骨架可直接 retarget。
- 采用项目自有 `CharacterController` 作为 NPC 位移唯一写入者，`NavMesh.CalculatePath` / `NavMeshPath` 提供路径；逐角点跟随且单子步不越过当前角点，使用有限 `SamplePosition`、水平/高度/真实承载面区分、`NavMesh.Raycast` 和 Move 后实际位移/位置校验；异常即停止并最多一次有界重算或明确失败，不吸附/传送。不依赖 Gameplay Input、玩家相机方向或摄像机可见性，不使用 Native `NavMeshAgent` 自动更新与项目时间并行写 Transform。
- 新增最小 Location Registry：分离业务 `LocationId` 与实际室外导航目标 `AnchorId`，覆盖 Market、Farm、Smithy、Tavern、Residences、Woodland，并区分 Entrance、WorkPoint、InteractionPoint。
- 审计现有 17 个 Transform 锚点的坐标、朝向、用途、室外属性和可通行条件，全部保留稳定身份；针对当前没有 Woodland 锚点、Farm 没有独立室外工作点两处缺口，提案新增两个仅含普通 `Transform` 的室外校正锚点 `FarmFieldWork` 与 `WoodlandEdgeWork`，不新增建筑内部、门系统、模型或其他美术。
- 使用 Unity 官方 `com.unity.ai.navigation` `1.1.7`（依赖已有 `com.unity.modules.ai` `1.0.0`），以 `NavMeshSurface` 与项目自有碰撞代理生成受控室外 NavMesh，建立合法室外区域、建筑/水域/悬崖/地图边界排除、**两桥各自真实双向连通**和烘焙可复现验证；统一 Agent Type 0 与 Walkable Area Mask。生成 NavMeshData **仅本地生成，不提交 Git**，保留可重复 Editor 烘焙、来源/配置指纹、本地重建文档、场景无 Missing Reference 恢复策略及构建前缺失/过期检查。
- NavMesh 只覆盖合法室外活动区域；建筑保持现有碰撞与不可进入状态，不启用作者 1173 个禁用 Collider，不添加穿越建筑或跨河的不合理 Link。农场工作、铁匠作业、集市活动与酒馆休闲全部使用现有室外场地/已有设施站位。
- 建立最小导航命令与结果契约：覆盖 `Idle`、`PathPending`、`Moving`、`Arrived`、`Failed`、`Cancelled`，包含目标校验、完整/部分/无效路径区分、目标替换、取消、有界重试、卡住检测、到达位置与朝向，以及场景卸载清理。
- 复用唯一 `WorldRuntimeSession`：由单一 `NpcSimulationCoordinator` 在 `WorldBootstrap` 之后按 `(session, SimulationFrameIndex)` 每实体每帧最多消费一次 `LastSimulationDeltaSeconds`；0.05 模拟秒子步、2.1 m/s walk、5.0 模拟秒/帧上限，超限在第一导航子步前 fail-fast，不积压/补偿/传送；Pause 是合法零 delta，非法/非有限时间安全失败；组件禁用再启用与 session 失效/重建均重新绑定。停止移动时 Speed=0 正常 Idle，世界 Pause 才冻结 Animator 姿态，恢复不补播；不创建独立时钟、不改全局 `Time.timeScale`、不重复乘日历压缩率。
- 在现有 `Village/DebugCanvas` 的 Runtime Debug UI 内增加最小 NPC 导航开发调试区：显示 NPC ID、职业、当前位置、目标地点、导航状态和失败原因；提供有效锚点目标选择、取消移动、倍率验证与测试路线触发。所有测试路线明确标记为开发调试，不代表自主目标决策。
- 精确扩展 `RuntimeScenePolicy`、Village Validator、asmdef 依赖和 EditMode/PlayMode 测试；保留正式 Village 路径、GUID、Build Settings、唯一 WorldBootstrap、Player、Camera、EventSystem 和既有运行边界。

未来抽象室内状态仅作为后续 Change 的接口预留，不在本轮实现：住宅入口必须保持室外可达；未来回家/睡眠只能由后续 Change 在 NPC 真实抵达该入口后采用抽象状态隐藏表现并停止导航/实体碰撞，同时保留身份、运行时状态与模拟生命周期，并从安全入口位置恢复。本轮不加入任何隐藏、碰撞关闭、室内或睡眠逻辑。

明确不做：

- 不实现抽象室内状态、回家、睡眠、每日计划、Needs、Utility AI、Behavior Tree、LLM Provider、自然语言对话、委托、经济、认知、记忆、SQLite 或持久化。
- 不创建建筑内部、室内场景、门系统、场景传送、新建筑或大型美术资源；不把“PlayerSpawn”当作 NPC 出生点或默认导航目标。
- 不实现五名正式 NPC，不建设通用 ECS/任务调度框架、完整 NPC 状态面板、对话 UI、关系可视化或通用 ActionProposal。
- 不修改第三方源码、正式 Specs 或历史归档；不提前实现 Needs、Utility AI、Behavior Tree、LLM、回家、睡眠、抽象室内、对话、经济、记忆或持久化；不执行 Archive、Git add/commit/push。

## Capabilities

### New Capabilities

- `npc-runtime-navigation`: 定义首个农夫 NPC 的稳定身份与生命周期、室外 Location/Anchor 注册、NavMesh 生成与校验、模拟时间驱动的室外导航执行、碰撞/取消/重试语义，以及最小开发调试验收行为。

### Modified Capabilities

- `village-greybox`: 将“正式场景不含 NPCs、NavMesh 或其他后续玩法系统”的既有禁令演进为仅允许本 Change 批准的一名 NPC、Location Registry、室外 NavMesh 与模拟调度；保留建筑碰撞、无室内进入、既有 17 锚点语义，并加入两个经批准、仅含普通 Transform 的室外导航校正锚点。
- `runtime-debug-ui`: 在保留权威时间、倍率、昼夜预览和摄像机模式 UI 的前提下，允许并规定最小 NPC Navigation 开发调试区及其实际 UGUI 交互与生命周期。

## Impact

- 当前 Git 基线：`main`，HEAD `20fbcecc3c734e213464c07a6675a31a5c99e86e`（`feat: complete phase1 camera system`），本地领先远端 5 个提交；本 Change 已获用户 2026-12-15 的 Apply 批准，Phase 1 已归档关闭。
- 当前工作树已有且不属于本 Change 的用户改动：`docs/evidence/phase1-village-art-integration/VILLAGE_VALIDATION_REPORT.md`。Apply 保留其独立状态，不触碰、不混入。
- 新增依赖：`com.unity.ai.navigation` `1.1.7`（Unity Companion License；Unity 2022.3 兼容；仅依赖已存在的 `com.unity.modules.ai` `1.0.0`）。Apply 修改 `Packages/manifest.json` 与 `Packages/packages-lock.json` 并在本地安装验证。
- 新增程序集：仅增加有真实代码的 `Hearthvale.Agents` 纯 C# 领域程序集（不引用 Unity），承载稳定 ID、地点/锚点定义与注册、NPC/导航状态契约；Unity 适配、CharacterController 与动画仍位于 `Hearthvale.Presentation`。依赖方向为 `Presentation -> World -> Core` 与 `Presentation -> Agents -> Core`，不反向引用。
- 场景与资源：Apply 预计修改正式 `Village.unity`（新增唯一 NPC、Location Registry、NavMeshSurface 与两个室外 Transform 锚点、调试 UI 引用），并最小修改 `ProjectSettings/NavMeshAreas.asset` 使 Agent Type 0 与 NPC 步态/体型一致；新增 `Assets/_Project/Prefabs/Npcs/`、`Assets/_Project/Configs/Npcs/`、`Assets/_Project/Materials/Npc/`、`Assets/_Project/Animations/Npc/` 与对应 `.meta`；导入 Quaternius CC0 `Worker_Female.fbx` 作为候选并建立项目自有 URP Lit 材质与动画资源。所有场景/Prefab/资产变更须走 Unity Editor 并保留 GUID。
- 无存档格式变化、无网络或数据库操作、无主线程阻塞风险。NavMesh 数据只从项目自有简化碰撞代理生成，不引用 `AuthorLayout` 或第三方 FBX 渲染网格；生成的 NavMeshData 仅存于本地忽略的 `Assets/_Project/Navigation/Generated/`，不提交 Git；场景通过稳定 Resources 路径 Loader 绑定并在构建前检查缺失/过期。
- 回滚：移除 AI Navigation 包并恢复 manifest/lock；移除 NPC、Registry、NavMeshSurface、两个校正锚点、Debug NPC 区、相关脚本/配置/Prefab/资源与 `.meta`；恢复 RuntimeScenePolicy、Validator 与测试到 Phase 1 基线。回滚不得改动第三方源资源或正式 Specs。







