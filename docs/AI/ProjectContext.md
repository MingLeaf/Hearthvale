# Hearthvale 项目上下文

- 最后核实：2026-12-20
- 来源：实际文件系统、Unity Editor、MCP 会话和 Git 状态

## 1. 开发环境

| 项 | 当前值 |
|---|---|
| 操作系统 | Windows / PowerShell |
| 项目根 | D:\codes\Unity\Hearthvale |
| 仓库 | https://github.com/MingLeaf/Hearthvale.git |
| 当前分支 | main |
| Codex CLI | 0.177.1 |
| Git | 2.53.0 |
| Node.js | 24.13.0 |
| 现有 Conda | E:\SoftWare\Anaconda，使用 base Python 3.13.9 |
| Python 工具包目录 | D:\codes\Unity\Hearthvale\.ai-tools\python-packages |
| Unity Editor | E:\SoftWare\Unity Hub\Editor\2022.3.62f3c1\Editor\Unity.exe |

未创建新的 Conda 环境。MCP Python 包安装在项目内 D 盘目录，并通过现有 Conda 解释器运行。

## 2. Unity 与渲染

| 项 | 当前值 |
|---|---|
| Unity | 2022.3.62f3c1，China release |
| 渲染管线 | URP 14.0.12 |
| Input System | 1.14.2 |
| 激活输入模式 | Input System only |
| Color Space | Linear |
| 当前质量等级索引 | 5 |
| 正式场景 | Assets/_Project/Scenes/Village.unity |
| 序列化 | Force Text |
| Windows Standalone 模块 | 已安装 |

## 3. Packages

主要直接依赖：

- com.unity.render-pipelines.universal 14.0.12
- com.unity.inputsystem 1.14.2
- com.unity.textmeshpro 3.0.7
- com.unity.test-framework 1.1.33（由开发特性解析）
- com.unity.testtools.codecoverage 1.2.6
- com.unity.nuget.newtonsoft-json 3.0.2（由 MCP 包传递依赖）
- com.coplaydev.unity-mcp v10.3.0（Git 固定 Tag）
- com.unity.ai.navigation 1.1.7（Unity Companion License，`phase2-npc-runtime-navigation`）

已安装 AI Navigation 1.1.7；尚未安装 SQLite 或生产 LLM SDK。本地生成的 `Assets/_Project/Navigation/`（VillageNavMesh.asset + manifest，烘焙固定启用 HeightMesh / `buildHeightMesh=true`）保持 Git ignored，重建流程见 `docs/evidence/phase2-npc-runtime-navigation/LOCAL_NAVIGATION_REBUILD.md`。

## 4. 代码结构

当前项目自有脚本集中在以下位置：

- Assets/_Project/Scripts/Core：时间与事件基础。
- Assets/_Project/Scripts/World：世界运行时与昼夜循环。
- Assets/_Project/Scripts/Agents：纯 C# NPC 身份/StableId、LocationId-AnchorId 注册表、导航状态/失败契约与模拟策略（`Hearthvale.Agents`，`noEngineReferences`，只依赖 Core）。
- Assets/_Project/Scripts/Presentation：玩家控制、Camera System（含 2026-12-20 观察模式切向滑动/临时自动抬升碰撞响应）、NPC 运行时（Npc/）、导航（Navigation/）、World Runtime Debug UI 和场景策略。
- Assets/_Project/Editor：场景、资源、NavMesh 烘焙/Validator、NPC 安装、证据捕获、构建和 AI 环境工具。
- Assets/_Project/Tests/EditMode：193 个测试用例（167 passed / 26 ignored，最后实际运行 2026-12-20）。
- Assets/_Project/Tests/PlayMode：59 个测试用例（58 passed / 1 个证据捕获测试显式跳过，最后实际运行 2026-12-20）。

`phase2-npc-runtime-navigation` Apply 已落地首名 NPC（`npc.farmer.mira`）的地点注册/室外导航/模拟时间接入与最小 Debug UI，并于 2026-12-20 获用户人工验收通过；`phase2-observer-camera-collision-fix`（2026-12-20）已修复观察相机低于屋顶撞墙卡死：保留不穿建筑，新增沿墙滑动/自动抬升与临时偏移回落，EditMode 193、PlayMode 59、真实 Farm 建筑与证据采集通过，并获用户人工复验通过。当前没有完整 Needs/Utility AI/Behavior Tree、Cognition、LLM、Economy、Quests 或 Persistence 模块。

## 5. 场景、Prefab 与 UI

