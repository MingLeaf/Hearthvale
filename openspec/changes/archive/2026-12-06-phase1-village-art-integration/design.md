# Design

## Context

本设计承接 `proposal.md - Why`，只覆盖 Proposal 阶段的方案论证，不代表已进入 Apply。

当前可复用的工程事实：

- Unity `2022.3.62f3c1`、URP `14.0.12`、Input System `1.14.2` 已验收；本 Change 不升级版本或修改管线架构。
- `Assets/_Project/Scenes/Village.unity` 的 GUID 为 `48d50c9e36743b5478872439d8aacf31`，是 Build Settings 中唯一且索引为 0 的场景。
- Village 采用 80 × 80 米地面，现有路径为 `Village/Environment/{Ground,Roads,Woodland}`、`Village/Landmarks/{Market,Farm,Smithy,Tavern,Residences}`、`Village/Markers/PlayerSpawn`、`Village/Lighting/Directional Light` 与 `Village/Camera/VillageCamera`。
- 当前功能区域位置约为：农场 `(-25, 0, 22)`、铁匠铺 `(20, 0, 11)`、酒馆 `(-21, 0, -11)`、住宅区 `(19.5..26.25, 0, -17..-24)`；中央道路在原点附近交叉。
- 道路净宽当前已被测试约束为主路 4 米、支路 3 米；建筑和大型障碍净距为 2 米。正式美术必须保留这些约束。
- 现有 EditMode 测试包含灰盒材质数组、灰盒建筑 `/Walls` 路径、名为 `Trunk` 的临时树以及固定场景层级；PlayMode 测试要求单一 `Village` 根、URP Renderer、单一软阴影方向光、主摄像机 FOV 45 和场景内无 `MonoBehaviour`。
- `download/` 已被 Git 忽略，四套压缩包当前均未被跟踪；Proposal 阶段未解压、导入或修改原始归档。

## Goals / Non-Goals

**Goals:**

- 提供一份基于实际操作 ZIP 条目、许可证文本、文件清单和抽样模型元数据的资源选型依据。
- 在保留 Village GUID、80 × 80 米地图、既有区域和 `PlayerSpawn` 的前提下，把灰盒区域替换为统一 Low Poly 正式基础美术。
- 用有限的自研材质、Prefab 和 Editor 工具建立可复用、可重复执行、可测试的场景构建方式。
- 保持道路、出生点、碰撞和场景引用对后续玩家与 NPC 功能的可用性。
- 提供真实、可追溯、可区分“实际截图”和“概念参考图”的验收证据方案。

**Non-Goals:**

- 不导入 Ultimate Animated Character Pack 的角色或动画。
- 不建立角色控制器、NPC、NavMesh、AI、时钟、昼夜、EventBus、交互框架、UI、音效、经济、对话或存档系统。
- 不建立通用关卡编辑器、运行时资源加载框架、Addressables、复杂渲染特性或自定义 Shader 框架。
- 不把 Apply 后待验证的资产格式、尺寸、Pivot、材质或渲染结果在 Proposal 阶段宣称为已通过。

## Static Resource Investigation

### Archive identity and licensing

| Archive | Compressed bytes | Uncompressed bytes | ZIP entries / files | SHA-256 |
|---|---:|---:|---:|---|
| `Fantasy Props MegaKit[Standard].zip` | 150,213,360 | 162,871,281 | 523 / 517 | `8B6F7E806D222E585478F0E1BDC6B271BBC7BC6F84DD6AF8CA703A7C64F0CB1E` |
| `Medieval Village Pack.zip` | 8,759,271 | 38,657,787 | 178 / 178 | `BD52B3C6CFC21D3D14993EF05E6AB7F943905C8DD5EBE356513BC37120046D28` |
| `Stylized Nature MegaKit[Standard].zip` | 104,088,529 | 122,116,746 | 459 / 454 | `298F6732B872E4CF7B30E6E7ABF9641C7F6DC6B326DF37AC089533ED7E3D58C9` |
| `Ultimate Animated Character Pack.zip` | 76,506,651 | 351,580,695 | 264 / 264 | `A110049B6ADE0EDC5E155F76ED720126097E8CB834FF8AE44E2085D0A845E3D6` |

四套资源的许可证文本一致标明作者为 `@Quaternius`，授权为 `CC0 1.0 Universal`。CC0 允许商业使用和再分发，法律上不要求署名；项目仍保留许可证文本并在 `docs/THIRD_PARTY_ASSETS.md` 记录作者与感谢信息。

没有发现压缩包内存在明确版本号。Medieval 与 Character 仅使用文件名，Nature 与 Fantasy 明确标注为 Standard 免费版；文档必须以文件名、Standard 标识和 SHA-256 作为复核身份，不得虚构版本号。

### Directory and format inventory

| Archive | Directory structure | Formats and counts |
|---|---|---|
| Medieval Village Pack | `Buildings/{Blends,FBX,OBJ}`、`Props/{Blends,FBX,OBJ}`、根目录许可证与预览图 | 44 FBX、44 Blend、44 OBJ、44 MTL、1 JPG、1 License 文本 |
| Ultimate Animated Character Pack | 根级 `Blends`、`FBX`、`glTF`、`OBJ`、许可证与预览图 | 52 FBX、52 Blend、52 glTF、53 OBJ、53 MTL、1 PNG、1 License 文本 |
| Stylized Nature MegaKit Standard | `FBX`、`FBX (Unity)`、`glTF`、`OBJ`、`Textures`、许可证与预览图 | 136 FBX（普通版与 `FBX (Unity)` 各 68）、68 OBJ、68 glTF、68 MTL、68 BIN、40 PNG、4 JPG、1 INI、1 License 文本 |
| Fantasy Props MegaKit Standard | `Exports/{FBX,glTF,OBJ}`、`Textures`、`Normals-UnrealEngine`、许可证与预览图 | 94 FBX、94 OBJ、94 glTF、94 MTL、94 BIN、43 PNG、3 JPG、1 License 文本 |

Nature Standard 明确仅含 `68/116` 个模型，Fantasy Standard 也只含部分模型；两者均不包含官方 Unity URP 工程或 Source 版自定义 Shader。该限制已纳入材质自研方案。

### Static technical findings

