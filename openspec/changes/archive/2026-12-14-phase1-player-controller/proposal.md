# Proposal

## Why

正式 Village、World Runtime、静态碰撞、双桥、PlayerSpawn 与空间锚点已经通过上一 Change 验收，但当前玩家只能通过临时取景观察场景，工程没有真实玩家角色、项目自有 Gameplay Input Actions 或运行时移动验证。现在需要补齐可操作居民角色的最小纵向切片，以便用真实 CharacterController 发现静态碰撞无法暴露的通行问题，并为下一独立 Camera System 与后续 NPC 交互提供稳定玩家实体。

## What Changes

- 从已有 `download/Ultimate Animated Character Pack.zip` 中选择并最小导入一个中世纪居民模型，优先选 `Worker_Male.fbx`；记录 CC0 1.0、来源文件 SHA-256、实际尺寸、方向、Pivot、材质槽、Avatar 和 Idle/Walk/Run 动画证据。仅导入所选 FBX、许可证与必要 `.meta`，不导入其他角色、Blend、OBJ、glTF 或预览大图。
- 为所选模型建立项目自有 URP Lit 平面材质与玩家 Prefab；代码驱动位置，Animator 使用 Generic Avatar、Idle/Walk/Run Blend Tree、循环片段并关闭 Root Motion。材质、视觉脚底、模型朝向和缩放必须按 Unity 实测校准，不修改第三方源文件。
- 新增项目自有 `Gameplay` Input Action Map，提供 `Move`（WASD Vector2）和 `Sprint`（Left Shift Button）；复用 Input System `1.14.2`，不引用旧 Input Manager API。输入地图只在玩家拥有控制权时启用，禁用时清空缓存状态并停止主动移动。
- 规划可测试的摄像机相对移动计算、输入归一化、行走/跑步目标速度、加减速、平滑转向、重力、贴地、CharacterController 碰撞和实际位移速度采样。最终 Height、Radius、Center、Step Offset、Slope Limit、Skin Width、速度和加速度必须在真实角色尺寸与正式场景中实测后记录，不预先把未验证默认值写成验收事实。
- 在 `Village/Spawn/PlayerSpawn` 初始化项目自有玩家 Prefab，保留正式场景路径、GUID、Build Settings 首位、唯一 WorldBootstrap、MainCamera、EventSystem 和既有 Runtime 合同。扩展 `RuntimeScenePolicy` 的精确 allowlist，只允许本 Change 明确路径上的玩家组件与临时取景组件。
- 本轮临时复用现有主摄像机，可增加一个仅用于观察玩家的固定偏移跟随适配器；它不读取玩家输入、不旋转、不缩放、不切换模式，并明确由本 Change 临时拥有，下一 Camera System 必须替换或移除。该适配器可从摄像机向玩家头部与躯干做射线检测，并把建筑、树木、道具、桥等命中代理对应的可视 Renderer 平滑淡出，离开遮挡后恢复；当树冠/树叶没有对应碰撞几何时，允许对 `Tree*` 可视 Renderer Bounds 做补充检测。不修改第三方材质源文件。不得安装 Cinemachine。
- 明确玩家帧级移动由权威模拟时间驱动：World Runtime 暂停时冻结玩家移动、转向、重力、碰撞推进与动画；`1x/2x/4x/10x` 同步改变玩家位移、重力、转向和动画速率。不建立第二份玩家时钟；未来观察模式仍通过控制权禁用玩家实体而不是销毁它，现有 WorldClock、EventBus 与生命周期契约不重写。
- 使用正式场景和实际 CharacterController 验证地面、道路、双桥、建筑、树木、箱笼、长椅、水域、悬崖、SafetyBoundary、六个功能区与 17 个锚点的接近能力；只有实测发现上一阶段静态检查遗漏的局部缝隙或错误代理时，才允许提出最小局部修复，不重建村庄。
- 增加 EditMode 与 PlayMode 覆盖，并生成真实 Play Mode 运行证据，包括移动、跑步、转向、阻挡、动画状态、暂停/倍率不影响玩家、场景重载和输入清理。静态截图或纯数学测试不得替代实际移动与动画验收。

明确不做：

- 不实现正式 Camera System、观察模式自由移动、旋转、缩放或居民/观察模式切换。
- 不实现 NPC Runtime、AI Navigation、NavMesh、交互、对话、交易、委托、LLM、记忆、持久化、战斗、跳跃、攀爬、游泳或翻滚。
- 不安装新包、Cinemachine、第三方角色控制器框架或大型状态机，不升级 Unity、URP 或 Input System。
- 不重构美术，不修改 OccaSoftware Demo/FBX/材质/纹理，不修改 `Packages/`、`ProjectSettings/` 或正式 Specs，不执行 Git 暂存、提交或推送。

## Capabilities

### New Capabilities

- `player-controller`: 定义可操作用户角色、Gameplay 输入、Camera 相对 CharacterController 移动、空中/贴地、动画驱动、出生与场景生命周期、控制权门控、World Runtime 时间隔离及真实通行验收。

### Modified Capabilities

- `village-greybox`: 将“场景不得实现任何玩家移动”和“相机不得包含跟随逻辑”的既有边界演进为精确 allowlist：允许本 Change 指定的玩家 Prefab/组件，以及不含输入、旋转、缩放和模式切换的临时玩家跟随适配器；其余后续系统继续保持禁止。

## Impact

- Unity 场景：`Assets/_Project/Scenes/Village.unity` 新增玩家 Prefab 实例与精确运行时组件路径；场景 GUID、Build Settings 和既有 World Runtime/Camera/EventSystem 身份保持不变。
- 项目资源：新增玩家 Prefab、Animator Controller、项目自有 URP 材质、Input Actions、玩家配置与必要 `.meta`。
- 第三方资源：从现有 Quaternius CC0 ZIP 最小导入一个角色 FBX 与许可证到 `Assets/ThirdParty/Quaternius/`；不使用受限 OccaSoftware 资产数据，不修改第三方源。
- 代码：在现有 `Hearthvale.Presentation` 边界内新增输入、移动、动画与临时取景适配；纯计算与状态选择保持可测试，不建立通用角色框架或新空程序集。
- 校验：扩展 Runtime Scene Policy、EditMode/PlayMode 场景完整性与输入/移动测试，更新第三方面资源记录和玩家控制证据；实际运行会暴露的碰撞缺陷只做最小局部修复。
- 兼容与回滚：无存档格式、依赖版本或正式 Spec 变更；回滚为移除玩家 Prefab/资源并从场景删除玩家实例和临时取景组件，同时恢复 `RuntimeScenePolicy` 与本 Change 的 Delta Spec。既有 Village、World Runtime 和静态碰撞基线不受破坏。