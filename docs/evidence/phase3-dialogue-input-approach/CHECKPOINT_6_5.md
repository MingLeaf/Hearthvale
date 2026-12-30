# CHECKPOINT 6.5 — 自动采集（非人工验收）

- 日期：2026-12-29（本地时间 UTC+8）
- Change：`phase3-dialogue-input-approach`
- 阶段：Apply，tasks 4.4 + 6.5 收口（未进入 6.6 / 7+）
- Unity：2022.3.62f3c1，Input System only（`activeInputHandler: 1`）
- 性质：**本文件由工具（Unity MCP `execute_code` / `read_console`、Unity Test Runner XML）自动采集，不是人工验收。** tasks 6.6（Windows Development Build 中文 IME 人工门）与 7.x（PlayMode 迁移/新增）尚未执行。

## 1. 本轮改动与根因

### 1.1 `CameraSystemInputHandoffPlayModeTests.HeldKeysFocusTextAndMouseInputTransferWithoutDuplicateControl` 偶发失败

根因（已由临时诊断确认，诊断代码与 DIAG 日志均已移除）：

1. `Village.unity` 的 `InputSystemUIInputModule` 把 `UI/Navigate` 绑到了 `<Keyboard>/w`、`a`、`s`、`d`（场景约 19657 行起）。
2. 测试在同一帧连续 `Release(wKey)` 与 `Release(leftShiftKey)`；`InputTestFixture` 对 `[UnityTest]` 只排队 delta state event，第二个事件基于旧设备状态计算，导致 `Release(Shift)` 把 `W` 重新写回按下态（日志确认 `wPressed=True`，UI `Navigate=(0,1)`）。
3. 旧探针是**裸 `TMP_InputField`**（无 `TMP_Text`）：`ActivateInputField()` 因 `m_TextComponent == null` 直接返回，`isFocused == false`，`OnUpdateSelected` 提前返回不 `Use()` 导航事件；观察模式下 `HistoryButton` 是唯一可交互 `Selectable`，EventSystem 便把选中从探针移到 `HistoryButton`，`CameraInputReader` 抑制随之解除（旧 DIAG：frame1 `selected=TextFocusProbe suppressed=True`，frame2 `selected=HistoryButton suppressed=False`）。

修复（只修原因/修探针，不删断言、不无限放宽等待）：

- `Release(wKey)` 后 `yield return null` 并断言 `wKey.isPressed == false`，再 `Release(leftShiftKey)`；测试结尾同样处理。
- 探针补全：子对象 `TextMeshProUGUI`（复用正式 `DialogueInput` 的 Noto 字体）、设置 `textComponent` / `textViewport`、`navigation.mode = None`，并新增 `probeTextField.isFocused == true` 断言。
- 新增有界 `WaitForObserverDistanceStable`（上限 2 s、连续 5 帧距离变化 <= 0.0001），仅用于等前一次滚轮的平滑缩放收敛；保留原 0.001 断言，不是放宽。
- 移除正式测试里的全部 `DIAG TestContext.WriteLine` 与临时放宽；删除临时诊断测试文件 `InputFocusDiagnosticPlayModeTests.cs(.meta)`。

### 1.2 正式 `DialogueInput` 聚焦时键入 W/A/S/D 的真实风险：**无抢焦点**

临时 PlayMode 诊断（已删除）验证：

- 正式 `DialogueInput` 有完整 `TMP_Text`；聚焦后按 W/A/S/D，`EventSystem.current.currentSelectedGameObject` 始终是 `DialogueInput`，`isFocused == true`；UI `Navigate` 值虽依次为 `(0,1)/(-1,0)/(0,-1)/(1,0)`，但 TMP `OnUpdateSelected` 消费了导航事件。
- 即使选中前已按住 W，选中仍保持 `DialogueInput` 且聚焦；经 `TMP_InputField.ProcessEvent` 注入 KeyDown，文本依次为 `w`、`wa`、`was`、`wasd`。
- 结论：**无需改场景 `DialogueInput.Navigation.Mode`**，本轮未修改场景导航（`Village.unity` 本轮零改动）。

