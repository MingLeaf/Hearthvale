# Third-Party Assets

本文件跨越多个 Change，按资源包记录来源、授权、导入范围与 Git 策略。各节的调查日期和“正式使用”状态只适用于对应 Change，不应把旧资源的验收状态套用到当前村庄替换。

## Current Change: OccaSoftware Low Poly Fantasy Village Environment

- Change：`phase1-village-scene-replacement`
- 调查、迁移与审计日期：2026-12-09（Asia/Shanghai）
- Asset Store 商店显示名：`Low Poly Fantasy Village Environment`
- 包内 `package.json` 显示名：`Low Poly Fantasy Village`（与商店显示名不同，二者均为原始元数据事实，不互相替代）
- 包 ID：`com.occasoftware.low-poly-fantasy-village`
- 版本：`0.1.0`（来自包内 `package.json` 与 `CHANGELOG.md`，不是项目推测）
- 作者：OccaSoftware（`hello@occasoftware.com`，`https://www.occasoftware.com/`）
- Unity 兼容基线：`2022.3`；包声明 Universal、Built-in 与 High Definition 渲染管线，其中当前项目使用并为本轮验收的是 URP `14.0.12`
- 获取来源：`https://marketplace.unity.com/packages/3d/environments/fantasy/low-poly-fantasy-village-environment-286054`
- 适用条款：Standard Unity Asset Store EULA，`https://unity.com/legal/as-terms`
- Asset Store 属性：Extension Asset
- 获取事实：该资源可免费获取；此项事实来自用户对官方商店页面的人工核实
- 授权边界：免费获取不代表 CC0、公有领域或允许公开再分发。未经明确再分发授权，不把受限原始资源或包含其实际资产数据的派生文件提交到公开仓库
- 隔离目录：`Assets/ThirdParty/OccaSoftware/LowPolyFantasyVillage/`
- 正式使用范围：Hearthvale 正式 `Assets/_Project/Scenes/Village.unity` 的完整作者村庄布局、视觉环境及其运行依赖；正式碰撞、锚点、相机、灯光、World Runtime 与 gameplay 配置由 `Assets/_Project/` 自研内容承担
- 保留范围：完整场景 FBX、Prefab、材质、纹理、Demo Scene、来源文档及 `.meta` 作为作者完整场景的原子依赖保留，不为了缩小体积破坏引用
- 文件足迹：244 个文件、21,206,814 字节；最大文件为 `Samples/Demo/Scene/Village.fbx`，18,198,316 字节
- 元数据：126 个 `.meta`；迁移后重复 GUID、孤立 `.meta`、缺失引用均为 0
- 关键资源：Demo Scene GUID `a6c782db10356fe4a93dd4985d7c143a`；完整场景 FBX GUID `8e590819e6512cd4687400d3587d8f0e`
- 源包许可证文本：当前包仅提供 `README.md`、`CHANGELOG.md` 与 `package.json`，未发现内嵌 EULA 或 CC0 许可证文件；本项目不伪造许可证文件，以商店来源和 Standard Unity Asset Store EULA 作为可复核授权依据
- Git 策略：受限原始资源及含实际资产数据的派生文件保持未跟踪；`phase1-village-scene-replacement` 的精确 `.gitignore` 规则在 Apply 任务 `2.5` 建立并演练，规则不得误忽略 `Assets/_Project/` 自研资源
- 工具与版本控制：不启用 Git LFS；不修改第三方源码、Demo Scene、FBX、材质、纹理或 `.meta`；未经人工明确授权不暂存、commit 或 push 受限资源

迁移、Demo 独立打开、GUID、引用和哈希证据见 `docs/evidence/phase1-village-scene-replacement/RESOURCE_MIGRATION.md`。可复现的本地重新导入步骤将在同一 Change 的 `docs/LOCAL_THIRD_PARTY_IMPORT.md` 中记录。

## Current Change: Quaternius Ultimate Animated Character Pack

