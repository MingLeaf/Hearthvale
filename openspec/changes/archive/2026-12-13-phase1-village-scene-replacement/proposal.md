# Proposal

## Why

现有正式 Village 由自研 Editor 工具拼接灰盒与第三方模型生成，地图尺寸、道路、建筑位置和 Prefab 结构均绑定旧生成流程；用户已完成新导入 Low Poly Fantasy Village 场景的视觉验收，并决定以其作者原有完整布局替代旧美术世界。现在需要把该场景纳入正式 Hearthvale 流程，同时保留已归档的 World Runtime、事件、时间、昼夜、调试 UI 和单场景生命周期成果。

本 Change 解决的是正式世界替换与功能适配问题，不重新制作村庄美术，也不借场景替换重写核心运行时架构。

## What Changes

- 保留正式场景 `Assets/_Project/Scenes/Village.unity`、其 GUID `48d50c9e36743b5478872439d8aacf31`、Build Settings 首位和单场景运行策略；用新场景的作者布局替换正式场景内的旧美术内容。
- 保持第三方源场景 `Assets/ThirdParty/OccaSoftware/LowPolyFantasyVillage/Samples/Demo/Scene/Village.unity` 原样不变；正式玩家可玩内容、运行时组件、碰撞代理、锚点和安全边界只存在于项目正式场景。
- **BREAKING**：以新地图实际布局取代旧 `80 × 80 m` 尺寸、既定道路网络、建筑坐标、对象数量、Prefab `Visual/Collision/Anchors` 内部结构及旧 Builder 场景所有权约束。替换不改变游戏业务语义。
- 按新场景现有建筑、道路、水域、桥、林地和开放空间映射 Market、Farm、Smithy、Tavern、Residences、Woodland 与 PlayerSpawn；不要求每个区域拥有专用建筑或重新搭建大量美术。
- 使用前序 `phase1-village-art-integration` 已导入并批准的 Quaternius CC0 `Bonfire_Lit` 与 `Lantern_Wall` Prefab，为夜间局部灯补充可视模型；模型只作为项目自有装饰包装接入，现有四灯数量、局部灯权威状态和 Runtime 架构保持不变。
- 保留原 17 个空间锚点的业务语义，重新确定其入口、工作、交互和站立位置、贴地高度与朝向；本轮只交付普通 `Transform` 锚点，不实现地点注册系统。
- 在受控自研层级中为地面、建筑、水域、桥和主要障碍建立适合后续 CharacterController/NavMesh 的静态碰撞代理，并按新地图实际可达外缘布置不可见安全边界。
- 保留 `WorldClock`、`WorldTimeController`、`EventBus`、`WorldBootstrap`、`DayNightCycle`、`RuntimeDebugUI` 及 `RuntimeScenePolicy` 的核心架构和行为；允许演进 `WorldTimeConfig` 的昼夜视觉样本，使主光方向在不同时间保持一致，白天采用暖橙黄色、夜间采用有足够环境可见度的深蓝色，并由光色、强度和环境光而不是太阳转向表达昼夜。现有调试 UI 的批准固定倍率集合新增 `10x`，保留 `1x/2x/4x` 的既有语义。
- 只调整正式场景挂接、昼夜视觉配置、必要的测试与 Editor 安装器，使新场景保持唯一 Camera、Bootstrap、EventSystem 和权威时间源；若固定方向与颜色驱动无法通过现有运行时实现，必须先停止并报告是否确需修改核心契约。
- 限制旧 `VillageArtVillageBuilder` 不得再生成或覆盖替换后的正式场景；保留其通用验证价值，并把地图专属验证演进为对新集成层级、代理碰撞、锚点、渲染资源和场景生命周期的验证。
- 将 OccaSoftware `com.occasoftware.low-poly-fantasy-village@0.1.0` 纳入可审计第三方资源记录；Apply 通过 Unity Editor 将当前导入根 `Assets/Low Poly Fantasy Village/` 整体迁移到规范隔离目录 `Assets/ThirdParty/OccaSoftware/LowPolyFantasyVillage/`，保持源场景、FBX、材质、纹理、`.meta` 与全部 GUID 不变，并记录免费公开来源、适用授权依据、文件数量、字节数及 Git 入库范围。
- 同步必要文档、测试和证据，记录 Unity 编译、场景加载、Game View、碰撞/锚点静态检查、World Runtime 交互、场景重载、工程重开、授权与 Git 范围审计结果。

明确不做：

