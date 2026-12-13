# Engineering Regression Guards Verification Report

- 日期：2026-12-06（Asia/Shanghai）
- Change：`phase1-engineering-regression-guards`
- 状态：Apply 验证完成，等待人工审核；未 Archive、未 Commit、未 Push
- Unity：`2022.3.62f3c1`
- URP：`14.0.12`
- 最终隔离基线 HEAD：`816cb580b03eba700c841f6eda7dcd1050334083`

## 1. 为什么使用干净工作树

主工作区包含大量不属于本 Change 的 `phase1-world-runtime` 未提交改动，以及同样未提交的场景/文档变化。这些文件会改变测试发现范围、场景集合和初始化状态，不能作为本 Change 的最终验收基线。

因此从当前 HEAD 创建隔离工作树：

```text
D:\codes\Unity\Hearthvale-clean-baseline
```

只带入本 Change 批准修改的三个 EditMode 测试文件，不复制主工作区的 World Runtime 源码、场景改动、Prefab、材质或其他未提交文件。

干净基线中的批准实现差异为：

```text
Assets/_Project/Tests/EditMode/GreyboxMaterialTests.cs
Assets/_Project/Tests/EditMode/VillageLayoutTests.cs
Assets/_Project/Tests/EditMode/VillageArtToolingTests.cs
```

`git diff --stat`：3 files changed, 320 insertions(+), 2 deletions(-)。

Unity 运行还在干净基线产生以下 ProjectSettings 工作副本变化；它们不是本 Change 的批准实现，不纳入提交：

```text
ProjectSettings/Packages/com.unity.testtools.codecoverage/Settings.json
ProjectSettings/QualitySettings.asset
ProjectSettings/ShaderGraphSettings.asset
```

## 2. 实际执行命令

通过仓库脚本启动 Unity：

```powershell
& '.\Logs\RunUnityMedium.ps1' -UnityArguments @(
  '-batchmode',
  '-nographics',
  '-projectPath', 'D:\codes\Unity\Hearthvale-clean-baseline',
  '-runTests',
  '-testPlatform', 'EditMode',
  '-testResults', 'D:\codes\Unity\Hearthvale-clean-baseline\Logs\regression-guards-editmode-02.xml',
  '-logFile', 'D:\codes\Unity\Hearthvale-clean-baseline\Logs\regression-guards-editmode-02.log'
)
```

```powershell
& '.\Logs\RunUnityMedium.ps1' -UnityArguments @(
  '-batchmode',
  '-nographics',
  '-projectPath', 'D:\codes\Unity\Hearthvale-clean-baseline',
  '-runTests',
  '-testPlatform', 'PlayMode',
  '-testResults', 'D:\codes\Unity\Hearthvale-clean-baseline\Logs\regression-guards-playmode.xml',
  '-logFile', 'D:\codes\Unity\Hearthvale-clean-baseline\Logs\regression-guards-playmode.log'
)
```

Unity 日志记录的实际参数与上述内容一致。两个 Unity 进程退出码均为 `0`，日志均显示 `ExitCode: 0`。

## 3. 最终测试结果

| 测试类型 | total | passed | failed | skipped | duration | result |
|---|---:|---:|---:|---:|---:|---|
| EditMode | 45 | 45 | 0 | 0 | 4.1062006 s | Passed |
| PlayMode | 1 | 1 | 0 | 0 | 0.1576702 s | Passed |

EditMode fixture 计数：

| Fixture | passed/total |
|---|---:|
| `ProjectFoundationSettingsTests` | 7/7 |
| `ThirdPartyAssetContractTests` | 5/5 |
| `VillageArtImportContractTests` | 4/4 |
| `VillageArtToolingTests` | 10/10 |
| `VillageBuildSettingsTests` | 2/2 |
| `VillageLayoutTests` | 9/9 |
| `VillageMaterialContractTests` | 4/4 |
| `VillagePrefabContractTests` | 4/4 |

PlayMode fixture：`VillageSmokeTests` 1/1。

## 4. 证据文件与 SHA-256

| 文件 | 字节数 | SHA-256 |
|---|---:|---|
| `Logs/regression-guards-editmode-02.xml` | 31515 | `93C3F749C971E0EA09FD4C57F568BAEC08D1F304989F3508EA23138034B1A75A` |
| `Logs/regression-guards-editmode-02.log` | 183107 | `6855C4533911B906CF04949A15B1FA4B0F251A5647A0FCA9F06161C5D0D4695E` |
| `Logs/regression-guards-playmode.xml` | 3440 | `20519AB52011862EA109FA1517EC14122A870DD6EF90F6714343E67A5A34077D` |
| `Logs/regression-guards-playmode.log` | 122978 | `F344D7601F362A2D2C90E1FD1ADDCA6A20AA6BA42CAD8FC7F26D479490C3D9CE` |

