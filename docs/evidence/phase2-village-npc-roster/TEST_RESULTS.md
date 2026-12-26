# phase2-village-npc-roster — 测试结果

- Change: `phase2-village-npc-roster`
- 日期: 2026-12-25 (Asia/Shanghai)
- 执行方式: Unity 2022.3.62f3c1 `-batchmode -runTests`（EditMode 用 `-nographics`；PlayMode 带图形，无 `-nographics`）。

## 1. 汇总

| 套件 | 总数 | 通过 | 失败 | 跳过 | 结果文件 | SHA-256 |
|---|---|---|---|---|---|---|
| 全量 EditMode | 237 | 211 | 0 | 26 | `.ai-tools/test-results/editmode-full-roster.xml` | `239F30FDEE4EA8E1DE54D40ADB50A06F023E40E302814CB6E8686074A90B259E` |
| 全量 PlayMode（正式采用） | 79 | 78 | 0 | 1 | `.ai-tools/test-results/playmode-full-roster-r2.xml` | `0896E05CDC1D89E52B6FBA38F2F63AEFB710827E27A0C9FCF2BBDC1EE898C61A` |
| 全量 PlayMode（首跑，含既有偶发失败） | 79 | 77 | 1 | 1 | `.ai-tools/test-results/playmode-full-roster.xml` | `2712B1E6CB36BD8D6D42C779968771392002D1D1B9A8639A8694BF35451A31E4` |
| 定向 EditMode `NpcRosterContractTests` | 7 | 7 | 0 | 0 | `.ai-tools/test-results/roster-editmode.xml` | `122024A000B46E4B8D005924F106DDEA4A752A2301E9726B12810E5FE153696C` |
| 定向 PlayMode `NpcRosterPlayModeTests` | 6 | 6 | 0 | 0 | `.ai-tools/test-results/roster-playmode.xml` | `C59FB58BAB12F042A6FD0022429759D595F5B723002C331BBA508C87688D5800` |
| 隔离 PlayMode `CameraSystemInputHandoffPlayModeTests` | 1 | 1 | 0 | 0 | `.ai-tools/test-results/inputhandoff-isolation.xml` | `452D8CE924BFBF2ED02EC47F0E42E59D7BCE7944B0737C489701842456B5C8AB` |

- EditMode 26 跳过与 PlayMode 1 跳过均为既有 `[Explicit]`/Ignored 采集用例，非本 Change 引入。
- 全量 PlayMode 正式采用值为 r2（78 passed / 0 failed / 1 skipped）；首跑的唯一失败是既有偶发相机/输入用例（见 §3），非本 Change 引入。

## 2. 本 Change 新增/相关用例

- EditMode `NpcRosterContractTests`（7）：枚举五值、未定义值拒绝、`npc.farmer.mira` 不变、四新定义 `NpcId` 唯一/中文名/职业/初始锚点/初始疲劳社交默认值、四 Prefab 结构与无 CC/Motor/NavRuntime/Routine、场景四静态居民就位、五头像存在、Noto Sans SC 动态 SDF、`RuntimeScenePolicy` 精确路径负向（错路径/第 6 个 NPC/未批准类型）。
- PlayMode `NpcRosterPlayModeTests`（6，全部通过）：`FormalVillageHasOneAgentFourStaticResidentsAndHiddenLegacyPanel`、`StaticResidentsKeepStillAndMirrorPauseOnAnimator`、`RosterPanelShowsFiveChineseEntriesWithPortraitsAndStaticDetail`、`DialogueButtonsAndSelectionHaveNoSideEffects`、`VillageButtonTogglesRosterBodyWhileToggleStaysVisible`、`StableDetailDoesNotReformatUntilSelectionChanges`。

## 3. 既有偶发失败说明（相机/输入，非本 Change 引入）

- 首跑全量 PlayMode 唯一失败：`CameraSystemInputHandoffPlayModeTests.HeldKeysFocusTextAndMouseInputTransferWithoutDuplicateControl`（"TMP text focus suppresses observer input Expected: True But was: False"）。
- 证据表明为既有偶发：
  - 同一用例在 **2026-12-21** 的定向结果 `.ai-tools/test-results/playmode-targeted-input.xml` 中即已失败（早于本 Change）。
  - 本 Change 期间隔离运行（仅该类）**通过**（`inputhandoff-isolation.xml`，1/1 passed）。
  - 全量 PlayMode 重跑（r2）该用例**通过**，全量 78 passed / 0 failed。
  - 历史 `flaky-focus.xml`/`flaky-focus2.xml`/`combo-repro.xml` 亦记录同类波动。
- 结论：该失败与本 Change 的 NPC 名册/字体/面板无关，属既有相机/输入偶发，不删除、不放宽、不跳过该断言。

## 4. 其它验证

- `openspec validate phase2-village-npc-roster --type change --strict` → `Change 'phase2-village-npc-roster' is valid`。
- `openspec validate --all --strict` → `Totals: 13 passed, 0 failed (13 items)`。
- `scripts/ai/check-repository.ps1 -SkipGit` → 所有 Assets 条目均有 `.meta`；无敏感文件。
