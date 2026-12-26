# Tasks

## 1. Identity and contracts

- [x] 1.1 扩展 `NpcOccupation` 为 `Farmer/Blacksmith/Merchant/TavernKeeper/Woodcutter` 并更新 `NpcDefinition` 校验；以 EditMode 测试验证五个枚举值、未定义值拒绝与既有 `npc.farmer.mira` 定义不变
- [x] 1.2 新增四名 NPC 的 `NpcDefinitionAsset`（`npc.blacksmith.bran` / `npc.merchant.sela` / `npc.tavernkeeper.owen` / `npc.woodcutter.tomas`），为静态居民加 `InitialFatigue`/`InitialSocial` 字段（默认 10.00/60.00）；以 EditMode 测试校验 `NpcId` 唯一、中文名/职业/初始锚点与批准清单一致、初始疲劳社交默认值正确，并覆盖重复/缺失/非法职业失败路径

## 2. Character assets and static resident prefabs

- [x] 2.1 从 `download/Ultimate Animated Character Pack.zip` 导入四个选定 FBX（`Viking_Male`、`OldClassy_Female`、`Chef_Male`、`Casual2_Male` 或按 Design 替代清单），逐个配置 Generic Avatar（`CreateFromThisModel`）、`materialImportMode=None`、动画导入与关闭相机/灯光导入；在 Unity 中确认四个 Avatar 有效且不跨骨架 retarget
- [x] 2.2 为每个新角色生成项目自有 URP Lit 材质、循环 Idle clip 与仅 Idle 循环的 AnimatorController（无移动 Blend Tree、不依赖 `Speed` 参数）；以 EditMode 资源合同测试验证材质、Idle 循环与无移动 Blend Tree
- [x] 2.3 生成四个轻量静态居民 Prefab（根 `NpcStaticResident`〔持 `NpcDefinitionAsset` 与初始疲劳/社交〕+ `Visual`〔模型/材质 + Animator 循环 Idle〕，**无** `CharacterController`/`NpcMotor`/`NpcAnimationDriver`/`NpcNavigationRuntime`/`NpcRuntimeAgent`/`NpcRoutineDriver`），校验 `Visual` 朝向/缩放/落地；在 Unity 中实际查看四名新角色外观、比例与区分度
- [x] 2.4 把米拉保留为唯一 `NpcRuntimeAgent` 装入 NPC 模拟协调器（`npcAgents` 仍仅米拉一项）；把四名静态居民安装到正式 `Village/Npcs/<Name>` 并按各自锚点 Transform 放置；以 PlayMode 验证 `NpcSimulationCoordinator.Agents` 仅含米拉、四名静态居民就位且无 Routine/无移动/位置朝向不随时间变化
- [x] 2.5 实现最小 `NpcStaticResident`（持 `NpcDefinitionAsset` 与初始疲劳/社交初值；无 CC/Motor/RuntimeAgent/NavigationRuntime；不写 Transform、不建时钟、不消费 delta），只读 session 暂停态设置 `Animator.speed` 0/1；验证 21 锚点测试路线中米拉无 `BlockedByObstacle`、四名静态居民不移动且 Idle 循环播放
- [x] 2.6 验证四名静态居民 Idle 与暂停一致（暂停 `Animator.speed=0` 冻结、恢复 `=1` 从当前姿态续播不补播），以 PlayMode 断言暂停前后 Transform 不变且五名 NPC 的 NEEDS 显示符合资产配置/真实值

## 3. Anchors and validators