- 抽检四套 FBX 均为 `Kaydara FBX Binary`，文件版本 `7400`。Unity `2022.3.62f3c1` 应可直接导入；实际导入结果仍须在 Apply 验证。
- 抽检 Medieval Blend 文件为 Blender `2.79` 格式；Nature/Fantasy 的 OBJ MTL 注释显示由 Blender `4.0.2` 等版本导出。项目以 FBX 为主，不依赖 Blender。
- OBJ 抽检为 Y-up，多数模型底部接近 `y=0`，但 Pivot、局部原点和朝向不一致。Unity FBX 导入后的真实包围盒、轴转换、比例和入口朝向必须逐一验证。
- Medieval 使用平色 MTL，未发现外部位图纹理，适合映射为项目控制的 URP Lit 平色材质。
- Nature MTL 含绝对纹理路径，例如 `C:/Bark_NormalTree.png`；不能依赖其自动解析，必须在 Unity 中重映射到选定纹理。
- Nature 树叶、草和部分花使用带透明信息的 PNG；应优先使用 URP Alpha Clipping，只有在实际验证确有必要时才切换透明队列，以减少排序问题。
- Fantasy MTL 引用 `BaseColor`、`Normal` 与独立 `ORM` 纹理。URP Lit 不直接按该 ORM 布局消费 AO/Roughness/Metallic；本 Change 只导入已批准的 4 张 BaseColor 纹理，不导入 Normal/ORM/Unreal Normal；采用 BaseColor-only 加标量材质参数，不写自定义 Shader。
- Nature 抽检纹理包括 Bark 2048²、Leaves 1024²、Grass 512²；Fantasy trim BaseColor 为 2048²。实际压缩与显存开销在 Apply 导入后记录。
- `TwistedTree_1` 静态包围盒约 `13.52 × 16.73 × 11.55` 米，相对村庄尺度过大，本轮不选。
- Fantasy `Chest_Wood.fbx` 为约 10.9 MB 的异常大文件，本轮排除，避免不必要的 Git 与导入成本。
- 抽样静态尺寸只用于选型：Blacksmith 约 `3.89 × 3.00 × 3.28` 米，Inn 约 `4.03 × 3.49 × 4.02` 米，CommonTree_1 约 `4.31 × 7.26 × 4.58` 米，Pine_1 约 `4.94 × 7.32 × 4.54` 米，Workbench 约 `2.02 × 0.89 × 1.02` 米，Table_Large 约 `2.85 × 0.81 × 1.10` 米。以上是 OBJ 静态包围盒抽样，不是 Unity 验收数据。
- Character 包抽检 `Worker_Male.gltf` 为 glTF 2.0，含 1 个 Mesh、6 个 Material、1 个 Skin 和 17 个动画，包括 Idle、Walk、Walk_Carry、Run、Run_Carry、SitDown、StandUp、PickUp、Punch、Roll、Death、Victory 等。本轮只记录，不导入。

### Selected asset inventory

以下清单是 Apply 的计划清单。若某模型在 Unity 中无法正确导入、比例不适用或造成验收失败，可在不改变 Specs 和验收行为的前提下删减或替换为同包已调查的等价模型；每次替换必须更新文档和报告。

**Medieval Village Pack：22 FBX**

- 建筑：`Blacksmith`、`Inn`、`House_1`、`House_2`、`House_3`、`Stable`（`House_4` 测量高度约 1.073 m，保留导入审计但排除正式场景）
- 道具：`MarketStand_1`、`MarketStand_2`、`Fence`、`Well`、`Cart`、`Hay`、`Barrel`、`Crate`、`Bench_1`、`Bench_2`、`Bonfire_Lit`、`Bag_Open`、`Cauldron`、`Bags`、`Package_1`

**Stylized Nature MegaKit：16 个 `FBX (Unity)` 模型与 9 个纹理**

- 植被：`CommonTree_1`–`CommonTree_3`、`Pine_1`–`Pine_3`、`Bush_Common`、`Bush_Common_Flowers`、`Fern_1`、`Grass_Common_Tall`、`Grass_Wispy_Tall`、`Flower_3_Group`、`Flower_4_Group`
- 岩石：`Rock_Medium_1`、`Rock_Medium_2`、`Pebble_Round_1`
- 纹理：`Bark_NormalTree.png`、`Bark_NormalTree_Normal.png`、`Leaves_NormalTree_C.png`、`Leaf_Pine_C.png`、`Leaves.png`、`Flowers.png`、`Grass.png`、`Rocks_Diffuse.png`、`PathRocks_Diffuse.png`

**Fantasy Props MegaKit：19 FBX 与 4 个 BaseColor 纹理**

- 铁匠铺：`Anvil`、`Anvil_Log`、`Workbench`、`WeaponStand`、`Whetstone`、`Pickaxe_Bronze`、`Axe_Bronze`、`Bucket_Metal`
- 农场：`FarmCrate_Empty`、`FarmCrate_Apple`、`FarmCrate_Carrot`
- 酒馆/集市/街道：`Table_Large`、`Chair_1`、`Stool`、`Mug`、`Bottle_1`、`Lantern_Wall`、`Pot_1`、`Banner_1`
- 纹理：`T_Trim_Cloth_BaseColor.png`、`T_Trim_Furniture_BaseColor.png`、`T_Trim_Metal_BaseColor.png`、`T_Trim_Props_BaseColor.png`

合计 57 个 FBX、13 个纹理、3 份 License，共 73 个源文件、27,529,020 字节（约 26.25 MiB）。上述路径与条目已逐一在 ZIP 中确认存在。

### Character pack investigation only

本轮不导入 Character 包。后续玩家控制或 NPC Change 可优先调查 `Worker_Male`、`Worker_Female`、`Chef_Male`、`Chef_Female`、`Casual_*`、`Cow` 与 `Pug`；实际角色身份、骨骼、动画和材质必须在对应 Change 中验证。

### Volume and Git strategy

- 73 个选定源文件的字节合计为 27,529,020；连同 Unity `.meta`、自研材质、Prefab、Editor 工具、测试、文档和 7 张截图，预计 Git 净新增体积约 35–55 MB。该范围是规划估算，Apply 必须按实际 Git diff 统计。
- 所有选定单文件均低于 100 MiB。本 Change 不启用 Git LFS；若 Apply 的实际增量明显超出批准范围，先报告再决定是否单独审批 LFS。
- 原始 `download/` 压缩包保持只读和 Git ignored；只将选定 FBX、纹理与许可证纳入 `Assets/ThirdParty/Quaternius/`。

## Decisions

### D1: Preserve scene identity and authored spatial constraints

保持 `Village.unity` 文件、GUID、Build Settings 顺序和现有区域根，不重建场景。只在批准范围内调整模型位置、旋转、材质、灯光色彩和摄像机取景。

选择原因：已有自动测试和后续玩法都将消费当前场景路径与空间结构；重建场景会增加 GUID、引用和布局回归风险。

替代方案：新建正式场景并替换 Build Settings。该方案会破坏稳定 GUID 和既有引用，不采用。

### D2: Import only the selected FBX and dependent textures

目录拟为：

```text
Assets/ThirdParty/Quaternius/
  MedievalVillagePack/
    Models/{Buildings,Props}/
    License.txt
  StylizedNatureMegaKit/
    Models/
    Textures/
    License_Standard.txt
  FantasyPropsMegaKit/
    Models/
    Textures/
    License_Standard.txt
```

不导入 Blend、OBJ、glTF、BIN、MTL、示例工程、预览图或未选模型。Nature 优先使用 `FBX (Unity)` 变体；所有源文件由 Unity Editor 创建 `.meta`，不修改第三方源内容。

模型导入基线：保留文件单位并先按 1 Unity unit = 1 米校验，禁用动画、读写和自动 Collider 生成；只有测量证明单位不一致时才针对模型调整 `globalScale`。模型压缩默认关闭或使用保守设置，最终以视觉和拓扑验证为准。

选择原因：Unity 原生 FBX 工作流稳定、无需 Blender，并且可把仓库体积限制在实际场景需求内。

### D3: Preserve the existing village plan and dress it by zone

场景保留现有地面和道路对象名称及尺寸，只更新为正式 URP 地面/道路材质。在各既有区域根下新增工具拥有的 `Art` 子根，正式内容按下列原则摆放：

