# Tasks

## 1. Pure C# domain: activity enable flag and validation

- [x] 1.1 在 `Hearthvale.Agents.NpcActivityOptionDeclaration` 增加可选参数 `bool isEnabled = true`，`NpcActivityOption` 暴露 `IsEnabled`；`NpcRoutineConfigAsset.ActivityOption` 增加 `[SerializeField] bool enabled = true` 并透传；保持 `.meta` GUID 与 `noEngineReferences`
- [x] 1.2 `NpcActivityStateMachine.TrySelectActivity` 在候选过滤阶段跳过 `IsEnabled == false` 的活动（先于评分与占用解析）；EditMode 验证禁用活动不参与评分/占座，不影响其他活动 tie-break/Blocked/补发语义
- [x] 1.3 支持小时+分钟窗口；`ValidateActivitySemantics` 校验“24 个整点每个点至少一个 enabled 的基础候选”“LeaveRest 分钟级窗口位于 enabled Work 内”；EditMode 验证分钟越界、同分钟起止、分钟覆盖缺口与禁用 Work 负向路径
- [x] 1.4 EditMode 覆盖到点占座/实时改目标：座位出发时不预占、抵达时 `TryAcquire`、被占/释放/失败时立即切换 `seating_01 → seating_02 → entrance`；入口无独占 owner，4 名客人可共享大厅，全部保持 TavernSocial/Doing；断言两座 owner 唯一且不同、无重复/无队列，不断言订阅顺序相关逐人映射

## 2. Presentation assets and drivers

- [x] 2.1 新增 4 份 `NpcRoutineConfigAsset`（`NpcRoutine_Blacksmith_Bran.asset` / `NpcRoutine_Merchant_Sela.asset` / `NpcRoutine_TavernKeeper_Owen.asset` / `NpcRoutine_Woodcutter_Tomas.asset`），按设计表配置速率/Utility/时段/锚点；欧文 Work=`16:00–02:30`、HomeRest=`02:30–16:00`、LeaveRest 位于 Work 内、`TavernSocial.enabled=false`；米拉现有资产保持不变
- [x] 2.2 4 个静态居民 Prefab 升级为完整 agent Prefab：增加 `CharacterController`、`NpcRuntimeAgent`、`NpcMotor`、`NpcAnimationDriver`、`NpcNavigationRuntime`、`NpcRoutineDriver`，绑定对应 `NpcDefinitionAsset` 与 `NpcRoutineConfigAsset`；保留原 `Visual` 子节点与材质/动画；删除 `NpcStaticResident.cs` 与 `.meta` 及所有残留引用（`NpcRosterView.staticResidents`、Validator、Policy、测试），报告列删除清单
- [x] 2.3 场景 `Village/Npcs` 4 个对象组件原位替换为完整 agent 组件集合，保留原 Transform 位置/朝向与定义引用；`NpcSimulationCoordinator.npcAgents` 扩展为 5 项且顺序为米拉、布兰、塞拉、欧文、托马斯
- [x] 2.4 `RuntimeScenePolicy` 精确路径集合更新：5 条 agent 运行时路径；`NpcStaticResident` 批准路径移除；负向测试覆盖错路径/第 6 NPC/未批准类型
- [x] 2.5 Editor 安装器/Validator（`VillageNpcInstaller` / `VillageNavigationValidator` / `VillageArtVillageValidator`）同步为 5 agent + 0 静态居民；重复执行幂等；`AnchorSpecs` 保持 21

## 3. UI, panel and contracts

- [x] 3.1 `NpcRosterView` 去 STATIC 分支：5 条目统一读 `Coordinator.Agents[i].GetComponent<NpcRoutineDriver>()` 的真实数据；删除 `RefreshStaticDetail` 与 STATIC 文案；`TryGetIdentity`/`TryGetWorldPosition` 统一走 agent 路径；保留头像/中文/对话禁用占位/空历史/观察对焦行为
- [x] 3.2 `NpcRosterContractTests` 更新为 5 agent + 0 静态居民；panel `StaticResidentCount` 断言删除；5 名 agent 组件存在性与家锚点唯一性断言加入
- [x] 3.3 `NpcRosterPlayModeTests` 更新为 5 条真实 NEEDS/ACTIVITY 断言；观察对焦/旧面板隐藏/空历史/对话按钮无副作用用例保留
- [x] 3.4 `NpcAssetContractTests` 增加 4 份新 routine asset 合法性与 Registry 锚点校验；断言欧文 16:00–02:30 / 02:30–16:00 分钟窗口与禁用 TavernSocial；米拉配置不变断言保留
- [x] 3.5 `NpcNeedsUtilityDomainTests` 增加分钟窗口、欧文 02:30 精确下班、到点占座/实时改目标/共享入口与 5 人纯域不变量用例