- 本轮 Proposal 不修改场景、Prefab、材质、Packages、ProjectSettings、正式 Specs 或历史归档。
- 不重写 World Runtime 核心架构，不改变统一事件、时间推进和既有调试交互语义；仅把调试 UI 批准固定倍率集合从 `1x/2x/4x` 扩展为 `1x/2x/4x/10x`。昼夜变化不再以太阳转向为表现手段，改为固定方向下的光色、强度与环境光变化。
- 不实现玩家控制、双模式摄像机、NPC、Utility AI、Behavior Tree、完整地点注册、Persistence 或其他后续系统。
- 不安装 AI Navigation、不烘焙正式 NavMesh、不实现 CharacterController，也不把静态碰撞验证冒充实际角色移动或 NPC 寻路验收。
- 不修改第三方源码、Demo Scene、源 FBX、材质或纹理，不删除或回滚用户已导入资源。
- 不升级 Unity `2022.3.62f3c1`、URP `14.0.12`、Input System `1.14.2`，不启用 Git LFS，不执行 `git add`、commit、push、删除或破坏性回滚。

## Capabilities

### New Capabilities

无。本 Change 演进现有村庄与第三方资源契约，不引入新的长期能力边界。

### Modified Capabilities

- `village-greybox`: 将正式场景的身份、区域、17 个锚点、碰撞/安全边界、Camera/Light/唯一运行时根和旧工具护栏从旧生成地图基线演进为新完整场景基线；保留后续玩法对稳定空间与生命周期契约的依赖。
- `village-presentation`: 移除旧 `80 × 80 m`、既有道路、旧 Prefab 内部结构和旧 Builder 所有权的硬编码，改为要求作者布局、正式集成包装层级、受控碰撞代理、实际地图范围及真实视觉证据。
- `third-party-art-assets`: 将来源与授权审计从仅 Quaternius 的选择性导入扩展为覆盖 OccaSoftware 完整场景包，并明确免费公开来源、包身份、授权记录、完整资源保留、体积与 Git 策略。
- `world-time-runtime`: 将批准固定倍率集合从 `1x/2x/4x` 扩展为 `1x/2x/4x/10x`，保持权威时间、暂停、预览和边界事件语义不变。
- `runtime-debug-ui`: 增加固定 `10x` 控件及其真实交互验收要求，保持现有状态显示、命令边界、预览与生命周期契约不变。

## Impact

- 场景与资源：重写 `Assets/_Project/Scenes/Village.unity` 的美术与集成内容；保留其路径、GUID 与 Build Settings 位置；把当前 `Assets/Low Poly Fantasy Village/` 通过 Unity Editor 整体迁移到 `Assets/ThirdParty/OccaSoftware/LowPolyFantasyVillage/`，内容、Demo Scene 与资源 GUID 不变。旧 Village 场景需以可恢复方式保留到 Apply 产生替换证据之后。
- 夜间地标视觉：正式场景新增 `Village/Landmarks/Market/Art/HV_Market_Bonfire` 与 `Village/Landmarks/Tavern/Art/HV_Tavern_Lantern` 两个既有 Quaternius CC0 Prefab 实例；两者的 Collider 在正式实例层禁用，不新增 Light、Camera 或运行时脚本，现有 NightSocket 位置与局部灯保持对齐。
- 运行时：保留现有 World Runtime 核心架构；修改 `WorldTimeConfig` 的色彩、方向与可见度基线、必要的场景绑定和 Runtime 回归测试，使昼夜由暖橙黄/深蓝光色表达；窄改 `WorldTimeSnapshot`、`WorldTimeConfig`、`RuntimeDebugUI` 与 `WorldRuntimeVillageInstaller`，新增固定 `10x` 档位，并同步 `world-time-runtime` 与 `runtime-debug-ui` 的 Delta Specs。
- Editor 工具与测试：调整 `VillageArtVillageBuilder`、`VillageArtVillageValidator`、场景完整性/布局/工具测试及新增场景适配测试；通用 GUID、URP、唯一根、生命周期和事件测试继续保留。
- 文档：同步 `README.md`、`docs/ROADMAP.md`、`docs/TDD.md`、`docs/DECISIONS.md`、`docs/THIRD_PARTY_ASSETS.md` 和 phase-specific 验收证据；不修改历史归档。
- 依赖与兼容性：不新增运行时代码依赖或插件版本；Unity、URP、Input System 基线保持不变。场景 GUID 与单场景策略保持兼容，存档和权威世界状态未在本 Change 中引入或变更。
- Git 体积：当前导入足迹为 244 个文件、21,206,814 字节，最大文件约 18.2 MB；低于 100 MiB 单文件阈值，但仍需在 Apply 审计完整 Git 增量且不得未经批准启用 LFS。
- 回滚：Apply 前保留旧正式场景的可恢复副本/版本证据；新资源源文件不修改。若替换失败，可恢复旧场景内容与工具接线，不触碰已归档 World Runtime 或第三方 Demo。
