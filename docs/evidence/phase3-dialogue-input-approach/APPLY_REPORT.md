# APPLY_REPORT — phase3-dialogue-input-approach

- Change：`phase3-dialogue-input-approach`（Hearthvale 第 13 号开发窗口「Dialogue Input, History & Approach」）
- 基线：`main @ 9622604`
- 阶段：Apply（tasks 1.1 → 8.6）。**未 Archive、未改正式 Specs、未 git add/commit/push。**
- 状态：实现与自动化验证完成，自动截图完成；**自动采集，非人工验收。**

## 1. 范围与落地结果

### A. 自由输入 + 意图由模型判定
- `NpcRosterPanel` 增加中文 `TMP_InputField`（`DialogueInput`）+ 发送按钮 + 回车提交；四个按钮保留为快捷短语（点击直接发送固定台词 + hint，不覆盖输入框正在编辑的文本）。
- `DialoguePlayerInputValidator`：Trim、非空、`StringInfo` 文本元素 ≤ 100、拒绝 C0/DEL/C1 控制字符，中文错误原因映射；非法输入状态行可见、不入历史。
- LLM 请求契约 `LLMProviderRequest`/`ScheduledDialogueRequest`/`DialoguePendingInfo` 的选项改为可空 `QuickOptionHint`；`DialogueSourceKind.FreeText` 追加末尾；`DialogueRuntime.SubmitUtterance(...)` 承载自由文本，`SubmitOption` 为薄封装。
- `intent` 由模型按解析后文本判定：`MockLLMProvider` 按告别词集合（再见/拜拜/告辞/回头见/先走了/下次见/晚安，`OrdinalIgnoreCase`）确定性返回 continue/leave，**模板只按解析后意图选择、不按 hint**。

### B. 历史按钮 + 独立历史面板
- 新增中文“历史”按钮与独立历史面板（背景 + `ScrollRect` + TMP 文本 + 关闭按钮，默认隐藏），显示当前选中 NPC 完整内存历史（上限 `MaxHistoryEntriesPerNpc`=128，`MaxVisibleHistoryEntries`=3）。
- 历史面板打开时新消息到达刷新、切换选中跟随、关闭隐藏；主面板保持最近 3 条 + `… 更早 N 条`。
- 鼠标位于历史面板滚轮不驱动观察相机（复用 UI 指针屏蔽）；输入框聚焦时 WASD/Shift 不移动玩家。
- `RuntimeScenePolicy` 精确路径登记新组件；场景经 Unity Editor/MCP 修改，保留 GUID。

### C. 靠近才能对话 + 模式限制（仅居民模式）
- 仅居民稳定态可发起对话；观察稳定态禁用并让输入框 placeholder 显示 `观察模式不能对话`、过渡期显示可见过渡原因（均不写状态行，见第 7.1 节修订）；历史按钮仍可打开只读历史；NPC 不主动发起。
- 居民模式点击发送/快捷时：XZ 距离 ≤ `TalkDistanceMeters`(2.5m) 立即提交；否则 `PlayerApproachController` 经 `NavMesh.CalculatePath` + 站立/段校验选停靠点，`CharacterController` 自动走近（`PlayerMovementConfig.SprintSpeed`=4.8 m/s，不传送、不穿模、受 WorldClock 暂停/倍率约束），到达后再提交（Provider 到达后仅调用一次）。
- 自动接近状态机 `Idle → Approaching → Replanning → Arrived | Cancelled | Failed`；中断（手动输入/切观察/切换选中/新请求）、停滞、超时、不可达均可见并恢复控制；目标移动最多重算一次，仍不达则失败。

### D. 明确不做
真实 Provider/API Key、NPC↔NPC 对话与会话模型、记忆/RAG、好感度、委托/动作执行、存档、自由镜头/HUD 重做、Behavior Tree。

## 2. 关键实现文件

新增（源码）：
- `Assets/_Project/Scripts/LLM/DialoguePlayerInputValidator.cs`
- `Assets/_Project/Scripts/Presentation/Player/ApproachDockingMath.cs`
- `Assets/_Project/Scripts/Presentation/Player/ApproachDockingPlanner.cs`
- `Assets/_Project/Scripts/Presentation/Player/DialogueApproachStateMachine.cs`
- `Assets/_Project/Scripts/Presentation/Player/PlayerApproachController.cs`

