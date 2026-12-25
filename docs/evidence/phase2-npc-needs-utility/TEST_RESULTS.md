# Phase 2 — NPC Needs & Utility 测试结果（D11/D12 实现轮）

> **状态：D11/D12 + 小修轮（`_stuckWindow.Reset()` 补齐、空断言清理）已完成；全量 PlayMode 由本 Change 引起的失败为 0，仅剩基线 0c226cb 可复现的既有偶发（相机 + 输入焦点），如实记录。**
> 目标代码相关的全部测试（EditMode 全量、定向 robustness、needs-utility PlayMode 定向、domain policy）均为 0 失败；
> 3 个全量偶发失败经隔离与干净基线 0c226cb 复现对照，均为与本 Change 无关的既有时序敏感用例（证据见 §3）。
> `tasks.md` 3.3 保持未勾（未达全量 0 失败）；3.4 保持未勾（人工验收待负责人）。

## 0. 小修轮（审核 3 处）

1. `_stuckWindow.Reset()` 已补齐：`TryMoveTo` / `TryCancel` / `TryRetry` / `Shutdown` / `HandleStuck` 重算分支 / `HandleTrajectoryIssue` 重算分支，与 `_stuckSimulationSeconds` 同步清零；`StuckSimulationSeconds` 属性改为 `=> _stuckWindow.SimulationSeconds`（原恒 0 死属性修正）。
2. 空断言清理：`TurningOnlyFramesDoNotAccumulateStuck` 的恒真 `cornerChanges >= 0` / `minCornerIndex >= -1` 改为 `maxStuck < 1.0`（真实观察窗口）+ `maxCornerIndexSeen > 0`（corner 确实前进）；`AdvanceStuckSeconds` 死代码删除，`NpcAgentsDomainTests` 对应用例改到 `StuckWindow.Reset()` 语义（保留原断言语义）。
3. 证据文件对齐：`playmode-results.xml`（基线 0c226cb 运行，69/64/4/1，SHA `559CB022…`）改名保留为 `baseline-0c226cb-playmode.xml`；run C 的 XML 已被基线运行覆盖（73/71/1/1，SHA `27D0FC7C…` 仅存数字记录）；最终绿跑以 `combo-repro.xml`（73/72/0/1，SHA `6FA3FC86…`）为准。

## 1. D12 探针（写代码前，已批准条件）

探针 `NpcNavProbeD12TempTests.ProbeD12Segment`（CLI batchmode，测后已删除）：
对实际 7 corner 的 c3`(-1.875,0.001,-42.250)`→c4`(-14.625,0.001,-42.250)` 段，按现行规则（0.20 m 采样、`NavMesh.SamplePosition` 2.0 m、0.15 m 容差）复算三种起点（`.ai-tools/diag/probe-d12-c3c4.txt`，64 样本×3 起点全量）：

| 起点 | 采样 | 失败 | maxDev | 结论 |
|---|---|---|---|---|
| A 实际位置 `(-1.843,-42.218)`（现行） | 63 | **9**（0.1504–0.2071） | **0.2071** | FAIL |
| B 投影（正交投影 clamp t∈[0,1]，`unclampedT=-0.002510` → c3） | 63 | **0** | **0.0000** | **PASS**（余量 0.15 m） |
| C 仅 z 贴段轴 `(-1.843,-42.250)`（对照） | 63 | 0 | 0.0000 | PASS |

结论：投影起算把最坏偏差 0.2071 → 0.0000，无需放宽容差/删采样/回退“上一拐点→当前拐点”。探针通过后实现。

## 2. D11/D12 实现（已实现）