新增正式 PlayMode 用例 `ResidentDialogueInputKeepsFocusAndTextWhenTypingWasd`：选中正式 `DialogueInput` 后依次按 W/A/S/D，断言选中/焦点始终在 `DialogueInput`、`PlayerInputReader.IsSuppressed == true`，文本为 `wasd`。（`InputTestFixture.Press` 只驱动 InputSystem action / UI Navigate，不产生 native IMGUI 文本队列，故文本经 `ProcessEvent` 的 KeyDown 注入，同时用 `Press` 验证 UI 导航不抢焦点。）

### 1.3 `RuntimeScenePolicy`：TMP 运行时生成对象的窄豁免

现象：场景打开后 `RuntimeScenePolicy` 报 6 条 `Unapproved runtime MonoBehaviour`，全部来自 TMP 运行时对象：

- `.../DialogueInput/Text Area/Placeholder/TMP SubMeshUI [NotoSansSC-Regular SDF Material + NotoSansSC-Regular SDF Atlas 0 1]` → `UnityEngine.UI.LayoutElement` + `TMPro.TMP_SubMeshUI`
- `.../SendButton/Label/TMP SubMeshUI [...]` → 同上
- `.../HistoryButton/Label/TMP SubMeshUI [...]` → 同上

PlayMode 下 `TMP_InputField` 还会生成 `.../DialogueInput/Text Area/Caret`（`TMP_SelectionCaret` + `LayoutElement`，`goHideFlags=DontSave`）——首次补丁后 `VillageSmokeTests` 因此失败（1 total / 0 passed / 1 failed，XML `.ai-tools/test-results/playmode-village-smoke-postfix.xml` 的首次失败记录已被同名通过结果覆盖，失败原文见下）：

```
Unapproved runtime MonoBehaviour: Village/DebugCanvas/NpcRosterPanel/Body/DialogueInput/Text Area/Caret -> TMPro.TMP_SelectionCaret.
Unapproved runtime MonoBehaviour: Village/DebugCanvas/NpcRosterPanel/Body/DialogueInput/Text Area/Caret -> UnityEngine.UI.LayoutElement.
```

上述对象均由 TMP 3.0.7 在运行时创建（`TMP_SubMeshUI.AddSubTextObject`、`TMP_InputField` 的 `CreateCaret`），`HideFlags.DontSave`，**不序列化进场景**（`Village.unity` YAML / `git diff` 中无 `TMP_SubMeshUI`、`TMP_SelectionCaret` 字符串），`sceneValid=True` 但 `hideFlags=DontSave`。

修复（`Assets/_Project/Scripts/Presentation/RuntimeScenePolicy.cs`）：

- **未改 `StandardUiTypes`**（仍只新增已批准的 4 个类型 `TMP_InputField`、`ScrollRect`、`RectMask2D`、`ContentSizeFitter`），**未新增 `LayoutElement`/布局组白名单**。
- 新增私有 `IsRuntimeGeneratedTmpUiObject(Component)` 窄豁免：仅当 **GameObject 带 `HideFlags.DontSave`**、组件是 `TMP_SubMeshUI` / `TMP_SelectionCaret` / `LayoutElement` 之一、且同 GameObject 上确实存在 `TMP_SubMeshUI` 或 `TMP_SelectionCaret` 时才跳过；任何不带 `DontSave` 的同类型组件、或孤立的 `LayoutElement` 仍被拒绝。
- `RuntimeScenePolicyTests` 新增 `RuntimeGeneratedTmpHelperObjectsAreIgnoredButSerializedOnesAreRejected`：覆盖 TMP_SubMeshUI（DontSave 通过 / 序列化失败）、TMP_SelectionCaret（DontSave 通过 / 序列化失败）、孤立 `LayoutElement` 失败。

说明：该豁免是必要的鲁棒性措施——动态 Noto 字体在玩家输入任意中文时可能在运行时新增图集并生成 `TMP_SubMeshUI`，若不豁免，PlayMode 的 `VillageSmokeTests` 策略断言会随字形覆盖情况偶发失败。

## 2. 测试结果（全部取自 XML 原始文件）

### 2.1 全量 EditMode（最终代码，2026-12-29 20:03 本地）

