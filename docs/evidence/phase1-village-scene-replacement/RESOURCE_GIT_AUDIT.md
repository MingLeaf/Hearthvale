# Third-Party Resource Git Audit

- Change：`phase1-village-scene-replacement`
- 日期：2026-12-09（Asia/Shanghai）
- Git HEAD：`816cb580b03eba700c841f6eda7dcd1050334083`
- 审计范围：OccaSoftware 资源迁移、对应 `.meta`、依赖/配置边界、暂存区、Git LFS 与第三方源文件完整性
- 结论：迁移产生 244 个未跟踪目标文件，旧导入根不存在，暂存区为空，未发现配置或第三方源内容意外修改；资源在精确忽略规则建立前继续保持未跟踪，不暂存、不提交

## Command Summary

本次使用只读 Git 和 PowerShell 文件检查，未执行 `git add`、commit、push、LFS 初始化、资源删除或文件移动。

```powershell
git status --porcelain=v1 --untracked-files=all -- Assets/ThirdParty/OccaSoftware/LowPolyFantasyVillage
git status --porcelain=v1 --untracked-files=all -- Packages
git status --porcelain=v1 --untracked-files=all -- ProjectSettings
git status --porcelain=v1 --untracked-files=all -- Assets/ThirdParty/Quaternius
git diff --cached --name-only
git diff --name-only HEAD -- Packages ProjectSettings Assets/ThirdParty/OccaSoftware/LowPolyFantasyVillage
git trace/git-lfs state checks:
  Test-Path .gitattributes
  git lfs ls-files

Get-ChildItem Assets/ThirdParty/OccaSoftware/LowPolyFantasyVillage -Recurse -File
Get-FileHash ... -Algorithm SHA256
Import-Csv RESOURCE_MANIFEST_BEFORE.csv
Import-Csv RESOURCE_MANIFEST_AFTER.csv
```

## Path and Status Audit

| 检查项 | 实测结果 |
|---|---:|
| 旧导入根 `Assets/Low Poly Fantasy Village/` 存在 | 否 |
| 旧同级 `.meta` 存在 | 否 |
| 目标导入根存在 | 是 |
| 目标同级 `.meta` 存在 | 是 |
| Git status 中旧路径条目 | 0 |
| Git status 中目标路径条目 | 244 |
| 目标路径已跟踪文件 | 0 |
| 目标路径暂存文件 | 0 |
| 全局暂存文件 | 0 |

Git 当前把目标包视为 244 个未跟踪文件，而不是暂存后的 rename；这是预期的隔离状态。迁移前后清单的逐文件映射、字节数和 SHA-256 已证明文件身份不变，未通过暂存或提交改变 Git 历史。

## Metadata and File Integrity

| 检查项 | 实测结果 |
|---|---:|
| 文件总数 | 244 |
| 总字节数 | 21,206,814 |
| `.meta` 数 | 126 |
| 非 `.meta` 资源数 | 118 |
| 有目标文件的 `.meta` | 126/126 |
| 有 `.meta` 的非资源文件 | 118/118 |
| 重复 GUID 分组 | 0 |
| 孤立 `.meta` | 0 |
| 迁移前后按相对路径映射的行数 | 244 |
| 映射后路径缺失 | 0 |
| 字节数或 SHA-256 不一致 | 0 |
| 最大文件 | `Samples/Demo/Scene/Village.fbx` |
| 最大文件字节数 | 18,198,316 |

作者 Demo Scene 与 FBX 在本次审计时重新计算的哈希与迁移证据一致：

| 文件 | 字节数 | SHA-256 |
|---|---:|---|
| `Samples/Demo/Scene/Village.unity` | 11,417 | `234F1741B6840221A9D2F9D84AA06BA92553482D1A14A4466C6B44AB1342BF56` |
| `Samples/Demo/Scene/Village.fbx` | 18,198,316 | `1E0A42B50A70C7FA62265908873270D5F6ED5BB167B6F84515038B647174F868` |
| `Samples/Demo/Scene/Village.unity.meta` | 155 | `9F2479BE48DCA76E31743FA1CFD562AD9E9B48F2D2BFEB1E56A27A85182D18E9` |
| `Samples/Demo/Scene/Village.fbx.meta` | 3,389 | `CF393326CC83438A38B3BA49F8F6F53FA7F362A632E7B6CDC806A438EC523FD5` |

## Configuration and Source Boundaries

| 边界 | 实测结果 |
|---|---|
| `Packages/` 的未跟踪/修改/删除条目 | 无 |
| `ProjectSettings/` 的未跟踪/修改/删除条目 | 无 |
| `Packages/manifest.json` 中 URP | `14.0.12` |
| `Packages/manifest.json` 中 Input System | `1.14.2` |
| `Assets/ThirdParty/Quaternius/` 修改条目 | 无 |
| Git LFS 指针/规则 | 无 `.gitattributes`，`git lfs ls-files` 为空 |
| 第三方 Demo Scene/FBX/材质/纹理/源码修改 | 未发现；关键源文件哈希与迁移前一致 |

## Git Strategy

当前资源按 Standard Unity Asset Store EULA 使用，免费获取不构成公开再分发授权。因此：

- 原始资源与包含实际资产数据的派生文件保持未跟踪。
- 下一任务建立仅针对受限导入根的精确 `.gitignore`，禁止使用会误忽略 `Assets/_Project/` 的宽泛规则。
- 不启用 Git LFS，不提交超过 `100 MiB` 的文件；当前最大文件为 18,198,316 字节。
- 在人工明确授权前不暂存、commit 或 push 这些文件，也不删除用户已导入资源。

## Limitations

- 本审计确认 Git 工作区边界，不代表已获得公开再分发许可。
- 本审计只证明迁移后的文件与迁移前逐文件一致；正式场景引用恢复验证将在场景替换和工程重开任务中继续执行。
- 既有用户未提交改动未被修改、暂存或清理。