## 4. PlayMode behaviour

- [x] 4.1 布兰完整日循环（08:00 Work → 17:00 满座仍进入共享 `tavern.entrance` → 22:00 HomeRest → 次日 08:00 Work）：单独启用布兰 driver、测试 setup 禁用其他 agent CC，合成预占仅占两座（不再预占共享入口）；真实到达与失败可见，不修改生产摆放
- [x] 4.2 欧文完整班次（08:00 HomeRest → 16:00 Work/`anchor.tavern.keeper_post` → 次日 02:30 精确 HomeRest/`anchor.tavern.keeper_door`）；断言 TavernSocial 禁用且不参与评分
- [x] 4.3 米拉回归：现有 `FormalVillageRunsNeedsUtilityDayLoop` 保持并继续通过；测试 setup 禁用其余 4 名新 NPC 的 `NpcRoutineDriver`（与必要时的 `CharacterController`），保持原断言文本与数量不变，测试结束恢复
- [x] 4.4 5 人真实酒馆争抢：启用全部 5 名 agent 运行到 17:00 后全部 Doing；断言两座 owner 唯一且不同、恰好 2 人占座、剩余 2 人共享 `tavern.entrance` 且保持 TavernSocial/Doing、入口无独占 owner、无重复/无队列；不断言依赖订阅顺序的逐人座位映射
- [x] 4.5 21 锚点调试路线：禁用 5 份 routine driver 与 4 名新 agent 的 `CharacterController` 后仍真实到达 21 锚点并跨越双桥，断言数量不削弱；测试结束后恢复上述组件状态；同步按 D7 清单隔离其他受 4 名新 agent CC 影响的既有 PlayMode 导航/名册测试
- [x] 4.6 10x 长帧/暂停/上下文恢复/`SimulationDeltaExceeded`/外部调试覆盖既有契约保持

## 5. Integration verification and acceptance

- [x] 5.1 运行定向 EditMode/PlayMode 测试、全量 EditMode、全量 PlayMode 与 Village Navigation/Art Validator，记录总数/通过/失败/跳过与结果路径；修复失败并区分既有警告
- [x] 5.2 在 Unity Editor Play Mode 实际验收：5 名 NPC 真实日常行为（至少 1 名新 NPC 完整日循环）、酒馆争抢/满座/入口回退、面板统一真实 NEEDS/ACTIVITY、观察对焦、旧面板隐藏、中文渲染；老大 2026-12-28 人工 Game View 验收通过（观察项：酒馆先到先得/共享大厅/有界绕行、布兰与欧文班次、面板、观察对焦；无人工截图，验收为人工 Game View 观察）。锚点挪动后请老大快速目视确认。
- [x] 5.3 执行 OpenSpec `validate phase2-npc-roster-behavior --type change --strict` 与 `validate --all --strict`，记录原始结果；不修改正式 Specs、不 Archive、不 git add/commit/push

## 6. Anchor adjustment revision (post-acceptance feedback)

- [x] 6.1 净空规则统一：所有锚点类型保留 1m 站立净空并移除 2m 障碍净空强制；VillageNavigationValidator、VillageReplacementSpatialInstaller、VillageArtVillageValidator 与 village-presentation/village-greybox Delta Specs 同步，PlayerSpawn 既有 2m 净空检查不变
- [x] 6.2 支持人工复核的建筑碰撞代理：Validator/Art Validator/Phase1 布局测试允许同一 GameObject 上启用非 Trigger BoxCollider 替换旧 MeshCollider，旧 MeshCollider 仅可在存在启用 BoxCollider 时退役；AuthorLayout 1173 个作者 Collider 继续全部禁用，负向删除/禁用建筑 Collider 测试保持
- [x] 6.3 保留老大手工锚点与三栋建筑代理位置：Farm/Plane.022、Residences/Plane.012、Tavern/Plane.008 使用人工 BoxCollider；TavernKeeperPost y 抬到 0.091；BlacksmithBran 与 TavernKeeperOwen 场景初始 Transform 同步到当前锚点
- [x] 6.4 Smithy 验证区域北边界由 Z=-7 扩到 Z=-6（center=(15,6,-28.5), size=(34,24,45)），南边界 Z=-51 不变，纳入视觉确认的 SmithyAnvilWork (11.840,0.029,-6.760)
- [x] 6.5 重新烘焙本地 NavMesh：agentRadius=0.40，sources=901/walkable=5/blockers=797/modifiers=99，vertices=9412/triangles=4262，geometryFingerprint=fce84898e6161fa0caa4e2b69ae744980475b796a005cc00cf71d83ef99fb6da；Navigation Validator errors=0; anchors=21; bridges=2，Village Art Validator PASS/errors=0
- [x] 6.6 最终全量 EditMode=246/220/0/26；最终全量 PlayMode=87/86/0/1（XML 4ece45a0…，本轮全绿）；21 锚点路线、5 人行为/争抢、布兰/欧文班次、米拉回归、观察对焦、面板均通过
- [x] 6.7 Windows Development Build 成功且启动 smoke 12s 存活并初始化 CameraSystemController；更新 ANCHOR_AUDIT.tsv、ANCHOR_ADJUSTMENT_REPORT、APPLY_REPORT、TEST_RESULTS、NAVBAKE_RESULT；恢复被测试重写的历史证据与 URP 设置并清理 InitTestScene
- [x] 6.8 openspec validate（change + all strict）、check-repository 通过；未修改正式 Specs、未 Archive、未 git add/commit/push

