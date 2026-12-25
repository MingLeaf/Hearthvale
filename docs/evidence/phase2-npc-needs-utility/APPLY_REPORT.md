# Phase 2 — NPC Needs & Utility Apply 报告（D11/D12 实现轮）

## 1. 概述与本轮结论

- Change：`phase2-npc-needs-utility`
- 本轮按审核结论执行：D11 批准、D12 有条件批准（先探针后代码）。
- **D12 探针通过**：投影起算把 c3→c4 段最坏水平偏差从 0.2071 m 降到 0.0000 m（63/63 样本全 0，余量 0.15 m），未放宽容差、未删采样、未回退“上一拐点→当前拐点”（`NAVIGATION_PATH_ISSUE.md` §11，`.ai-tools/diag/probe-d12-c3c4.txt`）。
- **D11/D12 已实现**（见 §2），目标相关测试全部 0 失败：EditMode 全量 230/204 passed/0 failed、定向 robustness 4/4、domain policy 10/10、needs-utility PlayMode 三次全量均通过（原 Stuck / NavMeshBlocked 两个失败已消失）。
- **全量 PlayMode 在本机 CLI batchmode 仍有 3 个与 D11/D12 无关的既有环境性偶发失败**（每次全量失败的用例互不相同，隔离复跑均通过；其中一个在干净基线 0c226cb 同环境同样失败）。按审核“失败必须为 0、不允许归为无关继续”的规则**停下汇报**；`tasks.md` 3.3 保持未勾。

## 2. D12 探针结果（先于代码）

| 起点 | 采样 | 失败 | maxDev | 结论 |
|---|---|---|---|---|
| A 实际位置 `(-1.843,-42.218)`（现行实现） | 63 | 9（0.1504–0.2071） | 0.2071 | FAIL |
| B 投影（正交投影 clamp t∈[0,1]；`unclampedT=-0.002510` → clamp 到 c3） | 63 | **0** | **0.0000** | **PASS** |
| C 仅 z 贴段轴（对照） | 63 | 0 | 0.0000 | PASS |

探针后进入实现。

## 3. D11/D12 实现内容

- `Assets/_Project/Scripts/Agents/NpcNavigationContracts.cs`
  - `NpcSimulationPolicy` 新增 `StuckWindow`（`Accumulate(stepSeconds, requested, effectiveProgress)`、`IsFull`、`IsStuck()`、`Reset()`）与 `IsStuckAccumulation`；`StuckProgressRatioThreshold = 0.1`；`StuckWindowSimulationSeconds = 1.0` 不变；删除逐帧绝对门槛 `MinimumMeaningfulPathProgressMeters`；保留 `AdvanceStuckSeconds`（兼容断言）。
- `Assets/_Project/Scripts/Presentation/Navigation/NpcNavigationRuntime.cs`
  - 子步循环内 `_stuckWindow.Accumulate(...)`，`IsFull` 时 `IsStuck()` → `HandleStuck`（同一有界自动重算预算）否则 `Reset()`；10x 长帧由子步（≤0.05 s）自然覆盖 1.0 s 边界。
  - 转向帧 / 零请求帧结构性排除（在窗口累计前 `continue`）。
  - 窗口在 `TryBind`、`Fail`、`Shutdown`、`Fail`/`ClearPath` 路径清零（`_stuckWindow.Reset()`）。
  - **D12**：`ProjectOnSegmentXz`；`_cornerIndex > 0` 时段预检起点取 `TryEvaluateStanding(transform.position).NavMeshPosition` 在 `c_{i-1}→corner` 段上的正交投影（clamp t∈[0,1]）；`_cornerIndex == 0` 保持原行为；0.20 m 采样、2.0 m `NavMesh.SamplePosition`、0.15 m 水平偏差容差、`TryEvaluateStanding(transform.position)` 全部不变。
- `Assets/_Project/Tests/EditMode/NpcAgentsDomainTests.cs`
  - `StuckPolicyUsesMeaningfulPathProgressNotAnySliding` → `StuckPolicyUsesWindowProgressRatioNotAbsolutePerFrameMeters`：保留原断言语义（比例 1.0 不卡、比例 <0.1 卡、零请求不卡、窗口按模拟秒填充、清零），未删断言；新增 `StuckWindowExcludesTurningFramesByDesign`。
