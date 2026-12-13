# Tasks

## 1. 前置条件与基线

- [x] 1.1 核验 `phase1-engineering-regression-guards` 已人工验收并独立归档：检查归档目录、`23/23` 任务、实际测试证据和人工验收记录，确认它未与本 Change 混合归档；用 `openspec status`、归档文件与证据索引复核后保留结论，不重复 Archive。
- [x] 1.2 记录 Apply 基线：Git HEAD、`git status --short --branch`、OpenSpec 状态、归档后正式 Specs 兼容性复核结果、Unity `2022.3.62f3c1`、URP `14.0.12`、Input System `1.14.2`、正式场景 GUID `48d50c9e36743b5478872439d8aacf31`、源 Demo GUID `a6c782db10356fe4a93dd4985d7c143a`、源 FBX GUID `8e590819e6512cd4687400d3587d8f0e`、Build Settings、第三方文件数/字节数/最大文件及授权来源；将结果写入 `docs/evidence/phase1-village-scene-replacement/BASELINE.md`，并逐项用只读命令或文件统计复核。
- [x] 1.3 将当前正式 `Assets/_Project/Scenes/Village.unity` 与 `.meta` 快照备份到 `docs/evidence/phase1-village-scene-replacement/backup/`，备份文件使用非 `.unity` 扩展名并记录 SHA-256、Git HEAD、当时 Git 状态和 Runtime 绑定摘要；重新读取备份并比对哈希，同时确认 Unity 未把备份导入为场景。
- [x] 1.4 建立 `docs/evidence/phase1-village-scene-replacement/` 的证据索引和回滚说明，列出基线、迁移、静态测量、截图、运行时、工程重开和 Git 审计证据路径；验证索引中的每个计划路径与任务产物命名一致，且说明恢复备份和撤销本 Change 窄改动的方法。

## 2. 第三方资源隔离与完整性

- [x] 2.1 通过 Unity Editor 将 `Assets/Low Poly Fantasy Village/` 整体迁移到 `Assets/ThirdParty/OccaSoftware/LowPolyFantasyVillage/`，保持原作者目录关系、全部源文件、`.meta` 与 GUID；在迁移前后生成文件清单并验证文件数 `244`、总字节数 `21,206,814`、最大文件约 `18.2 MB`、无重复 GUID 或孤立 `.meta`。
- [x] 2.2 迁移后验证源 Demo GUID、源 FBX GUID 及其相关引用不变，`Samples/Demo/Scene/Village.unity` 可独立打开，完整场景实例、相机和灯光与迁移前一致；将旧路径、新路径、GUID 对照、引用检查和源文件哈希写入证据文档。
- [x] 2.3 更新 `docs/THIRD_PARTY_ASSETS.md`，记录显示名 `Low Poly Fantasy Village Environment`、包 ID `com.occasoftware.low-poly-fantasy-village`、版本 `0.1.0`、作者 OccaSoftware、Unity `2022.3`/URP 基线、Asset Store 权威获取来源、Standard Unity Asset Store EULA 条款入口、Extension Asset 属性、免费获取事实、明确再分发限制、正式使用范围、文件数、字节数、最大文件和 Git 策略；明确免费获取不等于 CC0 或允许公开再分发，并逐项用迁移证据复核，不得伪造内嵌许可证文本。
- [x] 2.4 审计迁移产生的 Git 范围：检查当前未跟踪 `Assets/Low Poly Fantasy Village/` 与目标 `Assets/ThirdParty/OccaSoftware/LowPolyFantasyVillage/` 的新增、删除、重命名和 `.meta` 配对，确认没有修改 `Packages/`、`ProjectSettings/`、URP 配置、Input System、第三方源码或 Demo Scene，确认未启用 LFS 且未暂存无关或受限文件；将命令摘要和差异结论写入资源审计证据。
- [x] 2.5 建立精确 `.gitignore` 规则和可复现本地导入说明：受限原始资源及含实际资产数据的派生文件保持未跟踪，说明记录显示名、作者、版本、来源、EULA、目标路径、必要 Scene/FBX GUID、依赖与迁移步骤；重新按文档演练路径和引用恢复流程，并确认规则不误忽略 `Assets/_Project/` 自研资源。

