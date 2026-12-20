# Phase 2 NPC Runtime & Navigation — Remaining Tasks Verification

- 日期：2026-12-20（Asia/Shanghai）
- Change：`phase2-npc-runtime-navigation`
- 范围：补齐 `1.5 / 4.5 / 5.6 / 5.8 / 7.5 / 8.4`；后续获人工授权完成正式 Specs 同步，不 Archive、不 push。
- 结论：6 项均已实现并实际验证，任务簿 **59/59**。

## 1. 依赖、回滚与重装（Task 1.5）

### 1.1 可执行诊断

新增只读脚本 `scripts/ai/check-navigation-dependencies.ps1`，检查：

- `Packages/manifest.json`：`com.unity.ai.navigation=1.1.7`、`com.unity.modules.ai=1.0.0`；
- `Packages/packages-lock.json`：同一版本已解析且内置模块依赖存在；
- `ProjectSettings/NavMeshAreas.asset`：Agent Type 0（Humanoid）及 `agentRadius=0.4`、`agentHeight=1.8`、`agentSlope=45`、`agentClimb=0.3`、`minRegionArea=2`、`manualCellSize=1`、`cellSize=0.125`、`manualTileSize=1`、`tileSize=128`。

实际执行：

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/ai/check-navigation-dependencies.ps1
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/ai/check-navigation-dependencies.ps1 -SelfTest
```

真实项目输出：`[PASS] Phase 2 navigation dependencies: com.unity.ai.navigation 1.1.7 resolved; Agent Type 0 (Humanoid) settings match.`

`-SelfTest` 在 `.ai-tools/tmp/` 下创建隔离 fixture 并在 `finally` 清理，实际结果：

| fixture | 结果 | 诊断证据 |
|---|---|---|
| `valid-baseline` | PASS（valid=True） | 正向上限/配置全部通过 |
| `missing-package` | PASS（valid=False） | `com.unity.ai.navigation is missing from Packages/manifest.json; expected=1.1.7.` |
| `wrong-version` | PASS（valid=False） | manifest 与 lock 分别报告 `expected=1.1.7 actual=1.1.6` |
| `missing-agent-zero` | PASS（valid=False） | `Agent Type 0 (Humanoid) is missing from ProjectSettings/NavMeshAreas.asset.` |
| `invalid-agent-zero` | PASS（valid=False） | 分别报告 `agentRadius` mismatch、`agentHeight` mismatch、`cellSize` is not numeric |

没有修改 `Library/PackageCache` 或任何第三方源码。为了验证“包缺失/版本错误”而破坏正在编辑的工程并非必要；隔离 fixture 直接覆盖同一诊断函数的输入，真实工程另行验证正向通过。

### 1.2 回滚与重装步骤

Apply 基线备份保存在 `.ai-tools/backups/phase2-npc-runtime-navigation/`：`manifest.json`、`packages-lock.json`、`NavMeshAreas.asset`、`Village.unity`、`.gitignore`。

**仅回滚 AI Navigation / ProjectSettings 到 Change 前基线**：

1. 先退出 Unity Editor，避免 UPM 与 Editor 同时写文件。
2. 在仓库根执行：

   ```powershell
   Copy-Item -LiteralPath .ai-tools/backups/phase2-npc-runtime-navigation/manifest.json -Destination Packages/manifest.json -Force
   Copy-Item -LiteralPath .ai-tools/backups/phase2-npc-runtime-navigation/packages-lock.json -Destination Packages/packages-lock.json -Force
   Copy-Item -LiteralPath .ai-tools/backups/phase2-npc-runtime-navigation/NavMeshAreas.asset -Destination ProjectSettings/NavMeshAreas.asset -Force
   ```

3. 该回滚只恢复依赖声明/解析与 NavMesh Agent 设置；若要整体回滚 Change，还须按 `design.md` 的 Migration/回滚清单恢复场景、配置、asmdef、脚本、Prefab、动画/材质及 `.meta`。仅移除包而保留引用 `Unity.AI.Navigation` 的项目脚本会编译失败，这是预期的依赖缺失状态。
4. 重新打开 Unity，UPM 会按恢复的 manifest/lock 重新解析；不要手工改 `Library/PackageCache`。

**重新安装/恢复到当前 Change 基线**：

1. 退出 Unity。
2. 若本地 manifest/lock/ProjectSettings 被误改，执行：

   ```powershell
   git restore --source=HEAD -- Packages/manifest.json Packages/packages-lock.json ProjectSettings/NavMeshAreas.asset
   ```

3. 重新打开 Unity，等待 UPM 解析 `com.unity.ai.navigation 1.1.7` 与脚本编译完成。
4. 执行 `scripts/ai/check-navigation-dependencies.ps1` 确认 PASS；若本地 `Assets/_Project/Navigation/Generated/` 不存在，再按 `LOCAL_NAVIGATION_REBUILD.md` 烘焙并验证。

## 2. 安装器幂等性（Task 4.5）

### 2.1 首次实测与修复

首次连续调用暴露了真实非幂等问题：`VillageNpcInstaller.CreateOrUpdateAnimatorController` 每次删除并重建 `FarmerLocomotion.controller`，导致内部 fileID 重排、文件哈希与 git diff 变化。

最小修复：新增 `IsApprovedAnimatorController`，仅当既有控制器已经精确包含批准的单层 `Locomotion` 状态、`Speed` Float 参数、Simple1D BlendTree 及 Idle/Walk（可选 Run）阈值时才复用；不符合时才删除重建。其他材质、配置、Prefab、场景对象继续走既有复用/更新路径。

### 2.2 修复后连续两次真实执行

通过 Unity MCP 在正式 Village 上连续两次调用 `VillageNpcInstaller.InstallFromCommandLine()`，每轮前后重新读取文件哈希和场景层级：

| 检查 | 初始 | 第 1 次后 | 第 2 次后 |
|---|---:|---:|---:|
| 自有资产文件数（Scene/Prefab/Configs/Materials/Animations 及 meta） | 30 | 30 | 30 |
| 30 文件 Length+SHA-256 差异数 | — | 0 | 0 |
| 场景 Transform 数 | 2188 | 2188 | 2188 |
| 场景 Component 数 | 6808 | 6808 | 6808 |
| Coordinator / NPC / NavMeshSurface | 1 / 1 / 1 | 1 / 1 / 1 | 1 / 1 / 1 |
| 正式锚点（排除作者装饰性 `HV_Market_Bonfire/Anchors/Interaction`） | 19 | 19 | 19 |
| 场景层次/Transform/组件签名差异（相对初始） | — | 0 | 0 |
| `git diff --quiet`（上述自有资产路径） | — | 0（无 diff） | 0（无 diff） |

稳定 GUID：Village `48d50c9e36743b5478872439d8aacf31`；Prefab `37ab7ee0432dbf74184a2956a8ee5980`；NavigationConfig `f09abf058016c5e4ab393e85385fa77d`。

关键文件稳定 SHA-256：

- `Village.unity` `6F2D508035196A6748A546322F36D564262F1D0EC1C16E7A76E1514B1E80E926`（1755603 bytes）
- `Npc_Farmer_Mira.prefab` `940FE59BCE0C0992778F5F7DC780B4AFE1DAA3140DC9073C1AE25B3CD90C3088`（9886 bytes）
- `NpcNavigationConfig.asset` `02E85FDA7E93B811196E9697EE3B501FBA9B3D8CB297398FFB76BBF61B7A1068`（1032 bytes）
- `FarmerLocomotion.controller` `35D5FBC57538B89DB1150F4F01C5BB4BCFBCB7156FCD6DA169A1FA5243224527`（3369 bytes）

原始机器快照：`.ai-tools/test-results/installer-idem-{before,after1,after2}-{assets.json,hierarchy.txt}`。

## 3. 构建前本地 NavMesh 检查与删除重建（Task 5.6）

实现：

- `VillageNavMeshBaker.TryValidateLocalForBuild` 复用 `TryValidateLocalForBuildData`，逐字段检查 schema、Agent Type 0、Walkable Mask、烘焙参数、`sourceFingerprint`、`geometryFingerprint`，空/损坏数据拒绝；恢复信息同时给出 Editor 菜单和批处理 `-executeMethod`。
- `CommandLineBuild.BuildWindowsDevelopment` 在生成构建前先调用本地数据检查，再调用完整 `VillageNavigationValidator`。
- `VillageNavMeshLoader` 的缺失/损坏提示改为明确 Editor 菜单与命令行；内部数据绑定方法补足 surface 解析，供 EditMode 正向/负向验证。
- `docs/evidence/phase2-npc-runtime-navigation/LOCAL_NAVIGATION_REBUILD.md` 已包含相同恢复流程。

### 3.1 真实破坏性演练

1. 将 `Assets/_Project/Navigation/Generated/` 整体移至 `.ai-tools/backups/phase2-npc-runtime-navigation/remaining-tasks-20261220/Generated-before-drill`（git ignored 本地数据，可恢复）。
2. Unity AssetDatabase 强制刷新后，真实调用 `CommandLineBuild.BuildWindowsDevelopment()`；构建在任何 Player 构建前抛出：

   `BuildFailedException: Local NavMesh validation failed before Windows build: Local NavMeshData is missing at Assets/_Project/Navigation/Generated/Resources/Navigation/VillageNavMesh.asset. Rebake with Editor menu 'Tools/Hearthvale/Phase 2/Rebake Local Village NavMesh' or command: Unity.exe -batchmode -nographics -quit -projectPath <repo> -executeMethod Hearthvale.Editor.Navigation.VillageNavMeshBaker.BakeFromCommandLine`

   原始记录 `.ai-tools/test-results/build-precheck-after-delete.json`。
3. 调用 `VillageNavMeshBaker.BakeFromCommandLine()` 重建；资产/manifest 重新生成于原稳定路径，`.gitignore` 状态保持 ignored。
4. 构建前检查返回 `True|`（`.ai-tools/test-results/nav-precheck-after-rebuild.json`）。
5. 批处理 PlayMode 中的正式 Village 初始化、NPC 绑定与导航用例全部通过，证明重建后的 Loader 正常绑定。

### 3.2 复测发现的哈希问题与修复

重建后复测发现：相同输入连续烘焙的规范几何**内容**一致，但 `NavMeshBuilder` 返回的顶点/三角形顺序可变化，旧实现按原始数组顺序哈希，导致 manifest 的 `geometryFingerprint` 随顺序变化并误报“过期”。

修复：`CalculateGeometryFingerprint` 现在按 1e-5 精度规范化顶点坐标、去重并排序；三角形退化为无序顶点三元组、去重排序后参与 SHA-256。修复后连续两次烘焙：

- 两次 `NavigationBakeManifest.json` 文本逐字相等（canonical `geometryFingerprint=b0fd6830239e1521a5a8914cee89fea57ce0ebb39e976e59ce302cf4f9c886b8`）；
- 当前 manifest SHA-256 `6D432A5A4C565F21618383B9CE0BEC5C1B183DEDBC2846ABD7E1F3D63FDC21C9`；
- 当前本地 `VillageNavMesh.asset` SHA-256 `ACFC81968A28C52B6757B13789069DC367BFB6F8878636BD0403CF6800CF88E8`；Unity 原生序列化文件字节会因内部对象顺序不同而变化，故不以其字节哈希作为几何身份；
- 烘焙计数保持 `sources=895, walkable=5, blockers=794, modifiers=96, vertices=9384, triangles=4248`。

## 4. NavMesh / Loader / Validator 负向矩阵（Task 5.8）

新增/增强用例全部位于 `VillageNavigationTests`、`VillageArtToolingTests`，并在批处理 EditMode 全量中通过：

- 构建前数据：null 资产、空 `NavMeshData`、缺 manifest、损坏/错误 schema、Agent Type、Walkable Mask、radius/height/slope/climb/voxel/tile/minRegion/buildHeightMesh、来源/几何指纹过期、错误恢复命令；
- Loader：无 Surface、错误 Agent、缺失本地数据、空数据、失败后 `IsLoaded=false`/Surface 数据清空；
- 场景结构：错误 Agent、重复 Coordinator/NPC/Registry/NavMeshSurface/Loader、缺失正式锚点；
- 排除区：向真实三角剖分分别注入建筑内部、屋顶、水面、河床、SafetyBoundary 外顶点，Validator 必须给出具体路径/字段原因；
- 双桥：无桥面连通时 fail-closed 并点名 `bridge`/`bridge2`；正式数据时 19 锚点全部 Complete，两桥 W→E/E→W 全部 `PathComplete crossesOwnBridge=True`；
- 非法来源：在 `Village/Npcs` 下增加运行时 Collider 后来源指纹/正向下限不变，证明精确来源过滤不会误收运行时/第三方物体；
- 可复现/过期：上述规范几何哈希连续两次一致；任何 manifest 字段/指纹变化均被字段级拒绝。

正式 Validator 实际输出：`Village Navigation Validator: errors=0; anchors=19; bridges=2`；19 个 `COMPLETE` 行；4 条桥方向均为 `PathComplete/crossesOwnBridge=True`。原始报告 `.ai-tools/test-results/navigation-validator-final.txt`。

## 5. 模拟时间、暂停与 10x 长帧（Task 7.5）

批处理 PlayMode 中由 `NpcNavigationPlayModeTests` 实测；`NpcSimulationCoordinator.LastConsumedSimulationDeltaSeconds` 已与真实消费帧同步记录。数值来自 `.ai-tools/test-results/playmode-results.xml` 中各测试的 `[NpcTimingTest]` 输出。

### 5.1 同真实时间、1x/2x/4x/10x

路线 `FarmFieldWork → MarketBonfire`，每档重新加载正式 Village，观察窗 0.5 s：

| 倍率 | 实测真实秒 | 模拟秒 | 模拟/真实 | 距离 | 稳定速度 | 样本 | Animator Speed 参数 | Playback |
|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| 1x | 0.5000 | 0.5005 | 1.001x | 0.888 m | 2.100 m/s | 949 | 2.089 | 1.000 |
| 2x | 0.5004 | 1.0011 | 2.001x | 1.940 m | 2.100 m/s | 1018 | 2.100 | 2.000 |
| 4x | 0.5006 | 2.0032 | 4.001x | 4.046 m | 2.100 m/s | 977 | 2.100 | 4.000 |
| 10x | 0.5002 | 5.0054 | 10.006x | 9.917 m | 2.100 m/s | 824 | 2.100 | 10.000 |

`Time.timeScale` 全程保持 1；倍率只作用于权威模拟时间，不通过 Engine timeScale。

### 5.2 相同模拟时间位移

每档重新加载并注入相同 10 个 0.05 s 子步（合计 0.5000 模拟秒），起点/朝向/路线一致且未到达：1x/2x/4x/10x 的位移均为 **0.9450 m**，差异 < 0.02 m 断言通过；Animator Speed 参数 2.073、Playback 1.000、状态 Moving。

### 5.3 Pause

冻结后连续 5 帧：模拟计时增量 `0.000000 s`、位置增量 `0.000000 m`、Animator normalizedTime 增量 `0.000000`、`Animator.speed=0.000`、Playback=0.000；恢复仅消费恢复后的模拟时间，无补播跳跃。

### 5.4 10x 真实长帧

- 主线程实际阻塞 `0.4100 s`；Unity `Time.unscaledDeltaTime=0.4119 s`；
- 权威 session 产出并被 Coordinator 实际消费 `4.1192` 模拟秒；
- NPC 在同一模拟帧内按 0.05 s 子步推进 `7.282 m`，`state=Moving`、`failure=None`；
- Animator Speed 参数 `1.966`、Playback `10.000`；
- `>5.0` 模拟秒（测试注入 5.01 s）在首个子步前失败为 `SimulationDeltaExceeded`，位置/动画均无部分推进；NaN 同时覆盖为 `InvalidSimulationDelta`。

口径说明：以上证明模拟/动画消费语义与无部分提交，不等同于对屏幕可见帧率、GPU 呈现或主观手感的测量；这些不属于 Task 7.5 的自动化数值口径。

## 6. VillageArtVillageValidator NPC/导航装配检查（Task 8.4）

`ValidateReplacementScene` 新增 `NPC runtime, approved anchors and local navigation contract` 检查：

- 唯一且位于批准路径的 `NpcSimulationCoordinator`、`NpcRuntimeAgent`、`LocationRegistryScene`、`NavMeshSurface`、`VillageNavMeshLoader`、`NpcNavigationDebugView`；
- 禁止 `NavMeshLink`、运行时 `NavMeshModifier`/`NavMeshModifierVolume`；
- Surface `agentTypeID=0` 且序列化 `navMeshData=null`，Loader `surface` 引用指向唯一 Surface；
- 19 个正式锚点 Transform-only，原始 17 个 + Farm/Woodland 2 个新锚点全部存在，拒绝额外/未批准锚点；
- 五个 Landmark 的 `Collision/Buildings` 根与 Collider 存在、启用且非 Trigger；
- NpcNavigationPanel 的 Coordinator、Registry、2 个文本与 6 个按钮引用非空且关键对象一致。

临时场景负向用例实际覆盖：重复 NPC/Coordinator/Registry/Surface/Loader；错误 NPC 根路径；禁用或删除建筑 Collider；额外 NavMeshLink；删除原 17 锚点之一或新增锚点；Surface 错存本地 NavMeshData 引用；面板文本引用置空。正式 Village 的 `ValidateFormalScene()` 返回 `Passed=True, errors=0, anchors=19`。

## 7. 最终回归与证据

正式 Specs 同步后，人工核对发现 `runtime-debug-ui` 的“NPC 状态连续帧不变时不逐帧分配状态字符串” Scenario 仍需实现；已按正式要求补齐并复验。

### 7.1 调试面板稳定帧不再格式化字符串

- `NpcNavigationDebugView.RefreshView` 先读取并比较稳定输入：可用性和原因、NPC 静态身份/职业、按 `F2` 显示精度量化的位置、导航状态/失败原因/Revision、目标与选中锚点、调试路线状态；只有对应快照变化时才调用字符串插值/格式化。
- 显示文本仍经 `SetTextIfChanged` 有界写入；`UNAVAILABLE` 原因不变时同样复用已格式化文本。
- 新增 PlayMode `DebugViewSkipsStringFormattingWhileStableAndRefreshesOnChanges`：空闲稳定 12 帧状态/目标格式化计数均不增加；选择另一锚点只增加目标格式化计数；Coordinator 禁用后不可用提示只格式化一次，恢复绑定后再刷新并稳定。内部单调计数仅用于确定性测试，不依赖不稳定的 GC 字节采样。
- 全量回归中既有 `CameraSystemInputHandoffPlayModeTests` 的 TMP 焦点场景在批处理下出现一轮基线时序问题；测试现显式等待 `InputReader.IsSuppressed=true` 与 `ObserverMapEnabled=false` 后再采样，不改变相机生产代码或容差。

### 7.2 最终结果

最终代码由仓库统一批处理命令复验：

| 检查 | 实际结果 | 证据 |
|---|---|---|
| `scripts/ai/unity.ps1 test-editmode` | **210 total / 184 passed / 0 failed / 26 ignored**，15.3169981 s | `.ai-tools/test-results/editmode-results.xml`，SHA-256 `B791A805F7E0F115F40D70EDAAFD3CC884B8A0C376FDAC9B7C9EA90110A27BF7` |
| `scripts/ai/unity.ps1 test-playmode` | **62 total / 61 passed / 0 failed / 1 Explicit skipped**，130.5332118 s | `.ai-tools/test-results/playmode-results.xml`，SHA-256 `6BEE4DF6684E5810818A440333BCB93E5FEE042B107939075CEB3BD421756A4C` |
| 正式 Navigation Validator | `errors=0; anchors=19; bridges=2`；19 Complete；桥四向 Complete/本桥 True | `.ai-tools/test-results/navigation-validator-final.txt` |
| 正式 VillageArt Validator | `Passed=True; errors=0; anchors=19` | `.ai-tools/test-results/village-art-validator-final-mcp.json` |
| 依赖诊断 | 真实项目 PASS；5 组隔离 fixture 全 PASS | 本文 §1；`.ai-tools/tmp` 自测清理 |
| 安装器两次幂等 | 30 文件哈希/层级/GUID/锚点/diff 全部 0 差异 | `.ai-tools/test-results/installer-idem-*` |
| `scripts/ai/unity.ps1 build-windows` | 成功；日志报告 147013257 bytes、00:00:06.4384127s；`Hearthvale.Presentation.dll` SHA-256 `22C42E69552EC9226B1807EFD795B85C29EDFE29BEF70DB064B521DBC778CB41` | `.ai-tools/logs/build-windows.log` |
| `openspec validate phase2-npc-runtime-navigation --type change --strict` | exit 0；`Change 'phase2-npc-runtime-navigation' is valid` | 终端原始输出（2026-12-20） |
| `openspec validate --all --strict` | exit 0；`11 passed, 0 failed (11 items)` | 终端原始输出（2026-12-20） |
| `scripts/ai/check-repository.ps1` | exit 0；每项 Assets 有对应 `.meta`；未发现 credential/database/local secret | 终端原始输出（2026-12-20） |

说明：在长期运行的 MCP Editor 会话中曾出现既有观察相机超时失败；同一最终源码在关闭 Editor 后的仓库统一批处理 PlayMode 中为 **61 passed / 0 failed / 1 Explicit skipped**。该差异归因于 Editor/MCP 长会话状态，不涉及本轮 NPC/导航代码。