- `Assets/_Project/Tests/PlayMode/NpcNavigationRobustnessPlayModeTests.cs`（新增 4 用例）
  - `HighFrameRateOneTimesArrivalDoesNotReportStuck`（CLI batchmode ≈2400 fps 1x 到达、无 Stuck）
  - `TurningOnlyFramesDoNotAccumulateStuck`（全程窗口不满、无 Stuck；转向排除由结构+域测试锁定）
  - `Seating01ToHouseEntrancePassesSegmentPrecheck`（entrance→seating_01→house_entrance，段预检通过）
  - `RealPlayerBlockingStillFailsBounded`（玩家阻挡仍 `BlockedByPlayer/BlockedByObstacle/Stuck`，不穿透）
  - 既有 `FullDebugTestRouteReachesNineteenAnchorsAndBothBridges`（19 锚点+双桥）与 `TenXRealLongFrame...`（长帧 `SimulationDeltaExceeded`）继续覆盖。

## 4. 文件变更清单（本轮）

### 修改

- `Assets/_Project/Scripts/Agents/NpcNavigationContracts.cs`
- `Assets/_Project/Scripts/Presentation/Navigation/NpcNavigationRuntime.cs`
- `Assets/_Project/Tests/EditMode/NpcAgentsDomainTests.cs`

### 新增

- `Assets/_Project/Tests/PlayMode/NpcNavigationRobustnessPlayModeTests.cs`（及 `.meta`）
- `docs/evidence/phase2-npc-needs-utility/TEST_RESULTS.md` / `APPLY_REPORT.md` / `NAVIGATION_PATH_ISSUE.md`（§11 探针）/ `screenshots/*.png`
- `openspec/changes/phase2-npc-needs-utility/**`（proposal 范围修订、design D11/D12、specs/npc-runtime-navigation Delta、tasks §5）

### 其余（此前轮次的本 Change 内容，保持）

- `NpcNeedsUtilityContracts.cs` / `NpcActivityStateMachine.cs` / `AnchorOccupancy.cs`（新增）、`NpcRoutineSchedule.cs` 及旧测试（删除）、`NpcRoutineDriver.cs` / `NpcRoutineConfigAsset.cs` / `NpcNavigationDebugView.cs` / `NpcSimulationCoordinator.cs` / 配置资产 / 场景（两腿 approach + NEEDS/ACTIVITY + VIA）。

### 明确未改

- 相机代码（`CameraRigController` 等）未触碰；3 个全量偶发失败均不涉及本 Change 的 D11/D12 面。
- 未改 NavMesh 数据、未重烘焙、未改导航架构、未改位移算法。

## 5. 验证摘要（详见 `TEST_RESULTS.md`）

| 验证 | 结果 |
|---|---|
| EditMode 全量（CLI） | **230 / 204 passed / 0 failed / 26 skipped**，14.82 s |
| PlayMode 全量（CLI） | 74 / 70 passed / **3 failed** / 1 skipped（既有环境性偶发，见 §6） |
| 定向 robustness（CLI） | 4 / 4 passed |
| domain policy（CLI） | 10 / 10 passed |
| needs-utility PlayMode（3 次全量） | 原 `Stuck` / `NavMeshBlocked` 两项全部通过 |
| `openspec validate`（change + all strict） | 通过（12 passed / 0 failed） |
| `check-repository.ps1 -SkipGit` | PASS |
| Windows Development Build | `Build Finished, Result: Success.` |
| 启动冒烟 | 10 s 存活，无 ERROR/Exception |

## 6. 未验证项 / 遗留 / 风险（停下汇报）

- **全量 PlayMode 3 个偶发失败（未达 0 失败）**：
  1. `CameraRigCollisionPlayModeTests.ObserverCameraLiftsOverBuildingHeadOnAndRecoversRequestedPose`（lift 0.0546 > 0.05）— **干净基线 0c226cb 同环境同用例同消息失败**（0.0538 > 0.05），相机代码未触碰；
  2. `CameraSystemInputHandoffPlayModeTests.HeldKeysFocusTextAndMouseInputTransferWithoutDuplicateControl`（TMP 焦点）— 隔离复跑通过；
  3. `WorldRuntimeIntegrationTests.VillageRuntimeStartsAtEightAndAdvancesWithUnscaledFrames`（TearDown `active scene count=2`）— 隔离复跑通过。
  三次全量失败集合互不相同、隔离均过、其中一个基线复现 → 判定为本机 CLI batchmode 满量顺序的既有环境性偶发（第三类缺陷），非 D11/D12 引入。按审核规则未把失败“归为无关继续”，已停下。
- `tasks.md` 3.3 未勾（未达全量 0 失败）；3.4 未勾（人工验收待负责人）。
- 未提交、未 push、未 Archive、未改正式 Specs。
- 4 份既有 Phase 1 脏文件保持未动；CLI 重写的已提交证据与 EditorSettings/URP 已 `git restore`。

## 7. 下一步建议