## 3. 正式场景替换与功能布局

- [x] 3.1 通过 Unity Editor API 在正式 `Village.unity` 中替换旧美术内容，建立唯一 `Village/AuthorLayout/Visual/FullScene` 实例并保留场景路径、GUID、Build Settings 首位与单场景策略；加载正式场景并验证只存在该完整场景实例、无缺失引用、没有 Additive Demo 依赖。
- [x] 3.2 按作者实际布局建立 `Landmarks/Market`、`Landmarks/Farm`、`Landmarks/Smithy`、`Landmarks/Tavern`、`Landmarks/Residences` 与 `Environment/Woodland`，复用既有广场、建筑、庭院、绿地、桥和林带；在 `LAYOUT_MAPPING.md` 记录区域路径、视觉依据、映射限制和实际坐标范围，并在 Scene/Game View 中确认六区不依赖层级名仍可辨认。
- [x] 3.3 建立 `Spawn/PlayerSpawn` 于正式入口或可通行起点附近的开放地面，记录世界坐标、朝向、承载面高度与周边范围；在 Scene View 和静态场景检查中确认它位于可行走区域、未进入墙体/水域/树体/装饰物，且没有 CharacterController 或玩家控制组件。
- [x] 3.4 在对应 `Landmarks/<Area>/Anchors` 下建立恰好 17 个固定名称锚点：`FarmHouseEntrance`、`FarmStableEntrance`、`MarketBonfire`、`MarketStall01` 至 `MarketStall04`、`MarketWell`、`ResidenceEntranceA` 至 `ResidenceEntranceC`、`SmithyAnvilWork`、`SmithyEntrance`、`SmithyWorkbenchWork`、`TavernEntrance`、`TavernTable01`、`TavernTable02`；验证每个对象只有普通 `Transform`，并在锚点表中记录坐标、朝向、承载面、交互目标和缺失专用模型时的语义映射。
- [x] 3.5 为作者布局、六个功能区域、`PlayerSpawn`、固定视觉源和 17 个锚点新增或演进 EditMode 场景完整性测试，覆盖唯一 FullScene、稳定路径、区域可解析、锚点名称与组件约束；运行目标测试并确认旧地图对象数量或 `80 x 80 m` 不再被断言为必要条件。
- [x] 3.6 同步 `docs/TDD.md`、`docs/DECISIONS.md` 与 `README.md` 中正式场景身份、作者布局所有权、功能区域和锚点结构；用文档内路径、层级图和实际场景检查结果复核，确保不把未来地点注册或玩法系统描述为已实现。

## 4. 碰撞、安全边界与空间净空

- [x] 4.1 在正式 FullScene 实例层禁用 FBX 自动生成的 MeshCollider，并在 `Environment/Collision` 与各 `Landmarks/*/Collision` 建立项目拥有的地面、道路和建筑静态 Collider 代理；验证所有导入 MeshCollider 均不参与正式玩法碰撞，代理无 Renderer/Rigidbody/运行时脚本，且地面与连续道路可站立。
- [x] 4.2 为水域、桥梁、悬崖、围栏、树干和大型障碍建立与视觉位置匹配的静态代理，排除草花和小型装饰的无意义阻挡；验证桥面连续、桥两端连通道路、水域不可直接穿越，且不存在悬空 Collider、未闭合缝隙或错误 Trigger。
- [x] 4.3 按新地图实际可达外缘建立 `Environment/SafetyBoundary`，使用启用、非 Trigger、互相重叠闭合的不可见 Collider，禁用 Renderer、Rigidbody 和运行时脚本；验证边界保留 PlayerSpawn、道路、桥、入口与全部锚点的内圈净空，不重建旧 `80 x 80 m` 边界。
- [x] 4.4 演进 `VillageArtVillageValidator` 并新增静态空间测试，分别测量 Visual Bounds 与 Collider Bounds，验证锚点距承载面不超过 `0.15 m`、至少 `1 m` 站立半径、`2 m` 障碍净空，以及 Spawn/道路/桥/入口的静态净空；为缺失、悬浮、阻挡和边界断口构造失败用例并确认可定位到具体对象。
- [x] 4.5 生成 `COLLISION_ANCHOR_MEASUREMENTS.tsv` 和静态验证报告，列出实际 Collider 计数、桥/水/边界检查、17 个锚点坐标/朝向/净空及 Spawn 检查；报告明确本轮未安装 AI Navigation、未烘焙 NavMesh、未实现 CharacterController，因此不代表实际角色移动或 NPC 寻路通过。