- 中央集市：MarketStand_1/2、Well、Bonfire、农产品箱、包裹与桶沿广场边缘形成开放中心，保留足够的未来社交活动空间。所有摆设位于主路 4 米净宽之外，不封闭十字路口。
- 农场：House_2 作为农舍实例，Stable、Fence、Hay、Cart、农场箱与 Apple/Carrot 道具形成有边界的生产院落；保留现有 FarmPlot 种植空间，使用现有土壤/地面材质和低矮田垄几何表达作物区，不新增外部农作物资源，不阻断 `SpurRoad_Farm`。
- 铁匠铺：Blacksmith 建筑面向道路，Anvil、Anvil_Log、Workbench、工具、金属桶与 Whetstone 形成明确的室外工作场，入口和工作锚点朝向支路。
- 酒馆：Inn 面向道路，Table_Large、Chair_1、Stool、Mug、Bottle_1、Lantern_Wall、Cauldron 与 Banner_1 形成室外生活与识别区域，入口和桌区保持可达。
- 住宅区：House_1–House_3 实例保持围合感（House_4 因实测比例异常仅保留源资产审计），Barrel、Crate、Bags、Bench 等低矮生活道具靠墙布置，避免侵占净距与视线。
- 林地：至少 32 个 CommonTree/Pine 实例围绕村庄边界及非通行区域分布；另在地图四边内侧形成约 62 棵树的自然森林缓冲带，混合六种树木、旋转、0.8–1.25 倍尺度、位置交错和有变化的疏密，不使用等距行列。森林缓冲带使用现有树木及无碰撞 Grass/Fern/Flower 补充层次，以树冠适度越过地面视觉边缘、树干 Collider 留在地面内的方式弱化方形断崖感；不扩张地图、道路或功能区域，也不添加额外山体资源。外围森林只承担自然视觉边界，不替代物理边界。
- 道路：不引入会侵入道路的大型 Path_Rock 模型；可在道路边缘使用低矮贴图变化或不碰撞装饰。地面/道路尺寸和道路连接名称保持不变。
- 视觉平衡：草丛、碎石和生活道具按区域边缘与空地分组布置，避免全图均匀铺满；灯光提高暖色主光与环境亮度，摄像机可在保持 FOV 45 的前提下微调位置/旋转以更完整展示核心区域。

位置调整只允许围绕既有区域做构图微调。若需要移动区域、改变出生点或突破 4/3/2 米约束，必须停止并报告，不能静默扩大布局改动。

地图边界另设工具拥有的 Village/Environment/SafetyBoundary，包含 North、East、South、West 四段不可见静态安全 Collider。每段仅使用 Transform 与非 Trigger BoxCollider，不添加 Renderer、Rigidbody、运行时脚本或材质；墙体内表面分别对齐 Ground Collider 的 xMin/xMax/zMin/zMax，高度至少 10 米，四角通过 Collider 重叠闭合。安全边界只占地面外缘，不得侵入可走地面、道路、PlayerSpawn、建筑入口或空间锚点的净空。

### D4: Use a fixed Prefab contract for buildings and primary interaction sites

建筑和主要交互场所 Prefab 采用：

```text
Root
├─ Visual
├─ Collision
└─ Anchors
   ├─ Entrance      (适用时，普通 Transform)
   ├─ Work          (适用时，普通 Transform)
   └─ Interaction   (适用时，普通 Transform)
```

计划覆盖：

- 建筑：Blacksmith、Inn、Stable、House_1–House_3；House_4 因实测高度异常不创建正式 Prefab。
- 主要交互场所：MarketStand_1/2、Well、Bonfire_Lit、Workbench、Anvil。

装饰模型也以 Prefab 复用，但只有建筑和主要交互场所必须提供完整 `Anchors` 契约。所有锚点仅保存位置与朝向，不添加交互注册、任务、寻路或运行时组件。

有效锚点必须基于模型实际用途布置：底部贴地或位于可站立地面，Transform 朝向未来交互对象；周围不得与建筑、树干或大型道具 Collider 重叠，并预留至少 1 米站立半径和 2 米净空。没有实际用途的 `Work` 或 `Interaction` 锚点不创建。

选择原因：后续 Change 可在不重做场景资源的前提下接入交互、玩家和导航；固定层级也便于自动化验证。

替代方案：把模型直接散放为场景 GameObject。该方案复用性和测试性较差，不采用。

### D5: Prefer primitive compound collision and scene-level reuse

- 建筑使用 BoxCollider 组合近似占地，不按屋顶或凹槽使用复杂 MeshCollider。
- 树干使用 CapsuleCollider；岩石使用 BoxCollider/SphereCollider；围栏使用逐段 BoxCollider。
- 大型道具仅在实际会阻碍通行的部位添加 BoxCollider；Mug、Bottle、小工具、草花和落叶装饰不添加碰撞体。
- 树冠等高处视觉 Bounds 与树干 Collider 分开记录；树冠可覆盖道路上方，但树干和低矮实体 Collider 不得进入通行宽度。
- 统一使用静态对象设置，不添加 Rigidbody、NavMesh 数据、自定义 Layer 或运行时脚本。
- 通行净宽必须由实际 Collider 占地验证，不得以 Visual 聚合 Bounds 代替；Visual Bounds 另行用于悬浮、严重穿插和入口遮挡检查。
- 出生点和入口/工作/交互锚点验证同时检查实际 Collider 重叠与至少 1 米站立半径，不宣称完成 NavMesh 可达性验证。

选择原因：基础 Collider 成本低、利于后续 CharacterController 与 NavMesh 几何，避免对所有静态网格使用 MeshCollider。

### D6: Build a small controlled URP material palette

自研材质放在 `Assets/_Project/Art/Materials/Village/`，全部使用 `Universal Render Pipeline/Lit` 或项目已批准的 URP Shader：

- 地面、道路使用 Nature `PathRocks_Diffuse`/`Rocks_Diffuse` 或自控平色参数。
- Medieval 模型按源材质语义映射到 Wood、Stone、Plaster、Roof、Cloth、Metal 等有限调色板材质。
- Fantasy 家具、金属、布料与道具使用对应 BaseColor trim 纹理和 URP Lit 标量参数；不导入 ORM 作为自定义通道。
- Nature Leaves/Grass/Flowers 配置 Alpha Clipping；Bark 使用 BaseColor 和实际验证后可选的 Normal。
- 所有 Renderer 不使用 Built-in 材质；每次构建由验证工具检查材质、Shader、`_BaseMap` 和 Texture 引用。

材质数量以实际 Renderer 复用为主，不预先承诺固定数字。最终材质、纹理、Renderer 和三角形计数由 Apply 工具实测并写入验收记录。

选择原因：有限调色板与 URP Lit 能保持跨资源统一风格，同时避免为 Standard 版资源编写自定义 Shader 框架。

### D7: Editor tools are scoped, idempotent, and ownership-aware

菜单：

- `Tools/Hearthvale/Build Art Village`
- `Tools/Hearthvale/Validate Village`

建议模块边界：

- `VillageArtAssetImporter`：按白名单读取选定的临时解压文件并配置 `ModelImporter`；不从 ZIP 运行时直接导入，也不修改 `Assets/ThirdParty` 源资产内容。
- `VillageArtMaterialFactory`：创建/更新项目拥有的 URP 材质和纹理映射。
- `VillageArtPrefabFactory`：创建带 `Visual/Collision/Anchors` 的 Prefab。
- `VillageArtLayoutBuilder`：在既有区域根的 `Art` 子根中创建或定位 Prefab 实例。
- `VillageArtValidation`：执行场景、资源、Prefab 与通行测量，并输出结构化结果。
- `VillageArtBuildManifest`：Editor-only 资产，记录工具拥有的资源路径、源文件和场景实例路径。

安全规则：

