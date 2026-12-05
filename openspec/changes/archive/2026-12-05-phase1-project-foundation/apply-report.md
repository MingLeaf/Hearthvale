# Phase 1 Project Foundation Apply Report

- Change：`phase1-project-foundation`
- 报告日期：2026-12-05
- Unity：`2022.3.62f3c1`
- Apply 状态：实现、自动验证与人工验收完成
- Git 基线：`abb6e0a chore: merge remote initial commit`
- 本文更新时：Archive 已完成；commit 尚未执行；未 push

## 1. 实施摘要

本 Change 在保留现有 Unity 工程和引擎版本的前提下，完成了以下工程基础：

- 将渲染管线从 Built-in Render Pipeline 迁移到单 Forward Universal Renderer 的 URP。
- 将活动输入后端切换为 Input System only。
- 建立 `Assets/_Project/` 下当前实际需要的场景、渲染设置、灰盒材质和测试目录。
- 创建 `Village.unity` 80 x 80 米灰盒村庄并设为 Build Settings 唯一场景。
- 保留 `SampleScene` 资产但不加入 Build Settings。
- 将根目录 `download/` 加入本地忽略区；未解压、导入、修改或跟踪四套美术资源。
- 增加有限且有针对性的 EditMode/PlayMode 验证，并完成工程重开与人工视觉验收。

未实现玩家控制、双模式摄像机、游戏时钟、EventBus、NPC、Utility AI、行为树、NavMesh、LLM、RAG、SQLite、经济、委托、社交或存档系统。

## 2. 依赖与兼容性

| 包 | 解析版本 | 处理结果 |
|---|---:|---|
| Universal Render Pipeline | `14.0.12` | 已安装、解析并与 2022.3 编辑器内置版本线一致 |
| Input System | `1.14.2` | 已安装、解析并切换为唯一输入后端 |
| UGUI | `1.0.0` | 保留 |
| TextMeshPro | `3.0.7` | 保留 |
| Test Framework | `1.1.33` | 保留并实际运行 |
| AI Navigation | 未安装 | 按范围限制保持 absent |
| Newtonsoft.Json | 未安装 | 按范围限制保持 absent |
| SQLite | 未安装 | 按范围限制保持 absent |

`Packages/packages-lock.json` 与实际解析版本一致；URP 与 Input System 导入/编译日志中未发现 `error CS`、脚本编译失败、包解析失败或版本冲突。未发生任何包版本自动替换。

## 3. 工程配置

- `ProjectSettings/ProjectVersion.txt` 仍为 `2022.3.62f3c1`，未升级或重建工程。
- URP 资产：`Assets/_Project/Settings/Rendering/Hearthvale-URP.asset`。
- Renderer 资产：`Assets/_Project/Settings/Rendering/Hearthvale-URP-Renderer.asset`。
- Renderer 使用标准 Universal Renderer 的 Forward 模式，无自定义 Renderer Feature。
- Graphics Settings 使用同一 URP Asset；全部 6 个 Quality Level 均引用同一 URP Asset。
- Active Input Handling 为 Input System only，`ProjectSettings/ProjectSettings.asset` 记录 `activeInputHandler: 1`。
- Editor 使用 Force Text；资源使用 Visible Meta Files。
- `Village.unity` 为 Build Settings 索引 `0`；`SampleScene` 资产保留但不在 Build Settings 中。
- Village GUID：`48d50c9e36743b5478872439d8aacf31`。

## 4. 灰盒村庄设计

Village 位于 `Assets/_Project/Scenes/Village.unity`，使用 80 x 80 米地面和 Unity 基础几何体：

- 两条主路、连接支路、中央集市广场及农场区域。
- 铁匠铺、酒馆、住宅群、农场围栏/地块和外围林地。
- 主路净宽不小于 4 米，支路净宽不小于 3 米；主要建筑边界净距不小于 2 米。
- 建筑和大型障碍不侵入道路走廊，林地树干与道路、建筑保持通行净距。
- `PlayerSpawn` 位于南侧主路开放地面，可作为后续玩家控制器的实例化锚点。
- 基础方向光使用软阴影；静态 `VillageCamera` 标记为 `MainCamera`，提供可用的斜俯视构图。
- 8 个 URP Lit 灰盒材质分别用于地面、道路、集市、农场、建筑、木材、屋顶和林地。
- 场景层级按区域、视觉模型、碰撞体和出生点清晰组织，便于后续正式美术替换。

## 5. 自动验证

### 5.1 同一 Unity 会话测试

执行命令形态：

```powershell
E:\SoftWare\Unity Hub\Editor\2022.3.62f3c1\Editor\Unity.exe `
  -batchmode -nographics -projectPath D:\codes\Unity\Hearthvale `
  -executeMethod Hearthvale.Editor.Phase1.Phase1TestSessionOrchestrator.Run `
  -logFile D:\codes\Unity\Hearthvale\Logs\phase1-single-session.log
