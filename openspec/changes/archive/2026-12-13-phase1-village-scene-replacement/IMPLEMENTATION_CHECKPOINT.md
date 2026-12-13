# Implementation Checkpoint

> 执行辅助文档。正式范围、约束与验收条件仍以本 Change 的 Proposal、Design、Delta Specs 和 Tasks 为准。

## 当前状态

- Change：`phase1-village-scene-replacement`
- Git HEAD：`816cb580b03eba700c841f6eda7dcd1050334083`
- OpenSpec 进度：`44/44` 完成
- 当前任务：Apply、人工验收与截图豁免已收口；等待 Archive 与 Git 授权执行
- 本轮范围：第 8 组夜间地标可视模型补充
- Git 操作：未暂存、未提交、未推送、未归档
- Unity 许可证：用户已确认有效，本轮不再检查或诊断 LicensingClient
- 任务状态：`1.1`–`7.11` 与 `8.1`–`8.4` 共 44 项全部勾选

## 已完成任务与证据

- `1.1`–`1.4`：前置归档核验、Apply 基线、旧场景备份、证据索引与回滚说明。
  - `docs/evidence/phase1-village-scene-replacement/BASELINE.md`
  - `docs/evidence/phase1-village-scene-replacement/BACKUP_VERIFICATION.md`
  - `docs/evidence/phase1-village-scene-replacement/EVIDENCE_INDEX.md`
  - `docs/evidence/phase1-village-scene-replacement/ROLLBACK.md`
  - `docs/evidence/phase1-village-scene-replacement/backup/`
- `2.1`–`2.5`：OccaSoftware 资源隔离迁移、源场景/FBX 完整性、第三方资源清单、Git 范围审计与本地导入复现说明。
  - `docs/evidence/phase1-village-scene-replacement/RESOURCE_MIGRATION.md`
  - `docs/evidence/phase1-village-scene-replacement/RESOURCE_GIT_AUDIT.md`
  - `docs/evidence/phase1-village-scene-replacement/LOCAL_IMPORT_REHEARSAL.md`
  - `docs/evidence/phase1-village-scene-replacement/REPLACEMENT_SOURCE_LAYOUT.tsv`
- `3.1`：正式场景替换、Single 模式重载、唯一作者完整场景实例和引用完整性验证。
  - `docs/evidence/phase1-village-scene-replacement/SCENE_REPLACEMENT.md`
  - `docs/evidence/phase1-village-scene-replacement/logs/village-replacement-task-3-1.log`
- `3.2` 正式场景空间调查与区域映射已完成。
  - `docs/evidence/phase1-village-scene-replacement/FORMAL_SCENE_SPATIAL_NODES.tsv`
  - `docs/evidence/phase1-village-scene-replacement/LAYOUT_MAPPING.md`
  - `docs/evidence/phase1-village-scene-replacement/images/formal-spatial-top-down.png`
  - `docs/evidence/phase1-village-scene-replacement/images/formal-spatial-oblique-south.png`
  - `docs/evidence/phase1-village-scene-replacement/images/formal-spatial-existing-camera.png`
- `3.3`：`Village/Spawn/PlayerSpawn` 位于 `(0.507, 0.091, -43.260)`，朝向 Y `19.290°`，仅有普通 Transform。
- `3.4`：五个批准 `Anchors` 容器下共 17 个固定名称锚点，全部为普通 Transform；坐标、朝向、承载面和语义映射已写入 `COLLISION_ANCHOR_MEASUREMENTS.tsv`。
- `3.5`：用户在实际 Unity Test Runner 运行 `Hearthvale.Tests.EditMode.VillageLayoutTests`，结果为 `6 passed / 0 failed / 108 ignored`。
- `3.6`：`README.md`、`docs/TDD.md` 与 `docs/DECISIONS.md` 已同步正式场景身份、作者布局所有权、六区与锚点结构。
- 正式布局证据：
  - `docs/evidence/phase1-village-scene-replacement/LAYOUT_MAPPING.md`
  - `docs/evidence/phase1-village-scene-replacement/COLLISION_ANCHOR_MEASUREMENTS.tsv`
  - `docs/evidence/phase1-village-scene-replacement/images/formal-spatial-top-down.png`
  - `docs/evidence/phase1-village-scene-replacement/images/formal-spatial-oblique-south.png`
  - `docs/evidence/phase1-village-scene-replacement/images/formal-spatial-existing-camera.png`
