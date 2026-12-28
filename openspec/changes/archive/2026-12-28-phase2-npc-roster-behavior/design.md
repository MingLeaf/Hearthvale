# Design

## Context

本设计基于 `main @ 438b6d2`、已归档的 `phase2-npc-needs-utility` 与 `phase2-village-npc-roster`（含 D11 观察对焦）以及正式 Specs。当前能力：纯 C# Needs/Utility（`Hearthvale.Agents`，`noEngineReferences`）已支持多 NPC 复用（`NpcActivityStateMachine` 按 `NpcId` 构造、`AnchorOccupancy` 是普通字典，不绑定单一 NPC）；`NpcSimulationCoordinator` 已持共享占用表；`NpcRoutineDriver` 已是通用驱动（`routineConfig` 为 `NpcRoutineConfigAsset` 引用，`NpcRuntimeAgent` 携带 `CharacterController/Motor/AnimationDriver/NavigationRuntime`）；四名新 NPC 目前为 `NpcStaticResident` 轻量静态对象，无 CC/Motor/NavRuntime/Routine。

## Goals / Non-Goals

**Goals:**

- 把 4 名静态居民升级为与米拉同等能力的完整 agent，复用既有 Needs/Utility/状态机/`AnchorOccupancy`/导航，不新增行为类型。
- 为每人提供独立 `NpcRoutineConfigAsset`（职业化的锚点/时段/速率/Utility），5 人家锚点互不重复。
- 欧文上班时段（16:00–02:30）不被 TavernSocial 抢走；共享 `AnchorOccupancy` 在两个座位上形成先到先得争抢，`tavern.entrance` 作为共享大厅不独占，所有客人可在座位满后留在 TavernSocial。
- 面板 5 人统一显示真实数据，保留头像/中文/对话占位/空历史/观察对焦。
- 21 锚点调试路线在 4 名新 NPC 带碰撞后仍完整可达，不削弱断言。

**Non-Goals:**

- LLM/对话行为、好感度、存档、经济/委托、新活动类型、新锚点（除非证明必须且先报告）、NavMesh 重烘焙、玩家 HUD 重做、静态居民碰撞单独设计。
- 新增队列/容量/等待状态、任何多 NPC 调度框架、行为树库、持久化。
- 修改 `WorldClock`、`WorldRuntimeSession`、`PlayerController`、Camera、NavMesh 或锚点。导航运行时仅增加已批准的共享到达圈与每命令有界的 NPC 物理绕行；Player/静态障碍阻挡和既有失败语义不变。

## Decisions

### D1. 活动启用开关（欧文上班冲突解法）

纯 C# `NpcActivityOptionDeclaration` 增加可选布尔参数 `isEnabled = true`，`NpcActivityOption` 对应暴露 `IsEnabled`。`NpcRoutineConfigAsset.ActivityOption` 同步增加 `[SerializeField] bool enabled = true` 并透传；状态机在 `TrySelectActivity` 候选过滤阶段跳过 `IsEnabled == false` 的活动（与 `IsWindowActive` / `IsActivityAvailable` 并列、先于评分与占用解析）。

- 欧文（酒馆老板）在其 `NpcRoutine_TavernKeeper_Owen.asset` 中把 `TavernSocial.enabled = false`。Work 为 `16:00–02:30`（`anchor.tavern.keeper_post`），HomeRest 为 `02:30–16:00`（`anchor.tavern.keeper_door`），两者首尾相接且不重叠；时段支持分钟精度，故 02:30 精确结束工作并进入 HomeRest，不需要新活动类型。
- 其余 4 人保持 `enabled = true`（米拉既有行为回归由现有配置保证）。禁用开关仅做可用性过滤，不改变 Utility 公式、tie-break、决策点、Blocked 重提与上下文补发语义。
- 配置校验失败路径：`enabled=false` 的活动仍参与“每小时至少一个基础活动”覆盖校验？不——校验必须只统计 `enabled` 的基础活动；因此该开关参与 `ValidateActivitySemantics`：24 个小时点（0–23）每个小时都至少有一个 `enabled` 的基础（Work/TavernSocial/HomeRest）候选，且 LeaveRest 所属 Work 必须 `enabled`。违反时报具体错误并阻止构造定义。
- 分钟字段为 `startMinute`/`endMinute`（0–59），与整点组成 start-inclusive/end-exclusive 窗口。24 小时覆盖按每个整点 `00:00..23:00` 的实际配置窗口判定；`LeaveRest ⊆ Work` 按分钟级连续区间判定。
- 备选方案（按权重抬 Work 分）被否：Work base 60 与 Tavern base 20+socialDeficitWeight 100 在“fatigue 高/social 低”时会反超，无法在不破坏米拉“17:00 Tavern 120 > HomeRest 37.3”既有确定性结果的前提下全局保证；按 NPC 禁用是最小改动、语义明确且不引入新活动/新枚举值的方式。