- 首次迁移只处理预先记录且签名匹配的灰盒对象；发现额外子对象、未知组件或手工修改时停止，不删除。
- 后续重复执行只更新 manifest 中工具拥有的 `Art` 子树和自研资源。
- 已存在但不在 manifest 中的目标资源或对象视为冲突，不覆盖。
- Prefab 实例存在 override、目标路径被手工对象占用或生成数量不稳定时，报告并停止。
- 所有 Unity 资产、Prefab 和场景变更通过 Editor API 保存；不手工拼接或直接编辑复杂 YAML。

选择原因：简单所有权清单比通用关卡编辑器更符合当前 MVP，并能保护后续手工布景。

替代方案：每次清空区域根后重建。该方案可能删除用户手工修改，不采用。

### D8: Validation measures actual scene and reports truthfully

`Validate Village` 至少输出：

- Scene 加载、Village 根、Build Settings 与 GUID。
- 区域根、Prefab 实例、`Visual/Collision/Anchors` 契约。
- 地面 ≥ 80 × 80 米、主路 ≥ 4 米、支路 ≥ 3 米、建筑/大型障碍 ≥ 2 米净距；通行净宽使用实际 Collider/Physics 几何测量。
- 分别输出视觉 Bounds、Collider Bounds、树冠/高部视觉与地面实体碰撞信息，以及严重穿插、悬浮和入口遮挡检查。
- PlayerSpawn、Entrance/Work/Interaction 的地面归属、Collider 重叠、1 米站立半径和 Transform 朝向；不报告为 NavMesh 可达性。
- Renderer、独立 Material、Texture、Mesh、三角形总数与无效资源引用。
- 单一固定主摄像机、FOV 45、单一软阴影方向光和 URP Shader 有效性。
- 场景中的非静态玩法 `MonoBehaviour` 数量必须为 0。

只有工具实际渲染或测量得到的 Draw Call/FPS 才能记录；Proposal 和设计不得预设这些性能数字。

### D9: Update tests without weakening regression intent

- `GreyboxMaterialTests.cs`：重命名/重写为正式 Village 材质与资源测试，检查 URP Shader、材质非空、可选 BaseMap 纹理存在、无缺失引用；不再硬编码 8 个灰盒颜色。
- `VillageLayoutTests.cs`：继续检查区域根、地面尺寸、道路连接、建筑间距、林地避让、出生点、灯光和相机；道路净宽使用实际 Collider 占地，视觉 Bounds 单独用于悬浮、穿插和入口遮挡检查。建筑和树实例不依赖灰盒 `/Walls` 或 `Trunk` 名称。
- `VillageSmokeTests.cs`：保留单一 Village 根、加载/卸载、Renderer URP 有效性、唯一软阴影方向光、主摄像机 FOV 45、场景无玩法 `MonoBehaviour`，并扩展到 Prefab/纹理引用有效性。
- `VillageBuildSettingsTests.cs`：保持不变，继续验证 Village GUID 和唯一 Build 场景。
- `ProjectFoundationSettingsTests.cs`：保持不变，继续验证依赖、URP、Input System 与资源目录基线。
- 新增 `ThirdPartyAssetContractTests`、`VillagePrefabContractTests` 与正式美术资源完整性检查；所有测试基于清单和实际资源，不以固定“测试已通过”字符串或删除断言满足验收。

### D10: Produce actual screenshots, not generated concept media

Apply 在 Unity Editor 中完成下列真实场景截图：

- `village-overview.png`
- `market.png`
- `farm.png`
- `smithy.png`
- `tavern.png`
- `residences.png`
- `woodland-and-roads.png`

截图使用实际 Scene View 或 Game View 相机渲染，不用外部概念图、生成图或未实现草图。证据文档 `docs/evidence/phase1-village-art-integration/SCREENSHOTS.md` 为每张图标注区域、视图类型和“实际截图，非概念参考图”。Game View 与 Scene View 人工视觉验收仍由人在 Unity Editor 中完成；自动化截图不能替代视觉判断。

## Compatibility and Rollback

现有 Specs 处理：

- `unity-project-foundation` 不修改。其“本 Change 不解压/导入”条款只约束历史奠基 Change；本 Change 继续保留 `download/` 忽略、版本和缓存约束。
- `village-greybox` 通过 RENAMED/MODIFIED Requirements 把灰盒专属材质、区域辨识、临时灯光/摄像机更新为正式场景约束，并明确主路 4 米、支路 3 米、建筑/障碍 2 米。历史归档不修改。
- 新增 `third-party-art-assets` 与 `village-presentation` 分别承接许可/导入治理和正式美术/Prefab/验证行为。

Apply 迁移顺序：

1. 记录 Apply 前 Git HEAD、工作树、Village 与四个压缩包 SHA-256。
2. 只读解压选定的临时源文件到工作区外暂存位置，按白名单导入 `Assets/ThirdParty/Quaternius/` 和许可证。
3. 生成 URP 材质和建筑/交互/自然 Prefab，运行基础资源测试。
4. 运行 Build Art Village，迁移已知灰盒对象、摆放正式美术、保留道路/出生点/摄像机/灯光根。
5. 运行 Validate Village，修复合法范围内的导入、碰撞、材质和通行问题。
6. 运行 EditMode/PlayMode 回归、工程重开和人工 Scene/Game View 验收。
7. 生成真实截图、测量 Git 增量并更新 `docs/THIRD_PARTY_ASSETS.md`、证据文档与 ROADMAP/README 中经批准需要同步的状态。

回滚：

- 使用 Apply 前基线和实际变更文件清单恢复 Village、测试、材质、Prefab、Editor 工具和文档。
- 仅删除本次清单中由工具新建且未获批保留的 Unity 资产，避免删除手工或未知资源。
- 第三方导入失败时停止，不保留半导入的失效 Prefab/Renderer 并以占位实现冒充完成。

## Risks / Trade-offs

- [模型 Pivot、轴、比例和入口朝向不一致] → 在 Unity 中逐模型测量包围盒与入口方向；用 Prefab 根修正位置/旋转；未验证模型不得进入验收。
- [Nature 透明植被排序或材质接缝问题] → 优先 Alpha Clipping、限制透明重叠、复用材质；人工多个角度检查。
- [Fantasy ORM 与 URP Lit 通道不直接匹配] → 只使用已批准的 BaseColor 与标量参数，不导入 Normal/ORM，不写临时自定义 Shader。
- [57 个 FBX 产生过多材质槽和 Renderer] → 统一材质映射、Prefab 复用、剔除未选模型；记录实际 Renderer/Material 计数。
- [正式美术无意阻塞道路] → 用解析 Bounds、Collider 与人工截图双重验证 4/3/2 米约束。
- [自动工具覆盖手工修改] → 使用 manifest 所有权、Prefab override 检查和冲突中止，不使用区域全清空。
- [仓库体积估算失准] → Apply 按实际 Git 增量复核；超过预算时报告，不自行启用 LFS。
- [截图或视觉验收被伪造/夸大] → 仅接受 Unity Editor 实际画面，证据文档明确来源，人工验收记录不能被自动化结果替代。

## Open Questions

- Fantasy Normal 的批准范围已明确：当前 13 张批准纹理不含 Fantasy Normal，因此最终仅使用 BaseColor；不通过扩大导入范围进行 A/B 对比。
- 区域位置只允许在不影响 4/3/2 米约束、出生点和主路的前提下做像素级构图微调；若需要结构性调整，必须返回人工审核。
- 是否启用 Git LFS 只在实际 Git 增量测量显著超标后提出；当前方案不启用。


 # Design

