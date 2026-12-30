# Design

## Context

- 基线：`main @ 3ff400b`（`feat: complete phase 3 dialogue input approach`，已归档 `2026-12-30-phase3-dialogue-input-approach`，工作树仅本规划目录，无其他活跃 Change）。
- 正式规格：`openspec/specs/camera-system/spec.md`。相机代码位于 `Assets/_Project/Scripts/Presentation/Camera/`（`CameraSystemController`、`CameraRigController`、`CameraOcclusionFade`、`CameraSystemConfig`、`ObserverCameraMath`、`CameraModeStateMachine`、`CameraInputReader`、`RuntimeModeUI`）。
- 现状（代码事实）：
  - `CameraRigController.IsObstacleCollider(Collider)` 把 Ground、Trees、LargeObstacles、Bridges、Cliffs、Buildings、Props 都视为障碍；该方法同时服务居民弹簧臂（`ResolveSafeCameraTarget`/`ClampCameraMotion`/`IsCameraPositionObstructed`）、观察扫掠（`TrySweepObserverCamera`/`TryFindObserverOverlap`）与过渡路径验证。
  - 观察碰撞响应：`TickObserver` 直接候选 → 失败时 `SlideAlongWall` 切向滑动 → 仍失败时 `TryRaiseObserverLift` 在 `observerCollisionLiftMaxHeight`（默认 24m）内抬升越顶；`CurrentObserverLift` 暴露抬升值。`recoversRequestedPose` 语义要求抬升不改写请求 Pivot/Yaw/Pitch/Distance。
  - 对焦：`CameraSystemController.TryRequestObserverFocus` → `ObserverCameraMath.TryCreateFocusPose`（地图边界 clamp + 居民取景参数）→ `CameraRigController.TryFocusObserver`：以 0.5m 步进在抬升上限内找 `IsCameraPositionClear` 的位置，找不到则返回失败并保留最后安全位姿。
  - 遮挡虚化：`CameraOcclusionFade` 只服务单个 `_target`（玩家），`Tick(cameraPosition, headPosition, torsoPosition, dt)` 从相机向头/躯干射线；仅在 `TickResident` 调用，`TickObserver`/`TickTransition` 调 `ReleaseAll()`（观察/过渡期关闭虚化）。材质按 `_fadeStates` 克隆并恢复，树冠用 Bounds 补充探测。
  - `NpcSimulationCoordinator`（`[DefaultExecutionOrder(110)]`）暴露 `IReadOnlyList<NpcRuntimeAgent> Agents`，每个 `NpcRuntimeAgent` 是 MonoBehaviour（有 `.transform`）；正式场景恰 5 名，顺序 米拉/布兰/塞拉/欧文/托马斯。
- 需求见 `proposal.md` 与本 Change 的 `specs/camera-system/spec.md` Delta；本设计只说明如何满足。

## Goals / Non-Goals

**Goals:**

- 相机（居民弹簧臂、观察移动/旋转/缩放、观察对焦）不再与 Trees/Buildings/Props/LargeObstacles/Bridges 碰撞，可直接穿过。
- 仅 Ground、Cliffs、地图边界与既有观察枢轴/高度约束继续做几何约束（防钻地/穿出地图），无安全位姿时保守保持最后安全位姿，不传送/瞬移。
- 遮挡虚化常态化，覆盖所有模式下“玩家 + 全部 5 名 NPC”，多目标并集、共享一次、角色自渲染器排除、稳定帧零分配、材质恢复无泄漏。
- 以最小、可测试、低耦合方式取得 NPC Transform；旧断言改写为新契约、保留安全断言。

**Non-Goals:**

- 不改角色控制/动画、相机参数含义（除本设计明确说明的“保留但钝化”字段）、NPC 行为/对话/UI/NavMesh、世界时钟、存档/持久化。
- 不新增包、Prefab、相机、材质资产或第三方依赖；不新增能力程序集。
- 不引入传送/瞬移，不为楼房引入新的“看见角色”旁路；不使用真实网络/LLM。
- 不修改正式 Specs 或归档（规划阶段仅写 Delta，Apply 获人工批准后才同步）。