### D2. 5 名 NPC 配置表（每份 `NpcRoutineConfigAsset`）

所有配置继承米拉既有结构：`initialFatigue=10`、`initialSocial=60`、`leaveEnterFatigueThreshold=80`、`leaveReturnFatigueThreshold=40`、`maxLeaveAbsenceHours=4`。Work/TavernSocial/HomeRest/LeaveRest 的 `fatigueRatePerHour` / `socialRatePerHour` 与 Utility `base / fatigueWeight / socialDeficitWeight` 沿用米拉默认（与正式 Spec 一致），仅按时段/锚点/启用开关做职业微调。Tie-break 顺序保持固定枚举序 `Work(0)→TavernSocial(1)→HomeRest(2)→LeaveRest(3)`，与配置列表顺序无关。

| NPC | Activity | Enabled | 时段（含始/不含终） | 目标锚点 | fallback | approach | fatigue/h | social/h | base | fatW | socDefW |
|---|---|---|---|---|---|---|---|---|---|---|---|
| 布兰 `npc.blacksmith.bran` | Work | true | 08:00–17:00 | `anchor.smithy.anvil_work` | — | — | +8 | -7 | 60 | -20 | -10 |
| 布兰 | TavernSocial | true | 17:00–22:00 | `seating_01`,`seating_02` | `anchor.tavern.entrance` | `anchor.tavern.entrance` | 0 | +20 | 20 | 0 | 100 |
| 布兰 | HomeRest | true | 17:00–08:00 | `anchor.residence.east_a.entrance` | — | — | -3.5 | 0 | 25 | 15 | 0 |
| 布兰 | LeaveRest | true | 08:00–17:00 | `anchor.residence.east_a.entrance` | — | — | -20 | 0 | 25 | 100 | 0 |
| 塞拉 `npc.merchant.sela` | Work | true | 08:00–17:00 | `anchor.market.stall_02` | — | — | +8 | -7 | 60 | -20 | -10 |
| 塞拉 | TavernSocial | true | 17:00–22:00 | `seating_01`,`seating_02` | `anchor.tavern.entrance` | `anchor.tavern.entrance` | 0 | +20 | 20 | 0 | 100 |
| 塞拉 | HomeRest | true | 17:00–08:00 | `anchor.residence.east_b.entrance` | — | — | -3.5 | 0 | 25 | 15 | 0 |
| 塞拉 | LeaveRest | true | 08:00–17:00 | `anchor.residence.east_b.entrance` | — | — | -20 | 0 | 25 | 100 | 0 |
| 欧文 `npc.tavernkeeper.owen` | Work | true | 16:00–02:30 | `anchor.tavern.keeper_post` | — | — | +8 | -7 | 60 | -20 | -10 |
| 欧文 | TavernSocial | **false** | 17:00–22:00 | （保留米拉座位配置但整条禁用，防止时段被抢） | `anchor.tavern.entrance` | `anchor.tavern.entrance` | 0 | +20 | 20 | 0 | 100 |
| 欧文 | HomeRest | true | 02:30–16:00 | `anchor.tavern.keeper_door` | — | — | -3.5 | 0 | 25 | 15 | 0 |
| 欧文 | LeaveRest | true | 16:00–02:30（Work 时段内） | `anchor.tavern.keeper_door` | — | — | -20 | 0 | 25 | 100 | 0 |
| 托马斯 `npc.woodcutter.tomas` | Work | true | 08:00–17:00 | `anchor.woodland.edge_work` | — | — | +8 | -7 | 60 | -20 | -10 |
| 托马斯 | TavernSocial | true | 17:00–22:00 | `seating_01`,`seating_02` | `anchor.tavern.entrance` | `anchor.tavern.entrance` | 0 | +20 | 20 | 0 | 100 |
| 托马斯 | HomeRest | true | 17:00–08:00 | `anchor.residence.east_c.entrance` | — | — | -3.5 | 0 | 25 | 15 | 0 |
| 托马斯 | LeaveRest | true | 08:00–17:00 | `anchor.residence.east_c.entrance` | — | — | -20 | 0 | 25 | 100 | 0 |
| 米拉（不变） | Work/TavernSocial/HomeRest/LeaveRest | true | 按现有配置 | 按现有配置 | 按现有配置 | 按现有配置 | 按现有配置 | 按现有配置 | 按现有配置 | 按现有配置 | 按现有配置 |

