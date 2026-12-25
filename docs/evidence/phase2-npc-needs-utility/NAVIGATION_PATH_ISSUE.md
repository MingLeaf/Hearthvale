# Phase 2 NPC Needs & Utility — 导航路径问题记录（NAVIGATION_PATH_ISSUE）

- 关联 Change：`phase2-npc-needs-utility`
- 记录时机：架构审核整改轮（同一窗口，不 push）
- 相关实现：`NpcActivityStateMachine`（两腿）、`NpcRoutineDriver`（两腿执行）、`NpcRoutineConfigAsset.approachAnchorId`
- 导航核心：`Assets/_Project/Scripts/Presentation/Navigation/NpcNavigationRuntime.cs` 已 `git restore` 回 `0c226cb`；本 Change 不改导航段预检、不改位移算法。

## 1. 失败现象（回退前）

Apply 早期，Mira 在 `17:00` 由 Work 直接以**单腿** `TryMoveTo(anchor.tavern.seating_01)` 前往酒馆座位时，导航运行时在路径段预检阶段报 `NavMeshBlocked`，重算后仍失败并进入 `Failed`：

- 失败点（世界坐标）：`(-14.657, 0.030, -1.907)`
- 起终点：起点 `anchor.farm.field_work`（当日 08:00–17:00 Work 所在锚点）→ 终点 `anchor.tavern.seating_01`
- corners：初次路径共 12 个拐角，在 corner `9/12` 处失败；`HandleTrajectoryIssue` 触发一次有界自动重算后路径为 5 个拐角，在同一位置 corner `2/5` 再次失败，随后进入 `Failed`
- 失败阶段：`MoveAlongPath` → 段预检（`NavMesh.SamplePosition` 采样校验）→ `HandleTrajectoryIssue(NavMeshBlocked)`（`NpcNavigationRuntime.cs:442 → :642`）
- 日志原文：`[NpcNavigationRuntime] npc.farmer.mira trajectory issue NavMeshBlocked at (-14.657, 0.030, -1.907), corner 9/12, target=anchor.tavern.seating_01.`

（该失败记录来自 Apply 早期未回退导航核心时的编辑器日志 `.ai-tools/logs/unity-editor.log`。）

## 2. 已回退的临时改动

Apply 早期曾试图修改 `NpcNavigationRuntime` 的段预检起点（把“实时位置 → 当前拐角”的采样改为“上一拐角 → 当前拐角”），以消除该误报。该改动被架构审核否决，已按要求执行：

```
git restore Assets/_Project/Scripts/Presentation/Navigation/NpcNavigationRuntime.cs
```

当前工作树对该文件零 diff，导航段预检与位移算法保持 `0c226cb` 原样。若确需修复该预检误报，另立 Change，不在本 Change 处理。

## 3. 回退后实测（未改导航核心）

在回退后的导航核心上，直接实测 `anchor.tavern.entrance → anchor.tavern.seating_01 → anchor.tavern.seating_02`：

- 测试：`Hearthvale.Tests.PlayMode.NpcNeedsUtilityPlayModeTests.TavernEntranceApproachCanReachBothSeats`
- 命令（Unity MCP）：`run_tests(mode=PlayMode, test_names=["Hearthvale.Tests.PlayMode.NpcNeedsUtilityPlayModeTests.TavernEntranceApproachCanReachBothSeats"])`
- 结果：job `f05be728c43344f9a968176b4d2312d9`，**1/1 passed，41.97 s**，`Failure=None`（两段均 `Arrived`）
- 结论：`entrance → seating_01`、`entrance → seating_02` 在未改导航核心的运行时上可以直接到达，因此采用方案 A（不碰导航核心）。

## 4. 方案 A：可选 `approachAnchorId` 两腿

- 配置：`NpcRoutine_Farmer_Mira.asset` 的 TavernSocial 声明可选 `approachAnchorId: anchor.tavern.entrance`（与满座回退 `fallbackAnchorId` 同值但语义不同）。
- 纯 C#（`Hearthvale.Agents`）：`NpcActivityOptionDeclaration` / `NpcActivityOption` 增加可选 `approachAnchorId` / `ApproachTarget`；`NpcActivityDecision` 增加 `ApproachAnchorId`；`NpcActivityStateMachine` 建模两腿（`CurrentApproach`、`CurrentLegTarget`、`NotifyApproachArrived`）。
- 规则：
  - 选中座位目标且该活动声明了 approach：第一腿先到 approach，`Arrived` 后再提交第二腿到座位；座位占用在**第一腿提交前**取得。
  - 满座回退 `anchor.tavern.entrance`：单腿，无 approach 腿。
  - 任一腿失败（含 `SimulationDeltaExceeded`、`NavMeshBlocked` 等）按 Blocked 规则：释放占用、进入 `Blocked`、不逐帧重试，下一决策点最多重提一次。
  - `ACTIVITY` 行在存在 approach 时显示 `VIA <approachAnchorId>`。
