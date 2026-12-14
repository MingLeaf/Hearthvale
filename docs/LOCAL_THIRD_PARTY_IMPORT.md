# 本地第三方资源导入与恢复

本说明用于 Hearthvale 本地工作树恢复受限的 OccaSoftware 村庄美术。该包按 Standard Unity Asset Store EULA 使用，受限原始资源与包含实际资产数据的派生文件不进入公开 Git；正式场景仍会保存稳定的资源 GUID 引用，因此本地导入后无需改写场景 YAML。

## Quaternius 玩家角色恢复

`phase1-player-controller` 使用 CC0 `Ultimate Animated Character Pack` 的单一角色白名单：

```text
download/Ultimate Animated Character Pack.zip
Assets/ThirdParty/Quaternius/UltimateAnimatedCharacterPack/License.txt
Assets/ThirdParty/Quaternius/UltimateAnimatedCharacterPack/Models/Worker_Male.fbx
```

恢复步骤：

1. 确认 `download/Ultimate Animated Character Pack.zip` 的 SHA-256 为 `A110049B6ADE0EDC5E155F76ED720126097E8CB834FF8AE44E2085D0A845E3D6`。
2. 只提取 `License.txt` 与 `FBX/Worker_Male.fbx` 到上列路径，不使用系统文件管理器改写其他第三方资源或 `.meta`。
3. Worker_Male SHA-256 必须为 `66319EBF1151FFADA21B43F59896B962133F823BB9F4DFF647DBD1A644DB6A34`；许可证必须仍包含 CC0 1.0。
4. 在 Unity 中执行 `Tools/Hearthvale/Install Player Controller in Village` 或批准命令入口，重建 Generic Avatar 设置、项目自有循环动画副本、Animator Controller、材质和 Player Prefab。
5. 重新运行 PlayerAssetContractTests、PlayerSceneIntegrityTests 与 PlayerControllerPlayModeTests，复核 Player/Visual 缩放、脚底 Bounds、材质、输入绑定与场景引用。

该资源为 CC0，可纳入版本控制；`download/` ZIP 仍由精确忽略规则排除。
## 资源身份

| 项目 | 值 |
|---|---|
| 商店显示名 | `Low Poly Fantasy Village Environment` |
| 包内显示名 | `Low Poly Fantasy Village` |
| 包 ID | `com.occasoftware.low-poly-fantasy-village` |
| 版本 | `0.1.0` |
| 作者 | OccaSoftware |
| 获取来源 | `https://marketplace.unity.com/packages/3d/environments/fantasy/low-poly-fantasy-village-environment-286054` |
| 适用条款 | Standard Unity Asset Store EULA, `https://unity.com/legal/as-terms` |
| Unity / 渲染管线 | Unity `2022.3`；项目 URP `14.0.12` |

该资源可免费获取，但免费获取不等于 CC0 或公开再分发授权。不要将导入后的资源、打包产物或包含实际模型/纹理数据的派生文件提交到公开仓库。

## 本地目标路径

```text
Assets/ThirdParty/OccaSoftware/LowPolyFantasyVillage/
Assets/ThirdParty/OccaSoftware/LowPolyFantasyVillage.meta
```

`Assets/ThirdParty/OccaSoftware.meta` 是项目跟踪的目录元数据；其下受限包目录和包根 `.meta` 已在 `.gitignore` 中精确排除。

当前批准版本的关键身份如下。导入或移动后必须通过 Unity `AssetDatabase.AssetPathToGUID` 复核，不能通过手工改写 `.meta` 强制改 GUID：

| 资源 | 路径 | GUID |
|---|---|---|
| 包根目录 | `Assets/ThirdParty/OccaSoftware/LowPolyFantasyVillage` | `6fca85d6889f3bd409e83c3ffec3220b` |
| `package.json` | `Assets/ThirdParty/OccaSoftware/LowPolyFantasyVillage/package.json` | `389cbde61d7f02d4a94412ee7d35f1cd` |
| 作者 Demo Scene | `Assets/ThirdParty/OccaSoftware/LowPolyFantasyVillage/Samples/Demo/Scene/Village.unity` | `a6c782db10356fe4a93dd4985d7c143a` |
| 完整场景 FBX | `Assets/ThirdParty/OccaSoftware/LowPolyFantasyVillage/Samples/Demo/Scene/Village.fbx` | `8e590819e6512cd4687400d3587d8f0e` |

