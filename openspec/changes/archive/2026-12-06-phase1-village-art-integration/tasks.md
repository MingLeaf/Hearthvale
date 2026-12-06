# Tasks

## 1. Apply 审批与基线保护

- [x] 1.1 确认人工已批准本 Change、Proposal 中的选用范围与 Specs；运行 `openspec status --change "phase1-village-art-integration"`，确认 Proposal、Specs、Design、Tasks 均完成且未误入 Apply 前置条件之外的工作。
- [x] 1.2 记录 Apply 前 `git rev-parse HEAD`、`git status --short`、Village 场景哈希与 Build Settings 场景条目；验证未跟踪改动仅来自批准范围，并保存可回滚的真实基线。
- [x] 1.3 复核 `download/` 仍被 Git 忽略、四套压缩包未被跟踪，并重新计算四个 SHA-256；只有摘要与 Proposal 调查记录完全一致时才允许解压选定文件。
- [x] 1.4 将选定文件只读解压到工作区外临时目录，生成包含源 ZIP、条目、目标路径和单文件字节数的导入清单；验证清单共 57 个 FBX、13 个纹理、3 份 License、73 个文件且无压缩包之外来源。

## 2. 第三方授权与选择性导入

- [x] 2.1 创建 `docs/THIRD_PARTY_ASSETS.md`，记录作者 `@Quaternius`、CC0 1.0、压缩包文件名、SHA-256、无明确版本号的真实标识、选用文件及场景用途；验证每条导入资源均能映射到文档记录。
- [x] 2.2 在 `Assets/ThirdParty/Quaternius/MedievalVillagePack/` 导入 22 个批准 FBX 与 `License.txt`，保持原文件名和 Unity 生成的 `.meta`；验证建筑/道具文件数量、License、GUID 与引用均可解析。
- [x] 2.3 在 `Assets/ThirdParty/Quaternius/StylizedNatureMegaKit/` 从 `FBX (Unity)` 变体导入 16 个模型、9 个批准纹理与 `License_Standard.txt`；验证 Nature 无绝对 MTL 路径被带入运行资源且所有选定纹理存在。
- [x] 2.4 在 `Assets/ThirdParty/Quaternius/FantasyPropsMegaKit/` 导入 19 个批准 FBX、4 个 BaseColor 纹理与 `License_Standard.txt`；验证未导入 Character 包、ORM/Unreal 目录、预览图、OBJ、glTF、Blend 或未选模型。
- [x] 2.5 新增 `ThirdPartyAssetContractTests`，按实际文件清单验证资源数量、许可证、选定路径、单文件低于 100 MiB、`download/` 未被跟踪；运行 EditMode 测试并确认失败时会指出具体缺失或越界文件。
- [x] 2.6 报告实际导入文件数、总源字节、最大文件和 Git 预计增量，更新 `docs/THIRD_PARTY_ASSETS.md`；验证记录使用文件系统测量值，不沿用压缩包大小或虚构版本信息。

## 3. Unity 导入设置与资产测量

- [x] 3.1 实现 Editor-only `VillageArtBuildManifest` 与 `VillageArtAssetImporter`，通过白名单和显式所有权路径配置选定模型，不直接编辑第三方源内容或拼接 YAML；验证重复运行只更新清单内资产。
- [x] 3.2 为选定 FBX 配置 1 Unity unit = 1 米基线、禁用动画/Read-Write/自动 Collider，并仅在测量证明需要时调整单个模型缩放；验证导入日志逐个记录 Bounds、Pivot、朝向与三角形数。
- [x] 3.3 为选定纹理配置 sRGB、Mip Map、Wrap、压缩及树叶/草花 Alpha Clipping；验证没有绝对路径依赖、错误色彩空间或被误设为透明队列的纹理。
- [x] 3.4 新增导入设置与测量契约测试，验证所有模型可被 Unity 解析、无动画导入、无自动 MeshCollider、无超过地图合理尺度的未报告模型，并将实际测量报告写入 `docs/evidence/phase1-village-art-integration/ASSET_IMPORT_REPORT.md`。
- [x] 3.5 在 Unity 中抽检 Medieval、Nature、Fantasy 各至少 3 个模型的实际尺度、落地高度与朝向；验证报告中的待验证项已更新为实测结论，异常模型不进入 Prefab 或场景。

## 4. URP 材质适配