职业微调说明：速率/Utility 完全沿用米拉默认，避免引入新调参面；仅按时段与家锚点/工作锚点/禁用开关做必要区分。5 个家锚点互不重复：`anchor.farm.house_entrance`（米拉）、`anchor.residence.east_a.entrance`（布兰）、`anchor.residence.east_b.entrance`（塞拉）、`anchor.tavern.keeper_door`（欧文）、`anchor.residence.east_c.entrance`（托马斯）。欧文的 HomeRest 时段 02:30–16:00 与 Work 时段 16:00–次日 02:30 首尾相接，正常循环在 02:30 精确休息、16:00 回到岗位。

### D3. 5 人争抢的预期行为（先到先得 + 共享大厅，不新增队列）

`AnchorOccupancy` 继续作为独占占用表：Work/HomeRest/LeaveRest 及 TavernSocial 的两个座位各只有一个 owner；`tavern.entrance` 不登记独占 owner，允许多名客人共享。取得与释放语义如下：

1. 17:00 四名客人（米拉/布兰/塞拉/托马斯）均按 Utility 选择 TavernSocial；出发时所有座位尚未被真正占用，因此 A、B、C、D 可以同时把 `seating_01` 设为终点；此时没有任何预占。
2. 两个座位在实际抵达时才 `TryAcquire` 抢占，先到者成功。若 A 先到达 `seating_01`，A 成为唯一 owner；B/C/D 在下一帧实时评估发现 `seating_01` 已占，立即改为 `seating_02`。若 B 先到达 `seating_02`，C/D 立即改为 `anchor.tavern.entrance`；若 `seating_02` 被占则直接改入口，不等整点。
3. `anchor.tavern.entrance` 是酒馆大厅/入口区域，可同时容纳剩余客人；两人都保持 TavernSocial 并在终点圈内到达，不互相争抢 owner，不转投 HomeRest、不排队。
4. 座位释放（离开、取消、失败、切换、上下文关闭、组件禁用或场景卸载）后，已在大厅等待的 TavernSocial 客人在下一帧重新按 `seating_01 → seating_02 → entrance` 选择；不新增预约、队列或等待状态。
5. 路线失败或到达失败时，TavernSocial 在当前活动内立即尝试下一个目标（`seating_01 → seating_02 → entrance`）；入口也失败则重新评分其他可用活动。非 TavernSocial 活动保持既有 Blocked/下一决策点重试契约。
6. 到达圈与争抢结果依赖真实抵达和主线程占用状态，不依赖订阅顺序；测试只断言不变量：两个座位 owner 唯一且不同、恰好 2 人占座、剩余客人共享入口且全部为 TavernSocial/Doing、入口无独占 owner、无重复/无队列。

### D10. 导航运行时支持（共享终点圈与有界 NPC 绕行）

- **共享终点圈**：`anchor.tavern.entrance` 作为共享目标时，首个 NPC 到达锚点；后续 NPC 被其他 NPC 的 CharacterController 阻挡时，若距离目标 NavMesh 点不超过 `NpcSimulationPolicy.SharedArrivalRadiusMeters = 2.50 m`，则视为到达同一大厅到达圈，不越过静态障碍、不忽略碰撞。该规则仅对带 `AllowsSharedArrival` 的 Routine 命令生效，调试/21 锚点路线不变。
- **有界 NPC 绕行**：正式 Routine 命令（`NpcRoutineDriver`）遇到其他已启用 `NpcRuntimeAgent` 的 CharacterController 位于当前路径段前方时，在发生碰撞前按 `blockerCenter ± dir*clearance ± side*clearance` 计算左右绕行候选。每个候选点必须同时通过 `TryEvaluateStanding`（NavMesh 采样、水平/高度偏差、承载面、坡度）以及三段 `TryCheckSegment`。左右都非法时不绕行，继续原有碰撞/有界重算/失败流程。
- 边界：每个命令最多绕行 3 次（用于同时绕过静止 NPC 与座位旁 NPC 等真实障碍）；同一个 blocker 不在同一命令内连续重复绕行；每次绕行后重置 stuck window。Player、建筑、水域、静态障碍仍按既有 `BlockedByPlayer`/`BlockedByObstacle` 处理，不关闭 Collider、不写 Transform、不传送、不重烘焙 NavMesh、不改变锚点。调试/手动 `TryMoveTo` 不启用 NPC 绕行。
- 风险与实测：`keeper_post` 位于北侧来向通往 `tavern.entrance` 的路径上，欧文上班时会被塞拉/托马斯真实碰撞；单次绕行后仍可能在 `seating_02` 附近遇到已就座客人，因此上限为 3 次而不是 1 次。若周围没有合法 NavMesh 绕行空间，仍以可见 `BlockedByObstacle` 失败，不允许无限重试。