- Village 是唯一启用的 Build Settings 场景，GUID 为 48d50c9e36743b5478872439d8aacf31。
- Village 根路径下包含 Lighting、Camera、WorldRuntime、DebugCanvas、EventSystem、AuthorLayout、Landmarks、Environment、Spawn、Player、Navigation（LocationRegistryScene + NavMeshSurface + VillageNavMeshLoader）、Npcs（NpcSimulationCoordinator + FarmerMira）和 DebugCanvas/NpcNavigationPanel（NpcNavigationDebugView）。
- Player 使用 CharacterController、项目自有 Gameplay Input Actions 和 Generic Avatar 动画；NPC `FarmerMira` 使用 Worker_Female Generic Avatar + 项目自有 URP Lit 材质/Idle-Walk-Run clips（7 个材质槽）+ CharacterController（NpcMotor 唯一移动写入者）。
- 运行时 UI 使用 uGUI + TextMeshPro；DebugCanvas 由 RuntimeDebugUI 与 NpcNavigationDebugView（ASCII 状态行）拥有；默认字体不含 CJK 字形。
- 项目自有 Prefab 位于 Assets/_Project/Prefabs/Player、Assets/_Project/Prefabs/Village 和 Assets/_Project/Prefabs/Npcs。
- 19 个导航锚点为 Transform-only（原 17 + FarmFieldWork + WoodlandEdgeWork；SmithyAnvilWork 局部修正约 0.784 m）。
- 第三方资源位于 Assets/ThirdParty：OccaSoftware 与 Quaternius 包。

## 6. Git 现状

- 当前分支 `main`；截至 2026-12-16 的已提交基线 HEAD 为 `20fbcecc3c734e213464c07a6675a31a5c99e86e`（feat: complete phase1 camera system）。
- 2026-12-20 Phase 2 首个阶段完成收尾：`phase2-npc-runtime-navigation`（**59/59 tasks**）与 `phase2-observer-camera-collision-fix`（**17/17 tasks**）均完成人工验收、正式 Specs 同步与 Archive，并随 `main` 推送至 `231cee1`。`npc-runtime-navigation` 为正式能力，`runtime-debug-ui` 与 `village-greybox` 已合并对应增量，`camera-system` 已合并观察模式切向滑动、临时抬升与失败关闭契约。`231cee1` 是验收后的 NPC 调试面板稳定帧字符串缓存微调，由新增 PlayMode 测试覆盖；最终批处理 PlayMode `62 total / 61 passed / 0 failed / 1 Explicit skipped`。归档位置为 `openspec/changes/archive/2026-12-20-phase2-npc-runtime-navigation/` 与 `openspec/changes/archive/2026-12-20-phase2-observer-camera-collision-fix/`。下一步仍属 Phase 2：就 Needs、Utility AI、Behavior Tree 与基础自主行为另行创建 Proposal；Needs/Utility/Behavior Tree/LLM/存档/五名 NPC 尚未实现。
- 既有关联脏文件（`docs/evidence/phase1-camera-system/occlusion-fade/formal-tree-*.png`、`docs/evidence/phase1-village-art-integration/VILLAGE_VALIDATION_REPORT.md`、`docs/evidence/phase1-village-scene-replacement/VILLAGE_VALIDATION_REPORT.md`）在 Apply 基线时已存在，本 Change 不将其视为自身改动。
- 生成物 `Assets/_Project/Navigation/`、`Builds/` 与 `.ai-tools/` 均保持 Git ignored。

## 7. 当前 AI 能力

已验证：

- Codex 官方 Unity 插件安装并可列出。
- 14 个项目 Skills 通过官方 quick_validate。
- unityMCP 10.3.0 HTTP 服务启动并通过 MCP 初始握手。
- Unity 实例 Hearthvale@9ded2a54216aa3e2 已注册。
- 可读取 Editor 状态、Village Hierarchy、Console、组件属性和测试目录。
- 可创建、查找并删除临时 GameObject。
- 可进入/退出 Play Mode，读取玩家运行时状态并保存 Game View 截图。
- 可执行 EditMode 和 PlayMode 套件。
- 可构建 Windows Development Player，并实际启动观察画面。
- 脚本语法验证可发现隔离错误并保持主工程可编译。

## 8. 当前限制

- Unity AI 官方插件仍为 0.1.10-beta，使用固定 Beta Tag。
- MCP for Unity 是第三方 MIT 项目，不是 Unity 官方产品。
- Codex 插件缓存由 Codex 应用放在 C 盘用户目录，无法在项目内完全迁移；其源码市场固定在 D 盘。
- 官方 Unity CLI 未安装，当前 Hub 3.3.3 未提供可直接使用的 unity 命令，MCP + 项目脚本已覆盖当前需求。
- GameCI 未启用；China 版 c1 Editor 镜像和许可证可用性尚未验证。
- UI 截图已做运行视觉检查，但未在多个分辨率和 DPI 做完整适配矩阵。
