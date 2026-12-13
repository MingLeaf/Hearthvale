# Village Scene Replacement Apply Baseline

- 日期：2026-12-09（Asia/Shanghai）
- Change：`phase1-village-scene-replacement`
- 阶段：Apply 实施前基线
- Git HEAD：`816cb580b03eba700c841f6eda7dcd1050334083`
- 分支：`main...origin/main`
- 状态：基线已记录；本 Change 尚未修改正式场景、第三方源资源、`Packages/` 或 `ProjectSettings/`

## 1. 前置 Change 与 OpenSpec 基线

- `phase1-world-runtime` 归档目录存在：`openspec/changes/archive/2026-12-09-phase1-world-runtime/`。按用户已确认的人工验收结论，该 Change 已独立归档。
- `phase1-engineering-regression-guards` 归档目录存在：`openspec/changes/archive/2026-12-09-phase1-engineering-regression-guards/`。
- 归档任务复核：`phase1-engineering-regression-guards` 为 `23/23`，无未勾选任务。
- 人工验收复核：用户在本次审核中明确确认“`phase1-engineering-regression-guards` 人工验收通过，授权独立归档”；本次未重复执行 Archive。
- 自动测试证据：`docs/evidence/phase1-engineering-regression-guards/VERIFICATION_REPORT.md` 记录 EditMode `45/45`、PlayMode `1/1`、Unity 退出码 `0`。
- 归档后 `openspec list --json` 仅列出当前活动 Change `phase1-village-scene-replacement`；进度为基线任务 `1/40`，Apply 状态为 `ready`。
- 归档后正式 Specs 兼容性复核：正式 Specs 与当前 Delta Specs 的职责边界未发现冲突；本 Change 继续演进 `village-greybox`、`village-presentation` 和 `third-party-art-assets`，不修改历史归档或当前不属于本 Change 的正式 Specs。
- `openspec validate --all --strict` 实际结果：`8 passed, 0 failed`。覆盖工程验证、运行时调试 UI、第三方资源、工程基础、村庄灰盒、村庄表现、世界时间和当前 Change。

## 2. Git 工作树基线

- 完整 `git status --short --branch` 快照：`docs/evidence/phase1-village-scene-replacement/BASELINE_GIT_STATUS.txt`。
- 快照 SHA-256：`D0DD234FBDC21C6712EDBA2D6C946A512FD17E56D09B08CCC2BFD7A249537D57`。
- 默认 `git status --short --branch` 为 `62` 行，其中首行为分支关系；工作树包含大量用户既有或前置 Change 的修改、归档移动和未跟踪文件，必须全部保留。
- 受限第三方根目录在默认状态中以目录条目折叠显示；展开全部未跟踪文件时，当前工作树共有 `374` 个未跟踪条目。
- 当前暂存区为空：`git diff --cached --name-only` 计数为 `0`。
- 未执行 `git add`、commit、push、reset、checkout 或 Git LFS 启用；仓库未配置 `lfs.repositoryformatversion`。

## 3. Unity 与依赖版本

| 项目 | 实测值 | 权威文件 |
|---|---|---|
| Unity Editor | `2022.3.62f3c1` | `ProjectSettings/ProjectVersion.txt` |
| Unity revision | `1623fc0bbb97` | `ProjectSettings/ProjectVersion.txt` |
| URP | `14.0.12` | `Packages/manifest.json` 与 `Packages/packages-lock.json` 一致 |
| Input System | `1.14.2` | `Packages/manifest.json` 与 `Packages/packages-lock.json` 一致 |

## 4. 正式场景与第三方源资源身份

| 资源 | 路径 | GUID |
|---|---|---|
| 正式 Village Scene | `Assets/_Project/Scenes/Village.unity` | `48d50c9e36743b5478872439d8aacf31` |
| OccaSoftware Demo Scene | `Assets/Low Poly Fantasy Village/Samples/Demo/Scene/Village.unity` | `a6c782db10356fe4a93dd4985d7c143a` |
| OccaSoftware 完整场景 FBX | `Assets/Low Poly Fantasy Village/Samples/Demo/Scene/Village.fbx` | `8e590819e6512cd4687400d3587d8f0e` |

`ProjectSettings/EditorBuildSettings.asset` 实测仅包含一个启用场景：

```text
Assets/_Project/Scenes/Village.unity
48d50c9e36743b5478872439d8aacf31
```

该场景是 Build Settings 首位，也是当前唯一正式构建场景。正式场景路径、GUID 和单正式场景策略必须在 Apply 中保持不变。

## 5. 第三方资源规模与结构

当前导入根：`Assets/Low Poly Fantasy Village/`

| 指标 | 实测值 |
|---|---:|
| 文件总数 | 244 |
| 总字节数 | 21,206,814 |
| `.meta` 文件数 | 126 |
| 非 `.meta` 资源文件数 | 118 |
| GUID 数 | 126 |
| 重复 GUID 分组 | 0 |
| 孤立 `.meta` | 0 |
| 最大文件 | `Samples/Demo/Scene/Village.fbx` |
| 最大文件字节数 | 18,198,316 |

逐文件字节数和 SHA-256 基线：`docs/evidence/phase1-village-scene-replacement/RESOURCE_MANIFEST_BEFORE.csv`。

## 6. 第三方资源来源与授权边界

| 项目 | 已确认事实 |
|---|---|
| 显示名 | Low Poly Fantasy Village Environment |
| 资源作者 | OccaSoftware |
| 包 ID | `com.occasoftware.low-poly-fantasy-village` |
| 版本 | `0.1.0` |
| 包清单 Unity 基线 | `2022.3`，`pipelines.universal` 为 `supported` |
| 获取方式 | 用户在 Unity Asset Store 免费获取 |
| 授权条款 | Standard Unity Asset Store EULA |
| 商品属性 | Extension Asset |
| Asset Store 来源 | `https://marketplace.unity.com/packages/3d/environments/fantasy/low-poly-fantasy-village-environment-286054` |
| EULA 入口 | `https://unity.com/legal/as-terms` |

复核依据：

- 包内 `package.json` 可读值：`displayName`、`name`、`version`、`unity`、OccaSoftware 作者信息和 URP 支持声明。
- 包内 `CHANGELOG.md` 记录 `0.1.0 - 2024-05-27`。
- Asset Store 来源、免费获取、Standard Unity Asset Store EULA 和 Extension Asset 属性由用户在 Change 审核中人工核实并明确批准。
- 包内未发现可替代商店条款的独立 CC0 许可证文本；不得把免费获取解释为 CC0、公有领域或公开再分发许可。
- 在取得明确再分发授权前，受限原始资源及包含其实际资产数据的派生文件必须保持未跟踪，不得暂存或提交。

## 7. 基线结论与实施边界

- 前置 Change 均已独立归档，正式 Specs strict validation 通过，本 Change 可以继续 Apply。
- 实施前正式场景将以独立备份和 SHA-256 证据保留；第三方资源迁移必须通过 Unity Editor 保持目录关系、文件内容和 GUID。
- 现有用户修改与未跟踪资源均属于保留范围；本 Change 只允许新增或窄改任务明确列出的项目自有文件。
- 本基线不表示场景替换、运行时不回归、碰撞、截图或人工验收已经完成。