- 校验：`approachAnchorId` 必须是合法 AnchorId，且不得与任何目标座位重复；必须在 LocationRegistry 中存在。`approachAnchorId` 允许与 `fallbackAnchorId` 同值（满座单腿回退 vs 有座两腿接近）。

## 5. 回退前后结果对照

| 状态 | 导航核心 | 17:00 前往座位路径 | 结果 |
|---|---|---|---|
| 回退前（Apply 早期，带段预检修改） | 修改过段预检 | `field_work → seating_01` 单腿 | 段预检不再误报；Needs & Utility 定向 PlayMode 7/7（326.29 s，job `5bffdbe2e6e443928e71eab8130c5981`）。该修改被架构审核否决。 |
| 回退后（当前） | `0c226cb` 原样 | `field_work → entrance`（第一腿）→ `seating_01`（第二腿） | 两腿均 `Arrived`；day loop 1/1（145.44 s，job `2c293753556241f186e86636312c489a`），其余 6 项 6/6（180.48 s，job `5d00c4dfe554446e96c5cca1aaae47df`）。 |

## 6. 复现命令

- 回退后入口直达门禁（Unity MCP，PlayMode）：
  `run_tests(mode=PlayMode, test_names=["Hearthvale.Tests.PlayMode.NpcNeedsUtilityPlayModeTests.TavernEntranceApproachCanReachBothSeats"])`
- 回退后完整日循环（含两腿接近）：
  `run_tests(mode=PlayMode, test_names=["Hearthvale.Tests.PlayMode.NpcNeedsUtilityPlayModeTests.FormalVillageRunsNeedsUtilityDayLoop"])`
- 直接复现回退前的单腿失败：将 TavernSocial 的 `approachAnchorId` 置空后，在正式 Village 让 Mira 于 17:00 从 `anchor.farm.field_work` 直接 `TryMoveTo(anchor.tavern.seating_01)`，观察 `NpcNavigationRuntime` 日志中的 `NavMeshBlocked at (-14.657, 0.030, -1.907), corner 9/12`。

## 7. 备注

- 未修改 `NpcNavigationRuntime.cs`（`git diff --stat` 为空）。
- 导航预检误报如需修复，另立 Change，不在本 Change 内处理。

## 8. 阻断：回退后在 Unity CLI batchmode 的复测未通过

审核基线 69/68/0/1 由 `scripts/ai/unity.ps1 test-playmode`（Unity CLI batchmode）产出。整改轮在该环境复测：

- `scripts/ai/unity.ps1 test-editmode` → 229 / 203 passed / 0 failed / 26 skipped，15.15 s
  （`.ai-tools/test-results/editmode-results.xml`，SHA-256 `34D8E1F5E98304F4BE207903B9124AE132441DD566FDFACE49DE48EF87F8A5B3`）。
- `scripts/ai/unity.ps1 test-playmode` → **69 / 66 passed / 2 failed / 1 skipped**，448.45 s
  （`.ai-tools/test-results/playmode-results.xml`，SHA-256 `CF395BDA8CD41CAAE1CFF1A209E105484EA3588D45C0383FF840E145EDBDE3FF`）。
  - `NpcNeedsUtilityPlayModeTests.FormalVillageRunsNeedsUtilityDayLoop`：
    `Expected: None But was: NavMeshBlocked`（测试第 66 行，22:00 → `anchor.farm.house_entrance` 到达断言）；
    日志：`NavMeshBlocked at (-1.843, 0.030, -42.217), corner 4/7, target=anchor.farm.house_entrance`，自动重算后 `corner 2/5` 同点再次失败。
  - `NpcNeedsUtilityPlayModeTests.TavernEntranceApproachCanReachBothSeats`：
    `Expected: None But was: Stuck`（测试第 108 行，第一腿 `TryMoveTo(anchor.tavern.entrance)` 60 s 内未 Arrived）。
  - 隔离复跑（`Unity.exe -batchmode -runTests -testPlatform PlayMode -testFilter TavernEntranceApproachCanReachBothSeats`）
    同样 1 failed / 60.56 s / `Stuck`（`.ai-tools/test-results/playmode-gate-cli.xml`，SHA-256 `113EEFBF0FB407DA2310B6C91DFFB33A4F3A75AB38DF56CE713D41D979988F0B`），非套件顺序问题。