## 5. World Runtime 场景迁移

- [x] 5.1 检查 `WorldTimeConfig` 与 `DayNightCycle` 后保持 `WorldClock`、`WorldTimeController`、`TypedEventBus`、`WorldBootstrap`、`WorldRuntimeSession`、`DayNightCycle`、`RuntimeDebugUI` 和 `RuntimeScenePolicy` 的核心架构；将主光方向在所有时间样本中固定，配置暖橙黄色白天、深蓝色夜间及足够环境可见度，并把 `WorldRuntimeVillageInstaller` 的旧美术锚点适配到新 NightSockets；按人工批准新增固定 `10x` 档位且保持既有 `1x/2x/4x` 语义。通过测试确认时间、事件、暂停、倍率、预览与 UI 业务语义未变；若配置无法满足，停止并报告是否确需修改核心契约。
- [x] 5.2 在正式场景建立唯一 `Camera/VillageCamera`、`Lighting/Directional Light`、`Lighting/NightFill`、`Lighting/NightSockets`、`Lighting/NightLights`、`WorldRuntime/DayNightCycle`、`DebugCanvas` 与 `EventSystem`；用验证器确认恰好一个 Bootstrap、时间控制、主相机、EventSystem、Debug UI 和权威时间推进来源，且运行时组件只存在于批准路径。
- [x] 5.3 从新场景实际 Game View 审核并设置固定斜俯视相机位置、旋转、FOV、Audio Listener，以及固定主光方向、昼夜光色、强度、Trilight 环境色、NightFill、两盏局部灯和 `RenderSettings` 基线；编辑态保存值必须保证场景可直接辨认，不得保留覆盖整屏的序列化雾效。最终值写入验收记录，并复核 `00:00`、`06:00`、`08:00`、`12:00`、`18:00` 的方向一致、颜色语义和午夜可读性及场景重载后值可恢复，确认相机无输入、跟随、切换或控制器逻辑。
- [x] 5.4 扩充并演进 EditMode/PlayMode Runtime 集成测试，覆盖新层级绑定、安装器幂等与冲突拒绝、唯一运行时根、初始 Day 1 `08:00`、时间推进、暂停/恢复、`1x/2x/4x/10x` 倍率、固定 `Speed10xButton` 引用、Preview 进入/退出、五个时间点固定方向、暖色白天、深蓝午夜、`23:59` 至 `00:00` 连续过渡、午夜可读性和 Shutdown 基线恢复；删除或改写仅要求方向变化的失效断言，运行目标测试并确认既有 World Runtime 业务测试仍通过。
- [x] 5.5 更新 `docs/TDD.md`、`docs/DECISIONS.md` 和 `README.md` 中的 Village Runtime 挂接路径与兼容边界；按文档描述的安装/验证入口实际检查一次，确认文档没有暗示 Runtime 架构被重写或双模式摄像机、NPC 已实现。

## 6. 旧工具、验证器与规格演进