- [x] 4.1 实现 Editor-only `VillageArtMaterialFactory`，在 `Assets/_Project/Art/Materials/Village/` 创建或更新项目拥有的 URP 材质；验证已有手工材质或不属于 manifest 的资源被视为冲突而不覆盖。
- [x] 4.2 建立有限的地面、道路、木材、石材、灰泥、屋顶、布料、金属、树皮、树叶、松针、花草、岩石和 Fantasy trim 材质映射；验证相同模型族复用材质，不复制无必要的材质实例。
- [x] 4.3 将 Medieval 平色语义、Nature 纹理和 Alpha Clipping 映射到 `Universal Render Pipeline/Lit`，并将 Fantasy 已批准的 4 张 BaseColor 映射到同一 Shader；Fantasy Normal/ORM/Unreal Normal 不导入、不参与材质，采用 BaseColor-only 加标量参数的最终方案。
- [x] 4.4 新增或重写正式 Village 材质测试，检查 Shader 支持、材质非空、`_BaseMap` 纹理存在、无 Built-in Shader、无粉色占位材质；运行测试并验证所有可见素材通过。
- [x] 4.5 在 Unity 中检查导入模型与材质预览、纹理完整性和透明排序，记录实际 Material、Texture、Renderer 与三角形计数；验证没有缺失纹理、粉色材质或阻断性 Console 错误。

## 5. 可复用村庄 Prefab

- [x] 5.1 实现 Editor-only `VillageArtPrefabFactory`，在 `Assets/_Project/Prefabs/Village/` 通过 Unity Editor API 创建或更新 manifest 内 Prefab；验证重复运行不创建副本、不覆盖未知 Prefab。
- [x] 5.2 创建 `Blacksmith`、`Inn`、`Stable` 和 `House_1`–`House_3` 建筑 Prefab（`House_4` 实测高度约 1.073 m，仅保留源资产审计并禁止进入正式场景），根下固定包含 `Visual`、`Collision`、`Anchors`；验证模型 Renderer 只位于 `Visual`，锚点为普通 `Transform`。
- [x] 5.3 创建 `MarketStand_1/2`、`Well`、`Bonfire_Lit`、`Workbench` 和 `Anvil` 主要交互 Prefab，提供适用的 `Entrance`、`Work`、`Interaction` 锚点；验证无交互注册中心、任务组件或运行时脚本。
- [x] 5.4 为树木、岩石、围栏、摊位、家具和生活道具创建可复用装饰 Prefab，保持共享 Mesh/Material；验证 Mug、Bottle、小工具、草花等装饰不包含通行 Collider。
- [x] 5.5 为建筑使用基础 Collider 组合、树干使用 CapsuleCollider、岩石使用 Box/SphereCollider、围栏使用逐段 BoxCollider；验证 Collision 子结构不阻塞入口并避免无差别 MeshCollider。
- [x] 5.6 新增 `VillagePrefabContractTests`，检查建筑与主要交互 Prefab 的层级、组件、锚点朝向、Collider 归属和共享资源；运行 EditMode 测试并验证缺失或错层时失败。

## 6. 幂等构建与验证工具

- [x] 6.1 实现菜单 `Tools/Hearthvale/Build Art Village`，在既有区域根下只操作 manifest 拥有的静态对象，保留地面、道路、出生点、灯光和相机根；验证未识别的手工对象不会被删除。
- [x] 6.2 实现存在冲突时的安全停止：目标路径被未知对象占用、Prefab 实例存在手工 override 或生成数量不稳定时报告具体路径并中止；验证冲突不会导致覆盖或部分删除。
- [x] 6.3 连续执行两次 `Build Art Village`，比较 manifest、区域对象、Prefab 实例和资源路径；验证第二次运行对象数量稳定、无重复 Prefab、无手工修改丢失。
- [x] 6.4 实现菜单 `Tools/Hearthvale/Validate Village`，检查场景加载、区域、基于实际 Collider 的 4/3/2 米净空、出生点、Prefab 契约、锚点站立半径与净空、URP 材质、纹理、缺失引用、相机、灯光和玩法组件，并分别报告 Visual Bounds 与 Collider 检查、输出可定位对象路径的报告。
- [x] 6.5 为构建/验证工具新增 EditMode 测试，覆盖二次执行幂等、所有权冲突中止、失败条件真实抛出和成功报告包含实测计数；验证测试不以硬编码通过字符串代替场景测量。
- [x] 6.6 在证据目录记录一次实际构建与一次实际验证的命令/菜单结果，列出工具实际修改和跳过的资源；验证报告与实际 Unity 状态一致。