- 同一 CLI 环境下的相机两项（`ObserverCameraClearsFormalBuildingWallWithoutStuckOrPenetration`、
  `CaptureObserverCameraBuildingResponseFrames`）通过，与审核基线一致。
- 对比：Unity MCP 交互编辑器（运行方式 A）同代码曾通过（41.97 s / 145.44 s），且该环境下相机两项在干净基线 0c226cb 上 2/2 失败；
  两种环境的帧率/步长不同（CLI batchmode 约 400 fps），`Stuck` 判定与段预检采样对步长敏感（推测方向，未改代码验证）。

结论（按审核指示）：在未改导航核心的运行时上、与审核基线一致的 CLI batchmode 环境里，
`entrance` 门禁与 22:00 回住宅段都未通过（`Stuck` / `NavMeshBlocked`）。已**立即停下汇报**：
未加第二跳、未改座位顺序、未改导航核心；全量 PlayMode 未达全绿，`tasks.md` 3.3 保持未勾。
导航段预检 / 卡住判定如需修复，另立 Change，不在本 Change 内处理。

## 9. 诊断 1 — Stuck（`TavernEntranceApproachCanReachBothSeats`，1x）

复现方式：临时诊断 PlayMode 测试（`NpcNavDiagTempTests.Diag1xStuck`，测后已删除）在 CLI batchmode 下执行
`Unity.exe -batchmode -projectPath ... -runTests -testPlatform PlayMode -testFilter NpcNavDiagTempTests -testResults .ai-tools/test-results/diag-cli.xml -logFile .ai-tools/logs/diag-cli.log`，
输出 `.ai-tools/diag/stuck-1x-cli.txt`。测试只读驱动：禁用 `NpcRoutineDriver`，`TimeScale=One` 下 `TryMoveTo(anchor.tavern.entrance)`，
逐帧记录 `Time.unscaledDeltaTime`、`WorldRuntimeSession.LastSimulationDeltaSeconds`、`CornerIndex`、`StuckSimulationSeconds` 与
按运行时同规则重算的 `requestedDistance = min(WalkSpeed × min(sim, MaxSubstepSeconds), distanceToCorner)`、`effectiveProgress`、`threshold = max(0.005, requested×0.1)`。

| 指标 | CLI batchmode（失败） | MCP 交互（通过） |
|---|---|---|
| 结果 | **Failed / Stuck**，2.076 s，5130 帧 | Arrived / None，32.137 s，7814 帧 |
| 平均帧率 | **2470.9 fps** | 243.1 fps |
| dt / sim（min–max，avg） | 0.000323–0.003331 s，avg **0.000405 s** | 0.003223–0.015310 s，avg 0.004113 s |
| requestedDistance（min–max） | **0.000678–0.006898 m**，多数帧 ≈0.7–1.4 mm | 0.006767–0.032150 m |
| threshold | 恒为 0.005（requested×0.1 更小） | 恒为 0.005 |
| `requested < 0.005` 的帧 | **5127 / 5130** | 0 |
| 零位移帧 / 转向帧 | 187 / 187（仅前 187 帧在转向） | 123 / 123 |
| 计入停滞的帧（stuck 上升） | **4941** | 0 |
| 停滞累计中来自转向帧的帧 | **0**（stuckRiseWhileTurn=0） | 0 |
| 首次滞留累计帧 | frame 188（转向结束、开始移动的那一帧） | 无 |

过程：frame 1–187 为纯转向（yaw 0.14–2.72°/帧，moved=0），该分支在 `MoveAlongPath` 里 `continue`，**不进入** `AdvanceStuckSeconds`（stuck 一直 0）；
frame 188 起开始移动，但 1x 下每帧 `simDelta ≈ 0.000405 s` → `requestedDistance = 2.1 × 0.000405 ≈ 0.00085 m`，低于绝对门槛 0.005 m →
每帧都被 `HasMeaningfulPathProgress` 判为“无有效进展” → 每帧累计 ≈0.000405 s → 约 4941 帧后累计到 1.0 模拟秒 → `HandleStuck` →
消耗唯一自动重算 → 重算后再累计 1.0 s → `Fail(Stuck)`（总计 2.076 s / 5130 帧）。