- Change：`phase1-player-controller`
- 调查与最小导入日期：2026-12-13（Asia/Shanghai）
- 作者：`@Quaternius`
- 授权：CC0 1.0 Universal（Public Domain Dedication）。包内 `License.txt` 明确链接 `https://creativecommons.org/publicdomain/zero/1.0/`。
- 原始归档：`download/Ultimate Animated Character Pack.zip`，76,506,651 bytes，SHA-256 `A110049B6ADE0EDC5E155F76ED720126097E8CB834FF8AE44E2085D0A845E3D6`；该 ZIP 由 `/download/` 本地忽略。
- 正式导入范围：仅 `Models/Worker_Male.fbx`（2,259,980 bytes，SHA-256 `66319EBF1151FFADA21B43F59896B962133F823BB9F4DFF647DBD1A644DB6A34`）与 `License.txt`（364 bytes，SHA-256 `83D8959F9FC56353ED571FBE2DC52E4BCD64508E2399501CD45AC2CE3DF0BF8C`）及必要 `.meta`。
- 未导入：其余 51 个角色、Blend、OBJ、glTF、Preview、其他源文件与示例内容。
- Avatar/Rig：Generic Avatar，`CreateFromThisModel`，23 骨骼；`isValid=true`，`isHuman=false`。不承诺跨角色 Humanoid retarget。
- 动画：FBX 导入 17 个片段。正式使用 Idle/Walk/Run；源时间约 4.167/1.25/0.875 秒。导入设置启用 Loop Time，并生成项目自有循环副本 `Player_Idle.anim`、`Player_Walk.anim`、`Player_Run.anim`，由 `PlayerLocomotion.controller` 使用。
- 视觉适配：Player 根单位缩放；`Visual` 使用 `0.53` 均匀缩放与 `0.04 m` Y 偏移。Unity 实测 Prefab 总 Bounds 高度 `1.797187 m`、最小 Y `0.000034 m`，详细值见 `docs/evidence/phase1-player-controller/ASSET_MEASUREMENTS.json`。
- 材质：FBX 自动材质导入被禁用；六个槽 `Vest/Skin/Pants/Shirt/Hat/Face` 全部重映射到项目自有 URP Lit 材质，不使用第三方纹理。
- 使用路径：`Assets/ThirdParty/Quaternius/UltimateAnimatedCharacterPack/Models/Worker_Male.fbx`。
- Git：CC0 资源内容可跟踪；不启用 LFS，不修改第三方源文件，不把 ZIP、临时调查工程或运行时证据纳入受限资源提交。
### phase2-npc-runtime-navigation: Worker_Female（同包 CC0 角色补充）

- 来源：Quaternius `Ultimate Animated Character Pack`（CC0 1.0 Universal）
- Change：`phase2-npc-runtime-navigation`
- 调查与最小导入日期：2026-12-16（Asia/Shanghai）
- 正式导入范围：仅追加 `Models/Worker_Female.fbx`（2,350,748 bytes，SHA-256 `3C0F386DF2A4C487281F9406E7DC08E28F8AB90C9EF44A06C49D62EAF423073A`）及 `.meta`；同包 `License.txt`（CC0 1.0 Universal）沿用。
- Avatar/Rig：Generic Avatar `Worker_FemaleAvatar`，`CreateFromThisModel`；`isValid=true`，`isHuman=false`。不假定与 Worker_Male Avatar/Humanoid 动画兼容。
- 动画：源片段 17 个（含 Idle/Walk/Run）；本项目生成循环副本 `Farmer_Idle.anim`、`Farmer_Walk.anim`、`Farmer_Run.anim` 与 `FarmerLocomotion.controller`（1D Speed Blend Tree）。
- 视觉适配：`Visual` 均匀缩放 `0.516371`、脚底偏移 `+0.078938 m`；原始 renderer bounds `(1.784779, 3.485863, 1.663525)`，成品约 1.80 m 高。
- 材质：FBX 自动材质导入关闭（`materialImportMode: None`）；七个槽 `Vest/Skin/Pants/Shirt/Hat/Face/Hair` 全部重映射为项目自有 URP Lit 材质（`Assets/_Project/Materials/Npc/Farmer_*.mat`），不使用第三方纹理。
- 使用路径：`Assets/ThirdParty/Quaternius/UltimateAnimatedCharacterPack/Models/Worker_Female.fbx`。
- Git：CC0 资源可跟踪；不启用 Git LFS；不修改第三方源文件；原始 ZIP 继续 Git ignored。