- 人工空间检查：用户已在实际 Unity 中检查六区、PlayerSpawn、17 个锚点和 Gizmos，确认“基本没有问题”。
- 第 4 组实现（待 Unity 验收）：
  - 作者 `FullScene` 实例层 Collider 在安装时统一禁用，不修改 FBX、Demo Scene 或第三方源资源。
  - `Environment/Collision` 建立 Ground、Paths、Bridges、Water、Cliffs、Trees、LargeObstacles；各非 Woodland 区域建立 Buildings、Props；Woodland 建立 Trees、Cliffs。
  - Ground、两条 Paths、双桥、66 个不规则 Cliffs和作者建筑使用项目自有非凸静态 MeshFilter+MeshCollider 代理；箱笼、长椅、水面、围栏和大型障碍使用简化静态代理；树木使用树干 CapsuleCollider。
  - `Environment/SafetyBoundary` 依据作者 Ground 实际 world bounds 内缩 2 m 建立四段互叠、启用、非 Trigger BoxCollider。
  - Spawn 与 17 锚点使用项目自有 Ground/Paths/Bridges 作为承载面，保留 1 m 站立半径、2 m 障碍净空和 0.15 m 贴地容差。
  - `TryValidateInstalledCollision` 已支持 Additive EditMode 场景，不再要求 Single 场景或 active scene。
  - 失败关闭检查已覆盖悬浮锚点与安全边界断口；失败用例不修改正式场景。
- 为避免旧 Builder 在替换场景上执行破坏性写入，仅加入最小 replacement fail-closed guard；任务 `6.2` 的完整旧工具/规格演进尚未执行、未勾选。
- `5.1`：`DayNightCycle` 不再写入 `SunEuler`；所有视觉样本统一为 `(50, 330, 0)`，运行与 Preview 只变颜色、强度、Trilight 环境色和批准局部灯。新增固定方向断言和无效异向配置失败路径；调试倍率按人工批准扩展为固定的 `1x/2x/4x/10x`。
- `5.2`：正式场景已确认唯一 `Camera/VillageCamera`、双固定方向光、NightSockets/NightLights、唯一 Runtime/DayNightCycle、DebugCanvas 与 EventSystem；`WorldRuntimeSceneIntegrityTests` 和 `RuntimeScenePolicy` 保留批准路径约束。
- 用户此前在 Unity 完整 EditMode 见 `96 passed / 0 failed / 26 ignored`。其后已修改 PlayMode 路径断言、固定光向、配置校验和 Builder 哈希断言，因此该结果不再作为最终回归证据。
- PlayMode `VillageSmokeTests` 首个错误 `Missing required object: Village/Environment/Ground` 已定位为旧灰盒路径断言；已改用 `Village/Spawn/PlayerSpawn` 与正式集成路径，尚未在 Unity 复跑。

## 已确定约束

- 正式场景固定为 `Assets/_Project/Scenes/Village.unity`，GUID `48d50c9e36743b5478872439d8aacf31`。
- Build Settings 首位与单正式场景策略保持不变。
- 作者完整场景仅实例化一次：`Village/AuthorLayout/Visual/FullScene`。
- 源 FBX：`Assets/ThirdParty/OccaSoftware/LowPolyFantasyVillage/Samples/Demo/Scene/Village.fbx`，GUID `8e590819e6512cd4687400d3587d8f0e`。
- 源 Demo Scene 保持原样：`.../Samples/Demo/Scene/Village.unity`，GUID `a6c782db10356fe4a93dd4985d7c143a`。
- 不加载 Demo Additive 场景；不复制 Demo 相机或灯光。
- 保留项目自有 `Camera`、`Lighting`、`WorldRuntime`、`DebugCanvas`、`EventSystem`。
- `3.2`–`3.6` 只建立区域、Spawn、17 个 Transform 锚点、空间 Gizmos、目标测试和文档；不进入碰撞、Runtime、旧工具或集成交付任务。
- 新功能区域、PlayerSpawn 与锚点坐标必须由正式场景的实际射线、承载面和净空测量得出；不得使用源场景导出表或手工场景 YAML 替代 Unity Editor 验收。
- 作者 Collider 保留在 `FullScene` 实例层并全部禁用；项目玩法碰撞只认 `Environment/Collision`、`Landmarks/*/Collision`、`Woodland/Collision` 与安全边界。
- 水面与河床代理分离：`Water/water` 记录作者水面范围，`LargeObstacles/water-bed` 阻止角色落入不可恢复河床；本轮仍不声明实际角色移动通过。
- 桥、路、地面的静态连通性只代表当前 Collider 几何；未安装 AI Navigation、未烘焙 NavMesh、未实现 CharacterController。