- [x] 3.1 在正式场景酒馆区域新增两个仅 Transform 的室外锚点 `TavernKeeperPost`（`anchor.tavern.keeper_post`, `WorkPoint`, `location.tavern`）与 `TavernKeeperDoor`（`anchor.tavern.keeper_door`, `Entrance`, `location.tavern`）；通过 Validator 验证室外、NavMesh 合法站立、1 m 站立半径、2 m 净空与 Complete 路径，记录坐标/朝向
- [x] 3.2 更新 `VillageNpcInstaller.AnchorSpecs`、`LocationRegistryScene` 序列化绑定与 `NpcNavigationDebugView.TestRouteAnchorIds` 至 21 项；验证 Registry 唯一 ID/Transform、测试路线覆盖 21 锚点
- [x] 3.3 更新 `VillageNavigationValidator` 菜单/报告至 21 锚点，并更新 `VillageArtVillageValidator` 使 `NpcRuntimeAgent` 仍唯一（米拉）、新增批准 4 条 `NpcStaticResident` 路径（无 CC/Motor/NavRuntime/Routine）与 21 锚点白名单（保留原 17 计数）；运行 Validator 验证正向通过、缺/重复锚点、未批准 NPC、静态居民挂错组件或 Routine 负向失败
- [x] 3.4 将 `RuntimeScenePolicy` 从单路径映射改为精确批准路径集合（`NpcRuntimeAgent/NpcMotor/NpcAnimationDriver/NpcNavigationRuntime/NpcRoutineDriver` 仍仅米拉；4 条 `NpcStaticResident` 精确路径；1 条 `NpcRosterView` 精确路径；无通配），并更新全部硬编码 19/唯一 NPC 的 EditMode/PlayMode 断言（`VillageLayoutTests`、`VillageNavigationTests`、`VillageArtToolingTests`、`NpcAssetContractTests`、`NpcNavigationPlayModeTests` 等）至 21 锚点；负向测试覆盖错路径/第 6 个 NPC/未批准类型；运行定向与全量 EditMode/PlayMode 验证不回归
- [x] 3.5 若 21 锚点验证导致必须重烘焙 NavMesh，先停下报告并取得批准；未获批准不得修改本地 NavMesh 数据

## 4. Font and portraits

- [x] 4.1 获取并校验 Noto Sans SC Regular 字体与 SIL OFL 1.1 许可证文本，入库 `Assets/_Project/Fonts/`（保留 `.meta`）；在 TMP 3.0.7 创建动态 SDF 字体资产并赋给 NPC 面板，登记为 fallback；验证中文无缺字警告且文件 SHA-256/许可已记录
- [x] 4.2 实现 Editor 头像渲染工具，使用统一相机/光照/背景/512×512 分辨率渲染五名 NPC 到 `Assets/_Project/UI/Portraits/` PNG（保留 `.meta`）；在 Unity 中逐张检查无缺失材质、无裁切、五人外观可区分
- [x] 4.3 更新 `docs/THIRD_PARTY_ASSETS.md` 与证据，记录四名 NPC 名字/模型/锚点、Noto Sans SC 字体/OFL（含 SHA-256）、头像生成说明与文件校验信息

## 5. NPC roster panel and legacy panel hiding

- [x] 5.1 实现 `NpcRosterView`（UGUI + TMP）与只读数据适配：五条目头像/中文名/职业、点击头像或条目切换详情、身份/位置/状态、统一 NEEDS 两栏 FATIGUE/SOCIAL（米拉真实 `NpcRoutineDriver`；四名静态居民显示定义资产初始值默认 10.00/60.00 + STATIC 标记、不用 N/A/--）、ACTIVITY（米拉真实/静态 IDLE·NOT ACTIVE·STATIC）、空状态与不可用状态；面板默认可见并提供中文“村民”按钮切换显隐；以 EditMode 数据适配测试与 PlayMode UI 测试验证
- [x] 5.2 实现中文对话选项按钮（打招呼/闲聊/询问/告别）与只读对话历史空状态“暂无对话记录”，按钮禁用或点击无副作用，不调用 LLM/不产生行为/不写状态；以 PlayMode 测试验证点击后状态与历史不变、面板“村民”显隐切换与 `RuntimeDebugUI` 保留
- [x] 5.3 实现稳定帧缓存，避免逐帧格式化/分配；以 PlayMode 测试验证稳定状态下文本不重复改写
- [x] 5.4 为 `Village/DebugCanvas/NpcNavigationPanel` 添加 CanvasGroup（alpha=0、interactable=false、blocksRaycasts=false），保持 GameObject 激活与组件启用；验证玩家不可见不可点且现有按钮/组件测试仍可驱动
- [x] 5.5 更新 `VillageArtVillageValidator`/`RuntimeScenePolicy` 批准 4 条 `NpcStaticResident` 路径与新 NPC 面板 `NpcRosterView` 路径（精确无通配）并继续拒绝未批准 UI/运行时组件；以 EditMode 测试验证共存与负向拒绝

## 6. Integration verification and acceptance evidence