### phase2-village-npc-roster: 四名静态居民角色（同包 CC0）

- 来源：Quaternius `Ultimate Animated Character Pack`（CC0 1.0 Universal，包内 `License.txt` 链接 `https://creativecommons.org/publicdomain/zero/1.0/`）；原始归档同节 `download/Ultimate Animated Character Pack.zip`（76,506,651 bytes，SHA-256 `A110049B6ADE0EDC5E155F76ED720126097E8CB834FF8AE44E2085D0A845E3D6`，`/download/` 本地忽略，不入库）。
- Change：`phase2-village-npc-roster`
- 调查与最小导入日期：2026-12-25（Asia/Shanghai）
- 正式导入范围：仅追加以下 4 个 FBX 及 `.meta`（未导入整包其余 48 个角色及 Blend/glTF/OBJ/Preview）；同包 `License.txt`（CC0 1.0 Universal）沿用：
  - `Models/Viking_Male.fbx`（布兰 / 铁匠 / `npc.blacksmith.bran`）2,365,580 bytes，SHA-256 `022D068D0308F485E372398C73C9D8A90A76B1603B3DD36DC09B29572C005DB5`
  - `Models/OldClassy_Female.fbx`（塞拉 / 商人 / `npc.merchant.sela`）2,382,988 bytes，SHA-256 `F996C724869C8A74AE48314D9DC8E610CFBD8F8191696D7F177E9AAC6442794D`
  - `Models/Chef_Male.fbx`（欧文 / 酒馆老板 / `npc.tavernkeeper.owen`）2,340,092 bytes，SHA-256 `50B2FC0DD7337E91F574639A4EB74047F77F351E649D010A53E88F66CE35C919`
  - `Models/Casual2_Male.fbx`（托马斯 / 樵夫 / `npc.woodcutter.tomas`）2,280,652 bytes，SHA-256 `64EE3DFF2EB56DE489F09437CF95E255398846537B2ECC35141B8A4EC79E9962`
- Avatar/Rig：每个 FBX 独立 `ModelImporter`：`animationType=Generic`、`avatarSetup=CreateFromThisModel`、`materialImportMode=None`、`importAnimation=true`、`importCameras=false`、`importLights=false`；不假设跨角色 Generic Avatar 或 clip 兼容，不做 Humanoid retarget。
- 动画：每个角色从该 FBX 的 `|Idle` 片段生成项目自有循环副本 `<Role>_Idle.anim` 与最小 `<Role>Idle.controller`（仅 Idle 状态循环，无移动 Blend Tree、不依赖 Speed 参数）；`Animator.speed` 由 `NpcStaticResident` 在暂停时置 0。
- 材质：每角色约 7 个的项目自有 URP Lit 材质（`Assets/_Project/Materials/Npc/<Role>_*.mat`），不使用第三方纹理；按 FBX 槽名（Skin/Main/Hair/Face/Pants 等）映射以避免串色/红脸。
- Prefab：`Assets/_Project/Prefabs/Npcs/Npc_<Occupation>_<Name>.prefab`（根 `NpcStaticResident` + `Visual`/`Animator` 循环 Idle，无 CharacterController/Motor/RuntimeAgent/NavRuntime/Routine）；场景实例 `Village/Npcs/<Name>`。
- 定义资产：`Assets/_Project/Configs/Npcs/Npc_<Occupation>_<Name>.asset`。
- 视觉适配与区分度：模型选型理由/替代清单与 Apply 时逐张外观、比例、朝向、落地确认见 `docs/evidence/phase2-village-npc-roster/APPLY_REPORT.md` 与 `docs/evidence/phase2-village-npc-roster/CHARACTER_AND_PREFABS.md`。
- 头像生成：Editor 工具 `Assets/_Project/Editor/Navigation/NpcPortraitRenderer.cs` 打开正式 Village、对 `Village/Npcs/<Name>` 场景实例用隔离相机（固定 FOV 30、统一距离/朝向、纯色背景、两盏方向光）统一渲染 512×512 PNG 到 `Assets/_Project/UI/Portraits/portrait_npc_<id>.png`（含 `.meta` 与 `PORTRAITS_MANIFEST.tsv`），幂等；头像为上述 CC0 模型的机器渲染产物、非人工验收。
- 使用路径：`Assets/ThirdParty/Quaternius/UltimateAnimatedCharacterPack/Models/<Name>.fbx`。
- Git：CC0 资源可跟踪；不启用 Git LFS；不修改第三方源文件；原始 ZIP 继续 Git ignored。