## 修改文件与工具入口

任务 `3.1` 实际修改或新增：

- `Assets/_Project/Editor/VillageReplacement/VillageReplacementSceneInstaller.cs`
- `Assets/_Project/Editor/VillageReplacement/VillageReplacementSceneInstaller.cs.meta`
- `Assets/_Project/Scenes/Village.unity`
- `Assets/_Project/Scenes/Village.unity.meta`
- `docs/evidence/phase1-village-scene-replacement/SCENE_REPLACEMENT.md`
- `docs/evidence/phase1-village-scene-replacement/logs/village-replacement-task-3-1.log`
- `docs/evidence/phase1-village-scene-replacement/EVIDENCE_INDEX.md`
- `openspec/changes/phase1-village-scene-replacement/tasks.md`
- `openspec/changes/phase1-village-scene-replacement/IMPLEMENTATION_CHECKPOINT.md`

第 3 组实际新增或修改的相关文件：

- `Assets/_Project/Editor/VillageReplacement/VillageReplacementSpatialInstaller.cs`
- `Assets/_Project/Editor/VillageReplacement/VillageReplacementSpatialInstaller.cs.meta`
- `Assets/_Project/Editor/VillageReplacement/VillageReplacementSpatialDiagnostics.cs`
- `Assets/_Project/Editor/VillageReplacement/VillageReplacementSpatialDiagnostics.cs.meta`
- `Assets/_Project/Editor/VillageReplacement/VillageReplacementSpatialGizmos.cs`
- `Assets/_Project/Editor/VillageReplacement/VillageReplacementSpatialGizmos.cs.meta`
- `Assets/_Project/Tests/EditMode/VillageLayoutTests.cs`
- `Assets/_Project/Scenes/Village.unity`
- `README.md`
- `docs/TDD.md`
- `docs/DECISIONS.md`
- `docs/evidence/phase1-village-scene-replacement/LAYOUT_MAPPING.md`
- `docs/evidence/phase1-village-scene-replacement/COLLISION_ANCHOR_MEASUREMENTS.tsv`
- `docs/evidence/phase1-village-scene-replacement/FORMAL_SCENE_SPATIAL_NODES.tsv`
- `docs/evidence/phase1-village-scene-replacement/images/formal-spatial-*.png`
- `openspec/changes/phase1-village-scene-replacement/tasks.md`
- `openspec/changes/phase1-village-scene-replacement/IMPLEMENTATION_CHECKPOINT.md`

第 4 组本轮实现新增或修改的相关文件：

- `Assets/_Project/Editor/VillageReplacement/VillageReplacementSpatialInstaller.cs`
- `Assets/_Project/Editor/VillageReplacement/VillageReplacementSpatialGizmos.cs`
- `Assets/_Project/Editor/VillageArt/VillageArtVillageBuilder.cs`
- `Assets/_Project/Tests/EditMode/VillageLayoutTests.cs`
- `Assets/_Project/Editor/VillageArt/VillageArtVillageValidator.cs`
- `Assets/_Project/Tests/EditMode/VillageArtToolingTests.cs`
- `Assets/_Project/Tests/EditMode/VillageArtValidatorRuntimePolicyTests.cs`
- `docs/evidence/phase1-village-scene-replacement/COLLISION_VALIDATION_REPORT.md`
- `docs/evidence/phase1-village-scene-replacement/EVIDENCE_INDEX.md`
- `openspec/changes/phase1-village-scene-replacement/IMPLEMENTATION_CHECKPOINT.md`

场景空间诊断入口：

- `Assets/_Project/Editor/VillageReplacement/VillageReplacementSpatialDiagnostics.cs`
  - 菜单：`Hearthvale/Village Replacement/3.2 Inspect Formal Spatial Layout`。
  - Batch Mode 入口：`Hearthvale.Editor.VillageReplacement.VillageReplacementSpatialDiagnostics.InspectFromCommandLine`。
  - 预期输出：`docs/evidence/phase1-village-scene-replacement/FORMAL_SCENE_SPATIAL_NODES.tsv` 及 `images/formal-spatial-*.png`。

Unity Editor 菜单：`Hearthvale/Village Replacement/3.1 Install Approved Full Scene`。Batch Mode 入口为同一安装器的 `InstallFromCommandLine` 静态方法。