- XML：`.ai-tools/test-results/editmode-results.xml`（264557 bytes，mtime 2026-12-29 20:03:25）
- `result=Skipped:Ignored`，**total=365，passed=339，failed=0，skipped=26，inconclusive=0**，duration=20.6418695s，start-time=2026-12-29 12:03:05Z，end-time=2026-12-29 12:03:25Z
- 新增/修改用例：`RuntimeScenePolicyTests.RuntimeGeneratedTmpHelperObjectsAreIgnoredButSerializedOnesAreRejected` Passed；`RuntimeScenePolicyTests.PlayerApproachControllerIsOnlyAllowedOnPlayerAndNewUiTypesOnlyUnderDebugCanvas` Passed；其余 `RuntimeScenePolicyTests` 11/11 Passed。
- 场景合同相关用例（同一次 XML，全部 Passed）：
  - `WorldRuntimeSceneIntegrityTests.VillageClosesReopensAndRetainsAllRuntimeReferences`
  - `WorldRuntimeSceneIntegrityTests.ReplacementSceneNightSocketsResolveToApprovedAnchors`
  - `NpcRosterContractTests.SceneContainsOneAgentFourStaticResidentsAtAnchorsAndRosterPanel`
  - `NpcRosterContractTests.NpcDialoguePanelIsBoundWithEnabledFixedOptionsAndEmptyHistory`
  - `NpcRosterContractTests.RuntimeScenePolicyAcceptsApprovedRosterButRejectsWrongPathExtraNpcAndUnapprovedType`
  - `NpcRosterContractTests.FontAndOflExistAndTmpAssetIsDynamicFallback`
  - `PlayerSceneIntegrityTests.FormalVillageContainsOneApprovedPlayerBoundToSpawnAndCamera`
  - `PlayerAssetContractTests.MovementConfigSprintSpeedMatchesApproachDefault`
  - `NpcAssetContractTests.FormalSceneContainsUniqueLocalNavigationAndNpcAssembly`
  - `VillageArtValidatorRuntimePolicyTests.ReplacementScenePassesValidatorAndRejectsMisplacedRuntimeComponents`

### 2.2 定向 PlayMode（最终代码）

| 运行 | XML | total | passed | failed | skipped | duration | start-end (UTC) |
| --- | --- | ---: | ---: | ---: | ---: | ---: | --- |
| Handoff 连续第 1 次 | `.ai-tools/test-results/playmode-dialogue-input-final-run1.xml` | 2 | 2 | 0 | 0 | 5.1940433s | 12:04:24Z-12:04:29Z |
| Handoff 连续第 2 次 | `.ai-tools/test-results/playmode-dialogue-input-final-run2.xml` | 2 | 2 | 0 | 0 | 5.0178401s | 12:04:43Z-12:04:48Z |
| Handoff 连续第 3 次 | `.ai-tools/test-results/playmode-dialogue-input-final-run3.xml` | 2 | 2 | 0 | 0 | 5.0153433s | 12:05:03Z-12:05:08Z |
| PlayerController 定向 | `.ai-tools/test-results/playmode-player-controller-final.xml` | 9 | 9 | 0 | 0 | 10.8997005s | 12:05:23Z-12:05:33Z |
| VillageSmokeTests（PlayMode 策略） | `.ai-tools/test-results/playmode-village-smoke-postfix.xml` | 1 | 1 | 0 | 0 | 0.852967s | 12:04:01Z-12:04:01Z |

三次 Handoff 每次包含：

- `CameraSystemInputHandoffPlayModeTests.HeldKeysFocusTextAndMouseInputTransferWithoutDuplicateControl` Passed
- `CameraSystemInputHandoffPlayModeTests.ResidentDialogueInputKeepsFocusAndTextWhenTypingWasd` Passed

`PlayerControllerPlayModeTests` 9 项全部 Passed：`ActualMovementFollowsCameraBasisAndDrivesAnimationFromDisplacement`、`CharacterControllerCannotCrossRebuiltRiverBankAtFormerEntryGaps`、`CharacterControllerCannotPassThroughARepresentativeBlocker`、`DebugUiButtonInvocationDoesNotInjectPlayerMovement`、`FormalPlayerInitializesAtSpawnAndRemainsGrounded`、`SceneReloadCreatesExactlyOneCleanPlayer`、`SpawnGaitsUseMetresPerRealSecondAtOneX`、`SprintControlDisableAndHeldKeyRestoreAreDeterministic`、`WorldClockPauseAndScaleDrivePlayerMovementAndAnimation`。