## Decisions

### D1. 相机几何约束集合收敛为 Ground + Cliffs + 地图边界/枢轴高度

- 收敛点为单一集中谓词 `CameraRigController.IsObstacleCollider(Collider)`：只保留 `Village/Environment/Collision/Ground/` 与 `Village/Environment/Collision/Cliffs/` 两条路径为“几何障碍”，并继续排除 Trigger 与 `followTarget` 自身。Trees、LargeObstacles、Bridges、Buildings、Props 从该谓词移除。
- 由于居民弹簧臂、观察扫掠/重叠、过渡路径验证都复用同一谓词，收缩此处即同时让“居民弹簧臂、观察移动/旋转/缩放、观察对焦、模式过渡”对建筑与可虚化遮挡物一律穿透，避免多处分支不一致。
- 地图边界：观察枢轴继续经 `ObserverCameraMath.ClampPivot`（`observerPivotMinX/MaxX/MinZ/MaxZ`）clamp；高度继续经 `ResolveObserverPivot`（`observerMinHeight` + 地面高度 `TryResolveGroundHeight`，Ground/Paths/Bridges 作为可行走面求高度，属“高度安全约束”而非阻挡碰撞，保持不变）。居民模式地图边界由玩家 `CharacterController` 与既有安全边界约束，相机随玩家保持在图内。
- 保守行为：无安全位姿时沿用既有 `ClampCameraMotion`/观察 `moved=false` 保持当前最后安全位姿；不采用传送或瞬移，也不为穿过保留几何制造“最近安全点外推”。保留既有“最后安全位姿/保守锚点/查询饱和安全回退”语义，只是其障碍来源收敛为 Ground/Cliff。

### D2. 观察碰撞响应：建筑类穿透、不抬升；Ground/Cliff 仍约束；lift 字段保留但钝化

- 建筑/树/道具/大障碍/桥不再是障碍 → `TrySweepObserverCamera` 只在 Ground/Cliffs 命中时报告 blocking；建筑处相机按请求位姿直接穿过，`CurrentObserverLift` 保持 0，`CurrentObserverPose`（Pivot/Yaw/Pitch/Distance）不被改写。
- 越顶抬升：禁用（`TryRaiseObserverLift` 不再产生有效抬升；可保留方法签名为返回 false 或移除调用点），避免相机在悬崖等保留几何上“越顶攀爬”，并让“建筑/树处不抬升”语义清晰。对残余 Ground/Cliff：先尝试切向滑动（`SlideAlongWall` 保留为通用纯数学，仍可测），滑动无有效进展或饱和时保持最后安全位姿。
- 配置兼容：`CameraSystemConfig.observerCollisionLiftMaxHeight`/`observerCollisionLiftSmoothTime` 及其 `TryValidate` 校验**保留**，`CurrentObserverLift` 属性**保留**（常态恒为 0）。理由：`CameraSystemConfigTests` 对这两个字段的范围/非有限校验断言不删除（“不删断言”），字段语义从“建筑越顶抬升上限”收敛为“保留字段（当前不参与越顶）”。在 `DECISIONS.md` 与代码注释中明确标注为保留/钝化并列为后续清理候选，不静默留下误导性死参。

### D3. 一次性对焦简化：仅地图边界 + 地面高度

- `CameraRigController.TryFocusObserver` 移除“0.5m 步进抬升找清晰位置”循环与 `IsCameraPositionClear` 门槛；改为：`ResolveObserverPivot`（X/Z 地图边界 clamp + 地面高度）→ 由居民 yaw/pitch/distance 构造 `ObserverCameraPose` → 校验 `CameraPosition` 有限即接受并应用。不再因建筑抬升或失败。
- 失败条件收敛为：rig 未初始化、非 `StableObserver`、非有限/无效点（`ObserverCameraMath.TryCreateFocusPose` 对 null 配置/非有限点返回 false）。失败时保持最后安全位姿并返回原因（给面板小字）。
- 地面高度约束：枢轴 y 已抬到 `max(observerMinHeight, groundHeight+groundOffset)`；因 `observerMinPitch..MaxPitch`（默认 25–70°）且俯视为相机在枢轴上方，相机位姿位于枢轴上方，不会钻到地面以下。残余风险（相机 XZ 处更高地形）作为已知限制记录于风险段。