## Context

本设计承接 `proposal.md - Why`，只覆盖 Proposal 阶段的方案论证，不代表已进入 Apply。

当前可复用的工程事实：

- Unity `2022.3.62f3c1`、URP `14.0.12`、Input System `1.14.2` 已验收；本 Change 不升级版本或修改管线架构。
- `Assets/_Project/Scenes/Village.unity` 的 GUID 为 `48d50c9e36743b5478872439d8aacf31`，是 Build Settings 中唯一且索引为 0 的场景。
- Village 采用 80 × 80 米地面，现有路径为 `Village/Environment/{Ground,Roads,Woodland}`、`Village/Landmarks/{Market,Farm,Smithy,Tavern,Residences}`、`Village/Markers/PlayerSpawn`、`Village/Lighting/Directional Light` 与 `Village/Camera/VillageCamera`。
- 当前功能区域位置约为：农场 `(-25, 0, 22)`、铁匠铺 `(20, 0, 11)`、酒馆 `(-21, 0, -11)`、住宅区 `(19.5..26.25, 0, -17..-24)`；中央道路在原点附近交叉。
- 道路净宽当前已被测试约束为主路 4 米、支路 3 米；建筑和大型障碍净距为 2 米。正式美术必须保留这些约束。
- 现有 EditMode 测试包含灰盒材质数组、灰盒建筑 `/Walls` 路径、名为 `Trunk` 的临时树以及固定场景层级；PlayMode 测试要求单一 `Village` 根、URP Renderer、单一软阴影方向光、主摄像机 FOV 45 和场景内无 `MonoBehaviour`。
- `download/` 已被 Git 忽略，四套压缩包当前均未被跟踪；Proposal 阶段未解压、导入或修改原始归档。

## Goals / Non-Goals

**Goals:**

- 提供一份基于实际操作 ZIP 条目、许可证文本、文件清单和抽样模型元数据的资源选型依据。
- 在保留 Village GUID、80 × 80 米地图、既有区域和 `PlayerSpawn` 的前提下，把灰盒区域替换为统一 Low Poly 正式基础美术。
- 用有限的自研材质、Prefab 和 Editor 工具建立可复用、可重复执行、可测试的场景构建方式。
- 保持道路、出生点、碰撞和场景引用对后续玩家与 NPC 功能的可用性。
- 提供真实、可追溯、可区分“实际截图”和“概念参考图”的验收证据方案。

**Non-Goals:**

- 不导入 Ultimate Animated Character Pack 的角色或动画。
- 不建立角色控制器、NPC、NavMesh、AI、时钟、昼夜、EventBus、交互框架、UI、音效、经济、对话或存档系统。
- 不建立通用关卡编辑器、运行时资源加载框架、Addressables、复杂渲染特性或自定义 Shader 框架。
- 不把 Apply 后待验证的资产格式、尺寸、Pivot、材质或渲染结果在 Proposal 阶段宣称为已通过。

## Static Resource Investigation

### Archive identity and licensing

| Archive | Compressed bytes | Uncompressed bytes | ZIP entries / files | SHA-256 |
|---|---:|---:|---:|---|
| `Fantasy Props MegaKit[Standard].zip` | 150,213,360 | 162,871,281 | 523 / 517 | `8B6F7E806D222E585478F0E1BDC6B271BBC7BC6F84DD6AF8CA703A7C64F0CB1E` |
| `Medieval Village Pack.zip` | 8,759,271 | 38,657,787 | 178 / 178 | `BD52B3C6CFC21D3D14993EF05E6AB7F943905C8DD5EBE356513BC37120046D28` |
| `Stylized Nature MegaKit[Standard].zip` | 104,088,529 | 122,116,746 | 459 / 454 | `298F6732B872E4CF7B30E6E7ABF9641C7F6DC6B326DF37AC089533ED7E3D58C9` |
| `Ultimate Animated Character Pack.zip` | 76,506,651 | 351,580,695 | 264 / 264 | `A110049B6ADE0EDC5E155F76ED720126097E8CB834FF8AE44E2085D0A845E3D6` |

四套资源的许可证文本一致标明作者为 `@Quaternius`，授权为 `CC0 1.0 Universal`。CC0 允许商业使用和再分发，法律上不要求署名；项目仍保留许可证文本并在 `docs/THIRD_PARTY_ASSETS.md` 记录作者与感谢信息。

没有发现压缩包内存在明确版本号。Medieval 与 Character 仅使用文件名，Nature 与 Fantasy 明确标注为 Standard 免费版；文档必须以文件名、Standard 标识和 SHA-256 作为复核身份，不得虚构版本号。

### Directory and format inventory

| Archive | Directory structure | Formats and counts |
|---|---|---|
| Medieval Village Pack | `Buildings/{Blends,FBX,OBJ}`、`Props/{Blends,FBX,OBJ}`、根目录许可证与预览图 | 44 FBX、44 Blend、44 OBJ、44 MTL、1 JPG、1 License 文本 |
| Ultimate Animated Character Pack | 根级 `Blends`、`FBX`、`glTF`、`OBJ`、许可证与预览图 | 52 FBX、52 Blend、52 glTF、53 OBJ、53 MTL、1 PNG、1 License 文本 |
| Stylized Nature MegaKit Standard | `FBX`、`FBX (Unity)`、`glTF`、`OBJ`、`Textures`、许可证与预览图 | 136 FBX（普通版与 `FBX (Unity)` 各 68）、68 OBJ、68 glTF、68 MTL、68 BIN、40 PNG、4 JPG、1 INI、1 License 文本 |
| Fantasy Props MegaKit Standard | `Exports/{FBX,glTF,OBJ}`、`Textures`、`Normals-UnrealEngine`、许可证与预览图 | 94 FBX、94 OBJ、94 glTF、94 MTL、94 BIN、43 PNG、3 JPG、1 License 文本 |

Nature Standard 明确仅含 `68/116` 个模型，Fantasy Standard 也只含部分模型；两者均不包含官方 Unity URP 工程或 Source 版自定义 Shader。该限制已纳入材质自研方案。

### Static technical findings