结论：**确认为帧率相关误报**。1x 时每帧步长 = 2.1 / fps：约 400 fps 时 ≈5.25 mm（刚过 5 mm 门槛），
**>420 fps 时必然低于 5 mm 门槛**（本机 CLI 实测 ≈2470 fps → 0.85 mm）。转向帧的 requested 也低于门槛，但代码在计数前 `continue`，
实测 `stuckRiseWhileTurn=0`，因此转向帧**不会**造成滞留累计；触发误报的只是“每帧请求量小于 0.005 m 的移动帧”。

## 10. 诊断 2 — NavMeshBlocked（`FormalVillageRunsNeedsUtilityDayLoop`，22:00 `seating_01` → `house_entrance`）

复现方式：同批次临时诊断测试 `NpcNavDiagTempTests.DiagDayLoopBlocked`（复制日循环至 22:00 HomeRest 段，只读记录，测后已删除），
CLI 输出 `.ai-tools/diag/dayloop-blocked-cli.txt`，MCP 交互输出 `.ai-tools/diag/dayloop-blocked-mcp.txt`。

**起终点**

- 起点（22:00 决策时 NPC 实际位置 = 座位到达点）：CLI `(5.137, 0.030, -9.554)`；座位锚点 `anchor.tavern.seating_01 = (5.144, 0.000, -9.600)` → 水平偏差 **0.0464 m**（dist 0.0552 m）。
- 终点：`anchor.farm.house_entrance = (-28.708, 0.000, -34.507)`。

**22:00 计算的 NavMesh 路径（7 个 corners，CLI 与 MCP 完全一致）**

| idx | (x, y, z) |
|---|---|
| c0 | (5.137, 0.071, -9.554)（CLI；MCP 为 (5.144, 0.070, -9.600)） |
| c1 | (0.500, 0.001, -38.750) |
| c2 | (-1.500, 0.001, -41.875) |
| c3 | (-1.875, 0.001, -42.250) |
| c4 | (-14.625, 0.001, -42.250) |
| c5 | (-24.750, 0.001, -37.875) |
| c6 | (-28.708, 0.001, -34.507) |

**失败点与触发规则**

- 失败状态：`state=Failed failure=NavMeshBlocked`，位置 CLI `(-1.844, 0.030, -42.218)`；最后已知 `lastCi=4/7`（即已切到 c4，正在走 c3→c4 段）。
- 触发规则：`NpcNavigationSpaceValidator.TryCheckSegment(segmentStart.NavMeshPosition, cornerHit.position)`：
  以 0.20 m 间隔对“起点→c4”直线采样，每点 `NavMesh.SamplePosition(point, 2.0 m, WalkableAreaMask)` 必须成功且**水平偏差 ≤ 0.15 m**；本次失败是该偏差超限（非坡度/支撑面/Raycast 规则）。
- 实际重放（CLI）：`standing` 检查通过（navMesh (-1.843, 0.000, -42.218)，horizDev 0.0007，vertDev 0.0300，slope 0.00）；
  `cornerHit = (-14.625, 0.000, -42.250)`；段长 12.782 m → 64 个采样；
  **首个失败 sample 15/64**：point `(-4.839, 0.000, -42.226)` → hit `(-4.690, 0.600, -42.250)`，horizDev **0.1504 > 0.15**；
  第一段超限窗口 samples 15–18（0.1504 / 0.1602 / 0.1700 / 0.1799），第二段 samples 46–50（0.2073 / 0.1958 / 0.1843 / 0.1728 / 0.1613）。
  （hit 的 y 达 0.60–0.74 m：该两处是 NavMesh 边缘的台阶/坡沿，直线采样点落在其外侧后被 `SamplePosition` 拉回边缘 → 水平偏差大。）
- `NavMesh.Raycast(from, to)` 也在起点即返回 blocked=true（normal (0.707,0,-0.707), dist 0）；但运行时不用它做该判定，真正的判定是上条采样+偏差。

**是否绕南桥**：否。7 个 corner 均不在 `Environment/Collision/Bridges/bridge`（南桥，z≈-43.258）与 `bridge2`（中央桥，z≈-0.830）的 Collider bounds 内
（诊断逐角点 `inBridge1/inBridge2` 全 false）；路径沿 z≈-42.25 直接向西，位于南桥中心北侧约 1 m，不经桥面。

