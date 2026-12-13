# 第三方资源迁移记录

- 日期：2026-12-09（Asia/Shanghai）
- Change：`phase1-village-scene-replacement`
- 迁移工具：Unity Editor `2022.3.62f3c1`
- 源目录：`Assets/Low Poly Fantasy Village/`
- 目标目录：`Assets/ThirdParty/OccaSoftware/LowPolyFantasyVillage/`
- 执行入口：`Hearthvale.Editor.VillageReplacement.VillageReplacementAssetMigration.MigrateFromCommandLine`

## 执行记录

迁移通过 Unity Editor API 完成，未直接移动或重写资源 YAML。首次由 `Logs/RunUnityMedium.ps1` 启动时，Unity Licensing Client 的 IPC 启动失败，进程退出码为 `199`；该次启动未发生资源迁移。随后直接使用已安装 Unity Editor 执行同一迁移入口，日志报告：

```text
OCCA_MIGRATION_MOVED: Assets/Low Poly Fantasy Village -> Assets/ThirdParty/OccaSoftware/LowPolyFantasyVillage
OCCA_MIGRATION_OK
Exiting without the bug reporter. Application will terminate with return code 0
```

迁移后旧目录和旧同级 `.meta` 均不存在；目标目录和 `Assets/ThirdParty/OccaSoftware/LowPolyFantasyVillage.meta` 均存在。

证据：

- 成功日志：`docs/evidence/phase1-village-scene-replacement/logs/phase1-village-replacement-migration-success.log`
- 成功日志 SHA-256：`385857E187350629633C31F1F954A5372C691419AF17E75485D6D8D60F730A76`
- 首次启动失败日志：`docs/evidence/phase1-village-scene-replacement/logs/phase1-village-replacement-migration-license-startup-failure.log`
- 迁移前清单：`docs/evidence/phase1-village-scene-replacement/RESOURCE_MANIFEST_BEFORE.csv`
- 迁移后清单：`docs/evidence/phase1-village-scene-replacement/RESOURCE_MANIFEST_AFTER.csv`
- 迁移后清单 SHA-256：`F4F0446EA4A8A18683EC1BBBDEA2C0865946ED90ED520834F85A7D488E900A58`

## 完整性验证

迁移后清单已将源路径的前缀统一替换为目标路径前缀，并逐文件核对字节数与 SHA-256。本次复核实际结果如下：

| 检查项 | 结果 |
|---|---:|
| 迁移前文件数 | 244 |
| 迁移后文件数 | 244 |
| 迁移后总字节数 | 21,206,814 |
| 最大文件 | `Samples/Demo/Scene/Village.fbx` |
| 最大文件字节数 | 18,198,316 |
| `.meta` 文件数 | 126 |
| 非 `.meta` 资源文件数 | 118 |
| GUID 数 | 126 |
| 重复 GUID 分组 | 0 |
| 无法解析 GUID 的 `.meta` | 0 |
| 孤立 `.meta` | 0 |
| 路径重映射后缺失文件 | 0 |
| 额外文件 | 0 |
| 字节数或 SHA-256 不一致 | 0 |

目标根目录 `.meta` 复核：

| 项目 | 值 |
|---|---|
| GUID | `6fca85d6889f3bd409e83c3ffec3220b` |
| 字节数 | 172 |
| SHA-256 | `0191BEB63CA82FB5174F1C92F85C570A5A2EEA2CD18A46EBB91EA5D7939FCA0F` |

## 关键资源身份

| 资源 | 迁移后路径 | GUID |
|---|---|---|
| 作者 Demo Scene | `Assets/ThirdParty/OccaSoftware/LowPolyFantasyVillage/Samples/Demo/Scene/Village.unity` | `a6c782db10356fe4a93dd4985d7c143a` |
| 作者完整场景 FBX | `Assets/ThirdParty/OccaSoftware/LowPolyFantasyVillage/Samples/Demo/Scene/Village.fbx` | `8e590819e6512cd4687400d3587d8f0e` |

## Demo 场景加载与引用验证

