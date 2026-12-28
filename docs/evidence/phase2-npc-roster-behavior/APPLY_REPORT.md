# phase2-npc-roster-behavior — Apply Report（酒馆争抢、共享入口与分钟班次修订）

## 基线

- 基线 `main @ 438b6d2`；全部 Change 修改随收尾提交（不 push）；已于 2026-12-28 同步正式 Specs 并 Archive。
- 工作树仅包含本 Change 的源码、配置、测试、已批准的场景修订、OpenSpec Delta 与本证据目录。

## 实现范围

### 1. 纯域、分钟级窗口与活动开关

- `NpcActivityOptionDeclaration` 增加分钟精度（`startMinute`/`endMinute`、0–59）与 `isEnabled=true`；`NpcActivityOption` 暴露对应只读属性，`NpcRoutineConfigAsset.ActivityOption` 透传，保持 `Hearthvale.Agents` 无引擎引用。
- `ValidateActivitySemantics` 校验：
  - 24 个整点 `00:00..23:00` 均至少有一个 enabled 的 Work/TavernSocial/HomeRest 基础候选；
  - LeaveRest 分钟级窗口必须位于 enabled Work 内；
  - 禁用活动不参与评分与目标解析；
  - 分钟越界、同分钟起止、覆盖缺口均以具体错误阻止构造定义。
- 欧文资产：
  - Work：`16:00–02:30` → `anchor.tavern.keeper_post`
  - HomeRest：`02:30–16:00` → `anchor.tavern.keeper_door`
  - LeaveRest：`16:00–02:30`，保留疲劳请假语义
  - TavernSocial：`enabled=false`
- 其余 4 名 NPC 的速率、Utility、座位与家锚点保持 D2 表；米拉配置语义不变。

### 2. 到点占座、实时改目标与共享大厅

- 两个座位不再在出发/提交导航前预占；A/B/C/D 可同时把 `seating_01` 设为当前目标，实际抵达时才 `TryAcquire`。
- 座位 owner 唯一：先抵达者成功；其他客人下一帧发现被占后立即按 `seating_01 → seating_02 → entrance` 重选。
- `anchor.tavern.entrance` 不登记独占 owner，作为酒馆大厅允许多人共享；座位已满时所有客人仍保持 TavernSocial，不再被迫转 HomeRest。
- 座位释放后，在大厅等待的客人下一次刷新即可改选空出的更高优先级座位。
- TavernSocial 路线失败时立即尝试下一目标；入口也失败则重新评分其他活动。`SimulationDeltaExceeded`、`InvalidSimulationDelta`、上下文失败、Player 阻挡等安全/既有失败不触发 tavern 自动换目标。
- 稳定目标在该整点边界不重新下发命令，避免 18:00 统一移动。

### 3. 共享入口到达圈与有界 NPC 绕行（方案 A，负责人批准）

- `NpcNavigationStateMachine` 增加每命令 `AllowsSharedArrival` 与有界 `NpcDetoursRemaining`；仅 `NpcRoutineDriver` 的正式 Routine 命令启用，调试/21 锚点路线默认关闭。
- **共享到达圈**：TavernSocial 的入口/approach 目标被定义为首个 NPC 到达精确 NavMesh 点、后续 NPC 在 `SharedArrivalRadiusMeters = 2.50 m` 内被另一个 NPC CharacterController 阻挡时视为到达共享大厅。
- **有界绕行**：只针对其他活跃 `NpcRuntimeAgent` 的 CharacterController；在发生碰撞前选择左右绕行点 `blocker ± dir*clearance ± side*clearance`。
  - `clearance = 自身半径 + skin + blocker 半径 + skin + 0.25 m`。
  - 每个绕行点必须通过 `TryEvaluateStanding`（NavMesh/水平/高度/承载面/坡度）和三段 `TryCheckSegment`。
  - 每命令最多 3 次（实测需先绕欧文，再绕已到座位的 Tomas）；同一 blocker 不在同一命令内连续重复；插入后重置 stuck window。
  - 左右候选都非法或预算耗尽时保持真实碰撞与既有 `BlockedByObstacle`/重算/失败语义。
- 未关闭 Collider、未改 Transform/锚点/NavMesh、未增加队列或容量层；Player/建筑/水域阻挡语义不变。

### 4. 5 名完整 agent、面板与场景

- 4 名静态居民已是完整 agent：`CharacterController` + `NpcRuntimeAgent` + `NpcMotor` + `NpcAnimationDriver` + `NpcNavigationRuntime` + `NpcRoutineDriver`；`NpcSimulationCoordinator` 顺序为米拉、布兰、塞拉、欧文、托马斯。
- 4 个 Prefab 与场景实例使用各自 Idle/Walk/Run Locomotion Blend Tree；Play Mode 实测移动动画与真实速度一致。
- `NpcRosterView` 5 条目统一读取真实 driver 的 NEEDS/ACTIVITY；保留头像、中文、禁用对话占位、空历史、观察对焦与隐藏旧面板。
- `NpcStaticResident.cs`/`.meta` 及残留引用已删除；Validator 保留“场景无 NpcStaticResident”负向断言。

### 5. 既有锚点、碰撞代理与区域修订

