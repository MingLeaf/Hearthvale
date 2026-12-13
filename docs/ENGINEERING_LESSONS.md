# Hearthvale 工程经验库

## 1. 目的与权威顺序

本文件沉淀已发生的工程故障、已证实或候选根因、当前修复、验证证据与防回归规则。它用于减少重复排障并帮助审计自动化覆盖，但**不是正式规格的替代品**。

权威顺序固定为：

1. 用户当前明确指令与人工审核结论。
2. 已批准的 OpenSpec Change 与正式 Specs。
3. `docs/TDD.md`、`docs/DECISIONS.md`。
4. `docs/GDD.md`。
5. `docs/ROADMAP.md`。
6. `AGENTS.md` 的通用工程规范。
7. 本经验库。

若本文件与正式 Specs 冲突，以正式 Specs 为准并立即修正本文件。历史归档保持只读；新发现只能记录在当前 Change 或正式文档中，不得回填历史归档。

## 2. 状态定义

- `Closed`：已有可复现的最终通过证据，修复已进入当前工程基线，防回归检查存在或已明确记录合理的人工验收方式；没有阻塞该结论的未验证核心语义。
- `Open`：问题仍属于活动 Change、根因尚未完全证实、修复尚未获得最终验收，或验证证据只覆盖了失败路径/局部路径。`Open` 条目不得作为任何 Change 的完成证据。
- `未测量`：当前没有可复现的性能或运行时数据，不得用推测值替代。

每个条目包含：所属状态/范围/最后验证基线、症状与复现信号、已证实根因或候选根因、修复或当前处理、实际验证与证据、防回归规则、正式 Spec 映射、已知限制与升级为 `Closed` 的条件。

## 3. 证据引用格式

- 路径使用仓库相对路径，例如 `Logs/village-art-safety-boundary-editmode.xml`。
- XML 证据同时记录实际命令或菜单操作、Unity 基线、`total/passed/failed/skipped` 计数、进程退出码（如有）。
- SHA-256 明确记录被哈希对象的路径与算法；不得把场景快照签名描述为 `Village.unity` 文件哈希。
- 人工证据记录检查者结论、日期、图片或报告路径；概念参考图不能冒充实际 Unity 截图。
- `Closed` 结论必须指向至少一个有效证据；无证据结论只能标为 `Open` 或未验证。
- 批处理结论以编译结果、结构化 XML 和 Unity 进程退出码为主；日志中的环境提示只在逐条分类后作为诊断，不做全局 `error` 关键词忽略。

标准命令模板：

```powershell
& '.\Logs\RunUnityMedium.ps1' -UnityArguments @(
  '-batchmode',
  '-nographics',
  '-projectPath', 'D:\codes\Unity\Hearthvale',
  '-runTests',
  '-testPlatform', 'EditMode',
  '-testResults', 'D:\codes\Unity\Hearthvale\Logs\<result>.xml',
  '-logFile', 'D:\codes\Unity\Hearthvale\Logs\<result>.log'
)
```

PlayMode 使用相同模板并将 `-testPlatform` 改为 `PlayMode`。Unity 基线为 `2022.3.62f3c1`。

## 4. 稳定 ID 索引

### 4.1 空间规则