- [x] 6.1 运行定向 EditMode/PlayMode 测试、全量 EditMode、全量 PlayMode 与 Village Navigation/Art Validator，记录总数/通过/失败/跳过与结果路径；修复失败并区分既有警告
- [x] 6.2 在 Unity Editor Play Mode 实际验收：五名 NPC 外观与锚点、21 锚点路线、旧面板不可见、新面板默认可见/“村民”切换/中文/头像/详情（米拉真实 NEEDS/ACTIVITY、四名静态居民初值+STATIC）/空历史/对话按钮无副作用、米拉既有行为不回归；保留截图或明确记录无法截图原因 —— **2026-12-26 老大人工 Game View 验收通过**（观察项：五名 NPC 外观/站位正确、中文 NPC 面板与“村民”切换正常、统一 NEEDS/ACTIVITY 显示正确、头像与中文渲染正常、对话按钮禁用且无副作用、空历史“暂无对话记录”、旧调试面板不可见；无人工截图，验收为人工 Game View 观察）
- [x] 6.3 执行 OpenSpec `validate phase2-village-npc-roster --type change --strict` 与 `validate --all --strict`，记录原始结果；不修改正式 Specs、不 Archive、不 git add/commit/push


## 7. Observer one-shot camera focus（范围修订 D11，2026-12-26）

- [x] 7.1 修订规划文档：proposal/design 增加范围修订与 D11；新增 `specs/camera-system/spec.md` Delta（观察相机可经显式请求一次性对焦、复用 Resident 参数、失败安全）；`village-npc-roster-ui` Delta 增加观察点击对焦/Resident 仅展开的场景；运行 change + all strict 校验
- [x] 7.2 实现纯数学 `ObserverCameraMath.TryCreateFocusPose(worldPoint, config, out pose)`（Pivot=NPC 位置+ResidentFollowHeight、复用 resident yaw/pitch/distance、地图边界 clamp）
- [x] 7.3 实现 `CameraRigController.TryFocusObserver(pose, out reason)`（仅 StableObserver；复用 ResolveObserverPivot + 最终位置碰撞校验/抬升安全求解；无安全解保持最后安全位姿并返回原因）与 `CameraSystemController.TryRequestObserverFocus(worldPoint, out reason)`（校验初始化/模式/相位、成功更新 `_lastObserverPose`）；不反向依赖 NPC 领域
- [x] 7.4 `NpcRosterView` 接线：新增 `CameraSystemController cameraSystem` 引用与 `focusStatusText` 小字；点击条目/头像在 Observer Stable 时调用 `TryRequestObserverFocus`，Resident/过渡忽略；成功/失败原因显示到小字；installer 绑定相机引用与小字
- [x] 7.5 EditMode 测试：`TryCreateFocusPose` 参数复用（`CameraPosition-Pivot==ResidentWorldOffset`）、地图边界 clamp、null/非有限输入失败
- [x] 7.6 PlayMode 测试：Observer 点头像切换对焦、Resident 点头像不切换、过渡中点击忽略、聚焦后不跟随、退出再进入恢复聚焦位姿、聚焦相机位置不穿模
- [x] 7.7 验证与证据：定向→完整 EditMode/PlayMode、本 Change 引起失败为 0；openspec validate（change + all strict）、check-repository、Windows Development Build + smoke；证据更新到 `docs/evidence/phase2-village-npc-roster/` —— 已完成（以 Editor 关闭后 CLI batchmode 为准）：全量 EditMode 240/214/0/26、全量 PlayMode（v2）84/83/0/1 全绿；首跑唯一失败为既有输入偶发，隔离 1/1 通过、v2 通过；此前 MCP 后台两条相机越障失败在 CLI 下均通过），obs 对焦定向 EditMode 12/12、PlayMode 5/5；openspec change valid + all strict 13/13；check-repository PASS（meta/secret）；Windows Development Build 成功（151.92 MB, 0 error, 1 warning）+ 启动 smoke 通过（Player.log `[CameraSystemController] Initialized mode=Resident`）；CLI XML + SHA-256 与 MCP JSON 过程记录见 OBSERVER_FOCUS_REVISION.md §3/§5
- [x] 7.8 人工 Unity 复验（留老大）：进 Observer 逐个点头像确认镜头切到该 NPC、视角与居民视角一致、不跟随、不穿模；Resident 点头像不动相机；退出再进 Observer 恢复聚焦位姿 —— **2026-12-26 老大人工复验通过**（观察项：一次性对焦、视角同 Resident、不跟随、不穿模、Resident 不切、退出再进恢复；无人工截图，为人工 Game View 观察）