## 7. Runtime animation and tavern-anchor regression（人工复验后的缺陷修复）

- [x] 7.1 复现并定位“酒馆老板滑步”和“其余 NPC 到点不移动”：原因是 4 名新 NPC 只有 Idle controller；17:00 TavernSocial 的 TavernEntrance 落在旧 Plane.005 排除体导致 TargetOffNavMesh
- [x] 7.2 为 Blacksmith/Merchant/TavernKeeper/Woodcutter 生成各自 Idle/Walk/Run 循环片段与 *Locomotion.controller（Speed 1D Blend Tree），更新 Prefab、场景实例、VillageNpcRosterInstaller 与 NpcRosterContractTests；Play Mode 实测移动时 SpeedParam/animSpeed 随真实速度变化、不再滑步
- [x] 7.3 保留老大最终酒馆锚点位置，Tavern/Plane.005 使用人工 BoxCollider 替换旧 MeshCollider，重烘焙 NavMesh（sourceFingerprint=818073c4e80715ee17c1817153146409dae9595a2611859c9448996416606a35，geometryFingerprint=fce84898e6161fa0caa4e2b69ae744980475b796a005cc00cf71d83ef99fb6da，vertices=9412/triangles=4262），Navigation Validator errors=0; anchors=21; bridges=2，Village Art Validator PASS/0
- [x] 7.4 最终全量 EditMode=246/220/0/26（SHA 4837f8c9…）、PlayMode=87/86/0/1（SHA 4ece45a0…）、Windows Build+smoke 通过；更新 ANCHOR_AUDIT/ANCHOR_ADJUSTMENT_REPORT/NAVBAKE_RESULT/APPLY_REPORT/TEST_RESULTS，并重跑 openspec validate（change+all strict）与 check-repository

## 8. 酒馆先到先得、共享入口、分钟班次与有界 NPC 绕行修订

- [x] 8.1 活动选项增加分钟精度并通过纯域校验：24 个整点覆盖、`LeaveRest ⊆ enabled Work`、`02:30` 精确窗口结束；欧文资产改为 Work `16:00–02:30` / HomeRest `02:30–16:00`、LeaveRest 位于 Work 内、TavernSocial 禁用
- [x] 8.2 目标改为到达时占座：两座出发不预占、抵达 `TryAcquire`，被占/释放/失败时实时刷新；`tavern.entrance` 不登记独占 owner，可多人共享，4 名客人全部保持 TavernSocial 而非被迫 HomeRest
- [x] 8.3 导航运行时增加共享到达圈（仅共享目标 Routine 命令）与有界 NPC 物理绕行：仅针对其他活跃 `NpcRuntimeAgent`，每命令最多 3 次、同一 blocker 不连续重复、候选点通过 standing/NavMesh/segment 校验；不改锚点/NavMesh、不关 Collider、不传送；调试与 21 锚点路线默认不启用
- [x] 8.4 定向 PlayMode 复验：5 人真实争抢（两座唯一 owner + 2 人共享入口 + 至少一次真实绕行 + 整点不重发命令）、布兰完整日循环、欧文 16:00–02:30 班次、米拉回归与既有长帧/暂停/覆盖契约全部通过；定向 EditMode 44/44 通过
- [x] 8.5 最终 CLI batchmode 全量 EditMode=251/225/0/26（editmode-results-tavern-revision.xml，SHA `e729e711…`）、PlayMode=87/86/0/1（playmode-results-tavern-revision.xml，SHA `8cbb0173…`）；Navigation Validator errors=0; anchors=21; bridges=2，Village Art Validator PASS/Errors 0；check-repository PASS，Windows Development Build + 启动 smoke 通过；openspec change/all strict 通过；更新 APPLY_REPORT/TEST_RESULTS/ISOLATION_LIST 与酒馆争抢/绕行报告