- 保留 21 个手工确认坐标；净空统一为 1 m 站立净空（不再强制 2 m 障碍净空），建筑/道路 2 m 规则与 PlayerSpawn 2 m 不变。
- 人工复核建筑使用启用非 Trigger BoxCollider 替换旧 MeshCollider；`AuthorLayout` 1173 个作者 Collider 仍禁用。
- Smithy 验证区域北边界扩到 Z=-6；NavMesh 仍为 agentRadius=0.40、sources=901/walkable=5/blockers=797/modifiers=99、vertices=9412/triangles=4262。
- 详表见 `ANCHOR_AUDIT.tsv`、`ANCHOR_ADJUSTMENT_REPORT.md`、`NAVBAKE_RESULT.md`。

## 删除清单与隔离

- 删除：`Assets/_Project/Scripts/Presentation/Npc/NpcStaticResident.cs`（+ `.meta`）及所有残留引用；详见 `DELETION_LIST.md`。
- 隔离：米拉精确断言/21 锚点路线继续禁用其他 driver/CC；布兰与欧文隔离单测只启用本人 driver；5 人真实争抢测试不隔离，全部启用并真实执行 NPC 绕行；详见 `ISOLATION_LIST.md`。

## 最终验证

- **EditMode CLI batchmode**：251 total / 225 passed / 0 failed / 26 skipped；XML `.ai-tools/test-results/editmode-results-final.xml`；SHA-256 `22a15bbc21c10f58153e6335beaf3006d2aef77029101e434be13386f37b86c0`（2026-12-28 收尾清理后最终代码重跑）。
- **PlayMode CLI batchmode**：87 total / 86 passed / 0 failed / 1 skipped；XML `.ai-tools/test-results/playmode-results-final.xml`；SHA-256 `26bd7354c275920de2b734188e42ca773961acc5557b3642b88682f772f3e1bf`（2026-12-28 收尾清理后最终代码重跑）。
- 5 人真实争抢最终通过（约 58 秒）：两座唯一 owner、2 人共享入口、全部 TavernSocial/Doing；实际日志出现塞拉绕行欧文与 Tomas；稳定整点无 Revision 重发。
- 布兰完整日循环、欧文 16:00–02:30 / 02:30–16:00 班次、米拉回归、暂停、长帧 `SimulationDeltaExceeded`、外部调试覆盖和上下文恢复均通过。
- **Village Navigation Validator（MCP）**：`errors=0; anchors=21; bridges=2`；21 锚点全 COMPLETE；两桥双向 PathComplete 且 `crossesOwnBridge=True`。
- **Village Art Validator（MCP）**：PASS；`Errors: 0`。
- **Windows Development Build**：PASS，`Builds/Windows/Hearthvale.exe`。
- **启动 smoke**：PASS，运行 12 秒存活并初始化 `CameraSystemController mode=Resident`，`.ai-tools/logs/smoke-player-tavern-revision.log` 无 Exception/Error。
- **check-repository**：PASS（Asset meta audit PASS；Sensitive-file audit PASS）。
- **OpenSpec**：change strict 通过；`validate --all --strict` 14 passed / 0 failed。

## 风险 / 已知限制

- `tavern.entrance` 共享圈内可在 2.50 m 范围聚集；不关闭碰撞，极端拥堵下仍可能等待/Blocked，不会穿模或无限重试。
- 有界绕行最多 3 次；若 NPC 周围完全没有合法绕行/NavMesh 空间，仍以 `BlockedByObstacle` 可见失败，不会重烘焙或自动挪锚点。
- 欧文 TavernSocial 长期禁用且 Work 只降社交，其 social 长期为 0 且本轮无恢复途径；无当前玩法后果，记为已知限制。
- 历史 `HeldKeysFocus` 偶发未在本轮复现；本轮两组全量均无 Change 引起失败。
- tasks 5.2 已于 2026-12-28 由老大在 Unity Editor Game View 人工验收通过（观察项：5 名 NPC 真实日常行为、酒馆先到先得/共享大厅/有界绕行、布兰与欧文 16:00–02:30 班次、面板统一真实 NEEDS/ACTIVITY、观察对焦、旧面板隐藏、中文渲染；无人工截图，验收为人工 Game View 观察）。锚点手工挪动后请老大快速目视确认。

## 最终状态

- 2026-12-28：老大人工验收通过；已完成规格 Delta 修正、正式 Specs 同步与 OpenSpec Archive（归档位置 `openspec/changes/archive/2026-12-28-phase2-npc-roster-behavior/`）。正式 Specs 中 `npc-needs-utility`、`npc-runtime-navigation`、`npc-daily-routine`、`village-greybox`、`village-presentation`、`village-npc-roster-ui` 已同步且无 Delta 矛盾。
- 清理：`AnchorPlacementOverlay.cs` 保留（Editor-only Scene 视图辅助，用法：菜单 `Hearthvale/Debug/Show Anchor Placement Overlay` 开关；显示本地烘焙 NavMesh 三角面、21 锚点标签与 standing 通过/失败、启用 BoxCollider 轮廓；不写场景/资产/运行时）。一次性诊断 `AnchorGroundDiag.cs` 与 `.meta` 已删除，`CommandLineBuild.cs` 中的临时 `RunAnchorGroundDiag`/`RunVillageNpcInstaller` 入口已恢复移除；`NotoSansSC-Regular SDF.asset` 动态图集噪声已恢复。
- 本轮未修改测试或运行时代码，仅清理诊断脚本与文档/Specs；最终全量测试仍为 EditMode 251/225/0/26（`editmode-results-final.xml`，SHA `22a15bbc…`）、PlayMode 87/86/0/1（`playmode-results-final.xml`，SHA `26bd7354…`）。
- 未执行 push；未修改 WorldClock/WorldRuntimeSession/Player/Camera/导航位移；未移动锚点、未重烘焙 NavMesh。