## Current Change: Noto Sans SC Regular（UI 中文字体）

- Change：`phase2-village-npc-roster`
- 字体：Noto Sans SC Regular（Google Noto CJK 官方仓库发布）
- 来源：Google Noto CJK 官方仓库 `https://github.com/notofonts/noto-cjk`（Sans/OTF/SimplifiedChinese/NotoSansSC-Regular.otf）与 Google Fonts `https://fonts.google.com/noto/specimen/Noto+Sans+SC`。下载/校验日期 2026-12-25（Asia/Shanghai）。
- 授权：SIL Open Font License 1.1（OFL 1.1）。许可证全文入库 `Assets/_Project/Fonts/OFL.txt`（4,301 bytes，SHA-256 `6A73F9541C2DE74158C0E7CF6B0A58EF774F5A780BF191F2D7EC9CC53EFE2BF2`），文件头声明 “SIL Open Font License, Version 1.1”。
- 正式导入范围：`Assets/_Project/Fonts/NotoSansSC-Regular.otf`（8,331,336 bytes，SHA-256 `FAA6C9DF652116DDE789D351359F3D7E5D2285A2B2A1F04A2D7244DF706D5EA9`）、`OFL.txt`，以及 TMP 3.0.7 动态 SDF 字体资产 `Assets/_Project/Fonts/NotoSansSC-Regular SDF.asset`（GUID `0d5fd355421ae504b92ce1c5fa1328d0`）与各自 `.meta`。
- 用途：NPC 名册面板（`NpcRosterView`）中文字体，并作为 TMP fallback 追加；不用于替换项目全部字体。
- Git：OFL 1.1 允许嵌入与再分发字体并保留许可证文本；字体与许可证入库，不启用 Git LFS。

## Current Change: Unity AI Navigation Package

- Change：`phase2-npc-runtime-navigation`
- 安装日期：2026-12-16（Asia/Shanghai）
- 包：`com.unity.ai.navigation` `1.1.7`（registry `https://packages.unity.cn`；依赖 `com.unity.modules.ai` `1.0.0`）
- 许可：Unity Companion License for Unity-dependent projects（包内 `LICENSE.md`，Copyright © 2016 Unity Technologies ApS）
- 用途：仅使用官方 `NavMeshBuilder`（Editor 本地烘焙）、`NavMeshSurface`（运行时挂载数据）与 `UnityEngine.AI` 路径/采样 API；`VillageNavMeshBaker`、`VillageNavMeshLoader` 与 `NpcNavigationRuntime` 为项目自有代码。
- 来源与版本控制：通过 `Packages/manifest.json` 与 `Packages/packages-lock.json` 解析，不拷贝或修改包源码；本地生成 `Assets/_Project/Navigation/`（VillageNavMesh.asset + manifest）继续 Git ignored，不随包或派生资源提交。
- 授权说明：属于 Unity 生态依赖；无第三方 GUID 不代表可公开再分发生成数据，授权审计继续执行。
## Historical Change: Quaternius