说明：早前 19:58 的 `playmode-dialogue-input-postfix-run1..3.xml`（各 2/2）与 `playmode-player-controller-postfix.xml`（9/9）为补 `TMP_SelectionCaret` 豁免前的运行；最终代码的权威结果是上表 `*-final*` 与 `playmode-village-smoke-postfix.xml`。

未运行全量 PlayMode（7.x 未迁移，按约束禁止）。

## 3. tasks 6.5 场景校验原始输出（最终代码，Editor 会话 PID 7940，2026-12-29 20:23 启动）

Unity MCP `execute_code` 原始返回（`validators_final.txt`）：

```
active scene=Assets/_Project/Scenes/Village.unity dirty=False
RuntimeScenePolicy ok=True errors=0
VillageNavigationValidator ok=True summary=Village Navigation Validator: errors=0; anchors=21; bridges=2
anchor_id	location_id	kind	position	yaw	nav_horizontal_delta	nav_vertical_delta	support_height	path_status
anchor.farm.house_entrance	location.farm	Entrance	(-36.590,0.000,-19.390)	318.727	0.000	0.091	0.091	COMPLETE
anchor.farm.stable_entrance	location.farm	Entrance	(-51.440,0.000,-55.750)	225.000	0.000	0.091	0.000	COMPLETE
anchor.farm.field_work	location.farm	WorkPoint	(-51.890,0.000,-40.670)	90.000	0.000	0.000	0.000	COMPLETE
anchor.market.bonfire	location.market	InteractionPoint	(8.590,0.000,32.067)	96.310	0.000	0.000	0.000	COMPLETE
anchor.market.stall_01	location.market	WorkPoint	(8.847,0.000,21.302)	50.386	0.000	0.091	0.000	COMPLETE
anchor.market.stall_02	location.market	WorkPoint	(14.044,0.000,39.325)	172.488	0.000	0.000	0.000	COMPLETE
anchor.market.stall_03	location.market	WorkPoint	(33.498,0.000,18.305)	160.135	0.000	0.000	0.000	COMPLETE
anchor.market.stall_04	location.market	WorkPoint	(40.073,0.000,37.844)	180.161	0.000	0.091	0.000	COMPLETE
anchor.market.well	location.market	InteractionPoint	(14.000,0.091,10.000)	216.414	0.000	0.000	0.091	COMPLETE
anchor.residence.east_a.entrance	location.residence.east_a	Entrance	(45.160,0.000,-58.360)	28.817	0.000	0.091	0.091	COMPLETE
anchor.residence.east_b.entrance	location.residence.east_b	Entrance	(60.710,0.000,-3.990)	148.039	0.012	0.000	0.000	COMPLETE
anchor.residence.east_c.entrance	location.residence.east_c	Entrance	(60.680,0.091,17.720)	274.928	0.000	0.000	0.000	COMPLETE
anchor.smithy.anvil_work	location.smithy	WorkPoint	(11.840,0.029,-6.760)	170.037	0.000	0.029	0.000	COMPLETE
anchor.smithy.entrance	location.smithy	Entrance	(3.456,0.091,-34.395)	89.469	0.000	0.000	0.091	COMPLETE
anchor.smithy.workbench_work	location.smithy	WorkPoint	(5.041,0.000,-15.647)	80.037	0.000	0.000	0.000	COMPLETE
anchor.tavern.entrance	location.tavern	Entrance	(5.000,0.000,-4.370)	300.000	0.000	0.091	0.000	COMPLETE
anchor.tavern.seating_01	location.tavern	InteractionPoint	(3.390,0.000,-9.750)	80.000	0.000	0.000	0.000	COMPLETE
anchor.tavern.seating_02	location.tavern	InteractionPoint	(4.810,0.000,0.950)	280.000	0.000	0.091	0.091	COMPLETE
anchor.woodland.edge_work	location.woodland	WorkPoint	(-25.000,0.000,-1.000)	90.000	0.000	0.000	0.000	COMPLETE
anchor.tavern.keeper_post	location.tavern	WorkPoint	(5.260,0.091,4.500)	248.340	0.000	0.000	0.091	COMPLETE
anchor.tavern.keeper_door	location.tavern	Entrance	(11.240,0.091,8.710)	180.000	0.000	0.000	0.091	COMPLETE
bridge	bridge	W->E	status=PathComplete	crossesOwnBridge=True	endpoints=(-16.461,0.000,-43.260)->(-0.093,0.091,-43.260)
bridge	bridge	E->W	status=PathComplete	crossesOwnBridge=True	endpoints=(-0.093,0.091,-43.260)->(-16.461,0.000,-43.260)
bridge	bridge2	W->E	status=PathComplete	crossesOwnBridge=True	endpoints=(-16.499,0.091,-0.832)->(-0.131,0.000,-0.832)
bridge	bridge2	E->W	status=PathComplete	crossesOwnBridge=True	endpoints=(-0.131,0.000,-0.832)->(-16.499,0.091,-0.832)
```