- 抽检四套 FBX 均为 `Kaydara FBX Binary`，文件版本 `7400`。Unity `2022.3.62f3c1` 应可直接导入；实际导入结果仍须在 Apply 验证。
- 抽检 Medieval Blend 文件为 Blender `2.79` 格式；Nature/Fantasy 的 OBJ MTL 注释显示由 Blender `4.0.2` 等版本导出。项目以 FBX 为主，不依赖 Blender。
- OBJ 抽检为 Y-up，多数模型底部接近 `y=0`，但 Pivot、局部原点和朝向不一致。Unity FBX 导入后的真实包围盒、轴转换、比例和入口朝向必须逐一验证。
- Medieval 使用平色 MTL，未发现外部位图纹理，适合映射为项目控制的 URP Lit 平色材质。
- Nature MTL 含绝对纹理路径，例如 `C:/Bark_NormalTree.png`；不能依赖其自动解析，必须在 Unity 中重映射到选定纹理。
- Nature 树叶、草和部分花使用带透明信息的 PNG；应优先使用 URP Alpha Clipping，只有在实际验证确有必要时才切换透明队列，以减少排序问题。
- Fantasy MTL 引用 `BaseColor`、`Normal` 与独立 `ORM` 纹理。URP Lit 不直接按该 ORM 布局消费 AO/Roughness/Metallic；本 Change 只导入已批准的 4 张 BaseColor 纹理，不导入 Normal/ORM/Unreal Normal；采用 BaseColor-only 加标量材质参数，不写自定义 Shader。
- Nature 抽检纹理包括 Bark 2048²、Leaves 1024²、Grass 512²；Fantasy trim BaseColor 为 2048²。实际压缩与显存开销在 Apply 导入后记录。
- `TwistedTree_1` 静态包围盒约 `13.52 × 16.73 × 11.55` 米，相对村庄尺度过大，本轮不选。
- Fantasy `Chest_Wood.fbx` 为约 10.9 MB 的异常大文件，本轮排除，避免不必要的 Git 与导入成本。
- 抽样静态尺寸只用于选型：Blacksmith 约 `3.89 × 3.00 × 3.28` 米，Inn 约 `4.03 × 3.49 × 4.02` 米，CommonTree_1 约 `4.31 × 7.26 × 4.58` 米，Pine_1 约 `4.94 × 7.32 × 4.54` 米，Workbench 约 `2.02 × 0.89 × 1.02` 米，Table_Large 约 `2.85 × 0.81 × 1.10` 米。以上是 OBJ 静态包围盒抽样，不是 Unity 验收数据。
- Character 包抽检 `Worker_Male.gltf` 为 glTF 2.0，含 1 个 Mesh、6 个 Material、1 个 Skin 和 17 个动画，包括 Idle、Walk、Walk_Carry、Run、Run_Carry、SitDown、StandUp、PickUp、Punch、Roll、Death、Victory 等。本轮只记录，不导入。

### Selected asset inventory

以下清单是 Apply 的计划清单。若某模型在 Unity 中无法正确导入、比例不适用或造成验收失败，可在不改变 Specs 和验收行为的前提下删减或替换为同包已调查的等价模型；每次替换必须更新文档和报告。

**Medieval Village Pack：22 FBX**

- 建筑：`Blacksmith`、`Inn`、`House_1`、`House_2`、`House_3`、`Stable`（`House_4` 测量高度约 1.073 m，保留导入审计但排除正式场景）
- 道具：`MarketStand_1`、`MarketStand_2`、`Fence`、`Well`、`Cart`、`Hay`、`Barrel`、`Crate`、`Bench_1`、`Bench_2`、`Bonfire_Lit`、`Bag_Open`、`Cauldron`、`Bags`、`Package_1`

**Stylized Nature MegaKit：16 个 `FBX (Unity)` 模型与 9 个纹理**

- 植被：`CommonTree_1`–`CommonTree_3`、`Pine_1`–`Pine_3`、`Bush_Common`、`Bush_Common_Flowers`、`Fern_1`、`Grass_Common_Tall`、`Grass_Wispy_Tall`、`Flower_3_Group`、`Flower_4_Group`
- 岩石：`Rock_Medium_1`、`Rock_Medium_2`、`Pebble_Round_1`
- 纹理：`Bark_NormalTree.png`、`Bark_NormalTree_Normal.png`、`Leaves_NormalTree_C.png`、`Leaf_Pine_C.png`、`Leaves.png`、`Flowers.png`、`Grass.png`、`Rocks_Diffuse.png`、`PathRocks_Diffuse.png`

**Fantasy Props MegaKit：19 FBX 与 4 个 BaseColor 纹理**

- 铁匠铺：`Anvil`、`Anvil_Log`、`Workbench`、`WeaponStand`、`Whetstone`、`Pickaxe_Bronze`、`Axe_Bronze`、`Bucket_Metal`
- 农场：`FarmCrate_Empty`、`FarmCrate_Apple`、`FarmCrate_Carrot`
- 酒馆/集市/街道：`Table_Large`、`Chair_1`、`Stool`、`Mug`、`Bottle_1`、`Lantern_Wall`、`Pot_1`、`Banner_1`
- 纹理：`T_Trim_Cloth_BaseColor.png`、`T_Trim_Furniture_BaseColor.png`、`T_Trim_Metal_BaseColor.png`、`T_Trim_Props_BaseColor.png`

合计 57 个 FBX、13 个纹理、3 份 License，共 73 个源文件、27,529,020 字节（约 26.25 MiB）。上述路径与条目已逐一在 ZIP 中确认存在。

### Character pack investigation only

本轮不导入 Character 包。后续玩家控制或 NPC Change 可优先调查 `Worker_Male`、`Worker_Female`、`Chef_Male`、`Chef_Female`、`Casual_*`、`Cow` 与 `Pug`；实际角色身份、骨骼、动画和材质必须在对应 Change 中验证。

### Volume and Git strategy

- 73 个选定源文件的字节合计为 27,529,020；连同 Unity `.meta`、自研材质、Prefab、Editor 工具、测试、文档和 7 张截图，预计 Git 净新增体积约 35–55 MB。该范围是规划估算，Apply 必须按实际 Git diff 统计。
- 所有选定单文件均低于 100 MiB。本 Change 不启用 Git LFS；若 Apply 的实际增量明显超出批准范围，先报告再决定是否单独审批 LFS。
- 原始 `download/` 压缩包保持只读和 Git ignored；只将选定 FBX、纹理与许可证纳入 `Assets/ThirdParty/Quaternius/`。

## Decisions

### D1: Preserve scene identity and authored spatial constraints

保持 `Village.unity` 文件、GUID、Build Settings 顺序和现有区域根，不重建场景。只在批准范围内调整模型位置、旋转、材质、灯光色彩和摄像机取景。

选择原因：已有自动测试和后续玩法都将消费当前场景路径与空间结构；重建场景会增加 GUID、引用和布局回归风险。

替代方案：新建正式场景并替换 Build Settings。该方案会破坏稳定 GUID 和既有引用，不采用。

### D2: Import only the selected FBX and dependent textures

目录拟为：

```text
Assets/ThirdParty/Quaternius/
  MedievalVillagePack/
    Models/{Buildings,Props}/
    License.txt
  StylizedNatureMegaKit/
    Models/
    Textures/
    License_Standard.txt
  FantasyPropsMegaKit/
    Models/
    Textures/
    License_Standard.txt
```

不导入 Blend、OBJ、glTF、BIN、MTL、示例工程、预览图或未选模型。Nature 优先使用 `FBX (Unity)` 变体；所有源文件由 Unity Editor 创建 `.meta`，不修改第三方源内容。

模型导入基线：保留文件单位并先按 1 Unity unit = 1 米校验，禁用动画、读写和自动 Collider 生成；只有测量证明单位不一致时才针对模型调整 `globalScale`。模型压缩默认关闭或使用保守设置，最终以视觉和拓扑验证为准。

选择原因：Unity 原生 FBX 工作流稳定、无需 Blender，并且可把仓库体积限制在实际场景需求内。

### D3: Preserve the existing village plan and dress it by zone

场景保留现有地面和道路对象名称及尺寸，只更新为正式 URP 地面/道路材质。在各既有区域根下新增工具拥有的 `Art` 子根，正式内容按下列原则摆放：