- 调查与导入日期：2026-12-05（Asia/Shanghai）
- 最终审计与视觉验收日期：2026-12-06（Asia/Shanghai）
- 作者：`@Quaternius`
- 授权：CC0 1.0 Universal（Public Domain Dedication），允许商业使用与再分发；项目仍保留原始许可证并记录来源。
- 版本标识：归档未提供明确版本号。以真实文件名、`Standard` 标识和 SHA-256 识别，不虚构版本号。
- 当时正式导入：57 个 FBX、13 个 PNG 纹理、3 份 License，共 73 个文件、27,529,020 字节。
- Ultimate Animated Character Pack 在该历史 Change 中仅调查、未导入；后续 `phase1-player-controller` 已按最小白名单导入 `Worker_Male`。
- 历史状态：`phase1-village-art-integration` 人工视觉验收 `PASS`。第三方源文件未修改，未启用 Git LFS，原始 ZIP 保持 Git ignored 且未删除或重打包。

## Archive Sources

| Archive | Size (bytes) | SHA-256 | Imported |
|---|---:|---|---|
| `Medieval Village Pack.zip` | 8,759,271 | `BD52B3C6CFC21D3D14993EF05E6AB7F943905C8DD5EBE356513BC37120046D28` | 22 FBX + License |
| `Stylized Nature MegaKit[Standard].zip` | 104,088,529 | `298F6732B872E4CF7B30E6E7ABF9641C7F6DC6B326DF37AC089533ED7E3D58C9` | 16 FBX + 9 PNG + License |
| `Fantasy Props MegaKit[Standard].zip` | 150,213,360 | `8B6F7E806D222E585478F0E1BDC6B271BBC7BC6F84DD6AF8CA703A7C64F0CB1E` | 19 FBX + 4 PNG + License |
| `Ultimate Animated Character Pack.zip` | 76,506,651 | `A110049B6ADE0EDC5E155F76ED720126097E8CB834FF8AE44E2085D0A845E3D6` | 历史 Change 未导入；`phase1-player-controller` 仅导入 Worker_Male |

原始 ZIP 位于本地 `download/`，保持 Git ignored、未修改、未重打包。逐文件来源、目标路径、字节数与 SHA-256 见 `docs/evidence/phase1-village-art-integration/ASSET_IMPORT_MANIFEST.tsv`。

## Medieval Village Pack

| Imported path | Intended use |
|---|---|
| `Assets/ThirdParty/Quaternius/MedievalVillagePack/Models/Buildings/Blacksmith.fbx` | 铁匠铺建筑主体与入口锚点 |
| `Assets/ThirdParty/Quaternius/MedievalVillagePack/Models/Buildings/House_1.fbx` | 住宅区民居 |
| `Assets/ThirdParty/Quaternius/MedievalVillagePack/Models/Buildings/House_2.fbx` | 住宅区民居 |
| `Assets/ThirdParty/Quaternius/MedievalVillagePack/Models/Buildings/House_3.fbx` | 住宅区民居 |
| `Assets/ThirdParty/Quaternius/MedievalVillagePack/Models/Buildings/House_4.fbx` | 已导入审计；实测高度异常，排除正式 Prefab 与场景使用 |
| `Assets/ThirdParty/Quaternius/MedievalVillagePack/Models/Buildings/Inn.fbx` | 酒馆建筑主体、入口与酒馆活动区 |
| `Assets/ThirdParty/Quaternius/MedievalVillagePack/Models/Buildings/Stable.fbx` | 农场生产建筑与入口锚点 |
| `Assets/ThirdParty/Quaternius/MedievalVillagePack/Models/Props/Bag_Open.fbx` | 集市与住宅生活道具 |
| `Assets/ThirdParty/Quaternius/MedievalVillagePack/Models/Props/Bags.fbx` | 集市与农场货物 |
| `Assets/ThirdParty/Quaternius/MedievalVillagePack/Models/Props/Barrel.fbx` | 集市/酒馆/农场道具 |
| `Assets/ThirdParty/Quaternius/MedievalVillagePack/Models/Props/Bench_1.fbx` | 集市与住宅公共座椅 |
| `Assets/ThirdParty/Quaternius/MedievalVillagePack/Models/Props/Bench_2.fbx` | 集市与住宅公共座椅 |
| `Assets/ThirdParty/Quaternius/MedievalVillagePack/Models/Props/Bonfire_Lit.fbx` | 中央集市夜间氛围与公共活动地标 |
| `Assets/ThirdParty/Quaternius/MedievalVillagePack/Models/Props/Cart.fbx` | 农场与道路生活道具 |
| `Assets/ThirdParty/Quaternius/MedievalVillagePack/Models/Props/Cauldron.fbx` | 集市/酒馆公共炊具 |
| `Assets/ThirdParty/Quaternius/MedievalVillagePack/Models/Props/Crate.fbx` | 集市/农场储物道具 |
| `Assets/ThirdParty/Quaternius/MedievalVillagePack/Models/Props/Fence.fbx` | 农场及住宅边界围栏 |
| `Assets/ThirdParty/Quaternius/MedievalVillagePack/Models/Props/Hay.fbx` | 农场生产资料 |
| `Assets/ThirdParty/Quaternius/MedievalVillagePack/Models/Props/MarketStand_1.fbx` | 中央集市摊位 |
| `Assets/ThirdParty/Quaternius/MedievalVillagePack/Models/Props/MarketStand_2.fbx` | 中央集市摊位 |
| `Assets/ThirdParty/Quaternius/MedievalVillagePack/Models/Props/Package_1.fbx` | 集市商品包裹 |
| `Assets/ThirdParty/Quaternius/MedievalVillagePack/Models/Props/Well.fbx` | 中央集市公共空间地标 |
| `Assets/ThirdParty/Quaternius/MedievalVillagePack/License.txt` | 原始 CC0 License |