- [SPA-001](#spa-001) — 从灰盒对象路径迁移到正式美术层级后，空间测试的陈旧定位器与最终修复轨迹
- [SPA-002](#spa-002) — 道路净距必须分别测量实际 Collider 与视觉 Bounds
- [SPA-003](#spa-003) — PlayerSpawn、软阴影方向光与固定摄像机验收
- [SPA-004](#spa-004) — 四段不可见 SafetyBoundary 的闭合、高度覆盖与幂等所有权

### 4.2 资产与材质

- [AST-001](#ast-001) — 第三方模型的尺度、Bounds、Pivot、朝向与受控补偿
- [MAT-001](#mat-001) — URP Lit BaseColor、ORM/法线语义与 Alpha Clipping

### 4.3 Editor 批处理

- [ED-001](#ed-001) — 场景美术构建的幂等、所有权预检与冲突中止
- [ED-002](#ed-002) — `-nographics` 环境提示与真实编译/测试失败的分类

### 4.4 测试夹具

- [FIX-001](#fix-001) — Editor 场景测试的隔离、失败清理与 active scene 恢复

### 4.5 World Runtime 开放问题

- [WRT-001](#wrt-001) — `Assert.Throws<ArgumentOutOfRangeException>` 编译不兼容
- [WRT-002](#wrt-002) — `SelectListIterator` 与物化数组比较
- [WRT-003](#wrt-003) — `StringAssert.Contains` 参数或类型错误
- [WRT-004](#wrt-004) — 初始化断言不稳定
- [WRT-005](#wrt-005) — 第二个 active scene 导致 `active scene count=2`
- [WRT-006](#wrt-006) — 未保存 untitled scene 阻止 additive 场景创建
- [WRT-007](#wrt-007) — 重复 bootstrap 与 `deterministic owner is '<none>'`
- [WRT-008](#wrt-008) — TypedEventBus 发布期间订阅与重入语义
- [WRT-009](#wrt-009) — 午夜连续性
- [WRT-010](#wrt-010) — `owner=<none>` 与其他不可定位诊断缺口

## 5. 条目模板

```markdown
### <ID> <标题>

- 状态：`Closed` / `Open`
- 适用范围：<Change、模块或工程范围>
- 最后验证基线：<HEAD SHA、日期、场景/资源版本>
- 症状/复现信号：<错误、测试名、对象路径、计数>
- 根因：<已证实根因；若未证实则写“候选根因”>
- 修复/当前处理：<代码、工具、场景或测试改动>
- 实际验证与证据：<命令/菜单操作、XML、计数、SHA-256、人工检查>
- 防回归规则：<测试名或人工检查步骤>
- 正式 Spec 映射：<Requirement/Scenario>
- 已知限制：<未测量或未覆盖内容>
- 升级为 `Closed` 的条件：<仅 Open 条目需要>
```

## 6. 空间规则

<a id="spa-001"></a>
### SPA-001 陈旧对象定位器导致的村庄空间测试失败

- 状态：`Closed`
- 适用范围：`phase1-village-art-integration` 的空间回归测试与正式 Village 层级迁移
- 最后验证基线：HEAD `816cb580b03eba700c841f6eda7dcd1050334083`，干净基线 `D:\codes\Unity\Hearthvale-clean-baseline`，2026-12-06
- 症状/复现信号：初始 EditMode 为 `28/33`。失败项为 `BuildingsRemainOutsideRoadCorridorsWithTwoMeterClearance`、`PrincipalBuildingsKeepAtLeastTwoMetersSeparation`、`SpawnLightingAndCameraAreUsable`、`SpurRoadsConnectMainRoutesToRequiredAreas`、`WoodlandTrunksStayClearOfRoadsAndBuildings`。前三项与支路测试在共享辅助定位处报 `Cannot measure missing object: Village/Landmarks/Farm/FarmShed/Walls` 或 `Village/Landmarks/Smithy/SmithyBuilding/Walls`；林地测试报树数量 `0`，期望至少 `32`。
- 根因：已证实为测试仍引用灰盒时期对象路径和命名，而正式美术将建筑碰撞根迁移到 `Village/Landmarks/<Area>/Art/HV_* /Collision`，树木也改用正式 `HV_*` 层级和非统一命名。共享定位器提前失败，使 Spawn/灯光/摄像机测试尚未执行其目标断言。
- 修复/当前处理：将空间测试定位器改为正式对象路径，建筑、树干、道路和功能区域分别使用实际 Collider；Spawn、灯光和 Camera 断言保留在同一可执行测试中；树木改为从正式 Woodland 层级枚举。
- 实际验证与证据：初始失败 `Logs/village-art-current-editmode.xml`，`total=33 passed=28 failed=5`，SHA-256 `E762138FCE3EE1B93A66205138EA50C1303D2A5A4FE359F6846F37D2BB209014`；修复后 `Logs/village-art-safety-boundary-editmode.xml` 为 `44/44` 通过，SHA-256 `F1CB42E3610B9CEB4F693CE0215F7DC927AD0F1B26F059A5E323879ACD1A76D3`；`Logs/village-art-safety-boundary-playmode.xml` 为 `1/1` 通过，SHA-256 `19C57178386B098A16272BC2069DF278726C2E4B8C99FD7063DEAF3FF9E18258`。
- 防回归规则：`VillageLayoutTests` 的九个测试必须全部保留；任何层级迁移必须同步测试定位器，不得通过跳过测试或放宽净距掩盖路径失效。
- 正式 Spec 映射：`village-greybox`/`Layout preserves traversal clearance`、`village-presentation`/`Village uses a coherent low-poly presentation` 与 `Prefab collision and anchors are spatially valid`。
- 已知限制：NavMesh 寻路、实际玩家 CharacterController 和 NPC 运行时碰撞通行未验证；FPS、Draw Call 与 GPU Frame Time 未测量。
- 升级为 `Closed` 的条件：不适用，已关闭。

<a id="spa-002"></a>
### SPA-002 Visual Bounds 不能代替 Collider 通行空间验收

- 状态：`Closed`
- 适用范围：村庄道路、建筑、树干及大型障碍的空间验收
- 最后验证基线：HEAD `816cb580b03eba700c841f6eda7dcd1050334083`，最终回归捕获 2026-12-06
- 症状/复现信号：曾以美术模型整体 Visual Bounds 推导通行净距，树冠等高处视觉范围会误报道路阻塞；反过来，聚合 Bounds 也可能掩盖实际 Collider 与入口接地问题。
- 根因：视觉包围盒描述渲染范围，不等价于角色或 NPC 在地面通行时遇到的物理几何。测试必须从实际 Collider 计算道路、建筑、树干和大型障碍的占用。
- 修复/当前处理：`VillageLayoutTests` 分别测量道路/建筑/树干 Collider；主路净宽至少 `4 m`、支路至少 `3 m`、建筑与道路及建筑之间至少 `2 m`；Visual Bounds 只用于视觉穿插、悬浮、比例和取景检查。
- 实际验证与证据：`VillageLayoutTests.SafetyBoundaryIsInvisibleClosedAndAlignedToGround`、`RoadsAndGroundUseMeasuredWidths`、`SpurRoadsConnectMainRoutesToRequiredAreas`、`BuildingsRemainOutsideRoadCorridorsWithTwoMeterClearance`、`PrincipalBuildingsKeepAtLeastTwoMetersSeparation`、`WoodlandTrunksStayClearOfRoadsAndBuildings` 全部在最终 EditMode `45/45` 中通过；结构化结果见 `Logs/regression-guards-editmode-02.xml`。
- 防回归规则：道路面积必须使用道路 Collider 或等价几何；障碍必须使用实际 Collider；不得以 Visual Bounds、单个聚合 Bounds 或人工目测替代 Collider 净距。
- 正式 Spec 映射：`village-greybox`/`Core routes remain walkable`；`village-presentation`/`Visual range and physical clearance are measured separately`。
- 已知限制：仅验证静态几何；没有 NavMesh、寻路路径、角色 Capsule 实测或动态 NPC 通行结果。
- 升级为 `Closed` 的条件：不适用，已关闭。

<a id="spa-003"></a>
### SPA-003 PlayerSpawn、灯光与固定 Camera 的可用性

- 状态：`Closed`
- 适用范围：正式 Village 的出生点、统一光照与验收取景
- 最后验证基线：HEAD `816cb580b03eba700c841f6eda7dcd1050334083`，2026-12-06
- 症状/复现信号：初始 `SpawnLightingAndCameraAreUsable` 因共享定位器在旧 `FarmShed/Walls` 处提前失败；修复路径后需要确认 PlayerSpawn 位于地面上方可得位置、方向光为软阴影、Camera 属于 Village 且 FOV 为 `45`。
- 根因：候选根因为灰盒测试定位器在到达 Spawn/灯光/Camera 断言前失败，并不证明这三项当时存在独立场景缺陷；正式美术迁移改变了对象层级，需要将断言绑定到正式路径。
- 修复/当前处理：测试检查 `Village/Markers/PlayerSpawn` 的 Y 高度、方向光数量与 Soft Shadows、固定 `Village/Camera/VillageCamera`、Camera.main 所有权及 FOV `45`；Game View 取景由实际截图确认。
- 实际验证与证据：`VillageLayoutTests.SpawnLightingAndCameraAreUsable` 在最终 EditMode `45/45` 中通过；`docs/evidence/phase1-village-art-integration/SCREENSHOTS.md` 记录七张实际 Unity 1920×1080 截图与人工 Scene/Game View 验收 PASS；`Logs/regression-guards-playmode.xml` 为 `1/1` 通过。
- 防回归规则：保留 Spawn、软阴影方向光、Camera FOV 与归属断言；截图必须来自实际 Unity 场景，并与 `SCREENSHOT_CAPTURE.tsv` 的哈希和参数一致。
- 正式 Spec 映射：`village-greybox`/`Player spawn is a valid walkable anchor` 与 `Lighting and camera frame the formal village`。
- 已知限制：FPS、Draw Call、GPU Frame Time 未测量；玩家运行时碰撞、Camera 控制与双模式摄像机未实现。
- 升级为 `Closed` 的条件：不适用，已关闭。

<a id="spa-004"></a>
### SPA-004 SafetyBoundary 空气墙的闭合、高度覆盖与幂等所有权

- 状态：`Closed`
- 适用范围：`Village/Environment/SafetyBoundary` 静态地图边界
- 最后验证基线：HEAD `816cb580b03eba700c841f6eda7dcd1050334083`，最终场景与 2026-12-06 构建证据
- 症状/复现信号：地图边缘原先可离开地面；扩展边界时容易重复生成墙段、把场景对象误当 Prefab、改变视觉内容，或留下未闭合角落。
- 根因：运行时地图需要独立于视觉植被的物理边界；若构建器不声明所有权和期望几何，二次执行或未知子对象会造成重复/覆盖风险。
- 修复/当前处理：场景根 `Village/Environment/SafetyBoundary` 下创建四段场景自有对象，每段仅有 `Transform + BoxCollider`，启用、非 Trigger、无 Renderer/Rigidbody/MonoBehaviour/材质，非 NavigationStatic。North/South 中心 `(0,5,±41)`、尺寸 `(84,10,2)`；East/West 中心 `(±41,5,0)`、尺寸 `(2,10,84)`；四角重叠闭合。构建器预检未知所有权并中止。
- 实际验证与证据：`docs/evidence/phase1-village-art-integration/BUILD_EVIDENCE.md` 记录首次 `1664 → 1669`、4 段/4 Collider，第二次 `1669 → 1669`、`AlreadyCurrent=True`、0 创建/4 复用；场景快照前后均为 `12C920174EA64E3585E2B42D4A679761737C043060B42FAC7DA42A6541C8DDEC`。`VillageLayoutTests.SafetyBoundaryIsInvisibleClosedAndAlignedToGround` 与 `VillageArtToolingTests.SafetyBoundaryPreflightConflictAbortsWithoutPartialMutation` 的 Trigger、WrongSize、ExtraComponent、UnknownChild、DuplicateSegment 五类 case 在最终 EditMode `45/45` 中通过。
- 防回归规则：保留四段数量、尺寸、位置、闭合、地面高度覆盖、组件白名单、场景自有所有权与二次构建幂等断言；未知子对象或冲突不得被静默覆盖。
- 正式 Spec 映射：`village-presentation`/`Village perimeter prevents leaving the authored map` 及其两个 Scenario。
- 已知限制：静态 BoxCollider 几何验证不等于玩家/NPC 实际运行时碰撞或 NavMesh 验证；边界不可见，视觉地图边缘仍可能被看到。
- 升级为 `Closed` 的条件：不适用，已关闭。

## 7. 资产与材质

<a id="ast-001"></a>
### AST-001 第三方模型必须先实测再摆放

- 状态：`Closed`
- 适用范围：Medieval Village Pack、Stylized Nature MegaKit、Fantasy Props MegaKit 的正式模型
- 最后验证基线：Unity `2022.3.62f3c1`，HEAD `816cb580b03eba700c841f6eda7dcd1050334083`，2026-12-06
- 症状/复现信号：第三方 FBX 可能在未说明的源单位、Pivot、轴向和高度下导入；直接按包名或文件名摆放会出现极小模型、悬空、偏移、背向道路和错误材质槽。
- 根因：资源包元数据不能替代 Unity 内实测。模型需要同时检查 `1 m` 参考、Bounds、Pivot/落地偏差、正面朝向、材质槽和使用的实例缩放。
- 修复/当前处理：正式导入前在 Unity 临时场景中渲染模型检查；Medieval 建筑正面实测朝负 Z；`Stable` Bounds 中心 X 相对 Pivot 偏移约 `1.307 m`，Prefab 使用 Bounds 补偿；`House_4` 高约 `1.073 m`，记录后排除 Prefab 和场景；Fantasy `Barrel` 原始高度 `0.204 m`，仅在实例层使用 `4.2x` 受控缩放，最终约 `0.858 m`。
- 实际验证与证据：`docs/evidence/phase1-village-art-integration/ModelChecks/MODEL_PREVIEW_CHECK.md` 和对应实际 Unity 渲染图；精确 Bounds/Pivot/材质槽见 `docs/evidence/phase1-village-art-integration/IMPORTED_MODEL_BOUNDS.tsv`；`docs/evidence/phase1-village-art-integration/ASSET_IMPORT_REPORT.md` 记录排除/补偿说明；`VillagePrefabContractTests.PrefabAssetsMatchApprovedUsableModelSelection` 断言 `House_4` 不进入 Prefab。
- 防回归规则：新增或替换第三方模型时先补测量记录；任何异常高度、Pivot 或朝向必须有排除原因或明确范围的实例级补偿；不得用全局任意缩放掩盖导入问题。
- 正式 Spec 映射：`village-presentation`/`Third-party models are validated before placement` 及三个 Scenario（本 Change Delta，待归档后进入正式 Spec）。
- 已知限制：`docs/evidence/phase1-village-art-integration/ASSET_IMPORT_REPORT.md` 的叙述性摘要仍残留“Barrel 约 0.16 m”的旧近似文本；精确值以 `IMPORTED_MODEL_BOUNDS.tsv` 的 `0.204 m` 和当前任务为准。该历史证据只读保留，不能覆盖正式验收数值。模型动画、骨骼与运行时 LOD 未验证。
- 升级为 `Closed` 的条件：不适用，已关闭。

<a id="mat-001"></a>
### MAT-001 URP Lit 材质通道与 Alpha Clipping 语义

- 状态：`Closed`
- 适用范围：Village 正式材质、Fantasy BaseColor、树叶/草花镂空材质
- 最后验证基线：URP `14.0.12`，HEAD `816cb580b03eba700c841f6eda7dcd1050334083`，2026-12-06
- 症状/复现信号：把颜色、ORM 或 Unreal 法线按文件名直连 URP Lit 会造成通道语义错误、粉色材质、缺失纹理或异常高光；树叶背景错误会变成不透明方块或明显花屏。
- 根因：纹理名和打包通道不等于 URP Lit 槽位语义。Fantasy 资源当前只确认 BaseColor；ORM 与 Unreal 法线未完成适配，不能连接 `_MetallicGlossMap`、`_OcclusionMap` 或 `_BumpMap`。镂空植被需要 Alpha Clipping、正确 Render Face 与 AlphaTest 队列。
- 修复/当前处理：`FantasyMetal`、`FantasyFurniture`、`FantasyProps` 仅映射确认的 BaseColor，Bump、MetallicGloss、Occlusion 保持未连接；`Flowers`、`Leaves`、`PineNeedles` 使用 `_AlphaClip=1`、`_AlphaToMask=1`、`_Cutoff=0.5`、`_Cull=0` 与 AlphaTest 队列。
- 实际验证与证据：`docs/evidence/phase1-village-art-integration/MaterialChecks/MATERIAL_PREVIEW_CHECK.md` 及实际 Unity 渲染图；`GreyboxMaterialTests.FantasyAssetsUseBaseColorOnlyWithoutOrmOrUnrealNormalMaps` 断言 Bump/MetallicGloss/Occlusion 均为空；`LeafFlowerMaterialsUseOpaqueAlphaClippingAndTwoSidedRendering` 与 `VillagePrefabContractTests.VisibleRenderersUseCompleteProjectUrpMaterials` 在最终 EditMode `45/45` 中通过；七张正式场景截图无粉色/缺失纹理。
- 防回归规则：BaseColor、ORM、法线、Alpha 必须逐槽验证语义；未确认通道保持未连接并记录；不得仅凭文件名接线；植被透明材质保留 Alpha Clipping/Render Face/Color Space 检查。
- 正式 Spec 映射：`village-presentation`/`URP material channels retain semantic meaning` 及三个 Scenario（本 Change Delta）。
- 已知限制：没有对全部源纹理进行自动化像素级通道审计；材质视觉结论依赖实际场景截图与人工验收；未测量渲染性能。
- 升级为 `Closed` 的条件：不适用，已关闭。

## 8. Editor 批处理

<a id="ed-001"></a>
### ED-001 场景构建必须幂等且按所有权预检

- 状态：`Closed`
- 适用范围：`Tools/Hearthvale/Build Art Village` 与正式 Village 场景构建
- 最后验证基线：HEAD `816cb580b03eba700c841f6eda7dcd1050334083`，2026-12-06
- 症状/复现信号：重复构建可能复制 Prefab、Primitive、道路 Collider 或 SafetyBoundary；未知用户对象可能被覆盖或删除；仅比较对象名称不足以证明场景无变化。
- 根因：构建器必须同时验证目标路径所有权、生成集合完整、运行前后场景快照一致；预检未通过时不得先修改再回滚。
- 修复/当前处理：首次构建替换已识别的本轮灰盒对象并创建生成资源；第二次构建识别已有生成结果，复用 Prefab/边界并报告 `AlreadyCurrent=True`。所有权冲突在预检阶段中止，并保持场景对象计数、快照与快照签名不变。
- 实际验证与证据：`docs/evidence/phase1-village-art-integration/BUILD_EVIDENCE.md` 记录首次 `1664 → 1669`、第二次 `1669 → 1669`，前后快照 `12C920174EA64E3585E2B42D4A679761737C043060B42FAC7DA42A6541C8DDEC`；`VillageArtToolingTests.SecondBuildIsIdempotentAndDoesNotChangeTheFormalScene` 与 `UnknownObjectInsideOwnedArtRootAbortsPreflightWithoutPartialMutation` 在最终 EditMode `45/45` 中通过。
- 防回归规则：构建器保留预检、对象快照、生成资源计数和二次执行断言；不得手工拼接 Unity YAML，不得用 `git add .` 或删除未知对象处理冲突。
- 正式 Spec 映射：`village-presentation`/`Village art build tooling is idempotent and ownership bounded` 及两个 Scenario。
- 已知限制：幂等证据覆盖正式 Village 当前基线；用户自定义场景布局无法自动合并，检测到冲突时仍应停止并报告。
- 升级为 `Closed` 的条件：不适用，已关闭。

<a id="ed-002"></a>
### ED-002 Unity `-nographics` 日志分类

- 状态：`Closed`
- 适用范围：Unity batchmode EditMode/PlayMode 验证
- 最后验证基线：Unity `2022.3.62f3c1`，2026-12-06 最终干净基线
- 症状/复现信号：`-nographics` 日志出现 Licensing、`Forcing GfxDevice: Null`、探针或视频解码提示；简单搜索 `error` 会把环境噪声误判为业务失败，也可能掩盖 XML 中的真实失败。
- 根因：Unity 编辑器在无图形设备/许可证环境会产生非业务诊断；验收真值来自编译结果、结构化测试 XML、测试计数和进程退出码。
- 修复/当前处理：最终验证同时保留 XML、完整日志和退出码；对日志提示逐条分类，不用全局关键词过滤。只有 XML 失败、编译错误或非零退出才改变验收结论。
- 实际验证与证据：`Logs/regression-guards-editmode-02.xml` 为 `45/45` 通过，SHA-256 `93C3F749C971E0EA09FD4C57F568BAEC08D1F304989F3508EA23138034B1A75A`；日志 `Logs/regression-guards-editmode-02.log` 虽含 `Forcing GfxDevice: Null` 和 Licensing 提示，但 Unity 进程 `ExitCode: 0`。PlayMode XML `1/1` 通过，日志同样 `ExitCode: 0`；报告与哈希见 `docs/evidence/phase1-engineering-regression-guards/VERIFICATION_REPORT.md`。
- 防回归规则：每次最终验收保存 XML 与日志；先读结构化结果，再解释环境提示；不得删除日志或把所有 `error` 行自动忽略。
- 正式 Spec 映射：`engineering-verification`/`Unity batch diagnostics distinguish environment warnings from failures` 及三个 Scenario（本 Change Delta）。
- 已知限制：日志分类依赖当前 Unity/许可证环境；其他图形后端或 CI 环境需重新分类，不得直接复用结论。
- 升级为 `Closed` 的条件：不适用，已关闭。

## 9. 测试夹具

<a id="fix-001"></a>
### FIX-001 Editor 场景测试必须隔离并恢复场景状态

- 状态：`Closed`
- 适用范围：`VillageLayoutTests`、`VillageArtToolingTests` 与其他会打开/创建/修改场景的 EditMode 测试
- 最后验证基线：HEAD `816cb580b03eba700c841f6eda7dcd1050334083`，2026-12-06
- 症状/复现信号：未保存的 untitled 场景、额外 active scene 或失败断言后的残留场景会污染后续测试；直接 `NewScene(Single)` 会破坏调用者上下文。
- 根因：测试必须只修改自己拥有的场景，并在 `TearDown`/`finally` 中恢复 active scene、场景集合和临时资源；未知未保存场景应作为前置条件失败，而不是被静默关闭。
- 修复/当前处理：两个场景测试类在 `SetUp` 捕获 `SceneStateSnapshot`，对 dirty/untitled 未知场景执行安全前置检查；测试按需 additive 打开 Village 或临时副本，在 `TearDown` 关闭自有场景并恢复 active scene。`SceneIsolationGuardReportsDirtyUntitledSceneWithoutMutatingActiveScene` 直接验证诊断与不修改行为。
- 实际验证与证据：最终 EditMode `45/45` 通过；`Logs/regression-guards-editmode-02.xml` 中 `VillageArtToolingTests=10/10`、`VillageLayoutTests=9/9`；`SceneIsolationGuardReportsDirtyUntitledSceneWithoutMutatingActiveScene` 在通过集合内。最终 PlayMode `1/1` 也关闭并卸载其加载的 Village。
- 防回归规则：场景测试保留 SetUp/TearDown 基线快照、前置失败信息和恢复断言；新增场景测试必须声明所有权；禁止静默关闭未知用户场景。
- 正式 Spec 映射：`engineering-verification`/`Editor tests isolate and restore scene state` 及三个 Scenario（本 Change Delta）。
- 已知限制：失败路径的 `TearDown` 清理经代码审查和测试套件执行确认，但本轮没有额外故意制造失败断言来单独观察清理过程；“无 locator 诊断被拒绝”没有完全独立的负向测试，仅由场景隔离诊断测试和源码审查提供部分证据。
- 升级为 `Closed` 的条件：不适用，已关闭。

## 10. World Runtime 开放问题

> 本节条目均属于未验收的 `phase1-world-runtime`，只记录排障事实，**不构成本 Change 的自动化验收证据**，也不修改或替代该活动 Change。最后验证基线为 HEAD `816cb580b03eba700c841f6eda7dcd1050334083` 的非验收工作区，不作为工程最终基线。

<a id="wrt-001"></a>
### WRT-001 `Assert.Throws<ArgumentOutOfRangeException>` 编译不兼容

- 状态：`Open / phase1-world-runtime`
- 适用范围：World Runtime EditMode 测试 API 使用
- 最后验证基线：HEAD `816cb580b03eba700c841f6eda7dcd1050334083`，World Runtime 工作区，2026-12-06
- 症状/复现信号：日志出现 `error CS0117: 'Throws' does not contain a definition for 'ArgumentOutOfRangeException'`。
- 根因：候选根因为调用了不存在的 `Assert.Throws` 便捷重载；当前版本需要泛型方法或正确委托签名。
- 修复/当前处理：候选修复为改用 `Assert.Throws<ArgumentOutOfRangeException>(() => ...)`，并在同类断言中统一 API 形式。
- 实际验证与证据：`Logs/world-runtime-tests-compile.log` 的编译错误；后续通过 XML 只能证明局部候选修复，不能替代该活动 Change 的最终验收。
- 防回归规则：暂不纳入本 Change 测试护栏；由 `phase1-world-runtime` 对异常类型和委托执行路径增加断言。
- 正式 Spec 映射：无本 Change 映射；归属 `phase1-world-runtime` 正式规格的待审核内容。
- 已知限制：未确认所有同类调用均已修复，未取得该活动 Change 的最终全量通过证据。
- 升级为 `Closed` 的条件：`phase1-world-runtime` 最终基线编译成功，相关异常断言在结构化 XML 中通过，并由该 Change 记录可复现命令与证据。

<a id="wrt-002"></a>
### WRT-002 `SelectListIterator` 与物化数组比较

- 状态：`Open / phase1-world-runtime`
- 适用范围：World Runtime LINQ 结果和 NUnit 集合断言
- 最后验证基线：HEAD `816cb580b03eba700c841f6eda7dcd1050334083`，World Runtime 工作区，2026-12-06
- 症状/复现信号：失败输出显示实际值类型为 `System.Linq.Enumerable+SelectListIterator...`，集合断言未按期望元素比较。
- 根因：候选根因为延迟 LINQ 序列被当作容器对象比较，而不是先比较物化元素集合。
- 修复/当前处理：候选修复为在断言前调用 `ToArray()`/`ToList()`，并保持顺序或集合语义明确。
- 实际验证与证据：`Logs/world-runtime-editmode-01.xml`、`Logs/world-runtime-editmode-02.xml` 中的相关失败与迭代器类型输出；后续局部通过不能证明该活动 Change 已验收。
- 防回归规则：由 `phase1-world-runtime` 对返回值显式物化并断言元素、数量和顺序；本 Change 不新增跨界测试。
- 正式 Spec 映射：无本 Change 映射；归属 `phase1-world-runtime`。
- 已知限制：未核实所有 LINQ 返回值是否都需要物化，语义可能因使用方而异。
- 升级为 `Closed` 的条件：该活动 Change 明确序列契约，且相关 EditMode 最终 XML 全通过。

<a id="wrt-003"></a>
### WRT-003 `StringAssert.Contains` 参数或类型问题

- 状态：`Open / phase1-world-runtime`
- 适用范围：World Runtime 文本断言
- 最后验证基线：HEAD `816cb580b03eba700c841f6eda7dcd1050334083`，World Runtime 工作区，2026-12-06
- 症状/复现信号：测试报 `The actual value must be an IEnumerable Parameter name: actual` 等文本断言参数/类型错误。
- 根因：候选根因为把非字符串或错误参数位置传给 `StringAssert.Contains`，或断言对象与期望语义不匹配。
- 修复/当前处理：候选修复为先取得实际字符串，再按 NUnit 重载正确排列参数；非文本集合改用集合断言。
- 实际验证与证据：`Logs/world-runtime-editmode-01.xml`、`Logs/world-runtime-editmode-02.xml` 中的参数错误；本 Change 不修改 World Runtime 测试。
- 防回归规则：由 `phase1-world-runtime` 保留类型明确的字符串断言，并在失败消息中包含实际值与期望片段。
- 正式 Spec 映射：无本 Change 映射；归属 `phase1-world-runtime`。
- 已知限制：未逐处审计所有文本断言，局部通过不足以证明语义完整。
- 升级为 `Closed` 的条件：该活动 Change 的最终基线无参数/类型错误且相关 XML 全通过。

<a id="wrt-004"></a>
### WRT-004 初始化断言不稳定

- 状态：`Open / phase1-world-runtime`
- 适用范围：World Runtime 初始化与 EditMode 测试顺序
- 最后验证基线：HEAD `816cb580b03eba700c841f6eda7dcd1050334083`，World Runtime 工作区，2026-12-06
- 症状/复现信号：生命周期测试在不同运行记录中出现从 8/8 失败到 4/8、再到 8/8 通过的波动。
- 根因：候选根因为静态/单例初始化、测试顺序、场景残留或一次性状态未在每个 fixture 重置。
- 修复/当前处理：候选修复包括隔离测试夹具、显式初始化和避免依赖上一次运行状态；需要由该活动 Change 固化。
- 实际验证与证据：`Logs/world-runtime-lifecycle-03.xml`（0/8 通过、8 失败）、`Logs/world-runtime-lifecycle-04.xml`（4/8 通过、4 失败）、`Logs/world-runtime-lifecycle-06.xml`（8/8 通过）及对应日志。最终归属仍未验收。
- 防回归规则：未来需在每个测试前建立确定性初始化并在结束后清理；本 Change 不将候选通过记录写成验收。
- 正式 Spec 映射：无本 Change 映射；归属 `phase1-world-runtime`。
- 已知限制：没有证明不稳定根因已经消除；顺序/并发/多场景影响仍未完全隔离。
- 升级为 `Closed` 的条件：该活动 Change 在全新 Editor 进程中重复运行多轮均稳定通过，并记录初始化/清理契约。

<a id="wrt-005"></a>
### WRT-005 第二个 active scene 导致 `active scene count=2`

- 状态：`Open / phase1-world-runtime`
- 适用范围：World Runtime 场景加载与生命周期
- 最后验证基线：HEAD `816cb580b03eba700c841f6eda7dcd1050334083`，World Runtime 工作区，2026-12-06
- 症状/复现信号：失败消息 `WorldBootstrap supports one independent Village scene only; active scene count=2.`。
- 根因：候选根因为测试或生命周期创建了第二个 active/loaded scene，而 bootstrap 的独立性约束与清理边界未统一。
- 修复/当前处理：候选处理为只允许单一独立 Village scene，测试显式记录并关闭其拥有的 additive scene，避免把调用者场景算入受管集合。
- 实际验证与证据：`Logs/world-runtime-lifecycle-03.xml`、`Logs/world-runtime-lifecycle-04.xml` 与对应日志；后续局部 XML 通过不替代最终验收。
- 防回归规则：由 `phase1-world-runtime` 断言 active scene 数量、场景所有权和清理结果；本 Change 仅记录症状。
- 正式 Spec 映射：无本 Change 映射；归属 `phase1-world-runtime`。
- 已知限制：尚未证明所有 additive/active scene 路径都由测试拥有并恢复。
- 升级为 `Closed` 的条件：该活动 Change 的 lifecycle 测试从多初始场景组合稳定通过，且失败诊断包含场景路径和数量。

<a id="wrt-006"></a>
### WRT-006 未保存 untitled scene 阻止 additive 场景创建

- 状态：`Open / phase1-world-runtime`
- 适用范围：World Runtime Editor 场景创建 API
- 最后验证基线：HEAD `816cb580b03eba700c841f6eda7dcd1050334083`，World Runtime 工作区，2026-12-06
- 症状/复现信号：`Cannot create a new scene additively with an untitled scene unsaved.`；另有提示 `This can only be used during play mode, please use EditorSceneManager.NewScene() instead.`
- 根因：候选根因为对未保存 active scene 直接调用 additive 创建，或在 EditMode 使用了仅适用于 Play Mode 的场景 API。
- 修复/当前处理：候选处理为在 EditMode 使用 `EditorSceneManager.NewScene()`/显式保存基线，并把 unsaved scene 作为前置条件失败；清理仅处理测试拥有的场景。
- 实际验证与证据：`Logs/world-runtime-lifecycle-03.log`、`Logs/world-runtime-lifecycle-04.log` 及对应 XML；FIX-001 的隔离思路可复用，但本 Change 不修复 World Runtime。
- 防回归规则：由 `phase1-world-runtime` 区分 EditMode/PlayMode API 并验证 unsaved scene 前置失败诊断。
- 正式 Spec 映射：无本 Change 映射；`engineering-verification` 的场景隔离原则可参考，但不能产生跨界验收。
- 已知限制：未确认所有调用点都已替换正确 API。
- 升级为 `Closed` 的条件：该活动 Change 的 Editor 测试在干净和 unsaved 前置状态下均有确定结果，且无同类 API 日志错误。

<a id="wrt-007"></a>
### WRT-007 重复 bootstrap 与 `deterministic owner is '<none>'`

- 状态：`Open / phase1-world-runtime`
- 适用范围：World Runtime bootstrap 所有权
- 最后验证基线：HEAD `816cb580b03eba700c841f6eda7dcd1050334083`，World Runtime 工作区，2026-12-06
- 症状/复现信号：失败消息 `Duplicate WorldBootstrap rejected; deterministic owner is '<none>'.`
- 根因：候选根因为 bootstrap 所有权来源未写入稳定 owner，重复对象或测试创建导致再次初始化时无法定位合法所有者。
- 修复/当前处理：候选处理为在创建时记录确定 owner、拒绝重复 bootstrap，并在测试中显式创建/清理所有权对象。
- 实际验证与证据：`Logs/world-runtime-default-diag.xml`、`Logs/world-runtime-default-diag-03.xml` 及日志；只证明诊断路径出现，不是该活动的最终通过证据。
- 防回归规则：由该活动 Change 断言 owner 字符串非空且稳定，重复 bootstrap 有可定位冲突诊断。
- 正式 Spec 映射：无本 Change 映射；归属 `phase1-world-runtime`。
- 已知限制：未证明所有 bootstrap 入口都传播 owner，也未验证重载/重开后的行为。
- 升级为 `Closed` 的条件：owner 在所有创建路径中确定生成，重复路径稳定失败且最终 XML 全通过。

<a id="wrt-008"></a>
### WRT-008 TypedEventBus 发布期间订阅与重入语义

- 状态：`Open / phase1-world-runtime`
- 适用范围：World Runtime `TypedEventBus`
- 最后验证基线：HEAD `816cb580b03eba700c841f6eda7dcd1050334083`，World Runtime 工作区，2026-12-06
- 症状/复现信号：发布期间新增/移除订阅、重入发布或异常类型在测试中出现不确定结果；部分相关测试记录曾失败，后续局部运行通过。
- 根因：候选根因为直接遍历可变订阅集合，未定义发布快照、订阅生效时点、重入顺序和异常传播语义。
- 修复/当前处理：候选修复为发布前物化订阅快照，并明确新增订阅从下一轮或当前轮生效；补充重入和异常断言。
- 实际验证与证据：`Logs/world-runtime-editmode-01.xml`、`Logs/world-runtime-editmode-02.xml`、`Logs/world-runtime-editmode-03.xml` 及 `Assets/_Project/Tests/EditMode/TypedEventBusTests.cs` 的当前工作区测试；最终归属仍 Open。
- 防回归规则：由 `phase1-world-runtime` 固化订阅快照、发布顺序、异常传播与重入的正式语义，并覆盖成功/失败路径。
- 正式 Spec 映射：无本 Change 映射；归属 `phase1-world-runtime`。
- 已知限制：当前测试通过记录不能替代该活动 Change 的规格审核与最终验收。
- 升级为 `Closed` 的条件：活动 Change 明确语义、测试覆盖新增/移除/重入/异常，且最终 XML 无失败。

<a id="wrt-009"></a>
### WRT-009 午夜连续性

- 状态：`Open / phase1-world-runtime`
- 适用范围：World Runtime 世界时间与日/夜推进
- 最后验证基线：HEAD `816cb580b03eba700c841f6eda7dcd1050334083`，World Runtime 工作区，2026-12-06
- 症状/复现信号：时间跨过午夜时存在重复/遗漏一天或断言不稳定的风险；相关 `DayNightCycleTests`/时间测试在不同记录中并非全部稳定通过。
- 根因：候选根因为时间区间边界被跨日处理后重复计数，或日期推进与当天分钟归一化顺序不一致。
- 修复/当前处理：候选修复为统一以连续时间轴计算，再一次性派生日期与当天时间，并补充午夜前后边界断言。
- 实际验证与证据：`Logs/world-runtime-editmode-01.xml`、`Logs/world-runtime-editmode-02.xml`、`Logs/world-runtime-editmode-03.xml` 及当前 `DayNightCycleTests.cs`/`WorldTimeRuntimeTests.cs` 工作区；本 Change 不将其计为验收。
- 防回归规则：由 `phase1-world-runtime` 对午夜前、午夜点、午夜后及大跨度推进保持确定性断言。
- 正式 Spec 映射：无本 Change 映射；归属 `phase1-world-runtime`。
- 已知限制：未验证长时间运行、存档恢复和暂停/恢复后的连续性。
- 升级为 `Closed` 的条件：活动 Change 的时间边界测试多轮稳定通过，并覆盖 reload/恢复语义。

<a id="wrt-010"></a>
### WRT-010 `owner=<none>` 与其他不可定位诊断缺口

- 状态：`Open / phase1-world-runtime`
- 适用范围：World Runtime 失败诊断
- 最后验证基线：HEAD `816cb580b03eba700c841f6eda7dcd1050334083`，World Runtime 工作区，2026-12-06
- 症状/复现信号：部分失败只报告 `owner=<none>` 或缺少具体对象、资源、字段、场景状态，无法从 XML 直接定位根因。
- 根因：候选根因为诊断上下文未在失败边界传播，或异常被统一包装后丢失 owner/路径/场景数量。
- 修复/当前处理：候选处理为在失败消息中加入 owner、对象/资源路径、期望/实际值、active scene 与场景数量；不能定位的失败不得计为完整诊断。
- 实际验证与证据：`Logs/world-runtime-default-diag.xml`、`Logs/world-runtime-default-diag-03.xml`、`Logs/world-runtime-lifecycle-03.xml` 等开放记录；这些不是本 Change 的验收证据。
- 防回归规则：由 `phase1-world-runtime` 增加诊断字段断言，并拒绝只含泛化错误文本的通过结论。
- 正式 Spec 映射：无本 Change 映射；与 `engineering-verification` 的 `Validation failures expose actionable context` 原则一致，但不在本 Change 修改其实现。
- 已知限制：尚未完成 owner 传播链路审计，其他不可定位失败仍可能存在。
- 升级为 `Closed` 的条件：活动 Change 的所有失败路径都能提供 owner/对象/字段/场景定位，或明确标记为不可诊断失败。