三个批准测试文件与干净基线一致：

| 文件 | SHA-256 |
|---|---|
| `Assets/_Project/Tests/EditMode/GreyboxMaterialTests.cs` | `94EB21895BAF0285A2669325DC44F5806E3AD32F307A59BD230D70F957694248` |
| `Assets/_Project/Tests/EditMode/VillageLayoutTests.cs` | `E674B178FA866ABECD7C5911F1B6B00EB223A69B6DEB2DDD07A7F92F8ACAC018` |
| `Assets/_Project/Tests/EditMode/VillageArtToolingTests.cs` | `CB6DD2A6CB5323F58D0B8FBF4832947A54A9C9C661A644385878020646DDFB8C` |

## 5. 主工作区组合测试为何不是最终基线

主工作区曾运行组合目标测试并生成：

```text
Logs/engineering-regression-guards-target-editmode.xml
65/84 passed, 19 failed
SHA-256 F93A122636E34844D64F08E27209380BB9948857EF9FCF65367C802AB6C2EEF6
```

失败由未归属本 Change 的 World Runtime 代码、场景状态和不稳定初始化引起，不能用于证明本 Change 失败，也不能用于证明其通过。该结果只作为污染基线诊断保留；最终结论使用隔离工作树的 `45/45 + 1/1`。

## 6. Requirement 追踪矩阵

### `engineering-verification`

| Requirement / Scenario | 自动化或人工证据 | 已知限制 |
|---|---|---|
| Automated verification produces reproducible evidence | 本报告列出 HEAD、Unity 版本、实际参数、XML/日志路径、计数与哈希；最终 XML 可重复读取 | 证据依赖当前机器路径与 Unity 安装；其他环境需保留同等字段 |
| Successful verification is replayable | EditMode XML、PlayMode XML、完整日志、进程退出码及测试文件哈希 | 未在第二台主机复跑 |
| Incomplete evidence cannot establish acceptance | 本 Change 不使用口头摘要或仅有控制台文本作为通过结论；使用结构化 XML | 属于审计规则，没有单独伪造不完整证据的负向测试 |
| Rerun result differs from recorded evidence | 主工作区 `65/84` 与隔离基线 `45/45` 的矛盾被明确隔离并报告，未合并为一个结果 | 仍需人工复核差异来源 |
| Unity batch diagnostics distinguish environment warnings from failures | `regression-guards-editmode-02.log`/PlayMode 日志含 Licensing 与 `Forcing GfxDevice: Null`，但 XML 全通过且退出码为 0；见 `ED-002` | 分类针对当前 Unity/许可证环境 |
| Null graphics warnings accompany passing tests | EditMode/PlayMode 日志与对应 XML | 无独立图形设备渲染性能数据 |
| Compilation or test failure is not hidden by logs | 最终测试前先检查 XML、失败计数和退出码；主工作区失败 XML 被保留而非忽略 | 未故意注入编译失败进行演练 |
| Expected exception is separated from unexpected failure | 最终通过 XML 不含失败；既有失败/预期异常记录保留在历史证据中。`VillageArtToolingTests` 对预期 `InvalidOperationException` 断言并检查无部分修改 | 没有全局异常分类器，按测试路径审查 |
| Editor tests isolate and restore scene state | `VillageArtToolingTests` 与 `VillageLayoutTests` 的 SetUp/TearDown 快照和恢复断言；`SceneIsolationGuardReportsDirtyUntitledSceneWithoutMutatingActiveScene`；两者最终共 19/19 通过 | `TearDown` 失败路径未用故意失败测试单独演练 |
| Passing test restores scene state | `SceneIsolationGuardReportsDirtyUntitledSceneWithoutMutatingActiveScene` 断言 dirty untitled 场景不被修改并报告诊断 | 仅覆盖当前诊断场景组合 |
| Failing test still performs cleanup | 代码审查确认 `finally`/TearDown 路径；最终整套测试未残留场景污染 | 缺少故意断言失败的独立演练 |
| Ambient unsaved scene blocks isolation | `SceneIsolationGuardReportsDirtyUntitledSceneWithoutMutatingActiveScene` 覆盖 dirty untitled；`VillageLayoutTests`/`VillageArtToolingTests` 前置检查覆盖通用 dirty/unsaved 条件 | 无路径但干净默认场景允许通过，属于已知白名单 |
| Validation failures expose actionable context | 场景与工具测试失败消息包含对象路径、检查项、期望/实际值；`ValidationFailsWithConcreteRoadPathWhenRequiredColliderIsDisabled` 与所有权冲突测试 | “无 locator”无完全独立负向测试，主要由源码审查与诊断内容断言支持 |
| Scene rule reports the failing object | `ValidationFailsWithConcreteRoadPathWhenRequiredColliderIsDisabled` 断言道路对象路径；`VillageLayoutTests` 对缺失路径输出具体路径 | 仅覆盖已实现检查项 |
| Ownership conflict reports both sides | `UnknownObjectInsideOwnedArtRootAbortsPreflightWithoutPartialMutation`；`SafetyBoundaryPreflightConflictAbortsWithoutPartialMutation` 的 5 类冲突 | 诊断 owner 文案未逐字快照 |
| Diagnostic lacks locator | 场景隔离测试报告 active scene、count、loaded/unsafe scenes；正式 Spec 禁止把泛化失败计为完整诊断 | 没有专门构造无 locator 异常的独立测试 |