- [x] 6.1 让 `VillageArtVillageBuilder` 在写入前识别 replacement scene 所有权并失败关闭，错误信息说明旧地图生成器不能接管正式场景；通过测试记录执行前后场景 SHA-256、对象数、Prefab、材质和 GUID 不变。
- [x] 6.2 演进 `VillageArtVillageValidator`，保留场景身份/GUID、Build Settings、URP 材质/纹理、缺失引用、唯一 Camera/Bootstrap/EventSystem、生命周期和 17 锚点等通用检查，将旧 `80 x 80 m`、旧道路网络、旧 Prefab `Visual/Collision/Anchors` 内部结构和旧对象数量检查替换为新集成层级、作者视觉源、代理碰撞和实际范围检查；运行验证器并确认失败项包含对象/资源路径。
- [x] 6.3 更新 `VillageArtToolingTests`、`VillageLayoutTests`、`VillagePrefabContractTests`、`VillageSmokeTests` 等依赖旧地图夹具的测试，保留仍有效的通用业务断言，并为 Builder 拒绝、Validator 静态碰撞/锚点、唯一 Runtime 与正式场景加载补充用例；运行相关 EditMode/PlayMode 测试并确认没有通过删除有效测试规避要求。
- [x] 6.4 同步 `docs/ROADMAP.md` 的当前阶段完成项、`docs/TDD.md` 的场景/工具架构、`docs/DECISIONS.md` 的替换所有权与静态碰撞决策、`README.md` 的打开/验证入口和第三方资源说明；逐项依据实际命令与证据复核，且不修改历史归档或正式 Specs。

## 7. 集成交付验收

- [x] 7.1 运行 Unity `2022.3.62f3c1` 非交互源码编译和正式 `Village.unity` 加载，保存日志、退出码和 Console 摘要；确认无 C# 编译错误、缺失脚本、缺失资源、重复场景、GameObject 初始化异常或 Runtime 启动错误。
- [x] 7.2 执行材质、Shader、纹理、Prefab、FBX、Collider 与场景引用完整性审计，统计 Renderer/Material/Texture/Collider 数量并检查粉色材质、空贴图、错误 URP Shader 和丢失引用；保存机器可复核的验证报告及 Console 证据。
- [x] 7.3 从替换后的正式场景实际 Game View 截取完整新证据集：新村庄全景、居民近地视角、Market/Farm/Smithy/Tavern/Residences/Woodland 六类功能区域、`00:00`/`06:00`/`08:00`/`12:00`/`18:00` 五个光照时刻及夜间 Bonfire/Lantern；另截取 Pause/Resume、`1x/2x/4x/10x`、四时刻 Preview 与 Exit Preview UI，以及 Scene View 中的 Collider、安全边界和 17 锚点。记录分辨率、采集时间、相机或 Scene View 参数、场景 GUID 和“实际截图，非概念参考图”，并确认没有使用 Demo、概念图、旧 Village 或未实现画面；居民近地视角标明为临时取景，不得冒充玩家控制器。
- [x] 7.4 运行最终静态布局、碰撞、安全边界、PlayerSpawn 与 17 锚点验证，复核 `COLLISION_ANCHOR_MEASUREMENTS.tsv` 中实际测量值；在所有失败项清零后再进入运行时验收，并在结论中保留“非 CharacterController/NavMesh 验收”的限制。
- [x] 7.5 在正式场景执行 World Runtime 自动验收，验证初始化、时间推进、暂停/恢复、`1x/2x/4x/10x`、午夜、Dawn/Noon/Dusk 和 Exit Preview；证明 `00:00`/`06:00`/`08:00`/`12:00`/`18:00` 的主光世界方向保持一致，白天呈暖橙黄光色，午夜呈深蓝光色并通过强度、Trilight 环境光与 Bonfire/Lantern 保持基本可读；保存 PlayMode 结果和最终截图对应的状态证据，确认场景重置后无残留覆盖或重复实例。
- [x] 7.6 由人工在实际 Game View 中点击 Pause/Resume、`1x/2x/4x/10x` 倍率、四个 Preview 与 Exit Preview，检查 `23:59` 至 `00:00` 的颜色、强度与环境光连续过渡、主光方向不跳变、午夜可读性、Bonfire/Lantern 可见性及 Console 异常；记录实际点击结果，不以 `Button.onClick.Invoke()` 自动化结果替代人工点击证据。
- [x] 7.7 验证场景退出、卸载与重新加载生命周期，检查事件订阅、UI、灯光状态、时间覆盖、Runtime 会话和临时对象被清理，加载后无监听器重复、缺失引用或第二套 Runtime 根；运行场景生命周期测试并复核 PlayMode 日志。
- [x] 7.8 运行完整 EditMode 与 PlayMode 测试套件，汇总总数、通过、失败、跳过和耗时；确认既有通用测试、World Runtime 测试及新增场景适配测试全部通过，并保存 XML、日志、退出码和 SHA-256。用户明确批准以交互式 Unity Test Runner 汇总结果替代 XML 导出，测试汇总记录于 `TEST_RESULTS.md`。
- [x] 7.9 检查 Build Settings 仍以正式 `Village.unity` 为首个场景且没有意外场景，重开 Unity 工程后复核场景 GUID、`.meta`、第三方引用、Runtime 绑定、URP/Input System 版本和 Console；把工程重开前后检查结果写入验证报告。
- [x] 7.10 完成最终资源授权与 Git 范围审计：确认包身份、来源、Standard Unity Asset Store EULA 与 Extension Asset 限制，明确免费获取不等于 CC0 或公开再分发，验证精确 `.gitignore` 和可复现的本地导入说明，核对文件数/字节数/最大文件、受限原始资源未进入跟踪范围、未启用 LFS、无 `Packages/`/`ProjectSettings/` 意外改动、无暂存、commit 或 push；在 `VERIFICATION_REPORT.md` 汇总实际执行项、结果、遗留风险、文件清单与回滚路径。
- [x] 7.11 将全部自动、人工和视觉证据整理到 `docs/evidence/phase1-village-scene-replacement/`，按 Proposal/Design/Delta Specs 建立 Requirement-Scenario 追踪矩阵；确认每项通过均有可复核证据后停止，等待人工审核，不进入 Archive 或 Git 提交。