（以上 anchor 21 行全部 `path_status=COMPLETE`；bridge 4 行全部 `status=PathComplete crossesOwnBridge=True`；`VillageArtVillageValidator` 在该工具里 `ToString()` 只输出类型名，完整报告见下。）

`VillageArtVillageValidator.ValidateFormalScene()` 原始报告头（`art_out_final.txt`）：

```
prop ScenePath = Assets/_Project/Scenes/Village.unity
prop Report = # Village Art Static Scene Validation

- Recorded at: 2026-12-29 20:26:17 +08:00
- Scene: `Assets/_Project/Scenes/Village.unity`
- Scope: static visual bounds and physical Collider geometry; this is not a NavMesh or runtime pathfinding validation.
- Result: PASS
- Errors: 0

## Metrics

| Metric | Actual |
| --- | ---: |
| Transforms | 2396 |
| Renderers | 1181 |
| Distinct Materials | 46 |
| Distinct Textures | 2 |
| Distinct Meshes | 1175 |
| Distinct Mesh Triangles | 481905 |
| Instanced Scene Triangles | 481905 |
| Prefab instances | 2 |
| Generated primitives | 0 |
| Spatial anchors | 21 |
| Trees | 110 |
| Colliders | 808 |
| Safety boundary Colliders | 4 |

## Checks

### PASS - Scene identity, load state, GUID and Build Settings

### PASS - Replacement scene identity and author ownership

### PASS - Missing component, mesh and material references

### PASS - Replacement collision, safety boundary, Spawn and 21 anchors

### PASS - URP renderers, materials and textures

### PASS - Replacement light ownership and fixed camera

### PASS - NPC runtime, approved anchors and local navigation contract

### PASS - Deferred runtime gameplay components
```

## 4. Console error/warning 结果

- 最终 Editor 会话（PID 7940）：场景打开后与校验器运行后各读一次 `read_console`（`types: ["error","warning"]`），两次均为 `{"success":true,"message":"Retrieved 0 log entries.","data":[]}`。
- 批测日志异常关键字计数：`playmode-village-smoke-postfix.log` 0、`playmode-dialogue-input-final-run1..3.log` 各 0、`playmode-player-controller-final.log` 0、`editmode.log` 中 `IndexOutOfRangeException|NullReferenceException` 0（`editmode.log` 的 15 处 `CaptureException` 是 Test Runner 对“断言期望抛异常”的用例所记录的框架栈行，非产品异常）。
- 如实记录一次已消失的瞬态：19:36 启动的 Editor 会话（此前多次 `git restore "Assets/_Project/Fonts/NotoSansSC-Regular SDF.asset"` 之后）Console 曾出现 3 条 `IndexOutOfRangeException: Index was outside the bounds of the array.`，位置 `TMP_MaterialManager.GetFallbackMaterial ... TMP_MaterialManager.cs:346`，栈为 `TextMeshProUGUI.OnPreRenderCanvas → SetArraySizes`。完全退出并重启 Editor 后（19:53、20:23 两次会话）未再出现，Console 0 条；推断为动态字体资产被 `git restore` 回退后内存中 TMP 图集索引残留，**未再复现**，记录在案不掩盖。