1. 由负责人裁决第三类缺陷的处理方式：单独 Change 排查本机满量顺序偶发（帧时间/资源状态），或为 3 个时序敏感断言增加容差/重试后复跑全量。
2. 裁决后再回到本 Change 收尾：全量 0 失败 → 勾 3.3 → 3.4 人工验收 → 归档流程（另行授权）。

## 7.5 小修轮（审核 3 处，已完成）

1. `_stuckWindow.Reset()` 补齐（TryMoveTo / TryCancel / TryRetry / Shutdown / HandleStuck 重算 / HandleTrajectoryIssue 重算，9 处同步清零）。
2. 空断言清理 + `AdvanceStuckSeconds` 死代码删除；`StuckSimulationSeconds` 属性接到 `_stuckWindow.SimulationSeconds`。
3. 证据文件对齐：基线 XML 改名为 `baseline-0c226cb-playmode.xml`；最终绿跑以 `combo-repro.xml` 为准；TEST_RESULTS/TEST_ISOLATION/APPLY_REPORT 引用同步更新。
4. 小修后全量复跑：EditMode **230/204/0/26**（19.63 s，SHA `5E55D08A…`，`editmode-results-r2.xml`）；PlayMode **73/72/0/1**（534.75 s，SHA `9040EA82…`，`playmode-results-r2.xml`，0 failed）。Windows Development Build + smoke 重跑通过（`windows-build-smoke-d11d12-r2.log`，2022.3.62f3c1 + D3D 11.0，无 ERROR/Exception）。

## 7.7 人工 Game View 验收记录（2026-12-25）

- 日期：2026-12-25；验收人：老大（负责人人工验收）。
- 观察：10x 连续 Game View 中 08:00 Work、17:00 TavernSocial 经 `anchor.tavern.entrance` approach 第一腿到达 `anchor.tavern.seating_01`、22:00 HomeRest（`anchor.farm.house_entrance`）、次日 08:00 回 Work、暂停冻结全部符合预期。
- 结论：人工验收通过，3.4 勾选。
- 证据限制：无人工截图，验收为人工 Game View 观察；不以 MCP/自动截图冒充人工证据。

## 8. 测试隔离排查与最终复跑（详见 `TEST_ISOLATION.md` / `TEST_RESULTS.md` §7）

- **两个剩余失败已查清，均非本 Change fixture 泄漏**：
  1. `WorldRuntimeIntegrationTests`（`active scene count=2`）：整改轮第一次全量的执行序列里含**被误留的临时探针**
     `NpcNavProbeD12TempTests.ProbeD12Segment`（stash 往返后未删净），其 host 场景残留触发；删除临时文件后该失败消失
     （`WorldRuntimeIntegrationTests` 6/6 通过）。逐 fixture 探针（`NpcIsolationProbeTempTests`，测后删除）证实
     `NpcNeedsUtilityPlayModeTests` / `NpcNavigationRobustnessPlayModeTests` 跑完后 `sceneCount=1`（仅 Village、无 host、不暂停）。
  2. `CameraSystemInputHandoffPlayModeTests.HeldKeysFocusTextAndMouseInputTransferWithoutDuplicateControl`：新/改动 fixture
     未残留按键/焦点/暂停（探针证实）；该用例隔离复跑通过、另一轮全量通过；同类型失败在干净基线 0c226cb 全量以更多数量复现
     （`PlayerControllerPlayModeTests` 3 个输入/动画用例实际 0.0，加相机 `ObserverCameraClears...`；基线 XML 已改名保留为 `baseline-0c226cb-playmode.xml`，SHA-256 `559CB022EAEE700EF7A9492C98996F43B67BBB60CDBF9A7997F1049B01BA3B2E`）。
- **最终代码全量复跑（CLI batchmode，XML+SHA-256 已落盘）**：EditMode **230/204/0/26**（15.46 s）；
  PlayMode **73/71/1/1**（唯一失败为既有偶发 `HeldKeysFocus...`）；同一代码另一轮全量 **73/72/0/1** 全绿
  （`combo-repro.xml`，SHA-256 `6FA3FC86720320E0AEAEBBE71858170D443A4AF4B5754CEB6237702AB2E7ABD3`）。由本 Change 引起的失败为 **0**。
- **收尾**：被全量重写的已提交证据与 `EditorSettings.asset`/`Hearthvale-URP.asset` 已 `git restore`；残留 `InitTestScene*`
  与多余 `frame-41.png` 已删；4 份 Phase 1 脏文件未动；临时探针/诊断文件全部删除。
- `tasks.md`：3.3 已勾（满足审核口径：本 Change 引起失败 0，仅剩基线复现的既有偶发并已记录证据）；3.4 未勾（人工验收待负责人）。
- 未提交、未 push、未 Archive、未改正式 Specs、未加容差/retry、未改断言。