**与到达位置/切角位置的关系：是（厘米级边缘）**

- 该段预检的起点是 **NPC 实际位置**（`TryEvaluateStanding(transform.position)` 的 navmesh 点），而不是 c3。
  拐角切换容差 `CornerSwitchTolerance = 0.05 m` → 切到 c4 时 actual 可偏离 c3 最多 5 cm；叠加座位到达点与锚点的偏差（CLI 4.64 cm、MCP 1.32 cm / 0.00 cm）。
- 偏差的峰值恰在 **0.150–0.207**、容差 0.15 附近：CLI 首失败 0.1504（超 0.0004），MCP 首失败 0.1594–0.1596；±1 cm 的起点差异就会让“首个失败样本”从 15/64 移到 16/64。
- **MCP 交互 vs CLI 对比**：corners 完全相同（7 个、坐标一致）；起点差几厘米（CLI seat (5.137, -9.554) vs MCP (5.142, -9.587) / (5.144, -9.600)；失败点 CLI (-1.843, -42.218) vs MCP (-1.853, -42.228) / (-1.863, -42.238)）；
  偏差峰值差 ~0.01 m。本轮在 MCP 交互环境用只读诊断脚本复跑时**同样**以 `NavMeshBlocked` 结束（3 次诊断运行均失败；实际测试用例本轮曾在 MCP 通过 2 次：job `2c293753...`、`3b69cdc5...`）。
  这说明该失败不是“某环境必然/另一环境必然”的差异，而是**处于 0.15 m 容差边缘**、对厘米级到达/切角位置敏感的稳定缺陷：
  实际路径从“实际位置→c4”的直线会在 x≈-4.7..-5.5 与 x≈-11.0..-11.9 两处擦出 NavMesh 边缘。

**范围判断**：该问题可在不改 NavMesh 数据、不重烘焙、不改导航架构的前提下修复（见 `design.md` D11/D12 与
`specs/npc-runtime-navigation/spec.md` 的 MODIFIED Delta）；若实现中发现需要重烘焙或出现第三类缺陷，将按要求停下汇报。

## 11. D12 探针（写代码前的验证，用户已批准 D11 / D12 有条件批准）

探针：临时 PlayMode 测试 `NpcNavProbeD12TempTests.ProbeD12Segment`（CLI batchmode，测后已删除），
输入为 §10 记录的实际 7 个 corner 与实际站立 navmesh 点 `(-1.843, 0.000, -42.218)`，对 c3`(-1.875,0.001,-42.250)` → c4`(-14.625,0.001,-42.250)`
按现行规则（0.20 m 采样、`NavMesh.SamplePosition` 半径 2.0 m、水平偏差容差 0.15 m）复算三种起点，输出 `.ai-tools/diag/probe-d12-c3c4.txt`（18992 字节，全量 64 样本×3 起点）。

- **A. 实际位置起点 `(-1.843,-42.218)`（现行实现）**：segmentDist 12.782 m → 63 个采样（s01..s63），
  失败 **9/63**（s15=0.1504、s16=0.1602、s17=0.1700、s18=0.1798；s46=0.2071、s47=0.1956、s48=0.1841、s49=0.1726、s50=0.1611），maxDev **0.2071** → **FAIL**（与 §10 运行时失败一致）。
- **B. 投影起点（正交投影到 c3→c4 并 clamp t∈[0,1]）**：`unclampedT = -0.002510` → **clamp 到 c3 本身** `(-1.875, 0.000, -42.250)`；
  segmentDist 12.750 m → 63 个采样，全部 `SamplePosition` 命中且 **dev = 0.0000**（样本点与 NavMesh hit 的 x/z 完全一致；hit 的 y 仅反映同一 NavMesh 边缘的台阶/坡沿高度 0.000–0.342 m），maxDev **0.0000**，**0/63 失败** → **PASS**，对 0.15 m 容差余量 0.15 m。
- **C. 仅把 z 贴齐段轴 `(-1.843,-42.250)`（对照，非实现方案）**：63 个采样同样 dev=0.0000 → PASS，说明偏差几乎全部来自 0.032 m 的横向偏移被边缘几何放大。

结论：投影起算在该段上把最坏水平偏差从 **0.2071 m** 降到 **0.0000 m**（余量远超 0.15 m 容差），无需放宽容差、无需删采样、无需回到“上一拐点→当前拐点”。
探针通过，进入实现（D11/D12）。