### D4. 全模式多目标遮挡虚化

- 目标集合：`玩家 + 全部 5 名 NPC`。`CameraOcclusionFade` 由单目标改为多目标：`SetTargets(Transform player, IReadOnlyList<Transform> npcTargets)`；内部持有 `_player` 与一份复用的 NPC 列表（仅集合变化时更新，不每帧分配）。
- 全模式运行：在 `TickResident`/`TickObserver`/`TickTransition` 三处都改为调用 `occlusionFade.Tick(targetCamera, deltaTime)`（不再在观察/过渡 `ReleaseAll()`）；仅在 `OnDisable`/`OnDestroy`/初始化失败/场景卸载时 `ReleaseAll()`。
- 可见性门控（每目标）：用 `targetCamera.WorldToViewportPoint(headProbe/torsoProbe)` 判定“在相机前方（z>0）且落在视锥视口内（x,y∈[0,1]）”；只有至少一个探针满足才探测。离屏或相机后方（z≤0 或视口越界）角色不触发。
- 探针方向：从角色 `headProbe`（`+HeadProbeHeight`）与 `torsoProbe`（`+TorsoProbeHeight`）**向相机**做 `Physics.RaycastNonAlloc`（`QueryTriggerInteraction.Ignore`，上限 `MaximumOcclusionRayDistance`）。方向改为“角色→相机”以便相机在建筑内部时，射线仍能从建筑外侧（角色所处）命中建筑近表面而淡出——从相机内部发射会漏检当前 Collider。仅保留既有可虚化路径白名单（Trees/Buildings/Props/LargeObstacles/Bridges）触发淡出。
- 集合与共享：每帧用复用的 `HashSet<Renderer>` 汇总全部目标的遮挡物（并集）；对并集内每个 Renderer 只维护一个 `FadeState`，多角色共享遮挡**只淡一次**。
- 角色自渲染器排除：作为目标（玩家或任一 NPC）子层的 Renderer/Collider 永不进入淡出集合；该排除 MUST NOT 烘进一次性 `BuildRendererMap`，必须在探测/解析时按“当前目标集合”判断（目标集合会随名册/绑定变化）。
- 保持既有 `OccludedAlpha`/`FadeDurationSeconds`/`FadeReleaseDelaySeconds` 语义：淡出用 `MoveTowards` 平滑到 `OccludedAlpha`，遮挡消失后经释放延迟平滑恢复 1.0。
- 零分配与幂等：为满足“稳定帧零分配”，必须缓存 `Collider→几何类别（Ground/Cliff/其它）` 与 `Collider→是否可虚化` 判定，稳态 `IsObstacleCollider`/`ProbeOccluders` 不再逐命中调用 `GetPath` 生成字符串；`BuildRendererMap` 仅首次构建（`_rendererMapBuilt`）；复用 `_raycastHits` 数组、`_activeOccluders` HashSet、NPC 目标列表与视口临时量，稳定帧不 `new`；`FadeState` 仅在首次遮挡时创建，材质克隆只在过渡到透明时创建、恢复即销毁源克隆并还原 `sharedMaterials`/`shadowCastingMode`/renderQueue/keywords。对树冠无碰撞几何继续用 Renderer Bounds 补充探测（改为按每个目标“角色→相机”方向/距离逐条判定）。
- 泄漏与恢复：`ReleaseAll` 恢复全部原始材质、阴影与透明状态；场景重载创建新实例重新 `TryInitialize`/`SetTargets`，`OnDisable`/`OnDestroy`/失败均 `ReleaseAll`。