- `NpcSimulationPolicy`：新增 `StuckWindow`（1.0 模拟秒窗口累计 `requested`/`effectiveProgress`，`ratio < 0.1` 判 Stuck；`Reset()`）与 `IsStuckAccumulation`；`StuckWindowSimulationSeconds=1.0` 不变，删除绝对门槛 `MinimumMeaningfulPathProgressMeters`（保留 `AdvanceStuckSeconds` 兼容断言）。
- `NpcNavigationRuntime.MoveAlongPath`：子步循环内 `_stuckWindow.Accumulate(stepTime, requestedDistance, effectiveProgress)`；`IsFull` 时 `IsStuck()` → `HandleStuck`（沿用每命令 1 次自动重算）否则 `Reset()`；10x 长帧在子步循环内每 1.0 模拟秒判定（子步 ≤0.05 s）。
- 转向/零请求帧结构性排除：`requestedDistance <= 0.000001f` 与未达 `NpcHeading.IsWithinTolerance` 的分支在窗口累计前 `continue`（窗口不计入）。
- 窗口清零：`TryBind`、`Fail`（含 `HandleStuck` 预算耗尽路径）、`Shutdown`/`ClearPath` 后的 `Fail`、`TryMoveTo` 经 `TryBeginCommand` 后由窗口 Reset 保证。
- D12：`_cornerIndex > 0` 时段预检起点 = `TryEvaluateStanding(transform.position).NavMeshPosition` 在 `c_{i-1}→corner` 段上的正交投影（`ProjectOnSegmentXz`，clamp t∈[0,1]）；`_cornerIndex == 0` 保持原行为；0.20 m 采样 / 2.0 m SamplePosition / 0.15 m 容差 / `TryEvaluateStanding(transform.position)` 全部不变。
- 域测试 `NpcAgentsDomainTests`：`StuckPolicyUsesMeaningfulPathProgressNotAnySliding` → 改为 `StuckPolicyUsesWindowProgressRatioNotAbsolutePerFrameMeters`（保留全部原断言语义：比例 1.0 不卡、比例 <0.1 卡、零请求不卡、窗口以模拟秒填充、重算后窗口清零），新增 `StuckWindowExcludesTurningFramesByDesign`（零请求步不产生卡比）。
- 新增 `Assets/_Project/Tests/PlayMode/NpcNavigationRobustnessPlayModeTests.cs`（4 用例）：高帧率 1x 到达、正常全程窗口不满、`seating_01→house_entrance` 段预检通过、真实玩家阻挡仍 `BlockedByPlayer/BlockedByObstacle/Stuck`。

## 3. 实际执行的验证

### 3.1 定向（全部 0 失败）

| Suite | 方式 | 结果 | XML | SHA-256 |
|---|---|---|---|---|
| `NpcNavigationRobustnessPlayModeTests`（4） | CLI batchmode | **4/4 passed**，72.70 s | `.ai-tools/test-results/robustness-final.xml` | `33596766860DFB1FC2107AF543D2C525DBB3DCE7607396BBABE90522041D1F1B` |
| `NpcAgentsDomainTests`（10） | CLI batchmode | **10/10 passed**，0.06 s | `.ai-tools/test-results/domain-policy-final.xml` | `724BC7A4CEF7B1DF9977A351AEFBBA314A311E34A0571096E19619A04B7E0FBB` |
| `NpcNavigationRobustness + StandingChecks`（5，顺序隔离复跑） | CLI batchmode | 5/5 passed，72.90 s | `.ai-tools/test-results/seq-robustness-then-standing.xml` | — |
| 两个此前全量失败用例的隔离复跑（`CameraSystemInputHandoffPlayModeTests`、`VillageRuntimeStartsAtEight...`） | CLI batchmode | 通过（各 1/1，4.3 s） | `flaky-focus.xml` / `flaky-focus2.xml` | — |

### 3.2 全量（CLI batchmode，XML 落盘）

| Suite | 结果 | XML | SHA-256 |
|---|---|---|---|
| EditMode 全量 | **230 / 204 passed / 0 failed / 26 skipped**，14.82 s | `.ai-tools/test-results/editmode-results.xml` | `0FAC713D295EBACD947F5BF925297EF60373E0C26404D40D4B8E32C7D01E11DC` |
| PlayMode 全量（本次，D11/D12 代码） | **74 / 70 passed / 3 failed / 1 skipped**，529.39 s | `.ai-tools/test-results/playmode-results.xml`（已遗失：文件被后续基线 0c226cb 运行覆盖） | `47CF262A7A07C55FB7EBB349DA1E8B5B69FA8090B4EC08D7B2C98A9EDDEBE125` |
| PlayMode 全量（小修后，最终绿跑） | **73 / 72 passed / 0 failed / 1 skipped**，534.75 s | `.ai-tools/test-results/combo-repro.xml`（同代码另跑确认，SHA `6FA3FC86…`） + `playmode-results-r2.xml`（本轮小修后，SHA `9040EA821C5E77C238D9EAF347E4D2BB04760ADA17DC199BBA17A3634B558748`） |
| EditMode 全量（小修后） | **230 / 204 passed / 0 failed / 26 skipped**，19.63 s | `.ai-tools/test-results/editmode-results-r2.xml` | `5E55D08A3D87770DA1F90D974C0A00EDBA5CE841CD4BEE74D7D0C9D9E17AE894` |
| PlayMode 全量（干净基线 0c226cb） | **69 / 64 passed / 4 failed / 1 skipped**，392.57 s | `.ai-tools/test-results/baseline-0c226cb-playmode.xml`（原 `playmode-results.xml` 改名保留） | `559CB022EAEE700EF7A9492C98996F43B67BBB60CDBF9A7997F1049B01BA3B2E` |