- 中央集市：MarketStand_1/2、Well、Bonfire、农产品箱、包裹与桶沿广场边缘形成开放中心，保留足够的未来社交活动空间。所有摆设位于主路 4 米净宽之外，不封闭十字路口。
- 农场：House_2 作为农舍实例，Stable、Fence、Hay、Cart、农场箱与 Apple/Carrot 道具形成有边界的生产院落；保留现有 FarmPlot 种植空间，使用现有土壤/地面材质和低矮田垄几何表达作物区，不新增外部农作物资源，不阻断 `SpurRoad_Farm`。
- 铁匠铺：Blacksmith 建筑面向道路，Anvil、Anvil_Log、Workbench、工具、金属桶与 Whetstone 形成明确的室外工作场，入口和工作锚点朝向支路。
- 酒馆：Inn 面向道路，Table_Large、Chair_1、Stool、Mug、Bottle_1、Lantern_Wall、Cauldron 与 Banner_1 形成室外生活与识别区域，入口和桌区保持可达。
- 住宅区：House_1–House_3 实例保持围合感（House_4 因实测比例异常仅保留源资产审计），Barrel、Crate、Bags、Bench 等低矮生活道具靠墙布置，避免侵占净距与视线。
- 林地：至少 32 个 CommonTree/Pine 实例围绕村庄边界及非通行区域分布；混合树种、旋转、0.8–1.25 倍尺度和疏密，不使用等距或整齐行列，以 Bush、Fern、Grass、Flower、Rock、Pebble 补充层次。外围树群适量越过方形地面视觉边缘内侧以弱化边界，但不扩张地图、道路或功能区域。
- 道路：不引入会侵入道路的大型 Path_Rock 模型；可在道路边缘使用低矮贴图变化或不碰撞装饰。地面/道路尺寸和道路连接名称保持不变。
- 视觉平衡：草丛、碎石和生活道具按区域边缘与空地分组布置，避免全图均匀铺满；灯光提高暖色主光与环境亮度，摄像机可在保持 FOV 45 的前提下微调位置/旋转以更完整展示核心区域。

位置调整只允许围绕既有区域做构图微调。若需要移动区域、改变出生点或突破 4/3/2 米约束，必须停止并报告，不能静默扩大布局改动。

地图边界另设工具拥有的 Village/Environment/SafetyBoundary，包含 North、East、South、West 四段不可见静态安全 Collider。每段仅使用 Transform 与非 Trigger BoxCollider，不添加 Renderer、Rigidbody、运行时脚本或材质；墙体内表面分别对齐 Ground Collider 的 xMin/xMax/zMin/zMax，高度至少 10 米，四角通过 Collider 重叠闭合。安全边界只占地面外缘，不得侵入可走地面、道路、PlayerSpawn、建筑入口或空间锚点的净空。

### D4: Use a fixed Prefab contract for buildings and primary interaction sites

建筑和主要交互场所 Prefab 采用：

```text
Root
├─ Visual
├─ Collision
└─ Anchors
   ├─ Entrance      (适用时，普通 Transform)
   ├─ Work          (适用时，普通 Transform)
   └─ Interaction   (适用时，普通 Transform)
```

计划覆盖：

- 建筑：Blacksmith、Inn、Stable、House_1–House_3；House_4 因实测高度异常不创建正式 Prefab。
- 主要交互场所：MarketStand_1/2、Well、Bonfire_Lit、Workbench、Anvil。

装饰模型也以 Prefab 复用，但只有建筑和主要交互场所必须提供完整 `Anchors` 契约。所有锚点仅保存位置与朝向，不添加交互注册、任务、寻路或运行时组件。

有效锚点必须基于模型实际用途布置：底部贴地或位于可站立地面，Transform 朝向未来交互对象；周围不得与建筑、树干或大型道具 Collider 重叠，并预留至少 1 米站立半径和 2 米净空。没有实际用途的 `Work` 或 `Interaction` 锚点不创建。

选择原因：后续 Change 可在不重做场景资源的前提下接入交互、玩家和导航；固定层级也便于自动化验证。

替代方案：把模型直接散放为场景 GameObject。该方案复用性和测试性较差，不采用。

### D5: Prefer primitive compound collision and scene-level reuse

- 建筑使用 BoxCollider 组合近似占地，不按屋顶或凹槽使用复杂 MeshCollider。
- 树干使用 CapsuleCollider；岩石使用 BoxCollider/SphereCollider；围栏使用逐段 BoxCollider。
- 大型道具仅在实际会阻碍通行的部位添加 BoxCollider；Mug、Bottle、小工具、草花和落叶装饰不添加碰撞体。
- 树冠等高处视觉 Bounds 与树干 Collider 分开记录；树冠可覆盖道路上方，但树干和低矮实体 Collider 不得进入通行宽度。
- 统一使用静态对象设置，不添加 Rigidbody、NavMesh 数据、自定义 Layer 或运行时脚本。
- 通行净宽必须由实际 Collider 占地验证，不得以 Visual 聚合 Bounds 代替；Visual Bounds 另行用于悬浮、严重穿插和入口遮挡检查。
- 出生点和入口/工作/交互锚点验证同时检查实际 Collider 重叠与至少 1 米站立半径，不宣称完成 NavMesh 可达性验证。

选择原因：基础 Collider 成本低、利于后续 CharacterController 与 NavMesh 几何，避免对所有静态网格使用 MeshCollider。

### D6: Build a small controlled URP material palette

自研材质放在 `Assets/_Project/Art/Materials/Village/`，全部使用 `Universal Render Pipeline/Lit` 或项目已批准的 URP Shader：

- 地面、道路使用 Nature `PathRocks_Diffuse`/`Rocks_Diffuse` 或自控平色参数。
- Medieval 模型按源材质语义映射到 Wood、Stone、Plaster、Roof、Cloth、Metal 等有限调色板材质。
- Fantasy 家具、金属、布料与道具使用对应 BaseColor trim 纹理和 URP Lit 标量参数；不导入 ORM 作为自定义通道。
- Nature Leaves/Grass/Flowers 配置 Alpha Clipping；Bark 使用 BaseColor 和实际验证后可选的 Normal。
- 所有 Renderer 不使用 Built-in 材质；每次构建由验证工具检查材质、Shader、`_BaseMap` 和 Texture 引用。

材质数量以实际 Renderer 复用为主，不预先承诺固定数字。最终材质、纹理、Renderer 和三角形计数由 Apply 工具实测并写入验收记录。

选择原因：有限调色板与 URP Lit 能保持跨资源统一风格，同时避免为 Standard 版资源编写自定义 Shader 框架。

### D7: Editor tools are scoped, idempotent, and ownership-aware

菜单：

- `Tools/Hearthvale/Build Art Village`
- `Tools/Hearthvale/Validate Village`

建议模块边界：

- `VillageArtAssetImporter`：按白名单读取选定的临时解压文件并配置 `ModelImporter`；不从 ZIP 运行时直接导入，也不修改 `Assets/ThirdParty` 源资产内容。
- `VillageArtMaterialFactory`：创建/更新项目拥有的 URP 材质和纹理映射。
- `VillageArtPrefabFactory`：创建带 `Visual/Collision/Anchors` 的 Prefab。
- `VillageArtLayoutBuilder`：在既有区域根的 `Art` 子根中创建或定位 Prefab 实例。
- `VillageArtValidation`：执行场景、资源、Prefab 与通行测量，并输出结构化结果。
- `VillageArtBuildManifest`：Editor-only 资产，记录工具拥有的资源路径、源文件和场景实例路径。

安全规则：

- 首次迁移只处理预先记录且签名匹配的灰盒对象；发现额外子对象、未知组件或手工修改时停止，不删除。
- 后续重复执行只更新 manifest 中工具拥有的 `Art` 子树和自研资源。
- 已存在但不在 manifest 中的目标资源或对象视为冲突，不覆盖。
- Prefab 实例存在 override、目标路径被手工对象占用或生成数量不稳定时，报告并停止。
- 所有 Unity 资产、Prefab 和场景变更通过 Editor API 保存；不手工拼接或直接编辑复杂 YAML。

