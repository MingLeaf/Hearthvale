# Phase 2 — NPC Needs & Utility 测试隔离排查（TEST_ISOLATION）

- Change：`phase2-npc-needs-utility`
- 目的：定位整改轮全量 PlayMode 中 2 个失败（`WorldRuntimeIntegrationTests` 场景计数、`CameraSystemInputHandoffPlayModeTests` 输入状态）是否由本 Change 的 fixture 泄漏引起。
- 结论：**两个失败都不是本 Change fixture 泄漏；均为本机 CLI batchmode 满量顺序下的既有偶发**（干净基线 0c226cb 同环境复现更多同类失败），且其中"场景计数"一次与被误留的**临时探针文件**直接相关（已删除）。

## 1. 场景残留（WorldRuntimeIntegrationTests TearDown `active scene count=2`）

### 1.1 逐 fixture 探针（临时 `NpcIsolationProbeTempTests`，测后已删除）

用临时探针（CLI batchmode，`-testFilter NpcIsolationProbeTempTests`，XML `.ai-tools/test-results/isolation-probe.xml`，4/4 passed，13.23 s）
镜像 4 个 fixture 的 setup/测试步并记录 `SceneManager.sceneCount`、已加载场景名、active 场景、timeScale、PlayerController/CameraSystem 输入状态、WorldRuntime pause/scale、EventSystem 选中态（`.ai-tools/diag/probe-after-*.txt`）：

| fixture 镜像 | sceneCount | 已加载场景 | active | timeScale | worldPaused | EventSystem.currentSelected |
|---|---|---|---|---|---|---|
| `NpcNeedsUtilityPlayModeTests` | 1 | Village | Village | Ten | False | `<none>` |
| `NpcNavigationRobustnessPlayModeTests` | 1 | Village | Village | Ten | False | `<none>` |
| `CameraSystemInputHandoffPlayModeTests` | 1 | Village | Village | Four | False | `<none>` |
| `WorldRuntimeIntegrationTests` | 1 | Village | Village | One | False | `<none>` |

**结论：`NpcNeedsUtilityPlayModeTests`、`NpcNavigationRobustnessPlayModeTests` 跑完后 `sceneCount=1`（仅 Village，无残留 host），且不暂停；未发现新/改动 fixture 的场景泄漏。**

### 1.2 真正的触发源：被误留的临时探针文件

整改轮第一次全量（`playmode-results.xml` `start=2026-12-24 10:50:29Z`，`total=74`）的执行序列中包含
**`Hearthvale.Tests.PlayMode.NpcNavProbeD12TempTests.ProbeD12Segment`**（本应已删除的临时探针，stash 往返后误留）。
该临时文件是带 `yield` 的 `[UnityTest]`，其 `ReloadVillageForMeasurement` 会创建 `NpcNavigationTestHost` host 场景，
其存在改变了后续 `UnloadVillageIfLoaded`/`LoadSceneAsync(Single)` 的场景计数路径，导致
`WorldRuntimeIntegrationTests`（以及同轮的 `StandingChecksRejectBridgeEdgeRiverbankAndBuildingCornerInPlayMode`）TearDown 时
`WorldBootstrap` 报 `unsupported-scene-combination: active scene count=2`。

删除该临时文件后，本轮（`start=2026-12-25 04:33:54Z`，`total=73`）中
`WorldRuntimeIntegrationTests` 6/6 通过、`StandingChecksReject...` 通过，场景计数失败消失 → **确认为临时探针残留，非本 Change fixture 泄漏**。

### 1.3 组合复现

- "新 fixture + 可疑前置 + 两个失败用例" 的 `-testNames` 组合（7 用例）在该轮实际被 Test Runner 扩展为全量（73 用例，`combo-repro.xml`，`start=2026-12-25 04:22:02Z`）：**73 / 72 passed / 0 failed / 1 skipped，529.59 s**，`HeldKeysFocusTextAndMouseInputTransferWithoutDuplicateControl` 与 `VillageRuntimeStartsAtEightAndAdvancesWithUnscaledFrames` 均通过 → 同一代码在同一环境可以在满量下全绿，进一步证明失败是顺序/时序偶发而非代码缺陷。

## 2. 输入状态串味（CameraSystemInputHandoffPlayModeTests.HeldKeysFocusTextAndMouseInputTransferWithoutDuplicateControl）

- 探针（§1.1）显示跑完 `NpcNeedsUtilityPlayModeTests` / `NpcNavigationRobustnessPlayModeTests` 后：
  `playerControlEnabled=True`、`inputEnabled=True`、`observerInputEnabled=False`、`modeControlEnabled=True`、`worldPaused=False`、`EventSystem.currentSelected=<none>`——**新/改动 fixture 未残留按键、焦点、暂停或 timescale 关闭状态**（仅 `TimeScale` 需求/robustness 留在 Ten，属既有 fixture 同类行为，`CameraSystemInputHandoffPlayModeTests` 自身的 setup 会重载 Village 并自行设置 Four）。