通过 Unity Editor `2022.3.62f3c1` 的 `Hearthvale.Editor.VillageReplacement.VillageReplacementDemoValidation.ValidateFromCommandLine` 入口，以 `EditorSceneManager.OpenScene(..., OpenSceneMode.Single)` 实际打开迁移后的作者 Demo Scene。验证过程不调用 `SaveScene`，不修改第三方资源。

最终实机结果：

| 检查项 | 实测结果 |
|---|---:|
| Unity 进程退出码 | `0` |
| 场景独立打开 | 成功 |
| 根 GameObject 数 | `3` |
| 根对象 | `Directional Light`、`Full scene`、`Main Camera` |
| 完整场景 FBX 根实例数 | `1` |
| Camera 数 | `1`（启用） |
| AudioListener 数 | `1`（启用） |
| Directional Light 数 | `1`（启用） |
| 缺失脚本 GameObject 数 | `0` |
| Unity 解析依赖数 | `8` |
| Demo Scene 内 FBX GUID 序列化引用数 | `13` |
| 打开后场景 dirty | `false` |

关键相机与灯光快照：

| 对象 | 属性 | 实测值 |
|---|---|---|
| Main Camera | Position | `0, 1, -10` |
| Main Camera | Rotation | `0, 0, 0` |
| Main Camera | FOV | `60.0000` |
| Main Camera | Near/Far Clip | `0.3000` / `1000.0000` |
| Directional Light | Position | `0, 3, 0` |
| Directional Light | Rotation | `50, 330, 0` |
| Directional Light | Color | `1, 0.956862748, 0.8392157, 1` |
| Directional Light | Intensity | `1.0000` |
| Directional Light | Shadows | `Soft` |

验证日志：

- `docs/evidence/phase1-village-scene-replacement/logs/phase1-village-replacement-demo-validation.log`
- SHA-256：`BB7B205EA61DBB605AFEBEF9A200DD7A6702D266D5AA6CDF781E4E755195077A`
- 日志字节数：`92,682`
- 日志包含 `OCCA_DEMO_VALIDATION_OK`，不含 `error CS`、`OCCA_DEMO_VALIDATION_FAILED` 或缺失脚本错误标记。

## 路径与源文件完整性

迁移映射保持作者目录关系：

| 资源 | 迁移前路径 | 迁移后路径 | GUID 是否不变 |
|---|---|---|---|
| Demo Scene | `Assets/Low Poly Fantasy Village/Samples/Demo/Scene/Village.unity` | `Assets/ThirdParty/OccaSoftware/LowPolyFantasyVillage/Samples/Demo/Scene/Village.unity` | 是 |
| 完整场景 FBX | `Assets/Low Poly Fantasy Village/Samples/Demo/Scene/Village.fbx` | `Assets/ThirdParty/OccaSoftware/LowPolyFantasyVillage/Samples/Demo/Scene/Village.fbx` | 是 |

迁移后关键文件字节数与 SHA-256：

| 文件 | 字节数 | SHA-256 |
|---|---:|---|
| `Village.unity` | 11,417 | `234F1741B6840221A9D2F9D84AA06BA92553482D1A14A4466C6B44AB1342BF56` |
| `Village.fbx` | 18,198,316 | `1E0A42B50A70C7FA62265908873270D5F6ED5BB167B6F84515038B647174F868` |
| `Village.unity.meta` | 155 | `9F2479BE48DCA76E31743FA1CFD562AD9E9B48F2D2BFEB1E56A27A85182D18E9` |
| `Village.fbx.meta` | 3,389 | `CF393326CC83438A38B3BA49F8F6F53FA7F362A632E7B6CDC806A438EC523FD5` |

Demo Scene 与 FBX 在上述验证执行前后重新计算 SHA-256，结果完全一致。迁移前、后清单也记录了相同的字节数与哈希，因此目录迁移和只读场景打开均未改写作者源文件。

## 边界与后续

- 受限第三方原始资源仍保持未跟踪，尚未建立最终 `.gitignore`；不得在资源范围审计完成前暂存或提交。
- 未修改 Demo Scene、FBX、材质、纹理、第三方源码、`Packages/` 或 `ProjectSettings/`。