### D5. NPC Transform 获取与低耦合可测

- `CameraSystemController` 新增可选序列化引用 `NpcSimulationCoordinator`；在初始化成功且协调器可用时，读取 `coordinator.Agents` 得到各 `NpcRuntimeAgent` 的 `transform`，与 `playerController.transform` 组合成目标集合传给 `CameraRigController.SetOcclusionTargets(...)`，再由 rig 传给 `CameraOcclusionFade.SetTargets(...)`。
- 刷新时机：仅在“协调器引用/Agents 数量/元素引用”变化时重建目标列表（用复用缓冲做廉价相等比较）；协调器尚未绑定或为空时安全降级为“仅玩家虚化”，不报错、不阻塞相机。
- 依赖方向：相机仅消费 `Transform`（不读取 NPC 决策/需求/对话等类型），不反向依赖 NPC 领域逻辑；`NpcSimulationCoordinator` 与相机同在 `Hearthvale.Presentation` 程序集，属同层单向“读取只读列表”。`CameraOcclusionFade` 保持可用任意注入 Transform 列表独立 EditMode/PlayMode 测试。

### D6. 测试迁移与新增策略

- 原则：旧“拉近/滑墙/抬升/拒绝对焦”断言改为新契约断言（穿透不动 + 遮挡淡出 + 仅地面/边界安全），**不删断言、不跳过**；凡“安全断言”（不钻地、不越地图、不传送、输入交接、模式权威）必须保留并加强。
- 迁移表见下节；主要手法：把依赖“建筑/大障碍阻挡相机”的旧用例改用 `Cliffs`（或 `Ground`）作为残余几何障碍以继续覆盖弹簧臂收拢/回退/饱和/重叠恢复；新增“建筑/树/道具处相机直接穿透”用例；把观察抬升/滑墙用例改为“建筑穿透 + lift==0”并另用 Cliff 覆盖剩余几何滑动/保持安全位姿。
- 新增虚化用例：多 NPC 虚化、观察模式玩家/NPC 建筑遮挡、相机在建筑内仍淡出、离屏/背后不触发、多角色共享遮挡、遮挡清除恢复、切模式/重载恢复、稳定帧零分配/不重复。
- OpenSpec strict 不允许在 MODIFIED 块内删除/重命名既有场景名，因此“Observer camera rises over a blocking building”旧场景名作为 legacy 对齐项保留（内容已改写为“不再抬升”），并新增规范命名场景“Observer camera passes through a blocking building without lifting”承载完整穿透/不抬升断言；迁移表与覆盖矩阵以新场景名为准。
- `NpcRosterObserverFocusPlayModeTests.FocusedObserverCameraDoesNotFollowAndStaysClear` 虽不在任务列的 6 个文件内，但其“对焦相机不穿入建筑”断言与新契约冲突，必须同步改为“保持一次性、不跟随、留在地面/地图内（允许与建筑重叠）”，避免留冲突。

### D7. 规范与文档一致性

- 正式 Specs：仅 `openspec/specs/camera-system/spec.md` 需要 Delta（MODIFIED 5 条 + ADDED 1 条：3 条任务显式指定 + 2 条因既有场景冲突顺带修改）。`grep` 复核：`dialogue-approach`、`npc-daily-routine`、`npc-needs-utility`、`npc-runtime-navigation`、`village-presentation` 中的“碰撞/遮挡”均指玩家/NPC 通行或安全边界，与相机碰撞无关；`village-npc-roster-ui` 的对焦 Requirement 只引用“复用 Resident 取景参数 + 失败原因小字”，与本 Change 对焦语义兼容，**无需** Delta。
- 文档（Apply 阶段同步，不在本轮修改）：`docs/AI/Architecture.md`（§2 相机行与 Observer 撞墙/抬升描述）、`docs/TDD.md`（L33、L267、L273 观察碰撞抬升、L276 遮挡透明、L277 相机路径）、`docs/DECISIONS.md`（L213 观察碰撞抬升、L214 遮挡透明，并新增本条变更决策 D-xxx）、`docs/ROADMAP.md`（归档后登记本 Change）。以上必须在 Apply 时改写为“可穿透 + 仅地面/悬崖/边界约束 + 全模式多目标虚化”，不得保留建筑抬升/碰撞旧描述。