## 7. 村庄区域美术整合

- [x] 7.1 保留 `Village.unity` 文件与 GUID `48d50c9e36743b5478872439d8aacf31`、80 × 80 米地面、既有区域根、道路对象名称、`PlayerSpawn` 和 Build Settings；验证场景不是重建产物且引用稳定。
- [x] 7.2 完成中央集市：沿广场边缘使用摊位、Well、Bonfire、农产品箱、包裹、桶和低矮生活道具形成开放中心；验证十字路口与 4 米主路净宽保持连续，中心区域为未来公共活动预留空间。
- [x] 7.3 完成农场：使用农舍、Stable、Fence、Hay、Cart 和 Apple/Carrot 箱形成生产院落，保留现有 `FarmPlot` 种植空间并使用现有地面/土壤材质与低矮田垄表现，不新增外部作物；验证 `SpurRoad_Farm` 与入口保持 3 米净宽、无围栏穿插或封闭。
- [x] 7.4 完成铁匠铺与酒馆：建筑入口面向道路，以砧、工作台、工具和金属杂物体现铁匠功能，以桌凳、招牌、灯和生活道具体现酒馆功能；验证 Work/Interaction 锚点贴地、朝向合理、具有 1 米站立半径与 2 米净空且不侵占道路。
- [x] 7.5 完成住宅区与四边森林缓冲：住宅实例保持围合感，生活道具靠墙布置；在既有林地基础上使用现有六种树木、0.8–1.25 倍尺度、旋转和交错疏密，在地图四边内侧新增连续自然森林缓冲带，并以现有无碰撞草、蕨和花补充层次；树冠可适度越过地面视觉边缘，但树干 Collider 必须位于地面内。外围森林只承担自然视觉边界；不可见的非 Trigger 安全 Collider 作为独立地图硬边界，并依据实际树干 Collider 验证树木和岩石不进入道路及出生点，树冠视觉范围单独记录。
- [x] 7.6 完成道路、地面、统一暖亮灯光与固定斜俯视主摄像机取景；依据实际 Collider 测量主路至少 4 米、支路至少 3 米、建筑/大型障碍至少 2 米，并验证 FOV 45、单一软阴影方向光且无摄像机控制脚本。
- [x] 7.7 将 `GreyboxMaterialTests.cs` 改写为正式材质/纹理完整性测试，将 `VillageLayoutTests.cs` 改写为分别测量 Prefab `Visual` 聚合 Bounds 与实际 Collider 占地的等价空间约束测试，并扩展 `VillageSmokeTests.cs` 的资源引用检查；运行相关 EditMode/PlayMode 测试并验证灰盒专属断言被等价替换而非删除、道路净宽不使用 Visual Bounds 判定。
- [x] 7.8 保持 `VillageBuildSettingsTests.cs` 与 `ProjectFoundationSettingsTests.cs` 的既有约束不变；运行测试并确认 Village GUID、唯一 Build 场景、依赖、URP 和 Input System 基线没有放宽。
- [x] 7.9 扩展 VillageLayoutTests.cs 验证四边均至少包含 10 棵边界树、边界树整体至少使用 4 个批准树种，且每棵边界树的实际树干 CapsuleCollider 完全位于 80 × 80 米地面 Collider 内；继续验证边界树与道路、建筑和出生点的实际 Collider 净距；森林视觉边界与独立安全 Collider 的职责分离。

## 8. 工程集成验证

- [x] 8.1 在 Unity `2022.3.62f3c1` 中运行全部 EditMode 与 PlayMode 测试，保存真实测试结果；验证无失败、无编译错误，且不是通过删除测试或放宽无关断言得到绿色结果。
- [x] 8.2 运行一次完整 `Build Art Village` 后执行 `Validate Village`，再运行测试；验证构建、验证和测试三层结果一致，所有失败均有具体对象或资源路径。
- [x] 8.3 关闭并重新打开 Unity 工程，加载 Village 并检查 Console、场景引用、材质、纹理、Prefab、灯光和相机；验证没有由本 Change 引入的缺失脚本、缺失资源、GUID 冲突或粉色材质。
- [x] 8.4 在 Scene View 和 Game View 实际检查六个区域、道路、玩家出生点、建筑入口、碰撞与锚点，检查悬浮、穿插、异常缩放和遮挡；人工于 2026-12-06 确认视觉验收通过，自动化截图不能替代人工判断。