修改（源码）：`DialogueConversationStore.cs`、`DialogueRuntime.cs`、`LLMDialogueOptions.cs`、`LLMDialogueScheduler.cs`、`LlmContracts.cs`、`MockLLMProvider.cs`、`NpcDialoguePanelController.cs`、`NpcRosterView.cs`、`PlayerController.cs`、`PlayerInputReader.cs`、`PlayerMovementConfig.cs`、`RuntimeScenePolicy.cs`、`Village.unity`。

新增（测试）：`ApproachDockingMathTests.cs`、`DialogueApproachStateMachineTests.cs`（EditMode）；`DialogueInputAndHistoryPlayModeTests.cs`、`DialogueApproachPlayModeTests.cs`（PlayMode）。
修改（测试）：`DialogueRuntimeTests.cs`、`LlmDialogueDomainTests.cs`、`LlmDialogueSchedulerTests.cs`、`NpcRosterContractTests.cs`、`PlayerAssetContractTests.cs`、`RuntimeScenePolicyTests.cs`、`CameraSystemInputHandoffPlayModeTests.cs`、`NpcDialoguePlayModeTests.cs`、`NpcNavigationPlayModeTestSupport.cs`、`NpcRosterPlayModeTests.cs`。

## 3. 关键设计取舍与已修复缺陷

- **接近速度用 `SprintSpeed`(4.8)**：NPC 步速 2.1，用 `WalkSpeed`(2.1) 追不上行走中的米拉；不新增配置，测试断言接近目标速度 = `SprintSpeed`。
- **武装态单源**：修 7.1 发现的双 armed 状态缺口——`PlayerController` 与 `DialogueApproachStateMachine` 各维护一套导致状态机已武装而控制器读到 false。最终 `DialogueApproachStateMachine` 为唯一 armed 源，`PlayerApproachController.ObserveIntent(...)` 委托采样，`PlayerController.IsApproachArmed` 直接返回 `approachController.IsArmed`。
- **未武装态**：接近开始后必须先观察到一帧“未抑制且零意图”帧（仅在 `!PlayerInputReader.IsSuppressed` 的零意图帧武装）才允许手动输入取消；输入框聚焦期间键入 WASD/Shift 不计为武装、失焦仍按住的旧键不误取消。
- **暂停中取消**：`PlayerController.Update` 在 `deltaTime<=0` 提前 return 前，若接近激活且控制可用则 `ReadIntent()` 采样，手动输入即取消（不移动）。
- **PlayerInputReader**：`IsSuppressed` 公开只读、`HasFreshManualInput`/`IsReadyForApproachArming`、基于物理 `InputControl.IsPressed()` 的按键上升沿；`UpdateMapState` 同时判断 `_inputEnableRequested && isActiveAndEnabled && _applicationFocused && !IsSuppressed`；`SetExternalTextSuppression` 在 `OnDisable/OnDestroy` 清零。
- **场景绑定**：`NpcNavigationSpaceValidator` 为纯 C#（内部 new，可注入）；`NpcNavigationConfig` 为 ScriptableObject；`PlayerApproachController` 只绑 `PlayerController` + `NpcNavigationConfig`。`NpcRosterView.TryGetNpcTransform(int, out Transform)` 暴露实时 Transform，`TryGetWorldPosition` 委托它；接近控制器每步读实时位置，不传 Vector3 快照。
- **布局**：手摆 `RectTransform`，未用 `HorizontalLayoutGroup`/`VerticalLayoutGroup`/`LayoutElement`；`StandardUiTypes` 只加已批准 4 类型（`TMP_InputField`、`ScrollRect`、`RectMask2D`、`ContentSizeFitter`）。
- **生命周期**：`NpcDialoguePanelController.OnDisable/OnDestroy` 取消接近（不回调已销毁 UI）、清 pending、清 EventSystem 选中；`Arrived` 回调只提交对话、不重入 `TryBeginApproach`。

## 4. RuntimeScenePolicy 窄豁免

