# Proposal

## Why

米拉当前的 08:00–17:00 工作、17:00 回家作息完全由固定时段决定，无法表达疲劳与社交变化，也不会让玩家看到“需求变化 → 可用活动评分 → 改变日常行为”的最小自主循环。本 Change 在现有权威时间、地点 Registry、室外导航与调试 UI 之上补齐确定性 Needs + Utility 基线，为后续 LLM、Behavior Tree 与更多 NPC 提供可验证但不越权的本地行为层。

## What Changes

- 在 `Hearthvale.Agents` 增加纯 C# 需求与 Utility 决策层：`fatigue` 与 `social` 取值 0..100，按权威模拟时间和当前活动变化；工作提高疲劳并降低社交，酒馆恢复社交，HomeRest 在夜间部分恢复疲劳，LeaveRest 在工作时段高疲劳时提供更快的白天恢复。变化只由单调权威时间与当前活动决定，暂停冻结，同模拟时长在不同帧切分下结果一致；同一权威时刻的整点、阈值或活动结束触发先去重，只执行一次需求积分与一次决策，不建立第二时钟。
- 增加四个带可用时段的活动：`Work`（08:00–17:00，`anchor.farm.field_work`）、`TavernSocial`（17:00–22:00，按固定顺序选择空闲酒馆座位，两座都占用时回退到 `anchor.tavern.entrance`）、`HomeRest`（17:00–次日 08:00，`anchor.farm.house_entrance`）与 `LeaveRest`（工作时段高疲劳时开放，受最多 4 小时上午预算约束，恢复至返回阈值后当天回到 Work）。默认配置不是只在注入高初值时才会请假：多日稳态循环会自然出现偶尔 LeaveRest，同时多数工作时段仍保持 Work。Utility 只在整点边界、活动自然结束或中断点评估，并使用固定候选顺序处理平分；完全满足、已休息的状态在 17:00 优先 HomeRest 而非无意义去酒馆。
- 增加纯 C#、仅内存的 `AnchorOccupancy`（`AnchorId -> NpcId`）：活动提交时原子占用，到达后保持持有；离开、取消、导航失败、上下文不可用、活动切换、组件禁用或场景重载时释放。酒馆选座按配置顺序过滤已占用锚点，两座均满时选择入口；不实现队列、预约、等待或容量扩张。
- 增加轻量活动状态机（`GoTo / Doing / Blocked / Interrupted / Completed` 等），到达后才执行活动，需求变化与状态机保持纯 C#；被更优活动打断时改道并释放旧占用。Doing 稳定时不因整点同胜者重复提交；Blocked 后的下一个决策点即使胜出活动/目标不变，也允许重新评估并最多提交一次。路径、阻挡、卡住、上下文未就绪和 10x 超限继续沿用现有导航失败语义；外部调试命令通过导航 `Revision` 或目标锚点不一致检测，不每帧抢回，下一决策点再恢复。
- 原位升级现有 `NpcRoutineDriver`、现有配置 ScriptableObject 与 `Assets/_Project/Configs/Npcs/` 下的米拉配置；唯一驱动仍位于 `Village/Npcs/FarmerMira`，`RuntimeScenePolicy` 不增加第二驱动者或新自定义路径。启动时校验速率、阈值、活动时段、锚点列表和 Registry 锚点存在性，非法配置可见失败，不静默回退。
- 将 NPC Navigation 调试区的只读 `ROUTINE` 行演进为 `NEEDS` 与 `ACTIVITY` 两行：显示疲劳/社交数值，以及当前活动、阶段、目标锚点、最近一次切换原因和失败原因；沿用有界刷新，稳定帧不格式化、不分配字符串。
- 补齐纯 C# EditMode 测试与正式 Village PlayMode 测试，并给出人工 Game View 验收脚本；默认配置下必须验证单日 17:00 酒馆、22:00 回家、次日 08:00 回工作，以及默认 7 天循环自然出现 LeaveRest、当天返工、多数工作时段仍在工作；另用受控高初值与合成占用覆盖极值和满座回退。

明确不做：饥饿、财富、需求/占用持久化、LLM、Behavior Tree 库、对话、委托、经济、认知/记忆、存档、其余四名 NPC、新动画、新场景模型、NavMesh 重烘焙、场景重排、建筑/碰撞修改、座位排队/预约/容量、通用多 NPC 调度器，以及 `WorldClock`、`WorldRuntimeSession`、`PlayerController`、Camera 或导航位移核心契约修改。

## 范围修订：导航鲁棒性修复（2 项，有界）

架构复审结论：方案 A（可选 `approachAnchorId` 两腿）与导航核心回退复核通过；相机两项接受为 MCP 交互环境问题（CLI 下通过）。
但整改轮在与审核基线相同的 Unity CLI batchmode 下复跑全量 PlayMode（69 / 66 passed / 2 failed / 1 skipped），
暴露 2 个既有导航核心缺陷（此前被新路线暴露，诊断见 `docs/evidence/phase2-npc-needs-utility/NAVIGATION_PATH_ISSUE.md` §9/§10）：