## 重新导入步骤

1. 使用 Unity `2022.3.62f3c1` 打开本工程，确认 `Packages/manifest.json` 中 URP 为 `14.0.12`、Input System 为 `1.14.2`。该资源不需要额外包依赖。
2. 从官方 Asset Store 页面进入 Unity Package Manager 的 My Assets，并导入 `Low Poly Fantasy Village Environment`。保持资源作者内容原样，不修改 FBX、材质、纹理、Demo Scene 或 `.meta`。
3. 默认导入通常先出现为 `Assets/Low Poly Fantasy Village/`。等待 Unity 完整导入结束，不使用系统文件管理器手工剪切，以免破坏 `.meta` 配对。
4. 在 Unity Editor 内执行一次迁移入口，将整个导入根移动到隔离目录：

```powershell
$unity = 'E:\SoftWare\Unity Hub\Editor\2022.3.62f3c1\Editor\Unity.exe'
& $unity -batchmode -nographics -quit -projectPath 'D:\codes\Unity\Hearthvale' -executeMethod Hearthvale.Editor.VillageReplacement.VillageReplacementAssetMigration.MigrateFromCommandLine -logFile 'Logs\local-occa-import.log'
```

迁移入口使用 `AssetDatabase.MoveAsset`，保持作者目录关系与 GUID，并拒绝覆盖已存在的目标目录。日志必须包含 `OCCA_MIGRATION_OK`；进程退出码必须为 `0`。

5. 在 Unity 中打开作者 `Samples/Demo/Scene/Village.unity`，确认可独立加载、无缺失资源/脚本，并确认相机、方向光与完整场景实例存在。随后打开正式 `Assets/_Project/Scenes/Village.unity`，确认 `AuthorLayout/Visual/FullScene` 和必需的材质、纹理引用恢复。首次解析依赖期间，Unity Console 若出现导入中临时错误，等待导入完成并重新打开场景后再判定。
6. 重新打开工程一次，确认正式场景引用、Build Settings、World Runtime 和 Console 仍有效。

## 可复核检查

在仓库根目录执行：

```powershell
$path = 'Assets/ThirdParty/OccaSoftware/LowPolyFantasyVillage'
$files = Get-ChildItem -LiteralPath $path -Recurse -File
[pscustomobject]@{
  FileCount = $files.Count
  TotalBytes = ($files | Measure-Object Length -Sum).Sum
  MaxBytes = ($files | Sort-Object Length -Descending | Select-Object -First 1).Length
}

git check-ignore -v $path $path.meta 'Assets/Low Poly Fantasy Village' 'Assets/Low Poly Fantasy Village.meta'
git check-ignore -q 'Assets/_Project/Scenes/Village.unity'; if ($LASTEXITCODE -ne 0) { 'PROJECT_ASSETS_NOT_IGNORED' }
git status --porcelain=v1 --untracked-files=all --ignored -- Assets/ThirdParty/OccaSoftware

Get-Content -LiteralPath 'Assets/ThirdParty/OccaSoftware/LowPolyFantasyVillage/package.json'
Get-Content -LiteralPath 'Assets/ThirdParty/OccaSoftware/LowPolyFantasyVillage/Samples/Demo/Scene/Village.unity.meta'
Get-Content -LiteralPath 'Assets/ThirdParty/OccaSoftware/LowPolyFantasyVillage/Samples/Demo/Scene/Village.fbx.meta'
```

批准版本实测为 244 个文件、21,206,814 字节，最大文件 18,198,316 字节。若数量不同，先核对 Asset Store 版本与包内容，不得直接删除差异文件或改写正式场景引用。

## Git 与恢复边界

- 受限导入根和旧导入根均由精确路径规则忽略；不要改成 `Assets/ThirdParty/` 或 `Assets/` 级宽泛规则。
- 不使用 Git LFS，不提交超过 `100 MiB` 的单文件。
- 本地导入缺失时正式场景可显示缺失引用，这是受限资源未随仓库分发的结果，不代表资源 GUID 已失效。
- 通过相同版本、相同官方来源和相同目录结构恢复；若关键 GUID 不一致，停止并报告，不修改正式场景或 `.meta` 规避问题。
- 原始包许可证文本不存在于当前导入内容中；授权依据见 `docs/THIRD_PARTY_ASSETS.md`，不得伪造许可证文件。