## Stylized Nature MegaKit (Standard)

| Imported path | Intended use |
|---|---|
| `Assets/ThirdParty/Quaternius/StylizedNatureMegaKit/License_Standard.txt` | None |
| `Assets/ThirdParty/Quaternius/StylizedNatureMegaKit/Models/Bush_Common.fbx` | 林地与外围灌木 |
| `Assets/ThirdParty/Quaternius/StylizedNatureMegaKit/Models/Bush_Common_Flowers.fbx` | 住宅/林地花灌木 |
| `Assets/ThirdParty/Quaternius/StylizedNatureMegaKit/Models/CommonTree_1.fbx` | 林地阔叶树 |
| `Assets/ThirdParty/Quaternius/StylizedNatureMegaKit/Models/CommonTree_2.fbx` | 林地阔叶树 |
| `Assets/ThirdParty/Quaternius/StylizedNatureMegaKit/Models/CommonTree_3.fbx` | 林地阔叶树 |
| `Assets/ThirdParty/Quaternius/StylizedNatureMegaKit/Models/Fern_1.fbx` | 林地地被 |
| `Assets/ThirdParty/Quaternius/StylizedNatureMegaKit/Models/Flower_3_Group.fbx` | 住宅与集市花丛 |
| `Assets/ThirdParty/Quaternius/StylizedNatureMegaKit/Models/Flower_4_Group.fbx` | 住宅与集市花丛 |
| `Assets/ThirdParty/Quaternius/StylizedNatureMegaKit/Models/Grass_Common_Tall.fbx` | 林缘与外围草丛 |
| `Assets/ThirdParty/Quaternius/StylizedNatureMegaKit/Models/Grass_Wispy_Tall.fbx` | 林缘与外围草丛 |
| `Assets/ThirdParty/Quaternius/StylizedNatureMegaKit/Models/Pebble_Round_1.fbx` | 道路与林地碎石 |
| `Assets/ThirdParty/Quaternius/StylizedNatureMegaKit/Models/Pine_1.fbx` | 林地针叶树 |
| `Assets/ThirdParty/Quaternius/StylizedNatureMegaKit/Models/Pine_2.fbx` | 林地针叶树 |
| `Assets/ThirdParty/Quaternius/StylizedNatureMegaKit/Models/Pine_3.fbx` | 林地针叶树 |
| `Assets/ThirdParty/Quaternius/StylizedNatureMegaKit/Models/Rock_Medium_1.fbx` | 林地岩石 |
| `Assets/ThirdParty/Quaternius/StylizedNatureMegaKit/Models/Rock_Medium_2.fbx` | 林地岩石 |
| `Assets/ThirdParty/Quaternius/StylizedNatureMegaKit/Textures/Bark_NormalTree.png` | 阔叶树干 BaseColor |
| `Assets/ThirdParty/Quaternius/StylizedNatureMegaKit/Textures/Bark_NormalTree_Normal.png` | 阔叶树干法线（仅视觉对比后决定是否启用） |
| `Assets/ThirdParty/Quaternius/StylizedNatureMegaKit/Textures/Flowers.png` | 花丛色板 |
| `Assets/ThirdParty/Quaternius/StylizedNatureMegaKit/Textures/Grass.png` | 草叶色板 |
| `Assets/ThirdParty/Quaternius/StylizedNatureMegaKit/Textures/Leaf_Pine_C.png` | 松针 Alpha Clipping 色板 |
| `Assets/ThirdParty/Quaternius/StylizedNatureMegaKit/Textures/Leaves.png` | 叶簇纹理参考/兼容审阅 |
| `Assets/ThirdParty/Quaternius/StylizedNatureMegaKit/Textures/Leaves_NormalTree_C.png` | 阔叶树叶 Alpha Clipping 色板 |
| `Assets/ThirdParty/Quaternius/StylizedNatureMegaKit/Textures/PathRocks_Diffuse.png` | 道路碎石色板 |
| `Assets/ThirdParty/Quaternius/StylizedNatureMegaKit/Textures/Rocks_Diffuse.png` | 岩石与碎石色板 |