```

结果：

- 同一 Unity 会话 PID：`39336`。
- EditMode：`18/18` 通过，失败 `0`，跳过 `0`，耗时 `0.1279169` 秒。
- PlayMode：`1/1` 通过，失败 `0`，跳过 `0`，耗时 `0.0409689` 秒。
- 会话退出码：`0`。
- PlayMode 测试 `VillageLoadsRendersAndUnloadsCleanly` 验证 Village additive 加载、必需根节点/区域/材质/灯光/摄像机/出生点、渲染器材质以及卸载。

证据：

- `Logs/phase1-single-session-editmode.xml`
- `Logs/phase1-single-session-playmode.xml`
- `Logs/phase1-single-session-evidence.txt`
- `Logs/phase1-single-session.log`

### 5.2 工程重开验证

执行命令形态：

```powershell
E:\SoftWare\Unity Hub\Editor\2022.3.62f3c1\Editor\Unity.exe `
  -batchmode -quit -nographics -projectPath D:\codes\Unity\Hearthvale `
  -executeMethod Hearthvale.Editor.Phase1.Phase1ProjectReopenVerifier.Verify `
  -logFile D:\codes\Unity\Hearthvale\Logs\phase1-project-reopen.log
```

结果：

- 新进程 PID：`64432`；编辑器退出码 `0`。
- Village 成功打开，根对象数 `1`。
- URP Pipeline GUID `2ef2eb1061a7f364aabb990a9698e5e8` 与 Renderer GUID `79a6f09fa64a028468ff14463032a40c` 引用有效。
- 157 个 Renderer 均引用有效 URP 材质/Shader。
- 缺失脚本检查通过。
- 11 个场景依赖全部可解析。
- 未发现本 Change 引入的缺失脚本、缺失材质或损坏 GUID 错误。

### 5.3 规格与实现一致性

执行 29 项自动一致性检查：

- `PASS_COUNT=29`
- `FAIL_COUNT=0`

覆盖引擎版本、依赖版本、URP/Quality、Input System only、Force Text、Visible Meta Files、Village Build Settings、`.meta`、无空目录、无范围外玩法代码、测试、工程重开、人工验收、`download/` 隔离和文档同步。

证据：`Logs/phase1-spec-consistency.txt`

### 5.4 资源与版本控制证据

- `.meta`：8 个目录、46 个文件，问题数 `0`。
- `download/`：4 个压缩包，4 个均被忽略，Git 跟踪数 `0`。
- 修改前暂存区文件数 `0`。
- Unity 生成缓存、日志、用户状态和下载区均未纳入版本控制。
- `git ls-files -- download "download/**"` 无输出。

证据：

- `Logs/phase1-meta-evidence.txt`
- `Logs/phase1-git-evidence.txt`

## 6. 人工验收

人工验收结果：`PASS`。

用户确认：

- Unity 工程能够正常打开。
- Village 场景正常加载。
- 灰盒场景布局、材质、光照、摄像机和 Play Mode 均符合本阶段验收要求。
- 当前模型简陋属于灰盒阶段的预期表现，不作为缺陷处理。

证据：`Logs/phase1-manual-acceptance-evidence.txt`

## 7. 文档同步

- `docs/DECISIONS.md` 增加 D-019，锁定 URP `14.0.12`、Input System `1.14.2`、单 Forward Universal Renderer 与 Input System only。
- 清理 URP/Input System 的过时待决描述，保留后续阶段的待决项。
- `docs/TDD.md` 同步当前技术基线、工程事实、Unity 集成和依赖策略；未重定义或提前实现后续玩法范围。

## 8. 已知限制与风险

- Unity 与人工视觉判断无法完全由 nographics 批处理替代；本轮已由用户在 Editor 中完成人工 PASS。
- `git diff --check` 可能报告 `Packages/manifest.json` 结尾空行及 Unity 自动序列化 YAML 的尾随空白；这是格式警告，不应通过手工重写 Unity 配置来掩盖。
- `AGENTS.md` 与 `openspec/config.yaml` 仍含“当前 Phase 0”的阶段描述；本轮用户明确授权 Phase 1 Change，且该明确指令优先级更高，因此未在实现范围外修改这些治理文件。
- 四套第三方美术资源仍保持原样；本 Change 未解压、导入、移动、删除或跟踪任何资源。
- 未执行 push；远端同步不是本 Change 的授权范围。

## 9. 下一阶段

归档并提交本 Change 后，下一阶段可单独规划 `phase1-village-art-integration`，处理四套资源的解压、导入、许可记录、材质/模型适配和 Village 正式美术替换。本报告不创建也不实施该 Change。

## 10. 归档结果

- 归档路径：`openspec/changes/archive/2026-12-05-phase1-project-foundation/`
- 活动 Change 数：`0`
- 正式规格：`openspec/specs/unity-project-foundation/spec.md`、`openspec/specs/village-greybox/spec.md`
- 正式规格要求：`10 + 8` 个 Requirements，`12 + 8` 个 Scenarios；与 delta 逐项一致。
- `openspec validate --specs --strict`：`2/2` valid，`0` failed。
- `openspec validate --archived`：`1/1` valid，`0` failed。
- 归档任务状态：`23/23` complete，`0` open。
## 11. 精确变更文件