- 现象：TMP 3.0.7 运行时为 `TMP_InputField`/按钮生成 `TMP_SubMeshUI`、`TMP_SelectionCaret`、`LayoutElement` 辅助对象（`HideFlags.DontSave`，不序列化进场景），触发 `Unapproved runtime MonoBehaviour`。
- 处理：`StandardUiTypes` **未新增** `LayoutElement`/布局组白名单；新增私有 `IsRuntimeGeneratedTmpUiObject(Component)` 窄豁免——仅当 GameObject 带 `HideFlags.DontSave`、组件为 `TMP_SubMeshUI`/`TMP_SelectionCaret`/`LayoutElement` 之一、且同 GameObject 确有 `TMP_SubMeshUI` 或 `TMP_SelectionCaret` 时跳过；孤立 `LayoutElement` 与非 `DontSave` 同类型仍被拒绝。理由：动态 Noto 字体在输入任意中文时可能运行时新增图集并生成 `TMP_SubMeshUI`，不豁免会让 `VillageSmokeTests` 策略断言随字形覆盖偶发失败。

## 5. 已接受限制 / 风险 / 未验证项

- **IME 限制（负责人 2026-12-28 确认接受）**：(a) 组合文本走普通文本路径（无下划线预览），只从 `onSubmit`/发送按钮提交，不加组合检测/禁发防护；(b) 候选确认回车可能触发 `onSubmit` 并失焦，不做 IME 适配。
- **仅 XZ 距离判定**：交谈距离按 XZ 平面 2.5m 计，2.5m 内隔墙/隔栏仍可对话（已知限制，未加视线遮挡判定）。
- **瞬态 TMP 异常**：Editor 曾一次出现 `IndexOutOfRangeException`（`TMP_MaterialManager.GetFallbackMaterial`，动态字体资产被 `git restore` 回退后内存图集索引残留），完全退出重启 Editor 后未复现；记录在 `CHECKPOINT_6_5.md`，不掩盖。
- **旧 XML 覆盖**：`VillageSmokeTests` 首次（补 `TMP_SelectionCaret` 豁免前）失败结果被同名通过结果覆盖，失败原文保留在 `CHECKPOINT_6_5.md`。
- **自动截图非人工验收**：见 `SCREENSHOTS.md`；IME 人工门见 `IME_GATE.md` / `WINDOWS_IME_GATE.md`。
- **未验证/待人工**：最终人工验收、正式 Specs 同步与 Archive 均未执行（按规范需人工批准）。

## 6. 证据索引

- `TEST_RESULTS.md` — 全量/定向测试、校验器、构建、smoke 原始数字与路径
- `SCREENSHOTS.md` — 自动截图（非人工验收）
- `CHECKPOINT_6_5.md` — 6.5 场景/策略/验证器与瞬态异常记录
- `IME_GATE.md` — Editor IME 人工探针（INCONCLUSIVE→通过，含限制）
- `WINDOWS_IME_GATE.md` — Windows Development Build 中文 IME 人工门（7 步）

## 7. 人工验收后修订（2026-12-30，未 Archive）

负责人人工验收通过后提出 2 项修改，仍在同一 Change 内完成（未同步正式 Specs、未 git add/commit/push）。

### 7.1 观察模式提示移入输入框（解决与历史文本重叠）
- 现象：`DialogueStatus`（y=-354，360×18）紧贴 `History`（y=-372），长模式文案换行会压到历史文本。
- 修复：观察/过渡/控制不可用原因改由输入框 placeholder 显示（观察稳定态“观察模式不能对话”、过渡“相机切换中，暂时不能对话”、控制不可用“玩家控制当前不可用”），**不再写 `DialogueStatus`**；`DialogueStatus` 只保留校验失败/正在接近/取消/失败原因，并关闭自动换行（最长校验文案实测 349.4 px×17.4 px，单行 360×18 不换行）；禁用时若输入框有草稿则 `SetTextWithoutNotify` 暂存清除、恢复可交互时原样还原；文案统一“观察模式不能对话”。
- 实现：`NpcDialoguePanelController.RefreshDialogueModePresentation()` + `GetDialogueInputPlaceholder()`；`CanInitiateDialogue` 两处提交入口不再把模式原因写入状态行；场景仅把 `DialogueStatus` 的 TMP 关闭自动换行（对象/GUID 不变）。
- 测试：PlayMode `ObserverModeAndTransitionsDisableDialogueControlsWithVisibleReason`（断言改为占位符语义、状态行不含模式原因）、新增 `ObserverModePlaceholderStashesDraftRestoresItAndControlUnavailableReason`（草稿观察往返 + 控制不可用文案）。
- 同步：delta `village-npc-roster-ui`、`dialogue-approach` 与 proposal/design/tasks。