第 4 组 Unity Editor 入口：

- 安装与静态验证：`Hearthvale/Village Replacement/4.1-4.5 Install and Validate Collision`
- Scene View 可视化：`Hearthvale/Village Replacement/Scene View/Layout Gizmos`
- Test Runner：`Hearthvale.Tests.EditMode.VillageLayoutTests`
- 通用验证器：`Tools/Hearthvale/Validate Village`

## 当前阻塞

- Unity `Tools/Hearthvale/Install World Runtime in Village` 已成功执行并保存正式场景；`Lighting/NightSockets` 与 `Bonfire`、`Lantern` 已写入。
- 完整 EditMode 首轮发现两个夹具问题：临时 Validator 副本的 Active Scene RenderSettings 未切换，以及空间验证把临时副本路径当作正式场景；已分别通过夹具切换/恢复和场景根归属检查修复。
- 下一阻塞为 Unity Test Runner 完整 EditMode/PlayMode 回归；在结果返回前不得宣称第 5–7 组通过。
- 许可证有效性已由用户确认，不再检查。
- Unity 静态碰撞验收已完成：安装器、`VillageLayoutTests` 和 `Validate Village` 均通过；Scene View Gizmos 可在阶段审核时人工复核，但不影响静态碰撞规格的通过结论。
- 本次 Unity 首次执行发现 Spawn 被 `Cliffs.021` 的 AABB BoxCollider 代理错误阻挡；已将该类不规则悬崖改为与作者网格一致的 Project-owned 非凸静态 MeshCollider，并加入 66 个 Cliff MeshCollider 的数量/类型检查。该修复尚未再次执行 Unity 验收。
- 第二次 Unity 执行发现 `FarmStableEntrance` 被 `rock.012.321` 的 AABB BoxCollider 错误阻挡；已清理旧 Rock 代理，按高度 `>=0.7 m` 或最大水平尺寸 `>=1.6 m` 从当前 FullScene Renderer Bounds 动态确定大型岩石，并改用 Project-owned 非凸静态 MeshCollider。验证不再硬编码离线数量，而是逐名比较源码集合与实际 Proxy 集合；该修复尚未再次执行 Unity 验收。
- 第三次 Unity 执行发现 `MarketBonfire` 被 `bank-east-2`（1 m 站立半径）及 `bank-east-5`（2 m 障碍净空）错误阻断；河岸墙重建前会清除旧 `bank-east-*`/`bank-west-*`，并从同一岸线区间扣除 Spawn 和 17 个锚点的完整 2 m 障碍净空，随后再验证每条岸墙与所有受保护点之间的静态净空；该修复尚未再次执行 Unity 验收。
- 第四次 Unity 执行发现 `MarketStall01` 被建筑 `Plane.003` 的 AABB BoxCollider 侵入 2 m 净空；全部作者建筑已改为贴合作者网格的非凸静态 MeshCollider，安装器会清理旧建筑 BoxCollider，并从当前 FullScene 动态核对建筑代理集合；该修复尚未再次执行 Unity 验收。
- 最终 Unity 安装成功：`VILLAGE_SPATIAL_INSTALL_COMPLETE=SAVED`，六区、17 锚点、PlayerSpawn、Collision 与 SafetyBoundary 均已安装并通过静态验证，场景已保存。自动生成的 `COLLISION_ANCHOR_MEASUREMENTS.tsv` 和 `COLLISION_VALIDATION_REPORT.md` 已核对：作者 Collider 1173/启用 0，项目 Collider 734，Ground 1、Paths 2、Bridges 2、Water 10、Cliffs 66、Trees 527、LargeObstacles 64、Buildings 20、Props 38，SafetyBoundary 4。
- 不得仅凭 `dotnet build` 将任务 `4.1`–`4.5` 标记完成；该构建只证明 C# 源码可编译，不证明场景碰撞、GUID、引用或 Physics 查询通过。
- Unity Test Runner 实际执行 `Hearthvale.Tests.EditMode.VillageLayoutTests`：`12 passed / 0 failed`。
- Unity `Tools/Hearthvale/Validate Village` 实际执行通过。
- `WorldRuntimeVillageInstaller` 已按 replacement scene 选择 `MarketBonfire` 与 `TavernTable01` 锚点，并创建/校验 `Lighting/NightSockets/Bonfire`、`Lantern`；新增 EditMode 覆盖锚点解析、冲突拒绝和 Socket 幂等。
- 用户要求的 Collider 对账已修正：报告现分为 Water Surface 1、Water Banks 8、Water Bed 1，并列入 SafetyBoundary 4；分类合计与实际项目 Collider 总数均为 734。
- 人工批准的 `10x` 已实现到 `WorldTimeScale`、`WorldTimeConfig`、`RuntimeDebugUI` 与 `WorldRuntimeVillageInstaller`；正式场景包含 `Village/DebugCanvas/RuntimePanel/Speed10xButton` 并完成 `speedTenButton` 引用绑定。
- 用户已确认场景运行无缺失引用、`10x` 档位和继续推进后的运行状态通过人工验收。
- 编辑态原本因 `Village.unity` 序列化 `m_Fog: 1`、`m_FogDensity: 1` 导致整屏不可见；当前保存基线已关闭全屏雾并保持可读环境光，用户确认编辑态可见，Runtime 继续负责运行时渲染状态与 Shutdown 恢复。
- 已将 `10x` 补充到本 Change 的 Proposal、Design、Tasks、`world-time-runtime` Delta 和 `runtime-debug-ui` Delta；正式 `world-time-runtime` 与 `runtime-debug-ui` Specs 已恢复到本次 Apply 前的归档基线，等待本 Change Archive 时统一同步。
- 定向回归曾出现三个失败，均已定位到明确根因并完成源码修复：
  - EditMode Fog 生命周期测试要求 Runtime 表现开始后启用低密度雾；`ApplySample` 已恢复启用 `ExponentialSquared` 雾、`0.001` 密度和采样环境色，并补充 Fog Mode/Color/Density 的 Shutdown 恢复。该密度由实际 Game View 检查从最初试用的 `0.01` 下调，避免村庄尺度出现整屏雾幕。
  - 默认昼夜配置的 `06/08/12/18` 环境天空色过冷且不是暖色；默认配置与 `WorldTimeConfig.asset` 已改为暖橙黄环境天空色，午夜仍保持深蓝。
  - Installer 原先只安装 Runtime，不写入编辑态光照基线，导致关闭 Runtime 后恢复的是旧的 `.1` 环境色，而测试基线是 Day 1 `08:00` 样本；`WorldRuntimeVillageInstaller` 现会写入初始 `08:00` 的固定主光、Trilight 环境色、Fog 关闭与 `0.001` 密度基线。
