# Third-Party Assets

- 调查与导入日期：2026-12-05（Asia/Shanghai）
- 最终审计与视觉验收日期：2026-12-06（Asia/Shanghai）
- 作者：`@Quaternius`
- 授权：CC0 1.0 Universal（Public Domain Dedication），允许商业使用与再分发；项目仍保留原始许可证并记录来源。
- 版本标识：归档未提供明确版本号。以真实文件名、`Standard` 标识和 SHA-256 识别，不虚构版本号。
- 本轮正式导入：57 个 FBX、13 个 PNG 纹理、3 份 License，共 73 个文件、27,529,020 字节。
- Ultimate Animated Character Pack 本轮仅调查、未导入；玩家/NPC 动画接入留给后续 Change。
- 最终状态：人工视觉验收 `PASS`；正式场景美术已冻结。第三方源文件未修改，未启用 Git LFS，原始 ZIP 保持 Git ignored 且未删除或重打包。

## Archive Sources

| Archive | Size (bytes) | SHA-256 | Imported |
|---|---:|---|---|
| `Medieval Village Pack.zip` | 8,759,271 | `BD52B3C6CFC21D3D14993EF05E6AB7F943905C8DD5EBE356513BC37120046D28` | 22 FBX + License |
| `Stylized Nature MegaKit[Standard].zip` | 104,088,529 | `298F6732B872E4CF7B30E6E7ABF9641C7F6DC6B326DF37AC089533ED7E3D58C9` | 16 FBX + 9 PNG + License |
| `Fantasy Props MegaKit[Standard].zip` | 150,213,360 | `8B6F7E806D222E585478F0E1BDC6B271BBC7BC6F84DD6AF8CA703A7C64F0CB1E` | 19 FBX + 4 PNG + License |
| `Ultimate Animated Character Pack.zip` | 76,506,651 | `A110049B6ADE0EDC5E155F76ED720126097E8CB834FF8AE44E2085D0A845E3D6` | 未导入（仅调查） |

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

- `Ultimate Animated Character Pack` 的模型、动画、glTF、OBJ、Blend 与预览文件均未导入。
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
- 仅调查、未导入：Ultimate Animated Character Pack 的模型、动画及预览文件；后续玩家/NPC Change 须重新确认实际选用范围和版本控制体积。
- 未导入格式：OBJ、Blend、glTF、BIN、ORM/Normal 附加纹理、示例工程、预览图及未列入白名单的整包资源。