1. **Stuck（`TavernEntranceApproachCanReachBothSeats`，1x）**：CLI batchmode ≈2470 fps 时 1x 每帧 simulation step ≈0.000405 s，
   `requestedDistance ≈ 0.85 mm`，低于 `HasMeaningfulPathProgress` 的绝对门槛 `max(0.005, requested×0.1) = 5 mm`，
   每帧被判“无有效进展”，累计 1.0 模拟秒后误报 `Stuck`（重算后复现 → Failed）。MCP 交互 ≈243 fps 时不触发。
   约 400 fps 时 ≈5.25 mm 贴门槛，>420 fps 必然低于门槛；转向帧在计数前 `continue`，实测不贡献滞留。
2. **NavMeshBlocked（`FormalVillageRunsNeedsUtilityDayLoop`，22:00 `seating_01` → `house_entrance`）**：
   7 拐角路径的 c3`(-1.875,0.001,-42.250)`→c4`(-14.625,0.001,-42.250)` 段，`TryCheckSegment` 以“NPC 实际位置（切角容差 ≤5 cm 的偏移）
   → c4”作 0.20 m 直线采样，在 x≈-4.7..-5.5 与 x≈-11.0..-11.9 两处水平偏差峰值 0.150–0.207 m 超过 0.15 m 容差 → `NavMeshBlocked`
   （首个失败样本 15/64；与座位到达位置/切角位置仅厘米级相关，属边缘性缺陷；路径不经过南桥/中央桥）。

有界修订决定（仅这 2 处；不重烘焙 NavMesh、不改导航架构、不改位移算法）：

- **Stuck**：改帧率无关的累计比例判定——在 `StuckWindowSimulationSeconds`（1.0 模拟秒）窗口内累计 `effectiveProgress / requestedDistance`，
  比值低于 0.1 才判停滞；转向帧与零请求帧不计入窗口；`HandleStuck` 复用同一有界自动重算预算。详见 `design.md` D11。
- **段预检**：保留安全校验，不删除“实际位置→拐角”的检查，不采用上一版“上一拐点→当前拐点”方案；改为**从 NPC 实际位置在路径段上的投影起算**
  （见 `design.md` D12 的选型与取舍），逐 0.20 m 采样与 0.15 m 水平偏差容差、`TryEvaluateStanding` 对实际位置的检查保持不变。
- 同步 `npc-runtime-navigation` 正式契约的 MODIFIED Delta（新增 `specs/npc-runtime-navigation/spec.md`）与 `tasks.md` 定向回归任务
  （高帧率 1x、转向帧、两桥、19 锚点、玩家阻挡、长帧、`seating_01 → house_entrance`）。
- 范围限制：只修这两处；若诊断/实现显示需要重烘焙 NavMesh、改导航架构或出现第三类缺陷，立即停下汇报。
## Capabilities

### New Capabilities

- `npc-needs-utility`: 定义 NPC 疲劳/社交需求演化、可用活动与 Utility 评分、默认与受控请假边界、同时刻触发去重、确定性活动状态机、内存锚点占用及对应失败语义。

### Modified Capabilities

- `npc-runtime-navigation`: 更新 “Runtime navigation preserves standing validity and follows path corners safely” 正式契约：段预检起点改为 NPC 实际位置在路径段上的投影（保留逐 0.20 m 采样与 0.15 m 水平偏差容差），停滞判定改为帧率无关的窗口累计比例（见 design D11/D12 与 NAVIGATION_PATH_ISSUE.md §9/§10）。
- `npc-daily-routine`: 将“固定时段直接决定意图”的作息要求替换为“时段可用性 + 需求评分选择 + 固定 tie-break”的确定性日常活动，并纳入默认多日偶发请假、Blocked 重提规则、同时刻去重与外部调试覆盖恢复，同时保留权威时间、配置校验、回调隔离和生命周期要求。
- `runtime-debug-ui`: 将只读 `ROUTINE` 行替换为只读 `NEEDS` 与 `ACTIVITY` 行，并更新可用性、失败与稳定帧不抖动的可观察契约。

## Impact

- 代码：`Hearthvale.Agents` 新增纯 C# 需求、Utility、活动状态机与占用类型，并删除旧固定日程公开类型；`Hearthvale.Presentation` 演进 `NpcRoutineDriver`、配置资产适配、`NpcNavigationDebugView` 与 `NpcSimulationCoordinator` 的共享内存占用生命周期。`Hearthvale.Agents` 继续保持 `noEngineReferences`。不修改 `Hearthvale.Core`、World 时间实现、Player、Camera 或 `NpcNavigationRuntime` 位移算法。
- 资源与场景：原位扩展 `NpcRoutineConfigAsset` 与米拉配置资产，调整现有 `NpcSimulationCoordinator` 的共享运行所有权并在现有调试面板中提供两行文本；保留脚本、资产、场景引用和 `.meta` GUID，不新增自定义运行时路径，不修改 NavMesh、碰撞、建筑或第三方资源。Unity 场景/配置的实际修改仅在人工批准并进入 Apply 后由 Editor 工具或受控资产编辑完成。
- 测试与验收：新增/更新 EditMode 纯领域多日循环、同刻去重、Blocked 重提与资产/策略测试，PlayMode 正式 Village 全日运行/高疲劳请假/满座回退测试，以及人工 Game View 观察口径；具体自动化计数只在 Apply 实际执行后报告。
- 依赖与持久化：不新增第三方依赖，不改存档格式，不持久化需求或占用。回滚可恢复现有固定日程配置/驱动实现、旧 `NpcRoutineSchedule` 公开类型与旧测试文件，并恢复调试面板文本；Apply 报告必须列出被删除的脚本/测试文件清单。时间、导航、玩家、相机和存档边界不受破坏。