## 5. 场景新增对象/组件清单（`Assets/_Project/Scenes/Village.unity`，经 Unity Editor/MCP 修改）

`Village/DebugCanvas/NpcRosterPanel/Body` 下新增（原有 `Dialogue0..3`、`History`、`FocusNote` 保留，面板高 520 → 560）：

| 路径 | 组件 |
| --- | --- |
| `.../Body/DialogueInput` | `TMP_InputField`、`Image`、`CanvasRenderer`、`RectTransform` |
| `.../Body/DialogueInput/Text Area` | `RectMask2D`、`RectTransform` |
| `.../Body/DialogueInput/Text Area/Text` | `TextMeshProUGUI`、`CanvasRenderer` |
| `.../Body/DialogueInput/Text Area/Placeholder` | `TextMeshProUGUI`、`CanvasRenderer` |
| `.../Body/SendButton` | `Button`、`Image`、`CanvasRenderer` |
| `.../Body/SendButton/Label` | `TextMeshProUGUI`、`CanvasRenderer` |
| `.../Body/HistoryButton` | `Button`、`Image`、`CanvasRenderer` |
| `.../Body/HistoryButton/Label` | `TextMeshProUGUI`、`CanvasRenderer` |
| `.../Body/DialogueStatus` | `TextMeshProUGUI`、`CanvasRenderer` |

`Village/DebugCanvas` 下新增（默认隐藏 `m_IsActive=0`）：

| 路径 | 组件 |
| --- | --- |
| `Village/DebugCanvas/NpcDialogueHistoryPanel` | `Image`、`CanvasRenderer` |
| `.../NpcDialogueHistoryPanel/Title` | `TextMeshProUGUI`、`CanvasRenderer` |
| `.../NpcDialogueHistoryPanel/CloseButton` | `Button`、`Image`、`CanvasRenderer` |
| `.../NpcDialogueHistoryPanel/CloseButton/Label` | `TextMeshProUGUI`、`CanvasRenderer` |
| `.../NpcDialogueHistoryPanel/ScrollArea` | `ScrollRect`（horizontal=false, vertical=true, movementType=Clamped） |
| `.../NpcDialogueHistoryPanel/ScrollArea/Viewport` | `RectMask2D`、`Image`、`CanvasRenderer` |
| `.../NpcDialogueHistoryPanel/ScrollArea/Viewport/Content` | `ContentSizeFitter`（vertical=PreferredSize）、`TextMeshProUGUI`、`CanvasRenderer` |

`Village/Player`：新增 `PlayerApproachController`（只绑 `PlayerController` + `NpcNavigationConfig`）；`PlayerController.approachController` 已绑定。`Village/DebugCanvas/NpcRosterPanel` 上 `NpcDialoguePanelController` 新字段全部绑定。全部手摆 `RectTransform`，未使用 `HorizontalLayoutGroup`/`VerticalLayoutGroup`/`LayoutElement`（场景中手工新增的对象没有这些组件）；未改既有对象 GUID 与引用。

## 6. 未验证项 / 已知限制 / 风险

- **tasks 6.6 未执行**：Windows Development Build 中文 IME 人工门（真实 `InputRow`）尚未进行，需要负责人人工敲字；不得用 CUA 注入。
- **tasks 7.x 未执行**：既有 PlayMode 迁移与新增行为测试（输入→回复、意图、历史面板滚动、靠近自动走、观察模式禁用、中断/不可达/超时、NPC 行为不受影响、稳定帧等）尚未迁移/新增，全量 PlayMode 未运行。
- 已接受的两条 IME 已知限制（负责人 2026-12-28 确认）：组合文本走普通文本路径（只从 `onSubmit`/发送按钮提交，不加组合检测/禁发防护）；候选确认回车可能触发 `onSubmit` 并失焦（不做 IME 适配）。
- 已知限制：接近判定仅按 XZ 距离，2.5 m 内隔墙/隔栏仍可对话。
- `RuntimeScenePolicy` 的 TMP 运行时对象豁免只认 `HideFlags.DontSave` + 特定 TMP 组件；若未来 TMP 版本改名/改标记，策略会重新报错（显式失败，不静默放过）。
