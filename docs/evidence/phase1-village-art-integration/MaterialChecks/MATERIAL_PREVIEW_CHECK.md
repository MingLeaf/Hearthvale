# Unity Material Visual Check

- Unity: `2022.3.62f3c1`
- 本报告与图片由当前工程中的正式 URP 材质和临时 Unity Scene 实际渲染生成，不是概念参考图。
- 图片使用 `Universal Render Pipeline/Lit`、暖色方向光、Soft Shadows 与 FOV 45。
- 树叶、松针与花材质使用 Alpha Clipping、双面渲染和 AlphaTest 队列。

## Medieval buildings

![Medieval buildings](medieval-material-check.png)

- `Blacksmith`: `1` Renderer，`7659` 三角形，源材质 `Plaster, RoofTiles_Red, Stone_Dark, Stone_Light, Windows, Wood, Wood_Light, Wood_Side`，正式材质 `DarkStone, LightWood, Plaster, RedRoof, Stone, Window, Wood, Wood`，BaseMap `无（纯色）`。
- `Inn`: `1` Renderer，`7756` 三角形，源材质 `Plaster, RoofTiles_Red, Stone_Dark, Stone_Light, Windows, Wood, Wood_Light`，正式材质 `DarkStone, LightWood, Plaster, RedRoof, Stone, Window, Wood`，BaseMap `无（纯色）`。
- `House_2`: `1` Renderer，`7162` 三角形，源材质 `Beige, RoofTiles, Stone, Stone_Dark, Stone_Light, Windows, Wood, Wood_Light, Wood_Side`，正式材质 `BeigePlaster, BrownRoof, DarkStone, LightWood, Stone, Stone, Window, Wood, Wood`，BaseMap `无（纯色）`。

## Nature models

![Nature models](nature-material-check.png)

- `Pine_1`: `1` Renderer，`3947` 三角形，源材质 `Bark_NormalTree, Leaves_Pine`，正式材质 `Bark, PineNeedles`，BaseMap `Assets/ThirdParty/Quaternius/StylizedNatureMegaKit/Textures/Bark_NormalTree.png, Assets/ThirdParty/Quaternius/StylizedNatureMegaKit/Textures/Leaf_Pine_C.png`。
- `CommonTree_1`: `1` Renderer，`6265` 三角形，源材质 `Bark_NormalTree, Leaves_NormalTree`，正式材质 `Bark, Leaves`，BaseMap `Assets/ThirdParty/Quaternius/StylizedNatureMegaKit/Textures/Bark_NormalTree.png, Assets/ThirdParty/Quaternius/StylizedNatureMegaKit/Textures/Leaves_NormalTree_C.png`。
- `Rock_Medium_1`: `1` Renderer，`342` 三角形，源材质 `Rocks`，正式材质 `Rock`，BaseMap `Assets/ThirdParty/Quaternius/StylizedNatureMegaKit/Textures/Rocks_Diffuse.png`。

## Fantasy interaction props

![Fantasy interaction props](fantasy-material-check.png)

- `Anvil`: `1` Renderer，`750` 三角形，源材质 `MI_Trim_Metal`，正式材质 `FantasyMetal`，BaseMap `Assets/ThirdParty/Quaternius/FantasyPropsMegaKit/Textures/T_Trim_Metal_BaseColor.png`。
- `Workbench`: `1` Renderer，`1368` 三角形，源材质 `MI_Trim_Furniture, MI_Trim_Metal`，正式材质 `FantasyFurniture, FantasyMetal`，BaseMap `Assets/ThirdParty/Quaternius/FantasyPropsMegaKit/Textures/T_Trim_Furniture_BaseColor.png, Assets/ThirdParty/Quaternius/FantasyPropsMegaKit/Textures/T_Trim_Metal_BaseColor.png`。
- `Barrel`: `1` Renderer，`1312` 三角形，源材质 `DarkWood, Stone, Wood`，正式材质 `DarkWood, Stone, Wood`，BaseMap `无（纯色）`。