## Workflow follow-up

## 8. 夜间地标可视模型补充

- [x] 8.1 在 `VillageReplacementSpatialInstaller` 中通过 Unity Editor API 幂等创建或复用 `Village/Landmarks/Market/Art/HV_Market_Bonfire` 与 `Village/Landmarks/Tavern/Art/HV_Tavern_Lantern`，来源固定为 `Assets/_Project/Prefabs/Village/Bonfire_Lit.prefab` 与 `Lantern_Wall.prefab`；禁用两个实例内全部 Collider，不增加 Light、Camera、Rigidbody 或运行时脚本。
- [x] 8.2 调整 replacement scene 的 NightSocket 解析，使视觉地标与语义锚点可以同时存在；篝火模型与 `MarketBonfire` 对齐，壁灯模型采用用户人工确认的墙面位置与朝向，Lantern 局部灯同步到模型位置；保持四灯 allowlist 和 Runtime 架构不变。
- [x] 8.3 扩充 EditMode 测试，验证两个 Prefab 来源 GUID、稳定路径、单实例、位置、禁用 Collider、无额外 Light/运行时组件及重复安装幂等；运行目标 EditMode、完整 EditMode/PlayMode、Validator 和场景加载验证。
- [x] 8.4 按用户当前指令取消截图及截图证据更新；用户已在 Unity 中人工运行查看 Market 与 Tavern 地标并确认通过；完成必要追踪文档与 strict validation 收尾。

- 人工审核通过后，先确认本 Change 的正式 Specs 同步范围与归档条件，再单独 Archive `phase1-village-scene-replacement`。
- Archive 后重新运行 OpenSpec strict validation，并核对正式 Specs、历史归档和证据索引。
- 仅在用户另行授权后执行 Git `add`、commit 和 push；届时继续排除无关脏文件，不启用 LFS。