### D4. `NpcStaticResident` 处理与场景/策略/面板变化

- 4 个静态居民 Prefab 升级为完整 agent Prefab（新增 `CharacterController`、`NpcRuntimeAgent`、`NpcMotor`、`NpcAnimationDriver`、`NpcNavigationRuntime`、`NpcRoutineDriver`，并绑定对应 `NpcRoutineConfigAsset` 与 `NpcDefinitionAsset`）；`NpcStaticResident.cs` 与 `.meta` 及所有残留引用删除，`RuntimeScenePolicy` 移除其批准路径，Validator 保留“场景无 NpcStaticResident”负向断言。
- 正式 Village `Village/Npcs` 下 5 个对象顺序与名字不变：`FarmerMira`（index 0）+ `BlacksmithBran`/`MerchantSela`/`TavernKeeperOwen`/`WoodcutterTomas`（index 1–4）。每个新 agent 对象组件替换而非删除重建，保留原有 Transform 位置/朝向与 `NpcDefinitionAsset` 引用。
- `RuntimeScenePolicy`：`NpcRuntimeAgent/NpcMotor/NpcAnimationDriver/NpcNavigationRuntime/NpcRoutineDriver` 的精确路径集合扩展为上述 5 条；`NpcStaticResident` 从批准集合移除；其余路径不变。
- `NpcRosterView`：`staticResidents` 字段删除，5 个统一 entry 读取 `NpcSimulationCoordinator.Agents[i]` 的真实 `NpcRoutineDriver`（`CurrentNeeds`/`CurrentActivity`/`CurrentPhase`/`CurrentTarget`/`ActivityError`）；`RefreshStaticDetail` 与 STATIC 文案分支删除；`TryGetIdentity`/`TryGetWorldPosition` 统一走 agent 路径。头像、中文条目、对话按钮禁用占位、空历史“暂无对话记录”、观察模式一次性对焦行为保持不变。
- `NpcDefinitionAsset.InitialFatigue/InitialSocial` 继续保留（静态居民时代的初始值字段），但面板改用真实 driver 值；`NpcRosterContractTests` 等场景契约测试同步更新为 5 个完整 agent、0 个静态居民。
- 旧调试面板保持 CanvasGroup 隐藏（alpha=0/interactable=false/blocksRaycasts=false）不变。

### D5. Validator / Policy / 测试影响清单（含 21 锚点路线处理）

| 文件 / 位置 | 现状 | 变更 |
|---|---|---|
| `VillageNpcInstaller` | 只安装米拉 agent + 4 静态居民 | 4 个静态居民升级安装为完整 agent（新增组件与 routine config 引用）；`AnchorSpecs` 保持 21 不变 |
| `VillageNavigationValidator` | `anchors=21` | 保持 21；错误/警告语义不变 |
| `VillageArtVillageValidator` | `NpcRuntimeAgent` 唯一（Mira）+ 4 静态居民 | 改为 5 个 `NpcRuntimeAgent` 精确路径、0 个 `NpcStaticResident`；其余校验（无第 6 NPC、无未批准组件）保持 |
| `RuntimeScenePolicy` | 米拉唯一 agent + 4 静态居民 | 5 条 agent 精确路径；`NpcStaticResident` 移除；负向测试覆盖错路径/第 6 NPC/未批准类型 |
| `NpcNavigationDebugView.TestRouteAnchorIds` | 21 项 | 不变（仍覆盖全部锚点） |
| `NpcNavigationPlayModeTests.FullDebugTestRouteReachesTwentyOneAnchorsAndBothBridges` | 禁用米拉 driver 后跑 21 锚点 | 禁用米拉与 4 名新 NPC 的 routine driver，并禁用 4 名新 NPC 的 `CharacterController`；21 锚点断言与双桥真实跨越断言不变 |
| `NpcRosterContractTests` | 4 静态居民 + 1 agent | 5 agent + 0 静态居民；panel `StaticResidentCount` 断言删除 |
| `NpcRosterPlayModeTests` | 4 条 STATIC 详情断言 | 5 条真实 NEEDS/ACTIVITY 断言；观察对焦用例保持 |
| `NpcNeedsUtilityPlayModeTests` | 米拉日循环 / 满座回退 / 请假 / 长帧 | 增加布兰完整日循环（08:00 Work → 17:00 满座仍去共享入口 → 22:00 HomeRest → 次日 08:00 Work）、欧文 16:00–02:30 班次、米拉回归、5 人真实酒馆争抢与共享入口不变量 |
| `NpcNeedsUtilityDomainTests` | 单 NPC 纯域 | 增加 5 人配置合法性、欧文禁用 TavernSocial 时段覆盖校验、5 人争抢纯域确定性结果 |
| `NpcAssetContractTests` | 仅米拉 routine asset | 增加 4 份新 routine asset 合法性与锚点存在性断言；米拉配置不变断言保留 |
| `RuntimeScenePolicyTests` | 单 agent / 4 静态居民 | 5 agent 正向 + `NpcStaticResident` 错路径/第 6 NPC/未批准类型负向 |

