# Local Third-Party Import Rehearsal

- Change：`phase1-village-scene-replacement`
- 日期：2026-12-09（Asia/Shanghai）
- 文档：`docs/LOCAL_THIRD_PARTY_IMPORT.md`
- 执行入口：`Hearthvale.Editor.VillageReplacement.VillageReplacementAssetMigration.MigrateFromCommandLine`
- Unity：`2022.3.62f3c1`
- 进程退出码：`0`
- 结果：`OCCA_MIGRATION_ALREADY_APPLIED`、`OCCA_MIGRATION_OK`

## Rehearsal Scope

为验证重新导入后采用的 Unity `AssetDatabase.MoveAsset` 路径和引用恢复入口，本次在当前已迁移工程中重新执行文档记录的同一入口。源目录正确缺失，目标目录已存在时，入口不移动或重写资源，而是重新验证：

- `Assets/ThirdParty/OccaSoftware/LowPolyFantasyVillage` 是有效 Unity 文件夹；
- 旧 `Assets/Low Poly Fantasy Village` 不再存在；
- `Samples/Demo/Scene/Village.unity` 可作为 `SceneAsset` 加载；
- `Samples/Demo/Scene/Village.fbx` 可作为完整场景 `GameObject` 加载；
- Demo Scene GUID 为 `a6c782db10356fe4a93dd4985d7c143a`；
- FBX GUID 为 `8e590819e6512cd4687400d3587d8f0e`。

正式 `Assets/_Project/Scenes/Village.unity` 对 `FullScene` 的序列化引用将在场景替换任务 `3.1` 建立，并在工程重开任务 `7.9` 再次验证。本节只证明本地导入路径、关键源资源和 GUID 恢复流程可执行。

## Validation Results

| 检查项 | 结果 |
|---|---|
| Unity batchmode 完成 | 是 |
| 进程退出码 | `0` |
| 入口识别迁移已完成 | 是 |
| 目标文件夹可解析 | 是 |
| 旧导入根不存在 | 是 |
| Demo Scene `SceneAsset` 加载 | 成功 |
| 完整场景 FBX `GameObject` 加载 | 成功 |
| Demo Scene GUID 校验 | 成功 |
| FBX GUID 校验 | 成功 |
| C# 编译错误 | 无 |
| 迁移失败标记 | 无 |

## Git Ignore Verification

```powershell
git check-ignore -v 'Assets/ThirdParty/OccaSoftware/LowPolyFantasyVillage' 'Assets/ThirdParty/OccaSoftware/LowPolyFantasyVillage.meta' 'Assets/Low Poly Fantasy Village' 'Assets/Low Poly Fantasy Village.meta'
```

实际命中：

```text
.gitignore:85:/Assets/ThirdParty/OccaSoftware/LowPolyFantasyVillage/ Assets/ThirdParty/OccaSoftware/LowPolyFantasyVillage
.gitignore:86:/Assets/ThirdParty/OccaSoftware/LowPolyFantasyVillage.meta Assets/ThirdParty/OccaSoftware/LowPolyFantasyVillage.meta
.gitignore:84:/Assets/Low Poly Fantasy Village.meta Assets/Low Poly Fantasy Village.meta
```

目标目录的 244 个文件现在均显示为 ignored，不再出现在普通 untracked 清单中。旧目录当前不存在；其精确目录规则保留，重新从 Asset Store 导入到默认路径时同样阻止误提交。

项目自有资源反证：

```text
PROJECT_ASSETS_NOT_IGNORED
PROJECT_META_NOT_IGNORED
```

## Source Integrity After Rehearsal

| 文件 | 字节数 | SHA-256 |
|---|---:|---|
| `Samples/Demo/Scene/Village.unity` | 11,417 | `234F1741B6840221A9D2F9D84AA06BA92553482D1A14A4466C6B44AB1342BF56` |
| `Samples/Demo/Scene/Village.fbx` | 18,198,316 | `1E0A42B50A70C7FA62265908873270D5F6ED5BB167B6F84515038B647174F868` |
| `Samples/Demo/Scene/Village.unity.meta` | 155 | `9F2479BE48DCA76E31743FA1CFD562AD9E9B48F2D2BFEB1E56A27A85182D18E9` |
| `Samples/Demo/Scene/Village.fbx.meta` | 3,389 | `CF393326CC83438A38B3BA49F8F6F53FA7F362A632E7B6CDC806A438EC523FD5` |

演练前后哈希一致，Demo Scene、FBX 与 `.meta` 未被改写。

## Evidence Files

- 运行日志：`docs/evidence/phase1-village-scene-replacement/logs/phase1-village-replacement-local-import-rehearsal.log`
- 日志字节数：67,922
- 日志 SHA-256：`1D577DBA1FF09584D1AFBB28E0929FB2F8C86A5435BDDEB67CD36C35B7E2BBBC`
- Git 范围基线：`docs/evidence/phase1-village-scene-replacement/RESOURCE_GIT_AUDIT.md`
- 可复现说明：`docs/LOCAL_THIRD_PARTY_IMPORT.md`

