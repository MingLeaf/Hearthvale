# Proposal

## Why

Village 已具备稳定的正式场景基础，但当前仍没有统一、可测试的权威游戏时间与运行时事件边界。后续玩家行为、NPC 日程、生产、委托和认知更新都需要共享同一时间来源；如果继续让各系统自行累计时间或直接互相引用，将产生漂移、事件丢失和生命周期泄漏。现在适合先建立最小世界运行时基础，为后续纵向闭环提供可验证的依赖。

本提案仅定义规划。代码、场景和测试修改必须在人工批准后通过 Apply 执行。

## What Changes

- 建立纯 C# 权威游戏时钟与时间控制：
  - 初始为 Day 1、08:00；
  - 1x 下现实 1 秒推进游戏 60 秒，完整游戏日为现实 24 分钟；
  - 支持暂停/恢复及 1x、2x、4x 倍率；
  - 与 Unity `Time.timeScale` 解耦，并保留小数时间累计以避免每帧取整丢失；
  - 跨分钟、小时、午夜和多日时按顺序产生事件，不合并或静默丢弃边界事件。
- 建立实例所有、主线程同步的强类型 EventBus：
  - 支持 `Subscribe`、`Publish` 和可释放订阅句柄；
  - 明确重复订阅、发布期间订阅变更、重入发布和监听器异常语义；
  - 不引入静态全局事件、跨线程消息队列或完整消息中间件。
- 定义并发布最小时间事件契约：`GameMinuteChanged`、`GameHourChanged`、`GameDayChanged`、`TimeScaleChanged` 和 `SimulationPauseChanged`，事件携带结构化时间或状态数据。
- 建立有限的 Unity 世界运行时生命周期：从 ScriptableObject 配置初始化唯一时钟、发布事件、驱动昼夜表现，并在场景卸载/重载时释放订阅、引用和实例状态。
- 复用 Village 主方向光、固定低强度 NightFill 方向光与 Trilight 环境设置实现连续昼夜表现，并增加篝火与提灯两盏局部 Point Light；主光方向、颜色、强度和必要环境光只读取权威时钟，不独立累计时间。初始 08:00 保持温暖明亮，夜间保留基本环境可见度，NightFill 始终启用且固定强度 `0.3`。
- 增加最小英文运行时调试 UI，显示 `Day / 时间 / 倍率`，提供暂停/恢复、1x/2x/4x 和与权威时间隔离的昼夜视觉预览。暂停时 UI 仍可操作。
- 对 Village 场景进行最小增量修改：只增加运行时根、配置引用、调试 Canvas/EventSystem 及批准的场景引用；不修改现有建筑、道路、Prefab、材质、空间锚点、SafetyBoundary 或固定摄像机取景。
- 通过当前 Change 的 Delta 精确演进 `village-greybox` 的“不得包含游戏时钟/EventBus”要求，改为允许 World Runtime allowlist，同时继续禁止玩家控制、NPC、NavMesh、存档及其他未批准系统。
- 更新现有 EditMode、PlayMode 与 Village Validator，使摄像机仍固定、主方向光仍唯一，并以精确四灯 allowlist 约束主方向光、NightFill、篝火与提灯；允许昼夜运行时合法改变批准灯光参数，但拒绝任何额外 Light，不得删除有效回归约束或放宽为任意运行时脚本均可。
- 增加自动化测试与人工 Unity 验收，覆盖时间确定性、事件顺序和异常路径、昼夜曲线、UI 同步、场景重载清理及既有 Village 完整性。

明确不做：

- 不实现玩家角色导入、输入映射、移动或动画，不导入 Character Pack。
- 不实现观察模式摄像机、摄像机控制器、跟随或双模式切换；Village 保持现有固定斜俯视主摄像机。
- 不实现 NPC、AI Navigation、NavMesh、Utility AI、行为树、需求、日程执行、LLM、Embedding、RAG、SQLite、认知、记忆、经济、委托或社交。
- 不实现存档/读档或正式存档格式；只保留未来从时间快照恢复的设计兼容性。
- 不实现天气、四季、实时 GI、额外渲染依赖、最终 HUD、游戏菜单或非必要美术优化。
- 不新增第三方依赖，不升级 Unity、URP、Input System、UGUI 或 TextMeshPro。

