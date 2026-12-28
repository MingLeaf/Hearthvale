# phase2-npc-roster-behavior — 酒馆争抢与共享入口证据（自动化采集，非人工验收）

## 结论

- 两个座位在实际到达时独占；`anchor.tavern.entrance` 作为共享大厅可同时容纳剩余客人。
- 5 名 NPC 真实运行中，4 名客人全部保持 TavernSocial/Doing：2 人占座、2 人共享入口；不再出现第 4 人被迫 HomeRest 或入口只容 1 人。
- 欧文上班时站在 `anchor.tavern.keeper_post` 会真实挡住北侧来向；方案 A 的 bounded NPC detour 实际绕开欧文与座位旁客人，未关闭碰撞、未改锚点/NavMesh。
- 稳定目标跨整点不会重发命令，未复现 18:00 所有 NPC 统一移动。

## 自动化用例

| 用例 | 结果 | 证据 |
|---|---|---|
| `FiveNpcTavernContentionInvariantsHold` | PASS（实测约 58 秒） | 两座唯一 owner、恰好 2 人占座、2 人 `CurrentTarget=anchor.tavern.entrance` 且 Doing、入口无独占 owner；4 名客人 `SubmittedRevision`/导航 `Revision` 跨整点不变 |
| `BranCompletesWorkTavernFallbackAndHomeCycle` | PASS | 08:00 Work → 17:00 两座被占仍到达共享入口 → 22:00 HomeRest → 次日 08:00 Work |
| `OwenWorksSixteenToTwoThirtyAndRestsOtherwise` | PASS | 08:00 HomeRest → 16:00 Work/keeper_post → 次日 02:30 HomeRest/keeper_door |
| `TavernSeatsClaimOnArrivalAndContentionRetargetsImmediately`（EditMode） | PASS | 4 人出发同指 seat1 且占用表为空；A 到后 B/C/D 依次实时转 seat2/entrance；释放座位后大厅客人立即补位 |
| `TavernSocialApproachProducesTwoLegDecisionWithoutLockingSeatBeforeArrival` | PASS | 首段前不占座，抵达 seat 才成为 owner |
| `FullSeatingFallsBackAllGuestsToSharedEntranceWithoutQueue`（EditMode） | PASS | 两座被合成占用时 4 人可同时共享入口且无额外 occupancy 项 |

## 真实运行日志摘录

```text
[NpcNavigationRuntime] npc.merchant.sela detours around npc.tavernkeeper.owen
  at (5.260, 0.110, 4.500) via (4.404, 0.000, 5.536)/(4.224, 0.091, 3.644).
[NpcNavigationRuntime] npc.merchant.sela detours around npc.woodcutter.tomas
  at (4.812, 0.030, 0.901) via (3.896, 0.091, 1.883)/(3.829, 0.091, -0.015).
```

- 绕行点为运行时临时路径角点，不写入 Location Registry，不成为新锚点。
- 每个绕行点均经过 `TryEvaluateStanding` 与三段 `TryCheckSegment`；当前命令最多 3 次，且同一 blocker 不连续重复。
- 其他 NPC 位于 `tavern.entrance` 终点圈 2.50 m 内时，共享目标允许真实 Collider 阻挡后被判定到达共享大厅，而不是失败或忽略碰撞。

## 修复过程记录

1. 初版将入口独占、出发前预占座位；不符合负责人确认的共享大厅与先到先得语义，已移除。
2. 改为到达时占座后，`SimulationDeltaExceeded` 被 TavernSocial 即时换目标逻辑误当成路线失败，导致长帧安全失败后 Revision 变化；已限定仅路线类失败可即时换目标。
3. 单次绕行在真实 5 人运行中不足：塞拉绕过守岗的欧文后，仍在 `seating_02` 附近被已落座客人阻挡。已将每命令上限调整为 3 次并保留有界失败语义，复跑全量通过。

## 边界与限制

- 不新增队列、预约、等待状态或容量配置；所有状态仍由现有 Needs/Utility、`AnchorOccupancy` 与导航状态机驱动。
- 若左右候选点均不能通过 NavMesh/standing/segment 校验，绕行不执行，保持可见 `BlockedByObstacle`。
- 本轮仅为自动化行为与静态 Validator 证据；最终视觉观感、聚集位置观感与人工验收仍待负责人在 Unity 中确认。