Nature MTL 中存在绝对纹理路径，但本项目未导入 MTL；材质由 Unity 自研 URP 材质工厂按显式 BaseColor/Normal/Alpha 配置建立，运行资产不依赖 MTL 绝对路径。

## Fantasy Props MegaKit (Standard)

| Imported path | Intended use |
|---|---|
| `Assets/ThirdParty/Quaternius/FantasyPropsMegaKit/License_Standard.txt` | None |
| `Assets/ThirdParty/Quaternius/FantasyPropsMegaKit/Models/Anvil.fbx` | 铁匠铺工作锚点与生产道具 |
| `Assets/ThirdParty/Quaternius/FantasyPropsMegaKit/Models/Anvil_Log.fbx` | 铁匠铺原木砧座 |
| `Assets/ThirdParty/Quaternius/FantasyPropsMegaKit/Models/Axe_Bronze.fbx` | 铁匠铺工具 |
| `Assets/ThirdParty/Quaternius/FantasyPropsMegaKit/Models/Banner_1.fbx` | 酒馆招牌视觉道具 |
| `Assets/ThirdParty/Quaternius/FantasyPropsMegaKit/Models/Bottle_1.fbx` | 酒馆生活道具 |
| `Assets/ThirdParty/Quaternius/FantasyPropsMegaKit/Models/Bucket_Metal.fbx` | 铁匠铺淬火/杂务道具 |
| `Assets/ThirdParty/Quaternius/FantasyPropsMegaKit/Models/Chair_1.fbx` | 酒馆座椅 |
| `Assets/ThirdParty/Quaternius/FantasyPropsMegaKit/Models/FarmCrate_Apple.fbx` | 农场/集市农产品 |
| `Assets/ThirdParty/Quaternius/FantasyPropsMegaKit/Models/FarmCrate_Carrot.fbx` | 农场/集市农产品 |
| `Assets/ThirdParty/Quaternius/FantasyPropsMegaKit/Models/FarmCrate_Empty.fbx` | 农场周转箱 |
| `Assets/ThirdParty/Quaternius/FantasyPropsMegaKit/Models/Lantern_Wall.fbx` | 酒馆/住宅墙面灯 |
| `Assets/ThirdParty/Quaternius/FantasyPropsMegaKit/Models/Mug.fbx` | 酒馆生活道具 |
| `Assets/ThirdParty/Quaternius/FantasyPropsMegaKit/Models/Pickaxe_Bronze.fbx` | 铁匠铺工具 |
| `Assets/ThirdParty/Quaternius/FantasyPropsMegaKit/Models/Pot_1.fbx` | 酒馆/住宅炊具 |
| `Assets/ThirdParty/Quaternius/FantasyPropsMegaKit/Models/Stool.fbx` | 酒馆座椅 |
| `Assets/ThirdParty/Quaternius/FantasyPropsMegaKit/Models/Table_Large.fbx` | 酒馆桌椅 |
| `Assets/ThirdParty/Quaternius/FantasyPropsMegaKit/Models/WeaponStand.fbx` | 铁匠铺工具展示 |
| `Assets/ThirdParty/Quaternius/FantasyPropsMegaKit/Models/Whetstone.fbx` | 铁匠铺磨刀工具 |
| `Assets/ThirdParty/Quaternius/FantasyPropsMegaKit/Models/Workbench.fbx` | 铁匠铺工作台 |
| `Assets/ThirdParty/Quaternius/FantasyPropsMegaKit/Textures/T_Trim_Cloth_BaseColor.png` | Fantasy 布料 BaseColor |
| `Assets/ThirdParty/Quaternius/FantasyPropsMegaKit/Textures/T_Trim_Furniture_BaseColor.png` | Fantasy 家具 BaseColor |
| `Assets/ThirdParty/Quaternius/FantasyPropsMegaKit/Textures/T_Trim_Metal_BaseColor.png` | Fantasy 金属 BaseColor |
| `Assets/ThirdParty/Quaternius/FantasyPropsMegaKit/Textures/T_Trim_Props_BaseColor.png` | Fantasy 道具 BaseColor |

