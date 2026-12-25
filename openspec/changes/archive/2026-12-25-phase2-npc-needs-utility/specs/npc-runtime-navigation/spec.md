# Spec Delta

## MODIFIED Requirements

### Requirement: Runtime navigation preserves standing validity and follows path corners safely

室外导航 MUST 逐角点跟随：单子步位移不得越过当前目标角点，角点切换使用明确容差。每个候选/实际位置 MUST 经有限 `SamplePosition`、水平偏差、高度偏差、真实承载面与 `NavMesh.Raycast`/等效检查；`CharacterController.Move` 后 MUST 复核真实位移与位置合法性，异常停止并最多一次有界重算或明确失败，不得吸附、直接写位置、传送或无限重试。段预检 MUST 从 NPC 实际位置在当前路径段上的投影起算并逐 0.20 m 采样至下一角点（水平偏差容差 0.15 m）；停滞判定 MUST 帧率无关：在 1.0 模拟秒窗口内累计 `effectiveProgress / requestedDistance`，比值低于 0.1 才判停滞，转向帧与零请求帧不计入窗口。诊断与复现见 `docs/evidence/phase2-npc-needs-utility/NAVIGATION_PATH_ISSUE.md` §9/§10。

#### Scenario: Corner following does not skip or overshoot a corner

- **WHEN** NPC 沿带多个角点的完整路径移动，某子步剩余时间足以超过当前角点
- **THEN** 该子步距离被限制为不超过当前角点剩余距离；进入明确容差并通过局部合法性检查后才切换到下一角点，不直接朝最终目标切角

#### Scenario: Standing sample distinguishes horizontal, height and support

- **WHEN** 对当前、候选或 Move 后位置执行有限采样检查
- **THEN** 系统分别验证水平偏差、高度偏差和实际承载面（Ground/Paths/Bridges 等允许表面），不仅凭 `SamplePosition` 返回 true 就接受；屋顶、建筑内、水/悬崖或承载面不匹配均视为非法

#### Scenario: Path deviation or blocked ray stops safely

- **WHEN** `NavMesh.Raycast` 检测到切边/非 Walkable，或 CharacterController.Move 后位置偏离合法 NavMesh/承载面
- **THEN** 立即停止当前子步和导航，不吸附/传送/直接写 Transform；若当前位置仍合法则使用同一命令唯一自动重算预算，否则进入带明确原因的 Failed（如 OffNavMesh、PathDeviation、InvalidStandingSurface、NavMeshBlocked）

#### Scenario: Segment precheck starts from the actual position projected onto the current path segment

- **GIVEN** 已切换到拐角 c_i（`_cornerIndex > 0`），NPC 实际位置距上一拐角 c_{i-1} 在 `CornerSwitchTolerance = 0.05 m` 内
- **WHEN** `TryCheckSegment` 对 c_{i-1}→c_i 段执行预检
- **THEN** 采样从 `TryEvaluateStanding(transform.position).NavMeshPosition` 在 c_{i-1}→c_i 段上的投影起算（clamp 在段内），仍按 0.20 m 间隔采样至 c_i，并在 `NavMesh.SamplePosition` 失败或水平偏差 > 0.15 m 时返回 `NavMeshBlocked`；实际位置本身仍必须通过 `TryEvaluateStanding`

#### Scenario: Actual path progress determines stuck

- **WHEN** NPC 持续发生碰撞滑动或其他水平位移，但沿当前路径的进展不足
- **THEN** 在 1.0 模拟秒窗口内累计 `effectiveProgress / requestedDistance`，仅当比值低于 0.1 时才按 Stuck 处理（最多一次自动重算，预算耗尽后明确 Failed）；正常前进（含高帧率下的细小步长）不误报

#### Scenario: High frame rate at 1x does not falsely report Stuck

- **GIVEN** CLI batchmode 约 2400 fps、1x 下每帧模拟步长约 0.4 ms、`requestedDistance` 约 0.85 mm（远低于旧 5 mm 绝对门槛）
- **WHEN** NPC 正常沿路径行走（如前往 `anchor.tavern.entrance`）
- **THEN** 窗口累计比值约 1.0 ≥ 0.1，不累计停滞，最终 Arrived 且 `Failure=None`，不出现 Stuck

#### Scenario: Turning frames and zero-request frames do not accumulate stuck

- **WHEN** 某帧只转向（`NpcHeading.IsWithinTolerance` 未满足、未发起位移）或 `requestedDistance <= 0`
- **THEN** 该帧不计入停滞窗口，纯转向/零请求不会导致 Stuck

#### Scenario: seating_01 to house_entrance passes the segment precheck

- **GIVEN** 米拉已到达 `anchor.tavern.seating_01`（到达点距锚点数厘米内），22:00 选择 HomeRest 并前往 `anchor.farm.house_entrance`
- **WHEN** 沿 7 拐角路径（c3(-1.875,0.001,-42.250) → c4(-14.625,0.001,-42.250) 等）行走并执行段预检
- **THEN** 段预检通过，不出现 `NavMeshBlocked`，最终 Arrived 且 `Failure=None`

#### Scenario: Existing navigation safety contracts remain unchanged

- **WHEN** 运行既有的 19 锚点路线、两桥（`bridge` 南桥与 `bridge2` 中央桥）、玩家阻挡与 10x 长帧测试
- **THEN** 行为与既有验收一致：19 锚点全部到达且两桥均被真实跨越，玩家/障碍仍造成 `Blocked`/`BlockedByPlayer` 并在预算内有界恢复或失败，长帧仍以 `SimulationDeltaExceeded` 安全失败且不自动重试