21 锚点调试路线的具体处理（不削弱断言）：路线测试启动后禁用 5 份 `NpcRoutineDriver`（米拉 + 4 名新 NPC）避免日常决策插手，并禁用 4 名新 NPC 的 `CharacterController` 使米拉物理穿越他们不产生 `BlockedByObstacle`；同时保留 4 名新 NPC 的 `NpcNavigationRuntime`/`NpcRoutineDriver` 组件存在性断言，以证明升级完整性。测试路线仍真实到达 21 锚点并跨越双桥，不排除被占锚点、不跳过测试。

### D6. PlayMode 拆分与既有测试隔离

- 米拉回归（`FormalVillageRunsNeedsUtilityDayLoop`、`HighFatigueStartingDayReturnsToWorkSameDay`、`FullTavernSeatingFallsBackToEntrance` 等既有精确断言用例）：测试 setup 禁用其余 4 名新 NPC 的 `NpcRoutineDriver`（与必要时的 `CharacterController`），保持原断言文本与断言数量完全不变；测试结束后恢复启用，避免污染其他用例。
- 布兰完整日循环（08:00 Work → 17:00 酒馆 → 22:00 HomeRest → 次日 08:00 Work）：setup 仅启用布兰 driver，其他 agent CC 禁用；测试用合成占用预占 `seating_01`/`seating_02`（不再占用共享 entrance），断言布兰 17:00 以 TavernSocial 前往并真实到达 `anchor.tavern.entrance`、22:00 真实转到 `anchor.residence.east_a.entrance`、次日 08:00 回到 `anchor.smithy.anvil_work`。测试结束随场景重载释放合成占用。
- 欧文班次：单独启用欧文 driver 并禁用其他 agent CC；初始 08:00 为 HomeRest/`keeper_door`，16:00 后真实到达 Work/`keeper_post`，次日 02:30 精确转 HomeRest/`keeper_door`；TavernSocial 保持禁用。
- 5 人争抢：启用全部 5 名 agent，真实运行到 17:00 后全员 Doing；断言两个座位 owner 唯一且不同、恰好 2 人占座、剩余 2 名客人共享 `tavern.entrance` 且为 TavernSocial/Doing、入口无独占 owner、无重复/无队列。不断言依赖订阅顺序的逐人座位映射；不预占入口，不用合成占用代替真实行为。5 人争抢单测实测约 58 秒。
- 21 锚点路线：禁用 5 份 `NpcRoutineDriver` 与 4 名新 NPC 的 `CharacterController`，21 锚点断言与双桥真实跨越断言不变；测试结束恢复。
- 10x 长帧/暂停/上下文恢复/`SimulationDeltaExceeded`/外部调试覆盖语义不变，仅扩展为“任一 agent 出现即可见失败”。

### D7. 受 4 名新 agent CharacterController 影响的既有 PlayMode 测试清单与隔离方式