Fantasy 仅导入 BaseColor；ORM、Normal、Unreal 法线及 glTF/OBJ/Blend 未导入，避免把 ORM 错误映射到 URP Lit 通道。

## Excluded During This Change

- `Ultimate Animated Character Pack` 在该历史 Change 中未导入模型、动画、glTF、OBJ、Blend 与预览；当前玩家 Change 仅导入 `Worker_Male` FBX 和许可证。
- Nature 普通 `FBX/` 变体、MTL、OBJ、glTF、BIN 与预览图未导入；正式导入使用 `FBX (Unity)` 变体。
- Fantasy ORM/Normal/Unreal 法线、OBJ、glTF、BIN 与预览图未导入。
- 未选中的任何第三方模型、未授权外部付费资源和概念参考图未导入。

## Runtime Use

正式场景只引用 `Assets/ThirdParty/Quaternius/` 中的白名单模型/纹理与 `Assets/_Project/` 中的自研 Prefab、材质和 Editor 工具；第三方源文件不修改。
## Measured Import Footprint

- 文件系统实测（含 Unity 生成 `.meta`）：157 个文件、27,726,379 字节。
- 已批准源文件实测：57 FBX + 13 PNG + 3 TXT，共 73 个文件、27,529,020 字节。
- 生成 `.meta`：84 个，共 197,359 字节。
- 当前最大文件：`Assets/ThirdParty/Quaternius/StylizedNatureMegaKit/Textures/Bark_NormalTree_Normal.png`，4,384,496 字节。
- Git 增量：第三方导入当前约 26.44 MiB；完整 Change 的自研材质、Prefab、Editor 工具、测试、报告和 7 张截图的实际工作区增量已记录在 `docs/evidence/phase1-village-art-integration/APPLY_AUDIT.md`。当前不使用 Git LFS。

## Imported vs Investigated

- 已正式导入并纳入版本控制：Medieval Village Pack、Stylized Nature MegaKit 与 Fantasy Props MegaKit 的 57 个白名单 FBX、13 张 PNG 和 3 份许可证。
- 历史状态：Ultimate Animated Character Pack 仅调查；当前 `phase1-player-controller` 已重新确认并最小导入 `Worker_Male`，其余角色与来源格式仍未导入。
- 未导入格式：OBJ、Blend、glTF、BIN、ORM/Normal 附加纹理、示例工程、预览图及未列入白名单的整包资源。