### `village-presentation` 新增 Requirements

| Requirement / Scenario | 自动化或人工证据 | 已知限制 |
|---|---|---|
| Third-party models are validated before placement | `ModelChecks/MODEL_PREVIEW_CHECK.md`、`IMPORTED_MODEL_BOUNDS.tsv`、`ASSET_IMPORT_REPORT.md`；`VillagePrefabContractTests.PrefabAssetsMatchApprovedUsableModelSelection` | 历史摘要残留“约0.16 m”旧文本；权威精确值为 `0.204 m` |
| Candidate model has measured placement evidence | 模型检查图、Bounds/Pivot/材质槽 TSV、Prefab 与布局引用 | 人工视觉检查，非逐模型自动几何比较 |
| Model scale or pivot is unsuitable | `House_4` 记录并排除；`Stable` 记录 Pivot X 偏移 `1.307 m` 并使用 Bounds 补偿；`Barrel` 原始 `0.204 m`，实例缩放 `4.2x` | 没有自动扫描全部候选源模型的排除规则 |
| Model facing differs from authored direction | Model Check 记录 Medieval 正面朝负 Z；截图与 Prefab 入口锚点检查确认朝向 | 朝向为人工判定 |
| URP material channels retain semantic meaning | `MATERIAL_PREVIEW_CHECK.md`、材质断言、正式场景截图 | 无全源纹理自动通道审计 |
| Unsupported ORM and normal sources remain unconnected | `GreyboxMaterialTests.FantasyAssetsUseBaseColorOnlyWithoutOrmOrUnrealNormalMaps` 断言 Bump/MetallicGloss/Occlusion 为空 | 未来新增纹理需重新审核 |
| Foliage transparency uses alpha clipping | `LeafFlowerMaterialsUseOpaqueAlphaClippingAndTwoSidedRendering`；七张截图无粉色/缺失纹理 | Cutoff 与视觉结论为当前资源实测，不代表所有未来资源 |
| Material semantic mismatch is detected | 上述材质测试与 `VisibleRenderersUseCompleteProjectUrpMaterials` | 不能自动识别所有未知法线空间/ORM 语义 |

## 7. 测试覆盖清单

### `VillageLayoutTests`（9/9）

- `RequiredZonesAndNamedRootsExist`
- `SafetyBoundaryIsInvisibleClosedAndAlignedToGround`
- `RoadsAndGroundUseMeasuredWidths`
- `SpurRoadsConnectMainRoutesToRequiredAreas`
- `BuildingsRemainOutsideRoadCorridorsWithTwoMeterClearance`
- `PrincipalBuildingsKeepAtLeastTwoMetersSeparation`
- `WoodlandTrunksStayClearOfRoadsAndBuildings`
- `PerimeterForestFormsNaturalBoundaryInsideGround`
- `SpawnLightingAndCameraAreUsable`

这些测试分别断言道路 `4 m`/`3 m`、`2 m` 净距、树干 Collider、外围森林在地面内、Spawn/灯光/Camera 与四段 SafetyBoundary；不是 Visual Bounds 聚合判断。

### `VillageArtToolingTests`（10/10）