### 7.2 自动接近在树前打转（缺陷）
- 根因：拐角推进要求 XZ 距**精确拐角** ≤ 0.15 m；`SprintSpeed` 4.8 + 加减速 14/20（`StepHorizontalVelocity` 用 `MoveTowards`）使转向半径约 1.6 m、刹车约 0.58 m，树旁锐角必然冲过头再转身追回 → 来回打转；且停滞只累加“到当前拐角距离减小量”，绕圈每次靠近都算进展、比例恒 ≥ 0.1 从不 `Blocked`，只能等 30 s 超时。
- 修复（纯 C#，无新增配置项、不改 NavMesh/锚点/NPC）：`AdvanceCorners` 到达容差或越过拐角平面（`ApproachDockingMath.HasPassedCorner` 投影点积）即推进并吸收重复/共线角；`ComputeLookaheadPoint` 沿剩余折线取约 1.2 m（`ApproachDockingMath.DefaultLookaheadMeters`）前瞻点转向，直道速度仍 = `SprintSpeed`；停滞改为窗口内剩余折线长度净进展 `max(0, 起始剩余 − 结束剩余) / (SprintSpeed × 窗口秒数)`，绕圈/摆动不累计，1 s 窗口内 `Blocked`；终点拐角越过且仍超交谈距离走既有最多一次重算/TargetMoved。
- 测试：EditMode `OvershootPastCornerAdvancesWithoutTurningBack`、`CirclingNearCornerDoesNotAccumulateProgressAndBlocksInWindow`、`SharpPolylineApproachCompletesWithinBoundedSteps` + `ApproachDockingMath` 三个辅助断言；PlayMode `DetourApproachAroundObstacleTerminatesWithinBoundedTime`（真实 Village 找 ≥2 转弯的 NavMesh 路径，约 2.3 s 有界到达，不打转到 30 s）。
- 同步：delta `dialogue-approach` 新增“树/锐角不无限打转”场景；design D4 记录根因与修复。

### 7.3 已知限制/风险（沿用 + 新增）
- 沿用：IME 两条已接受限制；仅 XZ 2.5 m 判定（隔墙/隔栏内仍可对话）；瞬态 TMP `IndexOutOfRangeException` 一次未复现；旧 `VillageSmoke` 首次失败 XML 被通过结果覆盖（原文见 `CHECKPOINT_6_5.md`）。
- 新增：`DialogueStatus` 关闭自动换行后，若未来出现更长文案会横向溢出（当前最长 349.4 px < 360，不溢出）。

### 7.4 证据
- `TEST_RESULTS.md` 第 6 节（EditMode 371/345/0/26、PlayMode 123/122/0/1，`.ai-tools/test-results/editmode-revision.xml`、`playmode-revision.xml`）。
- `SCREENSHOTS.md` 第 5/6 节新增 `auto-observer-placeholder.png`、`auto-tree-approach.png`（自动截图、非人工验收）。

## 8. 人工复验通过（2026-12-30，两处修订）

- 负责人已人工复验通过两处修订（观察提示移入输入框 + 树旁打转修复）。
- 收尾清理：删除生产未使用的 `ApproachDockingMath.IsCollinearOrDuplicate` 及对应测试 `IsCollinearOrDuplicateDetectsStraightAndDuplicateCorners`（重复/共线拐角仍由 `AdvanceCorners` 的到达容差/越过平面规则吸收）。
- 最终全量测试：EditMode **370 / 344 / 0 / 26**（`.ai-tools/test-results/editmode-final-archive.xml`，17.10s）；PlayMode **123 / 122 / 0 / 1**（`.ai-tools/test-results/playmode-revision.xml`，915.74s；唯一 skip 为 `-nographics` 自动截图用例）。清理只删了未使用的纯函数与单测、未改 `AdvanceCorners` 生产逻辑，故 PlayMode 无需重跑。
- 归档：`openspec/changes/archive/2026-12-30-phase3-dialogue-input-approach/`；正式 Specs 已同步（新增 `dialogue-approach`，合并 `llm-dialogue-provider` / `village-npc-roster-ui` / `player-controller` / `runtime-debug-ui`）。
