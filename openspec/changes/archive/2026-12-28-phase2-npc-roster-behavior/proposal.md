# Proposal

## Why

当前正式 Village 五名 NPC 中，只有米拉是真实可行动的完整 agent（Needs/Utility/日程/移动）；布兰（铁匠）、塞拉（商人）、欧文（酒馆老板）、托马斯（樵夫）仍为 `NpcStaticResident` 静态展示对象，面板上显示 STATIC。玩家已经能通过中文名册面板看到五名村民，但看不到四名新 NPC 的真实日常行为；村庄可玩性停留在“一人动、四人站”的状态。

本 Change 把这四名静态居民升级为与米拉同等能力的完整可行动 NPC，复用现有纯 C# Needs/Utility/活动状态机/`AnchorOccupancy`/`NpcNavigationRuntime`/`NpcRoutineDriver`，并按职业与家庭分配 5 套独立 `NpcRoutineConfigAsset`。升级后面板统一显示 5 名 NPC 的真实需求与活动，保留头像、中文名、对话占位与空历史；观察模式点击对焦行为不变。

## What Changes

- 4 名静态居民升级为完整 agent：`NpcStaticResident` 组件退役（不再出现在正式 Village），每人拥有 `NpcRuntimeAgent` + `NpcMotor` + `NpcAnimationDriver` + `NpcNavigationRuntime` + `NpcRoutineDriver`（带 `CharacterController`），复用现有 `NpcSimulationCoordinator` 与共享 `AnchorOccupancy`，不新增行为类型与活动枚举。
- 新增 4 份 `NpcRoutineConfigAsset`（`NpcRoutine_Blacksmith_Bran` / `NpcRoutine_Merchant_Sela` / `NpcRoutine_TavernKeeper_Owen` / `NpcRoutine_Woodcutter_Tomas`），米拉现有配置保持不变；5 人的家锚点互不重复（米拉 `anchor.farm.house_entrance`、布兰 `anchor.residence.east_a.entrance`、塞拉 `anchor.residence.east_b.entrance`、欧文 `anchor.tavern.keeper_door`、托马斯 `anchor.residence.east_c.entrance`）。
- 欧文（酒馆老板）禁用 TavernSocial（配置级活动开关），上班时段调整为 `16:00–02:30` 坚守 `anchor.tavern.keeper_post`，其余时间 `02:30–16:00` 在 `anchor.tavern.keeper_door` HomeRest；活动时段支持分钟精度。
- 共享 `AnchorOccupancy` 在 5 人下成为真实争抢：`seating_01` 与 `seating_02` 各限 1 人且仅在抵达时抢占，不再出发前预占；`anchor.tavern.entrance` 是共享大厅区域，不做独占登记，可同时容纳多名客人站在终点圈内。目标在座位被占、释放或导航失败时实时更新，不等待 18:00 等整点边界。不新增队列/容量/等待状态。
- 为使共享入口与 5 名带 CharacterController 的 agent 在真实场景中可达，导航运行时增加：共享目标的到达圈判定；正式 Routine 命令在遇到其他 NPC 物理阻挡时，最多执行 3 次有界的合法 NavMesh 绕行（同一障碍不连续重复）。Player、建筑、水域与物理碰撞语义保持不变，不关闭碰撞、不传送。
- `NpcRosterView` 改为 5 条目统一读取真实 `NpcRoutineDriver` 数据（不再有 STATIC 分支），保留头像、中文名/职业、对话禁用占位与空历史；观察模式一次性对焦行为保持。
- `RuntimeScenePolicy` 精确路径集合从“米拉 + 4 条 NpcStaticResident”扩展为“5 条 NpcRuntimeAgent/Motor/AnimationDriver/NavigationRuntime/RoutineDriver 精确路径”；移除 `NpcStaticResident` 批准路径。
- Validator / 契约测试 / 21 锚点调试路线同步更新：Village Navigation Validator 仍为 21 锚点；场景契约测试断言 5 个完整 agent、5 份 driver；21 锚点路线测试禁用全部 5 份 routine driver 与 4 名新 NPC 的 CharacterController 以避免被自身阻塞，不削弱断言。
- 10x 长帧/暂停/上下文恢复/`SimulationDeltaExceeded`/外部调试覆盖等既有契约全部保持。

## Capabilities

### Modified Capabilities

- `npc-needs-utility`：从“单名 NPC 的确定性需求与 Utility 行为”扩展为“正式 Village 五名 NPC 共享同一纯 C# 决策域与 `AnchorOccupancy`”；增加“正式 Village 默认配置下 5 人日程/家锚点/欧文禁用 TavernSocial/多人座位争抢与满座回退”的默认配置需求；保留全部既有单 NPC 契约不变。
- `npc-runtime-navigation`：正式 Village 从“1 agent + 4 静态居民”变为“5 名完整 agent”；补充 4 人升级后的导航/碰撞/日程驱动契约与 21 锚点调试路线的处理方式。
- `village-npc-roster-ui`：面板统一显示 5 名 NPC 真实 NEEDS/ACTIVITY，移除 STATIC 分支；保留头像/中文/对话占位/空历史/观察对焦。
- `village-greybox`：正式场景 NPC 层级从“米拉 agent + 4 静态居民”变为“5 个完整 agent 子层级”；不新增第 6 名 NPC，不新增室内/门/场景传送。

## Impact

- 代码：`Hearthvale.Agents`（新增可选活动启用开关，保持 `noEngineReferences`）、`Hearthvale.Presentation`（`NpcRosterView` 去除 STATIC 分支；`NpcStaticResident` 不再被正式 Village 使用）、Editor 安装器/Validator。
- 资源：4 份新 `NpcRoutineConfigAsset`；现有 4 份 `NpcDefinitionAsset` 保留但面板改用真实 driver 值；现有 4 个静态居民 Prefab 升级为完整 agent Prefab（增加 CC/Motor/AnimationDriver/NavRuntime/Routine），不新增模型/材质/动画。
- 场景：仅通过 Editor 工具修改正式 Village 的 Npcs 子层级（4 个对象组件与组件引用替换），不改变 NavMesh、锚点 Transform、Camera、Lighting、Player、WorldRuntime、DebugCanvas 结构。
- 测试：EditMode 覆盖 5 份配置合法性/锚点/职业/契约、分钟窗口、到点占座/实时改目标/共享入口不变量；PlayMode 覆盖 5 agent 绑定与真实行为（布兰完整日循环、欧文 16:00–02:30 班次、米拉回归、5 人真实酒馆争抢与共享入口、NPC 动态绕行）；21 锚点路线禁用 5 份 driver 后仍断言 21 锚点与双桥全部真实到达。
- 依赖与持久化：不新增第三方包；不引入存档/持久化；无 LLM、无网络。回滚可恢复 `NpcStaticResident` 批准路径与静态居民组件。

## 明确不做

- LLM/对话行为、好感度、存档、经济/委托。
- 新活动类型（仅使用现有 Work/TavernSocial/HomeRest/LeaveRest）、新锚点（除非证明必须且先报告）、NavMesh 重烘焙。
- 玩家 HUD 重做、静态居民碰撞单独设计（升级后即完整 agent 自带 CC）。
- 新增队列/容量/等待状态或任何多 NPC 调度框架；不引入通用动态避障、NavMeshAgent 或全局寻路重写，只允许已批准的有界 NPC 绕行与共享入口到达圈。
