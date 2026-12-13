# TextMeshPro Essential Resources 导入审计

- 来源包：`com.unity.textmeshpro@3.0.7`
- 源文件：`Library/PackageCache/com.unity.textmeshpro@3.0.7/Package Resources/TMP Essential Resources.unitypackage`
- 源文件大小：1,323,954 字节
- 来源授权：TextMesh Pro copyright © 2021 Unity Technologies ApS，按 Unity Companion License 用于 Unity 依赖项目。Liberation Sans 单独随附 SIL Open Font License 1.1 文本。
- 导入目录：`Assets/TextMesh Pro/`
- 目录例外：该路径是 Unity 官方包默认目录，仅作为本轮 TMP Essential Resources 的有限例外；未将其扩大到其他第三方资产。
- 未导入：`TMP Examples & Extras.unitypackage`、Examples & Extras 目录、额外字体、示例场景或演示资源。
- 完整性：导入树共 26 个文件，其中 10 个资源文件、10 个对应资源 `.meta`、5 个目录 `.meta` 和根目录 `.meta`。缺失或孤立 `.meta` 均为 0。

## 资源文件及大小

| 文件 | 字节 |
| --- | ---: |
| `Fonts/LiberationSans - OFL.txt` | 4,469 |
| `Fonts/LiberationSans.ttf` | 350,200 |
| `Resources/Fonts & Materials/LiberationSans SDF - Fallback.asset` | 9,266 |
| `Resources/Fonts & Materials/LiberationSans SDF.asset` | 2,256,862 |
| `Resources/LineBreaking Following Characters.txt` | 269 |
| `Resources/LineBreaking Leading Characters.txt` | 95 |
| `Resources/Style Sheets/Default Style Sheet.asset` | 4,953 |
| `Resources/TMP Settings.asset` | 1,646 |
| `Shaders/TMP_SDF-Mobile.shader` | 7,674 |
| `Shaders/TMPro_Properties.cginc` | 2,843 |

## `.meta` 清单

| `.meta` | 字节 |
| --- | ---: |
| `Assets/TextMesh Pro.meta` | 172 |
| `Assets/TextMesh Pro/Fonts.meta` | 172 |
| `Assets/TextMesh Pro/Fonts/LiberationSans - OFL.txt.meta` | 177 |
| `Assets/TextMesh Pro/Fonts/LiberationSans.ttf.meta` | 414 |
| `Assets/TextMesh Pro/Resources.meta` | 172 |
| `Assets/TextMesh Pro/Resources/Fonts & Materials.meta` | 191 |
| `Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF - Fallback.asset.meta` | 179 |
| `Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset.meta` | 179 |
| `Assets/TextMesh Pro/Resources/LineBreaking Following Characters.txt.meta` | 179 |
| `Assets/TextMesh Pro/Resources/LineBreaking Leading Characters.txt.meta` | 179 |
| `Assets/TextMesh Pro/Resources/Style Sheets.meta` | 191 |
| `Assets/TextMesh Pro/Resources/Style Sheets/Default Style Sheet.asset.meta` | 181 |
| `Assets/TextMesh Pro/Resources/TMP Settings.asset.meta` | 179 |
| `Assets/TextMesh Pro/Shaders.meta` | 172 |
| `Assets/TextMesh Pro/Shaders/TMP_SDF-Mobile.shader.meta` | 204 |
| `Assets/TextMesh Pro/Shaders/TMPro_Properties.cginc.meta` | 204 |

## 验证

- `Assets/TextMesh Pro/` 下仅存在 `Fonts`、`Resources`、`Shaders` 三个目录。
- 未发现名称包含 `Example` 或 `Extra` 的导入目录。
- 只存在 Liberation Sans 一份字体及官方 SDF 资源，未添加额外字体。
- 导入资源由 `WorldRuntimeVillageInstaller` 使用，并纳入全仓 `.meta` 完整性审计。