## 9. 视觉证据、指标与文档

- [x] 9.1 从实际 Unity Scene View 或 Game View 生成 `village-overview.png`、`market.png`、`farm.png`、`smithy.png`、`tavern.png`、`residences.png` 和 `woodland-and-roads.png`；验证每张图来自当前工程画面且区域用途可对应。
- [x] 9.2 创建 `docs/evidence/phase1-village-art-integration/SCREENSHOTS.md`，为七张截图标注区域、视图类型和“实际截图，非概念参考图”；验证不存在外部概念图或生成图冒充验收证据。
- [x] 9.3 记录实际场景对象、Renderer、独立 Material、Texture、Mesh、三角形总数、单文件最大值与 Git 增量；只有在真实测量后才记录 Draw Call/FPS，否则明确标为未测量。
- [x] 9.4 复核四套原始压缩包 SHA-256、Git ignored 状态及未修改时间/内容；验证导入没有删除、改名、重打包或暂存原始归档。
- [x] 9.5 审核 `git diff --stat`、`git status --short` 和第三方文件体积；验证所有单文件低于 100 MiB，未擅自启用 Git LFS，并由人工决定实际增量是否在批准预算内。
- [x] 9.6 完成 `docs/THIRD_PARTY_ASSETS.md`、导入报告、验证报告和截图证据的一致性复核；仅在人工验收后更新已批准需要同步的 README/ROADMAP 状态，验证没有把 Proposal 状态误报为已实施。
- [x] 9.7 输出最终 Apply 报告，列明修改文件、实际执行的 Unity/测试/视觉验证、未验证项、风险、资源体积和下一步；在人工验收前保持 Change 未归档。

## 10. 地图边界安全 Collider

- [x] 10.1 将用户批准的空气墙需求写入 Proposal、Design、`village-presentation` Spec 与 Tasks，消除灰盒/正式美术规格中关于不可见边界的冲突；运行 `openspec validate --all --strict` 并在进入代码实施前确认通过。
- [x] 10.2 扩展 `VillageArtVillageBuilder` 预检与构建：创建或复用 `Village/Environment/SafetyBoundary` 四段不可见、非 Trigger、无 Renderer/Rigidbody/脚本的 BoxCollider，内表面动态对齐 Ground Collider，四角重叠闭合；对未知对象、异常组件和手工修改中止而不覆盖。
- [x] 10.3 扩展 `VillageArtVillageValidator`，验证安全边界对象数量、组件白名单、高度、地面外缘对齐、四角闭合、道路/出生点/入口/锚点净空，并在报告中记录安全 Collider 数量。
- [x] 10.4 扩展 EditMode 自动化测试，逐项验证安全边界物理闭合、不可见组件约束、与 Ground Bounds 对齐及内部空间不收缩；保留道路 4/3、建筑/大型障碍 2 米和出生点净距回归断言。
- [x] 10.5 在 Unity 中执行编译、首次 Build、第二次 Build 和 Validate；验证首次记录新增 Transform/Collider 数量，第二次 `AlreadyCurrent=True`、场景 SHA 稳定且无重复对象。
- [x] 10.6 执行全部有效 EditMode 与 PlayMode 测试，关闭并重新打开 Village，检查场景、Prefab、材质、纹理、GUID、缺失组件、Lightmap/光照与安全 Collider 引用；完成 `.meta` 缺失、无效和重复 GUID 审计。
- [x] 10.7 更新 `BUILD_EVIDENCE.md`、`VILLAGE_VALIDATION_REPORT.md`、`APPLY_AUDIT.md`、`SCREENSHOTS.md`（说明空气墙不影响已有人工视觉截图）及必要指标，运行最终 `openspec validate --all --strict`；不 archive、commit 或 push。
## 后续工作流

- 人工审核 Apply 的测试结果、Game View/Scene View 视觉证据、授权记录和 Git 资源范围。
- 人工验收通过后使用 OpenSpec 归档 `phase1-village-art-integration`，并重新运行相关 strict validation。
- 归档与 Git 提交须获得用户明确授权；未获授权不得 commit 或 push。
- 玩家控制、NPC/寻路和角色动画留待各自 OpenSpec Change，不在本 Change 追加实现。