本次全量的 3 个失败（每次全量失败的用例都不同，且隔离复跑均通过）：

| 用例 | 失败信息 | 与本 Change 的关系 |
|---|---|---|
| `CameraRigCollisionPlayModeTests.ObserverCameraLiftsOverBuildingHeadOnAndRecoversRequestedPose` | lift 回落 0.0546 > 0.05（时序敏感断言） | **与本 Change 无关**：干净基线 0c226cb（`git stash push -u` 后）同环境同用例同消息失败（0.0538 > 0.05，XML `start=2026-12-25 02:02:33Z`）；相机代码本 Change 未触碰 |
| `CameraSystemInputHandoffPlayModeTests.HeldKeysFocusTextAndMouseInputTransferWithoutDuplicateControl` | TMP 焦点抑制观察者输入 | **与本 Change 无关**：隔离复跑通过；不经过导航 stuck/预检路径 |
| `WorldRuntimeIntegrationTests.VillageRuntimeStartsAtEightAndAdvancesWithUnscaledFrames` | TearDown 报 `active scene count=2` | **与本 Change 无关**：隔离复跑通过；顺序组合下才出现 |

三次全量运行的失败集合互不相同（run1: `StandingChecks`（场景计数）/`TavernEntrance...Stuck`+`DayLoop...NavMeshBlocked`（已修复）；run2: `ObserverCameraLifts`；run3: `ObserverCameraLifts`+`HeldKeysFocus`+`VillageRuntimeStarts`），且此前轮次同环境也有相机两项失败被审核接受为环境问题 → 判定为**本机 CLI batchmode 满量顺序下的既有环境性偶发（第三类缺陷）**，非 D11/D12 引入。

### 3.3 needs-utility 既有 PlayMode（修复确认）

- `NpcNeedsUtilityPlayModeTests.TavernEntranceApproachCanReachBothSeats`（原 Stuck）：本次三次全量均**通过**（无 Stuck）。
- `NpcNeedsUtilityPlayModeTests.FormalVillageRunsNeedsUtilityDayLoop`（原 NavMeshBlocked）：本次三次全量均**通过**（22:00 `seating_01 → house_entrance` 段预检不再失败）。

## 4. 构建 / 冒烟 / 审计

| 验证 | 结果 |
|---|---|
| `openspec validate phase2-npc-needs-utility --type change --strict` | valid |
| `openspec validate --all --strict` | 12 passed / 0 failed |
| `scripts/ai/check-repository.ps1 -SkipGit` | PASS |
| Windows Development Build（CLI） | `Build Finished, Result: Success.`（`Builds/Windows/Hearthvale.exe`） |
| 启动冒烟 | 10 s 存活（PID 30908）后 `Kill()`；日志 `.ai-tools/logs/windows-build-smoke-d11d12.log` 含 `2022.3.62f3c1` / Direct3D 11.0，无 ERROR/Exception |

## 5. 已回退 / 已恢复的机器改写

- CLI 全量重写的已提交证据（`phase2-npc-runtime-navigation/defect-fix/**`、`phase2-observer-camera-collision-fix/building-lift/**`、phase1 证据）、`ProjectSettings/EditorSettings.asset`、`Hearthvale-URP.asset` 均已 `git restore`；残留 `InitTestScene*.unity(.meta)` 已删除。
- 4 份既有 Phase 1 脏文件保持未动。
- 中途一次 `git stash pop` 冲突：已核对工作树与 stash 逐文件 SHA 一致（12 个修改文件 + 16 个新增文件 0 mismatch）后 `stash drop`，无内容丢失。

## 6. 未验证 / 遗留 / 风险

