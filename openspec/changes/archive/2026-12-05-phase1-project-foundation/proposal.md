# Proposal

## Why

当前工程仍是 Unity 默认的内置渲染管线与旧输入模式，只有默认 `SampleScene`，尚不足以作为后续 Phase 1 功能的稳定开发基线。现在需要一次有限范围的工程奠基 Change，把渲染、输入、目录、灰盒场景和验证方式统一到可运行且可回滚的状态，避免后续时间、玩家和 NPC 功能在错误工程基线上叠加。

本提案仅定义规划；依赖安装、工程配置、场景创建和代码修改均须在人工批准后进入 Apply 阶段执行。

## What Changes

- 保持 Unity `2022.3.62f3c1` 和现有工程，不升级引擎、不重建工程。
- 提案锁定并验证以下直接依赖：
  - Universal Render Pipeline `14.0.12`；
  - Input System `1.14.2`。
- 保留 UGUI `1.0.0`、TextMeshPro `3.0.7` 和现有 Test Framework `1.1.33`；不为后续阶段安装 AI Navigation、SQLite、Newtonsoft.Json 等依赖。
- 按 D-015 的流程，在本次功能 Change 中审议并锁定 URP 与 Input System 版本；版本最终以本提案人工批准且 Apply 验证通过为准，不修改 Phase 0 已确定的引擎、平台和分层架构决策。
- Apply 顺序固定为：建立可恢复基线 -> 安装并验证 URP -> 建立 Village 与材质 -> 安装 Input System 并切换后端 -> 完成测试与人工验收；每一步失败都在进入下一步前停止和记录。
- 本提案拟在人工批准且 Apply 验收通过后，于 docs/DECISIONS.md 记录 URP/Input System 版本与工程基线决定，并解决当前待决问题中的第 2、3 项；不会改动引擎、平台、纯 C# 分层或其他既定的项目需求。
- **BREAKING**：将渲染基线从 Built-in Render Pipeline 迁移到 URP，并配置 URP Pipeline Asset、Universal Renderer Asset、Graphics 与 Quality 引用。当前没有依赖内置管线的自研业务代码，但仍按迁移处理现有材质和默认场景。
- **BREAKING**：将活动输入处理切换为 Input System。当前没有依赖旧输入 API 的业务代码；切换后后续输入代码必须使用新输入方案。
- 建立 `Assets/_Project/` 下当前实际需要的目录，包括场景、渲染设置、材质和测试所需资源，不创建无用途的空目录、空类或框架。
- 新建 `Assets/_Project/Scenes/Village.unity` 灰盒村庄场景，包含地面与道路、中央集市、农场、铁匠铺、酒馆、住宅、林地、玩家出生点、基础灯光和临时斜俯视摄像机。
- 场景使用简单 URP 材质区分区域，保留建筑间隙和主通路以满足后续移动与寻路需求；不导入外部美术资产。
- 将 `Village` 配置为主要开发与验证场景，同时避免无必要地删除现有 `SampleScene`。
- 增加有限的自动化与人工验收：工程打开与包解析、无编译错误、URP 生效、Input System 启用、非粉色材质、场景进出 Play Mode、引用与 `.meta` 完整、Git 不包含缓存文件。
- 不实现游戏时钟、昼夜循环、EventBus、玩家移动、摄像机控制器、NPC、Utility AI、行为树、NavMesh、LLM、RAG、SQLite、经济、委托、社交或存档系统。
- 将项目根目录的本地 download/ 作为第三方美术资源暂存区加入 .gitignore；本 Change 只添加忽略规则和检查跟踪状态，不解压、不导入、不删除或改动其中资源，后续通过独立美术集成 Change 处理。

依赖兼容性依据与回滚考虑：

- URP `14.0.12` 与当前编辑器内置包清单一致，包清单声明 Unity `2022.3`，优先使用编辑器自带版本以减少额外版本漂移。
- Input System `1.14.2` 属于当前编辑器包元数据推荐的 `1.14.x` 线；该线官方包声明的最低 Unity 版本低于本项目基线。精确项目内兼容性仍需在 Apply 中通过包解析、编译和运行验证确认。
- URP 与 Input System 均为 Unity Technologies 官方包，随包使用 Unity Companion License；其传递依赖由 Unity Package Manager 解析，本 Change 不引入需要人工管理的独立第三方 SDK。
- 若 URP 迁移失败，应恢复 `Packages/`、相关 `ProjectSettings/`、URP 设置资产、Village 场景与材质到变更前状态。
- 若 Input System 切换失败，应先恢复 Player Settings 的旧输入处理模式，再移除包依赖，避免工程处在无法编译或无法输入的状态。
- 回滚只使用已确认的变更文件清单和可恢复的 Git 基线，不使用强制覆盖未知改动。

## Capabilities

### New Capabilities

- `unity-project-foundation`: 规定 Unity 版本、依赖、URP、Input System、目录、资源引用、版本控制与工程验证行为。
- `village-greybox`: 规定 Village 灰盒场景的空间组成、视觉区分、玩家出生点、灯光、摄像机及基础可进入性。

### Modified Capabilities

无。当前 `openspec/specs/` 尚无正式能力规格。

## Impact

- 依赖：`Packages/manifest.json`、`Packages/packages-lock.json`。
- 工程配置：Graphics、Quality、Player、Editor、Build Settings 等必要设置。
- 资源：新增 `Assets/_Project/` 下的 URP 设置、Village 场景、材质及 `.meta` 文件；现有 `SampleScene` 原则上保留。
- 测试：增加少量 EditMode/PlayMode 工程与场景集成验证，不引入与范围无关的测试。
- 架构：不新增业务模块、Assembly Definition 或权威世界实现；仅建立后续 Change 可复用的 Unity 工程基础。
- Git：纳入依赖锁定、工程设置、场景、材质与必要 `.meta`；继续忽略 `Library/`、`Temp/`、`Logs/`、`UserSettings/` 等缓存。
- Git 忽略规则：在 .gitignore 增加根目录 /download/，并验证其中现有压缩包未被 Git 跟踪。