- `SecondBuildIsIdempotentAndDoesNotChangeTheFormalScene`
- `UnknownObjectInsideOwnedArtRootAbortsPreflightWithoutPartialMutation`
- `SafetyBoundaryPreflightConflictAbortsWithoutPartialMutation`（Trigger、WrongSize、ExtraComponent、UnknownChild、DuplicateSegment 共 5 case）
- `ValidationFailsWithConcreteRoadPathWhenRequiredColliderIsDisabled`
- `SuccessfulValidationReportContainsMetricsMeasuredFromTheScene`
- `SceneIsolationGuardReportsDirtyUntitledSceneWithoutMutatingActiveScene`

覆盖二次构建幂等、场景签名不变、所有权冲突中止、部分修改防护、可定位验证失败、实测指标和场景隔离。

### `VillagePrefabContractTests`（4/4）

覆盖批准模型集合、`House_4` 排除、Visual/Collision/Anchors 分离、Renderer 归属、基础 Collider 白名单、无推迟的 MonoBehaviour、锚点站立空间与 URP 材质完整性。

### `VillageArtImportContractTests`（4/4）

覆盖模型导入设置、纹理颜色/Alpha/采样设置、无绝对源路径、依赖可解析及每个批准模型的测量报告覆盖。

### `VillageMaterialContractTests`（4/4）

覆盖批准材质集合、BaseMap 完整、Alpha Clipping/双面渲染，以及 Fantasy BaseColor-only 约束。

### `VillageSmokeTests`（PlayMode 1/1）

覆盖 Village 加载、必需区域、Renderer/Material/Shader/Texture 非空、Spawn、软阴影方向光、Camera FOV 45、运行时场景策略、Unload 和 active scene 恢复。

## 8. 文本一致性与资源审计

已逐项检索并人工复核：

- 道路净距要求只依据 Collider；Visual Bounds 仅用于视觉范围，不存在“Visual Bounds 作为道路通行证据”的冲突。
- Fantasy 材质的 ORM 与 Unreal 法线仍保持未连接；BaseColor-only 测试与 `MATERIAL_PREVIEW_CHECK.md` 一致。
- 树叶/花使用 Alpha Clipping、双面渲染；Prefab Collider 与锚点空间测试未被放宽。
- 正式 Spec 仍保留 Village GUID、Build Settings、URP、场景加载、内圈通行和资源完整性约束。
- `phase1-world-runtime` 条目全部为 `Open`，未计入本 Change 的 45/45 或 1/1 验收。
- 七张实际截图均存在、分辨率为 1920×1080，哈希与 `docs/evidence/phase1-village-art-integration/SCREENSHOT_CAPTURE.tsv` 一致；截图不是概念图。
- 第三方授权文件、导入清单、Bounds 记录和 SHA-256 清单存在；`download/` 原始 ZIP 未在本 Change 修改。
- `IMPORTED_MODEL_BOUNDS.tsv` 的 Barrel 高度为 `0.204 m`。历史叙述性 `ASSET_IMPORT_REPORT.md` 仍含旧近似“约 0.16 m”，已作为已知证据文本限制记录，不用于覆盖精确 TSV 或当前任务数值。
- BUILD_EVIDENCE 的 `12C920...` 是场景快照签名，不是 `Village.unity` 文件 SHA-256；报告未混淆两者。

## 9. 未自动化与未测量限制

- FPS、Draw Call、GPU Frame Time：未测量。
- NavMesh、NPC 寻路、玩家 CharacterController 实际通行：未验证。
- 双模式摄像机、玩家控制、NPC、游戏时钟、EventBus、存档与 UI：不在本 Change 范围。
- “失败测试仍执行清理”：通过代码审查、场景快照断言和整套测试执行确认，但没有额外故意制造失败断言来单独观察 TearDown。
- “无 locator 诊断被拒绝”：通过诊断内容测试和源码审查部分覆盖，没有完全独立的负向测试。
- 浏览器/CI 环境中的 Unity batch 日志分类：未验证。
- World Runtime 条目仍 Open，不能作为本 Change 或该活动 Change 的完成证明。

## 10. 结论

本 Change 的批准测试基线实际为：

```text
EditMode: 45/45 passed
PlayMode: 1/1 passed
Unity exit code: 0
Compilation: no errors
```

工程经验库已覆盖 Closed Village 经验及 Open World Runtime 记录；Requirement、测试与证据矩阵已建立。当前停在人工审核阶段，不执行 Archive、Commit 或 Push。