| 既有测试 | 影响 | 隔离方式 |
|---|---|---|
| `NpcNavigationPlayModeTests.FullDebugTestRouteReachesTwentyOneAnchorsAndBothBridges` | 米拉穿行可能被 4 名新 agent CC 阻挡 | setup 禁用 5 份 `NpcRoutineDriver` + 4 名新 agent `CharacterController`；21 锚点/双桥断言不变 |
| `NpcNavigationPlayModeTests.FarmFieldWorkToMarketStall01ArrivesAcrossBridge2Landing` | 路线可能穿过塞拉（`market.stall_02`）或布兰 | setup 禁用全部 5 份 driver + 4 名新 agent CC；断言不变 |
| `NpcNavigationPlayModeTests.CameraModeSwitchDoesNotResetNpcNavigationOrClock` | 米拉在移动中，可能撞上新 agent | setup 禁用 4 名新 agent driver + CC；米拉行为与相机断言不变 |
| `NpcNavigationRobustnessPlayModeTests` 全部 | 米拉短路线可能穿越新 agent | setup 禁用 4 名新 agent driver + CC；断言不变 |
| `NpcNeedsUtilityPlayModeTests`（米拉回归类） | 米拉 17:00/22:00 期望座次/入口/家锚点 | setup 禁用其余 4 名 driver；必要时再禁 CC；断言文本与数量不变 |
| `NpcRosterPlayModeTests`（5 名 NPC 展示） | 新 agent 默认开始移动，位置随时间变化可能干扰“位置不变”类断言 | 涉及位置不变断言的用例禁用 4 名新 agent driver；纯展示/点击类用例保持原断言 |
| `NpcDefectVisualCaptureTests` | 证据捕获可能受新 agent 影响 | setup 禁用 4 名新 agent driver + CC；捕获断言不变 |
| 其余未列 PlayMode 用例 | 米拉可能被新 agent 阻挡 | Apply 时若失败，按本 Change 规则补 setup 隔离（禁 driver/CC），并记录到证据；不削弱断言、不改生产摆放 |

统一原则：仅通过测试 setup 禁用 4 名新 agent 的 driver 与（必要时）CC，保持测试隔离；不修改生产摆放、不削弱任何既有断言、不新增“跳过测试”逻辑。

### D8. 锚点手工调整、净空统一与建筑碰撞代理修订（老大会后复验）