## Migration Table（旧断言 → 新契约）

| 测试文件 | 方法 | 旧断言/前提 | 新契约断言 | 处理 |
|---|---|---|---|---|
| CameraRigCollisionPlayModeTests | ResidentCameraAvoidsApprovedObstaclesAndSmoothlyRecovers | LargeObstacles 墙体把相机拉近到 z∈(-7,-5.5)，移除后恢复 | 改用 Cliff 作障碍：仍拉近并平滑恢复（保留安全）；另加建筑/树穿透用例 | 迁移障碍类型 + 新增 ResidentCameraPassesThroughBuildingAndTreeWithoutPullingIn |
| CameraRigCollisionPlayModeTests | CameraIgnoresTriggersPlayerCollidersAndUnapprovedProxyPaths | Trigger/玩家/未批准代理不拉近（z<-13.5） | 保留；并扩展断言 Buildings/Trees 也不拉近（穿透全距） | 扩断言 |
| CameraRigCollisionPlayModeTests | ObstructedTransitionTerminatesSafelyWithinHardLimit | 400m LargeObstacles 墙阻挡过渡→硬上限收束 | 改用 Cliff/边界作阻挡→仍硬上限收束（保留安全）；建筑墙不再阻挡（穿透完成） | 迁移障碍类型 + 断言建筑不阻挡 |
| CameraRigCollisionPlayModeTests | ResidentCameraChoosesNearestObstacleRegardlessOfUnsortedHits | 三面 LargeObstacles 墙取最近 | 改三面 Cliff 取最近（保留最近选择语义） | 迁移障碍类型 |
| CameraRigCollisionPlayModeTests | SaturatedSphereCastFallsBackToCurrentSafePosition | 70 个 LargeObstacles 盒饱和→安全回退 | 改 70 个 Cliff 盒饱和→安全回退（不进入障碍） | 迁移障碍类型 |
| CameraRigCollisionPlayModeTests | InitialCameraOverlapRecoversToSafePosition | 初始与 LargeObstacles 墙重叠→恢复 | 改 Cliff 墙重叠→恢复安全位姿 | 迁移障碍类型 |
| CameraRigCollisionPlayModeTests | ObserverCameraSlidesAlongBuildingWallWithoutEnteringGeometry | 建筑前切向滑动、不 lift | 建筑处直接穿透、不滑动、lift==0；另用 Cliff 覆盖滑动 | 拆分：改建筑穿透 + 新增 Cliff 滑动 |
| CameraRigCollisionPlayModeTests | ObserverCameraLiftsOverBuildingHeadOnAndRecoversRequestedPose | 正对建筑抬升越顶 peakLift>0.5 | 建筑穿透、lift 恒 0、Pitch/Distance 不被改写、持续响应 | 改为穿透断言（移除越顶），见新场景 "Observer camera passes through a blocking building without lifting" |
| CameraRigCollisionPlayModeTests | ObserverCameraHoldsSafePoseWhenBuildingCannotBeClearedWithinLiftLimit | 抬升上限=1 时停墙前不穿 | 改用 Cliff 阻挡且 lift 禁用→保持安全位姿不穿 | 迁移为 Cliff 保持安全 |
| CameraRigCollisionPlayModeTests | ObserverCameraHoldsSafePoseWhenCollisionQueryIsSaturated | Buildings 路径 70 盒饱和→停前、lift 0 | 改 Cliffs 路径 70 盒饱和→停前、lift 0 | 迁移障碍类型 |
| CameraSystemPlayModeTests | ObserverCameraClearsFormalBuildingWallWithoutStuckOrPenetration | 正式 Farm 建筑处抬升越墙（peakLift>0.5）、不穿建筑 | 穿透正式建筑（vertex 前进），不钻地、lift==0、Pitch/Distance 不变 | 改为穿透断言 |
| CameraSystemPlayModeTests | CaptureObserverCameraBuildingResponseFrames | 采集抬升越墙帧（manifest 含 lift/penetrating） | 采集建筑穿透帧：断言不钻地、lift==0；manifest 语义改穿透 | 改为穿透证据 |
| PlayerOcclusionFadePlayModeTests | CameraRaycastFadesVisualTreeCanopyAndRestoresMaterials | 单目标 Tick(pos,head,torso) 淡出+恢复 | 适配 SetTargets+Tick(camera,dt)；保留淡出→透明→恢复原始材质/阴影 | 适配签名 + 保留断言 |
| PlayerOcclusionFadePlayModeTests | FormalVillageCanopyFadesWhenRayMissesTrunkCollider | 正式树冠命中淡出 | 适配新签名；保留树冠淡出断言 | 适配签名 |
| PlayerOcclusionFadePlayModeTests | （新增）多 NPC 虚化 / 建筑内 / 离屏 / 共享 / 恢复 / 切模式重载 / 稳定帧 / 角色自渲染器不淡出 | — | 新增用例覆盖 D4 | 新增 |
| CameraSystemCoreTests | SlideAlongWallRemovesWallNormalComponent / SlideAlongWallFailsClosed… | 切向滑动纯数学 | 保留（SlideAlongWall 仍为通用纯数学） | 保留 |
| CameraSystemCoreTests | FocusPoseReusesResidentFraming… / FocusPoseClampsPivot… / FocusPoseFailsClosed… | 对焦纯数学 | 保留（TryCreateFocusPose 不变）；如提取遮挡门控/障碍集合纯函数则新增纯数学用例 | 保留 + 可选新增 |
| CameraSystemConfigTests | DefaultConfigurationIsValid / Invalid… / InvalidObserverCollisionLift… | 配置范围校验（含 lift 字段） | 保留（lift 字段与校验保留，钝化不改校验） | 无需改动（复核通过） |
| CameraSystemInputHandoffPlayModeTests | HeldKeysFocusTextAndMouseInput… / ResidentDialogueInputKeepsFocus… | 观察平移/旋转/缩放/聚焦抑制（相对断言） | 保留；重跑确认穿透后平移/缩放/加速仍成立（不依赖建筑阻挡） | 复核 + 重跑 |
| NpcRosterObserverFocusPlayModeTests | FocusedObserverCameraDoesNotFollowAndStaysClear | 对焦相机不穿入建筑/已批准几何 | 保留“一次性/不跟随”；改为不钻地、在地图内（允许与建筑重叠，穿透） | 改穿透断言（去除建筑 clear） |