- 最新源码串行编译结果：Editor、EditModeTests、PlayModeTests 均为 `0 errors`；首次并行构建出现的 `obj/Debug/Hearthvale.World.dll` 锁定属于并发写文件冲突，不作为代码失败证据。
- PlayMode `VillageUnloadReloadDisposesOldSubscriptionsAndRestoresBaseline` 的 Fog 失败来自测试采样时机：测试在 Runtime OnEnable 已应用 `fog=true` 后才采集“基线”，却要求 Shutdown 恢复到该运行值；实现实际正确恢复到场景保存的 `fog=false`。测试现先临时停用 Bootstrap 以捕获序列化编辑态基线，再重新启用并执行原预览、停用、重载断言，未放宽 Fog 或其他恢复检查。PlayMode 测试项目重新编译为 `0 errors`。
- 用户重新运行 `WorldRuntimeIntegrationTests`，结果通过；`5.4` 已勾选。定向 EditMode/PlayMode 中此前出现的 Fog、暖色环境天空和 Shutdown 基线问题均已收口。
- 用户运行 `VillageArtToolingTests`、`VillageLayoutTests`、`VillagePrefabContractTests`、`VillageArtValidatorRuntimePolicyTests`、`VillageSmokeTests` 和 `Tools/Hearthvale/Validate Village`，全部通过；`6.1`–`6.3` 已勾选。
- Validator 报告当前记录 `2008` Transforms、`1173` Renderers、`2` Materials、`1` Texture、`1173` Meshes、`734` Colliders、`17` anchors 和 `4` boundary Colliders，PASS / 0 errors；报告已同步到本 Change 证据目录。
- `7.2`、`7.4`、`7.7` 已勾选；旧的五时刻截图早于最终暖色环境光修改，不再作为最终证据。最终截图必须重新采集。
- `7.10` 已勾选：暂存区 0、LFS 跟踪文件 0、OccaSoftware tracked 0、受限包 244 文件/21,206,814 字节/最大 18,198,316 字节、126 个 `.meta`、`Packages/` 与 `ProjectSettings/` 当前无改动。历史 Validator 报告被早期运行覆盖的问题已在 `GIT_AUDIT.md` 记录；在任何未来 Git 纳入前须按用户授权恢复该历史文件。
- 自动 Scene View 证据工具使用普通 Camera.Render，实际不能绘制 Unity Gizmos；旧 manifest 中声称“Gizmos enabled”的 Scene View 行不得作为人工空间证据。最终 Collider、安全边界和 17 锚点必须从实际 Scene View 手工截图。
- 用户完成最终测试与视觉验收：EditMode `98 passed / 0 failed / 26 ignored / 4.558 s`；PlayMode `7 passed / 0 failed / 2.593 s`。用户明确免去 XML 导出，结果记录在 `TEST_RESULTS.md`。
- 用户确认四个 Preview、Exit Preview、`1x/2x/4x/10x`、Pause/Resume 均生效，午夜 Bonfire 与 Lantern 均可见，Console 无阻断异常。
- 四个最终时间截图和两张真实 Scene View Gizmos 图已归档；最终视觉、空间与工程重开检查通过；第 1–7 组所有 Tasks 已勾选。