老大在 Unity 中将若干锚点移到建筑正门、长椅或岗位旁，位置有意保留，不挪回。最终诊断表明，NavMeshMissing 的根因不是 agent radius 侵蚀带，而是 VillageNavMeshBaker 对每个 Landmarks/*/Collision/Buildings/Plane.xxx 的 MeshCollider 使用 sharedMesh.bounds 生成整栋建筑的 AABB/OBB ModifierBox：真实碰撞是屋顶/墙壳，门口和门廊锚点虽在碰撞表面外，却落在整栋包围盒的 Not Walkable 区域内。曾试验移除建筑 ModifierBox，结果 21 锚点虽可达，但 NavMesh 进入建筑内部，12 栋建筑有 25 个内部核心点可从锚点获得 PathComplete，因此已回滚该方案。

最终修订：

1. **保持导航参数与安全排除**
   - agentRadius 保持 0.40，不调整 radius，不移除建筑 ModifierBox，不新增锚点或 NavMeshLink。
   - 允许在每个建筑代理 GameObject 上，由人工复核后以启用、非 Trigger 的 BoxCollider 替换旧 MeshCollider；旧 MeshCollider 仅可在同一对象存在启用 BoxCollider 时禁用并保留。AuthorLayout 下作者 1173 个 Collider 必须全部保持禁用。

2. **净空规则统一为 1 m 站立净空**
   - 所有锚点类型（Entrance、InteractionPoint、WorkPoint）统一要求至少 1 m 站立半径（物理站立胶囊），不再对任何锚点强制 2 m 障碍净空；建筑之间/道路净距的 2 m 规则不变。
   - VillageNavigationValidator 移除锚点 2 m 障碍球检查；VillageReplacementSpatialInstaller 锚点静态检查仅保留 1 m 站立胶囊，PlayerSpawn 仍保留原 2 m 净空；VillageArtVillageValidator 锚点净空阈值同步为 1 m。
   - village-presentation 与 village-greybox Delta Specs 同步；负向/正向测试保留站立阻挡与锚点可达断言。

3. **人工复核的建筑碰撞代理**
   - Village/Landmarks/Farm/Collision/Buildings/Plane.022：禁用旧 MeshCollider，启用 2 个 BoxCollider：center=(-3.968, 6.228, -3.919), size=(12.531, 12.813, 8.428) 与 center=(-2.292, 6.228, -1.393), size=(4.458, 12.813, 13.480)。
   - Village/Landmarks/Residences/Collision/Buildings/Plane.012：禁用旧 MeshCollider，启用 2 个 BoxCollider：center=(-2.215, 6.228, -1.393), size=(4.595, 12.813, 13.480) 与 center=(-3.968, 6.228, -3.891), size=(12.531, 12.813, 8.482)。
   - Village/Landmarks/Tavern/Collision/Buildings/Plane.008：禁用旧 MeshCollider，启用 2 个 BoxCollider：center=(-3.968, 6.228, -3.878), size=(12.531, 12.813, 8.508) 与 center=(-1.049, 6.228, -1.393), size=(6.693, 12.813, 13.480)。
   - Village/Landmarks/Tavern/Collision/Buildings/Plane.005：禁用旧 MeshCollider，启用 1 个 BoxCollider：center=(-0.2566, 6.7666, 0.2858), size=(10.8670, 13.8599, 11.0986)；TavernEntrance 最终室外位置为 (5.000, 0.000, -4.370)，位于该 BoxCollider 外且在重烘焙后的 NavMesh 上。
   - 校验器只对指定 Collision/Buildings 代理集合做精确检查，允许上述旧 MeshCollider 退役；其余建筑仍使用非凸 MeshCollider。NavMesh 不得在任一启用建筑碰撞代理内部生成可行走多边形或 PathComplete 路径。

4. **位置与区域记录**
   - TavernKeeperPost 的 y 由本窗口按老大要求抬到地面 0.091；之后老大将 TavernEntrance 调整到 (5.000, 0.000, -4.370)、TavernTable02 调整到 (4.810, 0.091, 0.950)、TavernKeeperDoor 调整到 (11.240, 0.091, 8.710)，本窗口按这些视觉确认位置保留并重烘焙，不自动吸附。
   - SmithyAnvilWork 最终室外作业位为 (11.840, 0.029, -6.760)，位于 Plane.008 人工 Box 开口内；为保持 Smithy 语义，Smithy 验证区域北边界由 Z=-7 扩到 Z=-6，即 center=(15, 6, -28.5), size=(34, 24, 45)，南边界 Z=-51 不变。
   - BlacksmithBran 与 TavernKeeperOwen 的场景初始 Transform 同步到各自当前锚点；其他 NPC 初始位置保持与各自锚点一致；所有锚点保持 Transform-only。

5. **最终验证口径**
   - 最终重新烘焙本地 NavMesh，agentRadius=0.40，manifest 记录 sourceFingerprint=818073c4e80715ee17c1817153146409dae9595a2611859c9448996416606a35、geometryFingerprint=fce84898e6161fa0caa4e2b69ae744980475b796a005cc00cf71d83ef99fb6da，sources=901, walkable=5, blockers=797, modifiers=99, vertices=9412, triangles=4262。
   - Navigation Validator 必须 errors=0; anchors=21; bridges=2，21 锚点全部 COMPLETE 且双桥双向通过；Village Art Validator 必须 errors=0。
   - 重新跑全量 EditMode/PlayMode、Windows Development Build 与启动 smoke；测试隔离继续遵守 D6/D7，不削弱或跳过断言。

### D9. 居民移动动画与运行时复验（发现滑步与状态不切换后的修订）

- 现象：老大在 Unity Play Mode 观察到酒馆老板走路无动画、其余 NPC 到点不移动。诊断结果分两类。
- **滑步根因**：4 名新 NPC 的 Prefab/场景 Animator 只绑定了仅有 Idle 状态的 controllers（BlacksmithIdle/MerchantIdle/TavernKeeperIdle/WoodcutterIdle），没有 Walk/Run blend tree，移动时 Transform 位移而动画保持在 Idle。
- **修复**：VillageNpcRosterInstaller 为每个新模型提取各自的 Idle/Walk/Run 循环片段，生成 Blacksmith/Merchant/TavernKeeper/Woodcutter 的 Idle/Walk/Run .anim 与 *Locomotion.controller（Speed 1D Blend Tree，阈值 0 / 2.1 / 4.8），并新增 Editor 菜单 Refresh NPC Locomotion Controllers 将 controller 分配至 Prefab 与场景实例；NpcRosterContractTests 更新为断言 4 个新 Prefab 使用含 Idle/Walk/Run 的 Blend Tree。Play Mode 实测 Owen 移动时 animSpeed=2.10、SpeedParam=2.10、nav=Moving、normalizedTime 持续增长。
- **状态不切换根因**：老大再次手工调整酒馆锚点后，TavernEntrance 曾位于 (5.900, 0.000, -2.680)，落在 Tavern/Plane.005 旧 MeshCollider 内 0.027m，运行时第一步去 approach anchor 即 TargetOffNavMesh，4 名客人状态停在 Blocked；状态机本身正常。
- **修复**：保留老大视觉确认后的 TavernEntrance (5.000, 0.000, -4.370)、TavernTable02 (4.810, 0.091, 0.950)、TavernKeeperDoor (11.240, 0.091, 8.710)；将 Tavern/Plane.005 替换为单个启用 BoxCollider（见 D8），重烘焙 NavMesh 后 Navigation Validator errors=0; anchors=21; bridges=2，Village Art Validator PASS/0。运行时 5 名 NPC 全部绑定，17:00 后 4 名客人可正常进入 TavernSocial 路径。

## Risks / Trade-offs


- [人工 BoxCollider 建筑代理与区域边界是场景契约] → 三栋建筑代理由人工复核，后续若再调整这些建筑或锚点，必须同步更新 BoxCollider 形状、Smithy 区域边界、NPC 初始位置并重新烘焙与验证，不得静默改动。
- [禁用 TavernSocial 是配置级而非行为级] → 语义简单、测试直观；若未来需要“欧文有时也坐下”，必须通过新 Change 扩展为权重或时段策略，不能在本 Change 内静默改。
- [到点抢占座位仍存在同帧微小竞态] → 两个座位以实际抵达时的 `TryAcquire` 成败决定 owner，入口不登记独占；测试断言不变量（两座 owner 唯一且不同、2 人占座、2 人共享入口、全部 TavernSocial/Doing），不断言订阅顺序相关映射，不引入额外锁、队列或容量。
- [有界 NPC 绕行可能改变路径长度或绕行失败] → 只对正式 Routine 命令生效，每个命令最多 3 次；每个绕行点必须通过 NavMesh/standing/segment 校验，同一 blocker 不连续重复。周围无可走绕行点时仍真实 `BlockedByObstacle`，不会无限重试。Player/建筑/水域碰撞语义不变；需要新增动态阻挡、无绕行空间、10x 长帧和 Pause 回归覆盖。
- [共享入口到达圈可能让 NPC 在目标周围聚集] → 首个 NPC 到达精确 NavMesh 目标，后续只能在 2.50 m 圈内被其他 NPC CharacterController 阻挡时视为到达；不关闭碰撞，不越过建筑/水域。该判定仅用于 `tavern.entrance` 共享 Routine 目标，21 锚点调试路线与手动导航默认不启用。
- [4 名新 NPC 升级后自带 CC 可能挡住米拉路线] → 受影响测试在 setup 禁用 4 名新 agent 的 driver 与（必要时）CC；日常场景他们各在自己锚点，不主动横穿米拉路线；如实测仍挡路，先报告再考虑再放置或区域调整，不擅自重烘焙 NavMesh。
- [NpcStaticResident 为死代码] → 本 Change 删除 `NpcStaticResident.cs` 与 `.meta` 及所有残留引用（`NpcRosterView.staticResidents`、Validator、Policy、测试），报告列删除清单；Validator 保留“场景无 NpcStaticResident”负向断言。
- [欧文 social 长期为 0 且无恢复途径] → `TavernSocial.enabled=false` 且 Work 只降社交，欧文的 social 无法自然恢复。本轮无行为后果（无社交相关后续系统），记录为已知限制；如未来引入社交相关行为或 UI 呈现，需另行设计恢复途径。
- [面板 5 人统一真实数据可能放大 churn] → 复用现有 key 缓存与两位小数格式化，稳定帧零字符串分配；不新增每帧格式化路径。

## Migration Plan

1. 人工审核并批准本 Change 后才进入 Apply。
2. 在 `Hearthvale.Agents` 增加 `NpcActivityOptionDeclaration.isEnabled`（默认 true）与 `NpcActivityOption.IsEnabled`；`ValidateActivitySemantics` 覆盖“24 个小时点每个小时都至少有一个 enabled 的基础活动”与“LeaveRest 所属 Work 必须 enabled”。
3. `NpcRoutineConfigAsset.ActivityOption` 增加 `enabled` 字段并透传；新增 4 份配置资产（保序 `.meta` GUID 生成）。
4. 4 个静态居民 Prefab 与场景对象升级为完整 agent；Editor 安装器/Validator/Policy 同步更新。
5. `NpcRosterView` 去 STATIC 分支并接入 5 agent；`NpcRosterContractTests`/`NpcRosterPlayModeTests` 更新。
6. 更新 21 锚点路线测试（禁用 5 driver + 4 CC，断言不变）；新增/更新其余 PlayMode 用例；在人工建筑碰撞代理与锚点位置确定后重烘焙本地 NavMesh；跑全量 EditMode + PlayMode + Windows Development Build smoke。
7. 根据酒馆实机反馈补充分钟级窗口、共享入口到达圈、到点抢占/实时改目标与最多 3 次有界 NPC 绕行；不改锚点、NavMesh、Player/Camera/WorldClock。
8. 全量通过后人工 Game View 验收（布兰/欧文班次、酒馆争抢与共享入口、面板、观察对焦、旧面板隐藏）。

## Open Questions

- 无阻塞 Open Question。已知限制：欧文 `TavernSocial` 禁用且 Work 只降低社交，因而其 social 长期为 0 且本轮无恢复途径；无当前玩法后果，后续若引入社交后果需另行设计。