- 该用例本轮（无临时探针）全量中 1 次失败、前一轮全量中通过、隔离复跑通过（`flaky-focus.xml` / `flaky-focus2.xml` 各 1/1 passed，4.3 s）→ **顺序/时序偶发，非本 Change 引入**。
- 干净基线复现（见 §3）：同环境基线全量出现 `PlayerControllerPlayModeTests` 3 个输入/动画用例（`SpawnGaitsUseMetresPerRealSecondAtOneX`、`SprintControlDisableAndHeldKeyRestoreAreDeterministic`、`WorldClockPauseAndScaleDrivePlayerMovementAndAnimation`）同类型失败（期望速度/位移 >0，实际 0.0），与本用例同属"输入/焦点/时序敏感"类，且基线上失败数量更多。

## 3. 干净基线 0c226cb 全量复现证据（同环境）

命令：`git stash push -u`（工作树清到 0c226cb）→ `powershell -NoProfile -ExecutionPolicy Bypass -File scripts/ai/unity.ps1 test-playmode`

- XML：`.ai-tools/test-results/baseline-0c226cb-playmode.xml`（原 `playmode-results.xml` 已被该基线运行覆盖，已改名保留；执行参数与脚本一致，`start=2026-12-25 04:43:52Z`、`end=2026-12-25 04:50:24Z`、`duration=392.57 s`、SHA-256 `559CB022EAEE700EF7A9492C98996F43B67BBB60CDBF9A7997F1049B01BA3B2E`）
- 结果：**69 / 64 passed / 4 failed / 1 skipped**

| 用例 | 失败信息 |
|---|---|
| `CameraSystemPlayModeTests.ObserverCameraClearsFormalBuildingWallWithoutStuckOrPenetration` | 相机被建筑阻挡（lift=0.719） |
| `PlayerControllerPlayModeTests.SpawnGaitsUseMetresPerRealSecondAtOneX` | 期望速度 4.8 ± 0.01，实际 0.0 |
| `PlayerControllerPlayModeTests.SprintControlDisableAndHeldKeyRestoreAreDeterministic` | 期望 >1.5，实际 0.0 |
| `PlayerControllerPlayModeTests.WorldClockPauseAndScaleDrivePlayerMovementAndAnimation` | 期望 >0.25，实际 0.0 |

基线（不含本 Change 任何代码）在同环境全量中出现 4 个失败，其中 3 个为**输入/焦点/时序敏感**类（与本 Change 的 `HeldKeysFocus...` 失败同类型），另有相机既有偶发（已在架构审核确认并记录遗留）。

**结论：两条失败均为既有环境性偶发，非本 Change fixture 泄漏；已按审核要求记录，未添加容差、未加 retry、未改断言。**

## 4. 最终代码全量复跑（CLI batchmode）

| Suite | 结果 | XML | SHA-256 |
|---|---|---|---|
| EditMode 全量 | **230 / 204 passed / 0 failed / 26 skipped**，15.46 s | `.ai-tools/test-results/editmode-results.xml` | `BDDF692A5BFC4A07DA5A5E1A1DD59E4B55BBDA18383A9E5FD08850E44A2951D6` |
| PlayMode 全量 | **73 / 71 passed / 1 failed / 1 skipped**，534.47 s | `.ai-tools/test-results/playmode-results.xml`（已遗失：文件被后续基线运行覆盖，数字与哈希为当时落盘记录） | `27D0FC7C08A0ED64B8C49E0E0C8360BD0EB267E2035B9B1F4D50DDB51E331BFB` |
| PlayMode 全量（组合轮，同一代码） | **73 / 72 passed / 0 failed / 1 skipped**，529.59 s | `.ai-tools/test-results/combo-repro.xml` | `6FA3FC86720320E0AEAEBBE71858170D443A4AF4B5754CEB6237702AB2E7ABD3` |

最终代码全量唯一失败：`CameraSystemInputHandoffPlayModeTests.HeldKeysFocusTextAndMouseInputTransferWithoutDuplicateControl`
（TMP 焦点抑制观察者输入）——隔离复跑通过、前一轮全量通过、同类型失败在干净基线以更多数量复现 → 既有偶发，未处理。

由本 Change 引起的失败：**0**（needs-utility 7/7、robustness 4/4、既有导航 21/21、WorldRuntimeIntegration 6/6 均通过）。

## 5. 收尾状态

- 已 `git restore` 被 CLI 全量重写的已提交证据（`phase2-npc-runtime-navigation/defect-fix/**`、`phase2-observer-camera-collision-fix/building-lift/**`、phase1 证据）与 `ProjectSettings/EditorSettings.asset`、`Hearthvale-URP.asset`；删除残留 `InitTestScene*` 与多余 `frame-41.png`。
- 4 份既有 Phase 1 脏文件保持未动。
- 临时探针/诊断文件（`NpcNavDiagTempTests`、`NpcNavProbeD12TempTests`、`NpcIsolationProbeTempTests`）均已删除。
- `tasks.md`：5.1/5.2/5.3 已勾；**3.3 已勾**（满足审核口径：本 Change 引起失败 0，仅剩基线复现的既有偶发并已记录证据）；**3.4 未勾**（人工验收待负责人）。
- 未提交、未 push、未 Archive、未改正式 Specs、未加容差/retry、未改断言。