## Risks / Trade-offs

- **相机穿入建筑 / 内部渲染与近裁剪**：相机进入建筑体时可能穿模显示内壁或近裁剪切入；缓解：`nearClipPlane` 保持既有配置、真实 Game View 观感验收、必要时仅在证据中记录为已知观感限制，不重新引入建筑碰撞。
- **无淡出时的画面遮挡**：若遮挡物非可虚化路径、Renderer 缺失或 `occlusionFadeEnabled=false`，角色可能被实体遮挡；缓解：保持白名单覆盖 Trees/Buildings/Props/LargeObstacles/Bridges、Bounds 补充探测、失败时可见降级（不静默）。
- **6 角色 × 2 探针开销与映射缓存**：每帧最多 ~12 次射线 + 视口投影 + Bounds 相交；缓解：目标集合仅变更时刷新、复用数组/HashSet、Renderer 映射一次构建、稳定帧零分配；在性能样例中确认无明显帧抖动。
- **动态材质恢复与泄漏**：克隆材质若不恢复会污染共享材质/显存；缓解：`FadeState` 严格保存原始 `sharedMaterials`/`shadowCastingMode` 并在恢复/禁用/卸载销毁克隆；新增重载与多次淡出恢复用例。
- **旧测试迁移量大**：多个文件依赖“建筑阻挡”前提，迁移与新增用例工作量大且易回归；缓解：按迁移表逐条改写、保留安全断言、定向 + 全量 EditMode/PlayMode 回归，禁止删除或跳过断言。
- **观察相机失去建筑阻挡后的可操作边界**：相机可深入建筑/树林，玩家可能困惑“钻进墙里”；缓解：地图边界/枢轴高度仍约束、真实 Game View 人工观感验收、记录为设计取舍（负责人明确要求穿透）。
- **对焦地面高度残余**：若相机 XZ 落点处地形高于枢轴对应地面，理论上仍可能贴近地形；缓解：受 pitch/distance/地图边界约束、记录为已知限制，不引入建筑碰撞。
- **未来室内角色漏淡出（已知限制）**：当前玩家与 5 名 NPC 均在室外；若将来角色处于建筑 Collider 内部（室内状态），从角色头/躯干→相机的射线起点会位于该建筑 Collider 内部，Raycast 不会命中该建筑，可能漏掉该建筑淡出。待室内状态实现时再处理（可用 OverlapSphere/多起点/双面探测等等效方法），本 Change 不实现室内状态。