## 源码级验证

- `dotnet build Hearthvale.ProjectFoundation.Editor.csproj --no-restore`：0 errors；包括新增 `VillageReplacementEvidenceCapture` 与固定光向配置校验。
- `dotnet build Hearthvale.ProjectFoundation.EditModeTests.csproj --no-restore`：0 errors；仍存在 Unity/.NET 引用版本冲突和既有 `TextureImporter.normalmap` 过时警告，不是本轮代码错误。
- `dotnet build Hearthvale.ProjectFoundation.PlayModeTests.csproj --no-restore`：0 errors。
- 上述构建不替代 Unity 编译、`.meta`/GUID 检查、场景加载、Test Runner、Validator 或人工 Gizmos 验收。
- 第 5 组新补充的证据入口：`Hearthvale/Village Replacement/7.3-7.5 Capture Replacement Evidence`；执行后生成 Game View 全景/近地/六区/五个时间点截图、Runtime 光照摘要及 Scene View 静态空间图，并明确近地为临时取景。
- 2026-12-11 用户实际运行证据采集：场景图已开始写入；时间图在 `DayNightCycle.SetPreview` 失败，因其需 PlayMode 生命周期。当前采集器使用临时编辑场景，禁用临时场景 Runtime 组件，直接以正式 `WorldTimeConfig` 采样光照并恢复基线；不保存场景，不改 Runtime 核心。源码编译 0 errors，等待实际复跑。

## 下一条执行操作

1. 归档 `phase1-village-scene-replacement` 并同步正式 Specs。
2. 重新执行 OpenSpec strict validation 与 Git 范围审计。
3. 仅提交本 Change 相关改动并推送；排除历史 Validator 覆盖文件等无关脏文件。
- 第 8 组技术实现：
  - `8.1`–`8.2`：正式场景已通过固定 Prefab 路径安装 `HV_Market_Bonfire` 与 `HV_Tavern_Lantern`；两个实例均禁用 Collider，不包含 Light、Camera、Rigidbody、CharacterController 或运行时脚本；壁灯采用用户人工确认的世界位置 `(9.549, 2.020, -12.170)` 与旋转 `(0, -0.7028981, 0, 0.7112907)`，Lantern 局部灯同步至模型位置，NightSocket 继续解析语义锚点，四灯 allowlist 与 Runtime 架构未变。
  - `8.3`：EditMode 测试覆盖 Prefab 来源 GUID、稳定路径、单实例、位置、Collider 禁用、额外组件限制与重复安装幂等。最终完整 EditMode 为 `98 passed / 0 failed / 26 ignored`；PlayMode 为 `7 passed / 0 failed`；Validator 为 PASS / 0 errors；场景关闭重开与运行时引用检查通过。
  - 最终验证证据：`Logs/tavern-lantern-wall-placement-final-editmode.xml`、`Logs/tavern-lantern-wall-placement-final-playmode.xml`、`Logs/tavern-lantern-wall-placement-final-validator.log`。
  - 壁灯局部灯位置已同步为 `(9.549, 2.720, -12.170)`，NightSocket 使用同一世界位置。
  - `8.4`：用户明确要求不再截图；用户已在 2026-12-13 实际运行 Unity，确认壁灯贴墙、夜间局部灯与模型同步且无阻断异常，人工验收通过。预检 `openspec validate phase1-village-scene-replacement --strict` 已通过。