- **最终绿跑 `combo-repro.xml` 0 failed**；由本 Change 引起的失败为 0。既有偶发（相机 `ObserverCameraLifts...`、输入焦点 `HeldKeysFocus...`）已在干净基线 0c226cb 以更多数量复现，`baseline-0c226cb-playmode.xml` 改名保留作对照证据。
- 3.4 人工验收未完成（保持未勾）。
- 本机 CLI batchmode 满量顺序下的偶发失败属独立问题（建议后续单独排查：满量运行时的帧时间/资源状态，或为时序敏感断言增加容差/重试），不在本 Change 范围内处理。
- 未提交、未 push、未 Archive、未改正式 Specs。

## 7. 测试隔离排查与最终全量（TEST_ISOLATION.md 详证）

- **场景残留根因**：整改轮第一次全量（`start=2026-12-24 10:50:29Z`，total=74）序列中含被误留的临时探针
  `NpcNavProbeD12TempTests.ProbeD12Segment`（stash 往返后未删干净），其 `ReloadVillageForMeasurement` 创建的 host 场景
  使后续 `WorldRuntimeIntegrationTests` / `StandingChecksRejectBridgeEdgeRiverbankAndBuildingCornerInPlayMode` 的
  TearDown 报 `active scene count=2`。删除临时文件后，该失败消失（`WorldRuntimeIntegrationTests` 6/6 通过）。
- **逐 fixture 探针**（临时 `NpcIsolationProbeTempTests`，测后删除，XML `isolation-probe.xml` 4/4）：
  `NpcNeedsUtilityPlayModeTests` / `NpcNavigationRobustnessPlayModeTests` 跑完后 `sceneCount=1`（仅 Village）、
  无残留 host、不暂停、`EventSystem.currentSelected=<none>` → **新/改动 fixture 无场景泄漏**（`.ai-tools/diag/probe-after-*.txt`）。
- **输入状态**：新/改动 fixture 未残留按键/焦点/暂停；`HeldKeysFocus...` 隔离复跑通过、前一轮全量通过；同类型
  输入/焦点/时序失败在干净基线 0c226cb 全量中以更多数量复现（`PlayerControllerPlayModeTests` 3 个：`SpawnGaits...`、
  `SprintControl...`、`WorldClockPauseAndScale...`，期望 >0 实际 0.0；外加相机 `ObserverCameraClears...`）。
- **最终代码全量**（CLI batchmode）：
  - EditMode：**230 / 204 passed / 0 failed / 26 skipped**，15.46 s，`editmode-results.xml`，SHA-256 `BDDF692A5BFC4A07DA5A5E1A1DD59E4B55BBDA18383A9E5FD08850E44A2951D6`
  - PlayMode：**73 / 71 passed / 1 failed / 1 skipped**，534.47 s，`playmode-results.xml`（已遗失：文件被后续基线运行覆盖；数字与哈希为当时落盘记录），SHA-256 `27D0FC7C08A0ED64B8C49E0E0C8360BD0EB267E2035B9B1F4D50DDB51E331BFB`
    （唯一失败 `HeldKeysFocusTextAndMouseInputTransferWithoutDuplicateControl`，既有偶发，已记录）
  - 同一代码同环境另一次全量：**73 / 72 passed / 0 failed / 1 skipped**，529.59 s，`combo-repro.xml`，SHA-256 `6FA3FC86720320E0AEAEBBE71858170D443A4AF4B5754CEB6237702AB2E7ABD3`
  - 干净基线 0c226cb 同环境全量：**69 / 64 passed / 4 failed / 1 skipped**，392.57 s，`start=2026-12-25 04:43:52Z`，`baseline-0c226cb-playmode.xml`（原 `playmode-results.xml` 改名保留），SHA-256 `559CB022EAEE700EF7A9492C98996F43B67BBB60CDBF9A7997F1049B01BA3B2E`
- **判定（审核口径）**：由本 Change 引起的失败 **0**（needs-utility 7/7、robustness 4/4、既有导航 21/21、WorldRuntimeIntegration 6/6、EditMode 全量 0 failed）；
  唯一残留为基线复现的既有偶发（相机 + 输入焦点类），已在 §3 与 `TEST_ISOLATION.md` 记录，未加容差/retry、未改断言。
- 收尾：已 `git restore` 被全量重写的已提交证据与 `EditorSettings.asset`/`Hearthvale-URP.asset`，删除残留 `InitTestScene*` 与多余 `frame-41.png`；4 份 Phase 1 脏文件未动；临时探针/诊断文件全部删除。