## Verification Plan（Apply 阶段执行，本轮不执行）

- EditMode：`CameraOcclusionFade` 目标门控/并集/共享/角色排除纯逻辑（若提取纯辅助）；`ObserverCameraMath`/`SlideAlongWall` 既有断言保留；`CameraSystemConfig` 校验不变；`CameraModeStateMachine` 不变。
- PlayMode：建筑/树/道具/大障碍/桥穿透不拉近不抬升；Ground/Cliff 仍防钻地/收拢/回退；观察对焦不因建筑失败/抬升；全模式多目标虚化（居民 NPC 树挡、观察玩家/NPC 建筑挡、相机在建筑内、离屏/背后不触发、共享一次、清除恢复、切模式/重载恢复、稳定帧零分配、角色自渲染器不淡出）；输入交接与模式权威回归。
- 人工：Windows Development Build + Unity Game View 观感验收（穿墙/近裁剪/遮挡淡出/对焦取景）。
- OpenSpec：`openspec validate phase3-camera-occlusion-pass-through --type change --strict` 与 `openspec validate --all --strict` 全绿。

## Scenario Coverage Matrix（需求场景 → Requirement）

| 需求场景 | 落点 Requirement（Delta） |
|---|---|
| 居民视角 NPC 被树挡 → 淡出 | ADDED: All-mode occlusion fade …（Resident-view NPC occluded by tree fades） |
| 观察模式 玩家/NPC 被建筑挡 → 淡出 | ADDED: All-mode occlusion fade …（Observer-mode building occlusion fades） |
| 相机在建筑内部仍能判定并淡出 | ADDED: All-mode occlusion fade …（Camera inside a building still fades） |
| 离屏/相机后方角色不触发 | ADDED: All-mode occlusion fade …（Off-screen or behind targets do not trigger） |
| 多角色共享遮挡只淡一次 | ADDED: All-mode occlusion fade …（Shared occluder fades once） |
| 遮挡清除后平滑恢复 | ADDED: All-mode occlusion fade …（Occluder clearing restores） |
| 切模式/重载恢复 | ADDED: All-mode occlusion fade …（Mode switch and reload restore） |
| Ground/Cliff 仍防钻地 | MODIFIED: Resident camera handles … & Observer camera recovers …（ground/cliff safety） |
| 建筑/树处相机直接穿透、不拉近、不抬升 | MODIFIED: Resident camera handles …（"Camera passes through buildings…"） & Observer camera recovers …（"Observer camera passes through a blocking building without lifting"） |
| 对焦不再抬升/失败 | MODIFIED: Observer camera can one-shot focus …（map-bounds/ground only） |