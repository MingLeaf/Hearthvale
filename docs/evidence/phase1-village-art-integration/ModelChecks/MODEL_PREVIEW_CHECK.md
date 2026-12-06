# Unity Model Visual Check

- Unity: `2022.3.62f3c1`
- 视图: 使用当前工程中的临时 Unity Scene、相机和方向光渲染，不使用外部参考图。
- 每个模型的右侧放置一个 `1 × 1 × 1 m` 蓝色参考方块；模型根置于 `Y = 0`，未额外修正落地偏移。
- 相机从负 Z 方向看向正 Z；报告中的朝向判断以此视图和模型正面关系为准。

## Medieval buildings

![Medieval buildings](medieval-model-check.png)

- `Blacksmith`: `Assets/ThirdParty/Quaternius/MedievalVillagePack/Models/Buildings/Blacksmith.fbx`，场景缩放 `1.25`，位置 `(-4.60, 0.00, 0.00)`。
- `Inn`: `Assets/ThirdParty/Quaternius/MedievalVillagePack/Models/Buildings/Inn.fbx`，场景缩放 `1.30`，位置 `(0.00, 0.00, 0.00)`。
- `House_2`: `Assets/ThirdParty/Quaternius/MedievalVillagePack/Models/Buildings/House_2.fbx`，场景缩放 `1.15`，位置 `(4.60, 0.00, 0.00)`。

## Nature models

![Nature models](nature-model-check.png)

- `Pine_1`: `Assets/ThirdParty/Quaternius/StylizedNatureMegaKit/Models/Pine_1.fbx`，场景缩放 `1.00`，位置 `(-6.00, 0.00, 0.00)`。
- `CommonTree_1`: `Assets/ThirdParty/Quaternius/StylizedNatureMegaKit/Models/CommonTree_1.fbx`，场景缩放 `1.00`，位置 `(0.00, 0.00, 0.00)`。
- `Rock_Medium_1`: `Assets/ThirdParty/Quaternius/StylizedNatureMegaKit/Models/Rock_Medium_1.fbx`，场景缩放 `1.00`，位置 `(6.00, 0.00, 0.00)`。

## Fantasy interaction props

![Fantasy interaction props](fantasy-model-check.png)

- `Anvil`: `Assets/ThirdParty/Quaternius/FantasyPropsMegaKit/Models/Anvil.fbx`，场景缩放 `1.00`，位置 `(-2.60, 0.00, 0.00)`。
- `Workbench`: `Assets/ThirdParty/Quaternius/FantasyPropsMegaKit/Models/Workbench.fbx`，场景缩放 `1.00`，位置 `(0.00, 0.00, 0.00)`。
- `Barrel`: `Assets/ThirdParty/Quaternius/MedievalVillagePack/Models/Props/Barrel.fbx`，场景缩放 `1.00`，位置 `(2.60, 0.00, 0.00)`。