选择原因：简单所有权清单比通用关卡编辑器更符合当前 MVP，并能保护后续手工布景。

替代方案：每次清空区域根后重建。该方案可能删除用户手工修改，不采用。

### D8: Validation measures actual scene and reports truthfully

`Validate Village` 至少输出：

- Scene 加载、Village 根、Build Settings 与 GUID。
- 区域根、Prefab 实例、`Visual/Collision/Anchors` 契约。
- 地面 ≥ 80 × 80 米、主路 ≥ 4 米、支路 ≥ 3 米、建筑/大型障碍 ≥ 2 米净距；通行净宽使用实际 Collider/Physics 几何测量。
- 分别输出视觉 Bounds、Collider Bounds、树冠/高部视觉与地面实体碰撞信息，以及严重穿插、悬浮和入口遮挡检查。
- PlayerSpawn、Entrance/Work/Interaction 的地面归属、Collider 重叠、1 米站立半径和 Transform 朝向；不报告为 NavMesh 可达性。
- Renderer、独立 Material、Texture、Mesh、三角形总数与无效资源引用。
- 单一固定主摄像机、FOV 45、单一软阴影方向光和 URP Shader 有效性。
- 场景中的非静态玩法 `MonoBehaviour` 数量必须为 0。

只有工具实际渲染或测量得到的 Draw Call/FPS 才能记录；Proposal 和设计不得预设这些性能数字。

### D9: Update tests without weakening regression intent

- `GreyboxMaterialTests.cs`：重命名/重写为正式 Village 材质与资源测试，检查 URP Shader、材质非空、可选 BaseMap 纹理存在、无缺失引用；不再硬编码 8 个灰盒颜色。
- `VillageLayoutTests.cs`：继续检查区域根、地面尺寸、道路连接、建筑间距、林地避让、出生点、灯光和相机；道路净宽使用实际 Collider 占地，视觉 Bounds 单独用于悬浮、穿插和入口遮挡检查。建筑和树实例不依赖灰盒 `/Walls` 或 `Trunk` 名称。新增四边森林覆盖测试，验证每侧至少 10 棵边界树、至少 4 种边界树种、树干 CapsuleCollider 完全位于地面范围内，并继续执行道路、建筑和出生点净距断言。
- `VillageSmokeTests.cs`：保留单一 Village 根、加载/卸载、Renderer URP 有效性、唯一软阴影方向光、主摄像机 FOV 45、场景无玩法 `MonoBehaviour`，并扩展到 Prefab/纹理引用有效性。
- `VillageBuildSettingsTests.cs`：保持不变，继续验证 Village GUID 和唯一 Build 场景。
- `ProjectFoundationSettingsTests.cs`：保持不变，继续验证依赖、URP、Input System 与资源目录基线。
- 新增 `ThirdPartyAssetContractTests`、`VillagePrefabContractTests` 与正式美术资源完整性检查；所有测试基于清单和实际资源，不以固定“测试已通过”字符串或删除断言满足验收。

### D10: Produce actual screenshots, not generated concept media

Apply 在 Unity Editor 中完成下列真实场景截图：

- `village-overview.png`
- `market.png`
- `farm.png`
- `smithy.png`
- `tavern.png`
- `residences.png`
- `woodland-and-roads.png`

截图使用实际 Scene View 或 Game View 相机渲染，不用外部概念图、生成图或未实现草图。证据文档 `docs/evidence/phase1-village-art-integration/SCREENSHOTS.md` 为每张图标注区域、视图类型和“实际截图，非概念参考图”。Game View 与 Scene View 人工视觉验收仍由人在 Unity Editor 中完成；自动化截图不能替代视觉判断。

## Compatibility and Rollback

现有 Specs 处理：

- `unity-project-foundation` 不修改。其“本 Change 不解压/导入”条款只约束历史奠基 Change；本 Change 继续保留 `download/` 忽略、版本和缓存约束。
- `village-greybox` 通过 RENAMED/MODIFIED Requirements 把灰盒专属材质、区域辨识、临时灯光/摄像机更新为正式场景约束，并明确主路 4 米、支路 3 米、建筑/障碍 2 米。历史归档不修改。
- 新增 `third-party-art-assets` 与 `village-presentation` 分别承接许可/导入治理和正式美术/Prefab/验证行为。

Apply 迁移顺序：

1. 记录 Apply 前 Git HEAD、工作树、Village 与四个压缩包 SHA-256。
2. 只读解压选定的临时源文件到工作区外暂存位置，按白名单导入 `Assets/ThirdParty/Quaternius/` 和许可证。
3. 生成 URP 材质和建筑/交互/自然 Prefab，运行基础资源测试。
4. 运行 Build Art Village，迁移已知灰盒对象、摆放正式美术、保留道路/出生点/摄像机/灯光根。
5. 运行 Validate Village，修复合法范围内的导入、碰撞、材质和通行问题。
6. 运行 EditMode/PlayMode 回归、工程重开和人工 Scene/Game View 验收。
7. 生成真实截图、测量 Git 增量并更新 `docs/THIRD_PARTY_ASSETS.md`、证据文档与 ROADMAP/README 中经批准需要同步的状态。

回滚：

- 使用 Apply 前基线和实际变更文件清单恢复 Village、测试、材质、Prefab、Editor 工具和文档。
- 仅删除本次清单中由工具新建且未获批保留的 Unity 资产，避免删除手工或未知资源。
- 第三方导入失败时停止，不保留半导入的失效 Prefab/Renderer 并以占位实现冒充完成。

## Risks / Trade-offs

- [模型 Pivot、轴、比例和入口朝向不一致] → 在 Unity 中逐模型测量包围盒与入口方向；用 Prefab 根修正位置/旋转；未验证模型不得进入验收。
- [Nature 透明植被排序或材质接缝问题] → 优先 Alpha Clipping、限制透明重叠、复用材质；人工多个角度检查。
- [Fantasy ORM 与 URP Lit 通道不直接匹配] → 只使用已批准的 BaseColor 与标量参数，不导入 Normal/ORM，不写临时自定义 Shader。
- [57 个 FBX 产生过多材质槽和 Renderer] → 统一材质映射、Prefab 复用、剔除未选模型；记录实际 Renderer/Material 计数。
- [正式美术无意阻塞道路] → 用解析 Bounds、Collider 与人工截图双重验证 4/3/2 米约束。
- [自动工具覆盖手工修改] → 使用 manifest 所有权、Prefab override 检查和冲突中止，不使用区域全清空。
- [仓库体积估算失准] → Apply 按实际 Git 增量复核；超过预算时报告，不自行启用 LFS。
- [截图或视觉验收被伪造/夸大] → 仅接受 Unity Editor 实际画面，证据文档明确来源，人工验收记录不能被自动化结果替代。

## Open Questions

- Fantasy Normal 的批准范围已明确：当前 13 张批准纹理不含 Fantasy Normal，因此最终仅使用 BaseColor；不通过扩大导入范围进行 A/B 对比。
- 区域位置只允许在不影响 4/3/2 米约束、出生点和主路的前提下做像素级构图微调；若需要结构性调整，必须返回人工审核。
- 是否启用 Git LFS 只在实际 Git 增量测量显著超标后提出；当前方案不启用。