以下列表在归档后、提交前从 `git status --porcelain=v1 -uall` 取得，包含本报告文件：

```text
 M .gitignore
 M Packages/manifest.json
 M Packages/packages-lock.json
 M ProjectSettings/EditorBuildSettings.asset
 M ProjectSettings/GraphicsSettings.asset
 M ProjectSettings/InputManager.asset
 M ProjectSettings/ProjectSettings.asset
 M ProjectSettings/QualitySettings.asset
 M docs/DECISIONS.md
 M docs/TDD.md
?? Assets/_Project.meta
?? Assets/_Project/Materials.meta
?? Assets/_Project/Materials/Greybox.meta
?? Assets/_Project/Materials/Greybox/Buildings.mat
?? Assets/_Project/Materials/Greybox/Buildings.mat.meta
?? Assets/_Project/Materials/Greybox/Farm.mat
?? Assets/_Project/Materials/Greybox/Farm.mat.meta
?? Assets/_Project/Materials/Greybox/Ground.mat
?? Assets/_Project/Materials/Greybox/Ground.mat.meta
?? Assets/_Project/Materials/Greybox/Market.mat
?? Assets/_Project/Materials/Greybox/Market.mat.meta
?? Assets/_Project/Materials/Greybox/Road.mat
?? Assets/_Project/Materials/Greybox/Road.mat.meta
?? Assets/_Project/Materials/Greybox/Roof.mat
?? Assets/_Project/Materials/Greybox/Roof.mat.meta
?? Assets/_Project/Materials/Greybox/Timber.mat
?? Assets/_Project/Materials/Greybox/Timber.mat.meta
?? Assets/_Project/Materials/Greybox/Woodland.mat
?? Assets/_Project/Materials/Greybox/Woodland.mat.meta
?? Assets/_Project/Scenes.meta
?? Assets/_Project/Scenes/Village.unity
?? Assets/_Project/Scenes/Village.unity.meta
?? Assets/_Project/Settings.meta
?? Assets/_Project/Settings/Rendering.meta
?? Assets/_Project/Settings/Rendering/Hearthvale-URP-Renderer.asset
?? Assets/_Project/Settings/Rendering/Hearthvale-URP-Renderer.asset.meta
?? Assets/_Project/Settings/Rendering/Hearthvale-URP.asset
?? Assets/_Project/Settings/Rendering/Hearthvale-URP.asset.meta
?? Assets/_Project/Settings/Rendering/UniversalRenderPipelineGlobalSettings.asset
?? Assets/_Project/Settings/Rendering/UniversalRenderPipelineGlobalSettings.asset.meta
?? Assets/_Project/Tests.meta
?? Assets/_Project/Tests/EditMode.meta
?? Assets/_Project/Tests/EditMode/GreyboxMaterialTests.cs
?? Assets/_Project/Tests/EditMode/GreyboxMaterialTests.cs.meta
?? Assets/_Project/Tests/EditMode/Hearthvale.ProjectFoundation.EditModeTests.asmdef
?? Assets/_Project/Tests/EditMode/Hearthvale.ProjectFoundation.EditModeTests.asmdef.meta
?? Assets/_Project/Tests/EditMode/ProjectFoundationSettingsTests.cs
?? Assets/_Project/Tests/EditMode/ProjectFoundationSettingsTests.cs.meta
?? Assets/_Project/Tests/EditMode/VillageBuildSettingsTests.cs
?? Assets/_Project/Tests/EditMode/VillageBuildSettingsTests.cs.meta
?? Assets/_Project/Tests/EditMode/VillageLayoutTests.cs
?? Assets/_Project/Tests/EditMode/VillageLayoutTests.cs.meta
?? Assets/_Project/Tests/PlayMode.meta
?? Assets/_Project/Tests/PlayMode/Hearthvale.ProjectFoundation.PlayModeTests.asmdef
?? Assets/_Project/Tests/PlayMode/Hearthvale.ProjectFoundation.PlayModeTests.asmdef.meta
?? Assets/_Project/Tests/PlayMode/VillageSmokeTests.cs
?? Assets/_Project/Tests/PlayMode/VillageSmokeTests.cs.meta
?? ProjectSettings/SceneTemplateSettings.json
?? ProjectSettings/ShaderGraphSettings.asset
?? ProjectSettings/URPProjectSettings.asset
?? openspec/changes/archive/2026-12-05-phase1-project-foundation/.openspec.yaml
?? openspec/changes/archive/2026-12-05-phase1-project-foundation/apply-report.md
?? openspec/changes/archive/2026-12-05-phase1-project-foundation/design.md
?? openspec/changes/archive/2026-12-05-phase1-project-foundation/proposal.md
?? openspec/changes/archive/2026-12-05-phase1-project-foundation/specs/unity-project-foundation/spec.md
?? openspec/changes/archive/2026-12-05-phase1-project-foundation/specs/village-greybox/spec.md
?? openspec/changes/archive/2026-12-05-phase1-project-foundation/tasks.md
?? openspec/specs/unity-project-foundation/spec.md
?? openspec/specs/village-greybox/spec.md
```