需求冲突与审批事项：

- `docs/ROADMAP.md` 的 `phase1-world-runtime` 计划包含“居民模式基础移动”和“观察模式摄像机”，但用户本轮明确将二者列为非目标。按指令优先级，本提案采用更窄范围；人工批准本 Change 即表示接受将这两项留给后续独立 Change，但 Proposal 阶段不修改 ROADMAP。
- `openspec/specs/village-greybox/spec.md` 当前明确禁止游戏时钟与 EventBus。本 Change 必须通过 Delta 更新该要求，不能直接扩写正式 Spec，也不能在实现中绕过它。
- 现有 PlayMode 测试与 Village Validator 强制 Village 内不存在任何 `MonoBehaviour`，并冻结灯光参数。本 Change 将把约束演进为明确 allowlist 与动态昼夜参数检查，保留精确四灯结构、单主摄像机、固定摄像机及正式场景结构约束。

兼容性与回滚：

- 场景保持 GUID `48d50c9e36743b5478872439d8aacf31`，并保持唯一 Build Settings 场景。此项在 Apply 前再次核对，不手工重写 Unity YAML。
- 场景变更仅允许运行时所必需的对象和引用；损坏或验收失败时恢复该场景及测试到批准基线，不回滚未相关的正式美术。
- EventBus 与时钟为实例状态，不依赖 Domain Reload 清理；场景卸载时必须显式释放并可重复加载。
- 本 Change 不改变存档格式。若未来持久化需求不能通过当前只读时间快照扩展，需另立 Change，不静默扩大本轮范围。

## Capabilities

### New Capabilities

- `world-time-runtime`: 规定权威游戏时间、暂停与倍率控制、跨时间边界事件、强类型 EventBus、世界运行时生命周期及昼夜表现绑定。
- `runtime-debug-ui`: 规定最小运行时时间显示、时间控制、视觉预览隔离、状态同步与生命周期行为。

### Modified Capabilities

- `village-greybox`: 将“场景不得包含游戏时钟和 EventBus”演进为“仅允许已批准的 World Runtime 初始化、时间、昼夜和调试 UI 组件”，同时保留固定摄像机、主方向光唯一、精确四灯结构、静态场景结构和禁止玩家/NPC/导航/存档系统的约束。

## Impact

- 代码：新增 `Assets/_Project/Scripts/Core/`、`Assets/_Project/Scripts/World/`、`Assets/_Project/Scripts/Presentation/`，以及相应 Assembly Definition；测试程序集增加对新运行时的引用。
- 配置与场景：新增 `Assets/_Project/Configs/` 下的 `WorldTimeConfig`，并最小修改 `Assets/_Project/Scenes/Village.unity` 以挂接运行时根、灯光/环境引用和调试 UI。
- 测试与验证：新增纯 C# EditMode 测试、Unity 配置/昼夜 EditMode 测试、Village PlayMode 集成测试和场景重载清理测试；修改现有 Village 结构、灯光及 PlayMode 断言。
- 依赖与工程配置：不修改 `Packages/manifest.json`、包锁、ProjectSettings、URP Asset 或输入后端；使用已存在的 UGUI 与 TextMeshPro。若 TMP 必需资源缺失，Apply 使用包自带或最小生成资源，不引入外部大型字体。
- 资产边界：不新增或修改第三方资源、Prefab、材质、空间锚点、SafetyBoundary、场景美术布局或历史归档。
- 规格治理：只修改 `village-greybox` Delta 并新增两项能力 Delta；`unity-project-foundation`、`third-party-art-assets`、`village-presentation` 的正式 Requirements 不变，但 Village 集成与呈现回归仍必须继续通过。
- 回滚：可独立移除运行时代码、配置、调试 UI 对象与场景挂接，并恢复相关测试；既有静态村庄美术和已批准资源保持不变。