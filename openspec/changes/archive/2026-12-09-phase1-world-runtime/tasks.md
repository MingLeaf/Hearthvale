# Tasks

## 1. 人工批准与基线冻结

- [x] 1.1 取得人工对 Proposal、Design、Specs 和补充要求的批准；验证：用户于 2026-12-06 明确批准 World Runtime 范围、Delta 演进、三程序集、时间模型、EventBus、生命周期、昼夜与 Debug UI 设计，且明确本 Change 不含居民移动、玩家角色和观察模式摄像机。
- [x] 1.2 记录 Apply 前 Git 基线、工作区状态与指定基线祖先关系；验证：确认分支为 `main`、Apply 前 HEAD 为 `816cb580b03eba700c841f6eda7dcd1050334083`、指定基线 `de161bab7b735bb1950d783df726b5684874e7b1` 为 HEAD 祖先且未回退 Git。
- [x] 1.3 冻结 Village 与工程基线，包括场景 GUID `48d50c9e36743b5478872439d8aacf31`、唯一 Build Settings 场景、场景根层级、唯一主摄像机、唯一主方向光、初始 08:00 灯光与 Trilight `RenderSettings`、Input System only 和 Enter Play Mode Options；验证：场景检查、ProjectSettings 与 Build Settings 的实际值已记录并作为回归断言。
- [x] 1.4 执行现有 EditMode 与 PlayMode 基线测试并保存 NUnit XML 和日志；验证：基线 EditMode 44/44、PlayMode 1/1 实际通过，证据位于 `Logs/world-runtime-baseline-editmode-ipc.xml` 与 `Logs/world-runtime-baseline-playmode.xml`。
- [x] 1.5 在实施前执行 `openspec validate phase1-world-runtime --strict` 与 `openspec validate --all --strict`；验证：两条命令退出 0 且无 warning，否则停止 Apply 并修正规划文档。

## 2. Core 程序集与世界时间模型

- [x] 2.1 创建 `Hearthvale.Core` Assembly Definition，目录为 `Assets/_Project/Scripts/Core/`，设置 `noEngineReferences: true`；验证：Unity 编译成功，asmdef 不引用 Unity 模块、World、Presentation、Editor 或测试程序集。
- [x] 2.2 实现只读 `WorldTimeSnapshot`、时间边界结果、时间事件契约和受限倍率契约，包含 Day、Hour、Minute、Second、FractionalSecond、TotalGameSeconds、IsPaused 与 TimeScale；验证：EditMode 测试覆盖默认 Day 1、08:00、1x、未暂停及快照派生字段一致性。
- [x] 2.3 实现纯 C# `WorldClock`，从 Day 1 00:00 起仅以一个 `double` 总秒数保存时间并使用 Kahan 补偿累计；验证：测试覆盖小数余量、长帧不截断、不同分帧方式最终时间一致和重复换算稳定性。
- [x] 2.4 实现边界预检、单调分钟索引扫描和逐边界结果生成，共享边界顺序固定为 Minute -> Hour -> Day，每个事件携带该边界自身的不可变快照；验证：Day 1 23:58 至 Day 2 00:02 产生 4 Minute、1 Hour、1 Day，顺序及快照正确。
- [x] 2.5 实现恰好分钟边界、边界前后微小浮点增量、连续多日推进和不同分帧事件序列一致性；验证：边界不重复、不提前、不遗漏，不使用 epsilon 比较，连续多日结果与单次等价。
- [x] 2.6 实现 Day `1..1,000,000` 可表示范围、单次最多 7 个游戏日、负值、非有限值、乘法溢出和超范围输入的提交前拒绝；验证：所有非法输入均在状态修改和事件发布前失败，输入不通过简单截断或静默丢弃处理。
- [x] 2.7 实现 `WorldTimeController` 的只读快照门面、受控 `Advance`、`SetPaused` 与 `SetTimeScale` 命令；验证：暂停不消费 real delta、恢复不补算、1x/2x/4x 比例正确、切换倍率不跳时。
- [x] 2.8 实现回调期当前状态语义与重入保护：推进先提交一次最终状态，事件回调读取 `CurrentSnapshot` 时看到本次 `Advance` 最终状态；推进期间 `Advance`、pause、scale 和任意时间状态修改均被拒绝；验证：EditMode 重入测试的可观察异常和状态不变断言通过。
- [x] 2.9 让 EditMode 测试程序集引用 `Hearthvale.Core`，并将新增纯 C# 测试放入现有测试程序集；验证：Unity EditMode 编译及新增用例通过，无空程序集或测试拆分。

## 3. 强类型 EventBus 与时间事件发布故障策略

- [x] 3.1 实现实例级 `TypedEventBus` 的 `Subscribe<TEvent>(Action<TEvent>)`、`Publish<TEvent>` 与 `IDisposable` 句柄，不使用静态注册表、字符串主题或继承扫描；验证：测试覆盖具体类型路由、无关类型不触发和实例隔离。
- [x] 3.2 记录 EventBus owner managed thread，并拒绝非 owner thread 的 Subscribe、Publish、取消订阅和 Bus Dispose；验证：后台线程操作不调用订阅者且产生可观察错误。
- [x] 3.3 实现发布前不可变订阅快照、发布期间新增仅下一次生效、发布期间取消当前快照仍执行且句柄此后失活；验证：测试记录调用顺序与发布后订阅状态。
- [x] 3.4 实现同类型相同 delegate 重复订阅拒绝且保留原订阅，派发按订阅顺序执行；验证：重复订阅报错且 handler 仅调用一次。
- [x] 3.5 实现同步 depth-first 重入发布；验证：测试记录 `A1、B1、B2、A2` 顺序并确认无异步排队。
- [x] 3.6 实现监听器异常隔离、`IEventErrorReporter` 诊断、reporter 自身失败聚合和全部监听器分发后抛出；验证：单监听器失败不阻断其余监听器，reporter 失败可见且后续事件仍可发布。
- [x] 3.7 实现发布期间 Dispose EventBus 的语义：当前快照完成、之后操作失败；以及 EventBus 与订阅句柄幂等 Dispose、全部句柄失活和旧实例隔离；验证：相关 EditMode 测试全部通过。
- [x] 3.8 实现 WorldTimeController 的逐事件发布与故障处理：状态只提交一次、每个已生成边界各尝试发布一次、单次发布失败不阻断后续边界、全部尝试后聚合抛出、不自动回滚、重放或重复发布；验证：测试确认失败后时间状态为最终值且每个边界最多发布一次。
- [x] 3.9 运行 Core、WorldClock 和 EventBus 的新增全部 EditMode 测试；验证：NUnit XML 显示新增用例零失败。

## 4. World 适配层、配置与生命周期

- [x] 4.1 创建 `Hearthvale.World` Assembly Definition，依赖 `Hearthvale.Core` 与 Unity Engine；验证：依赖方向为 World -> Core，无 Presentation、Editor 或测试反向引用。
- [x] 4.2 实现 `WorldTimeConfig` ScriptableObject，包含初始日期时间、每秒现实秒换算、允许倍率、单次推进上限、太阳颜色/强度/环境色/旋转采样所需配置；验证：配置字段可序列化、默认值产生 Day 1 08:00 且非法值在激活前被拒绝。
- [x] 4.3 实现配置与场景引用的完整验证，缺失或非法参考值产生包含对象路径和字段名的可见诊断；验证：失败初始化不创建时钟推进、不保留部分订阅、不让 UI 显示伪造运行值。
- [x] 4.4 实现 `WorldBootstrap` 每次 `OnEnable` 从配置创建全新会话并在 `Update` 中作为唯一正常 Village 时间推进所有者调用 `Advance(Time.unscaledDeltaTime)`；验证：只有一个 Bootstrap 产生推进，暂停时无消费。
- [x] 4.5 实现 `OnDisable`/场景卸载的确定性清理和再次启用时全新配置初始化；验证：旧 EventBus、UI 订阅、按钮监听和运行时引用失活，新会话从配置初始时间开始。
- [x] 4.6 实现重复 Bootstrap 检测和单场景唯一 owner：初始场景以稳定层级路径确定 owner，后续重复实例不能同时推进；验证：重复实例可见失败，原 owner 不中断，运行时实例计数唯一。
- [x] 4.7 实现仅支持单个独立 Village 场景及卸载/重载的限制；检测到不支持的 additive 组合时在推进前明确失败，不建设通用多场景框架；验证：单场景正常，additive 拒绝测试通过。
- [x] 4.8 实现 Unity `IEventErrorReporter` 适配器，仅记录事件类型、订阅诊断和非敏感异常摘要；验证：reporter 失败可观察且不吞掉原始 EventBus 异常。
- [x] 4.9 增加世界配置与生命周期相关 EditMode 测试或可测试夹具；验证：合法初始化、非法配置、重复所有者判定和生命周期清理均有实际覆盖。

## 5. 昼夜表现与权威时间映射

- [x] 5.1 实现 `DayNightCycle`，只采样权威 snapshot 并驱动主方向光、固定 NightFill、Trilight `RenderSettings` 与两盏批准局部 Point Light，不新增额外灯、Camera 或独立累计器；验证：00:00、06:00、08:00、12:00、18:00 有可辨识表现，08:00 与 12:00 局部灯关闭，NightFill 始终启用且固定强度 `0.3`。
- [x] 5.2 保持初始 Day 1 08:00 的既有温暖明亮基线、固定摄像机取景和唯一主方向光/主摄像机结构；验证：初始运行画面与基线构图一致，现有校验仍通过。
- [x] 5.3 实现日出、正午、黄昏、夜晚连续插值，并使用实际旋转/方向验证 23:59 至 00:00 的连续性；验证：Quaternion 或方向夹角低于接受阈值，不仅比较 Euler 数字。
- [x] 5.4 实现暂停冻结表现、预览不影响权威时间/暂停/倍率、预览不发布边界事件、退出预览立即按当前权威 snapshot 恢复；验证：相关 EditMode 或 PlayMode 测试通过。
- [x] 5.5 实现 DayNightCycle 初始化时捕获方向光、两盏局部灯与 RenderSettings 的完整基线，并在 shutdown 仅恢复该基线；验证：局部灯 enabled、颜色、强度、range、阴影与阴影强度恢复，重复 shutdown 幂等且不覆盖非 owner 状态。

## 6. Presentation 程序集、Debug UI 与 TMP 资源

- [x] 6.1 创建 `Hearthvale.Presentation` Assembly Definition，依赖 Core、World、UGUI、TextMeshPro 与 Input System；验证：依赖方向为 Presentation -> World -> Core，运行时不引用 Editor。
- [x] 6.2 实现 `RuntimeDebugUI`，显示 `AUTHORITATIVE | Day N | HH:mm | Nx`，并以独立文本显示 `PREVIEW | HH:mm` 或 `PREVIEW | OFF`；验证：权威时间与预览时间不会混淆。
- [x] 6.3 实现 Pause/Resume、1x/2x/4x、四个预览按钮与 Exit Preview，所有按钮通过 `Button.onClick` 调用受控运行时命令；验证：按钮标签、活动倍率和状态刷新正确。
- [x] 6.4 实现 UI 文本有界刷新、异常命令可见拒绝、初始化前不显示伪造运行值和 shutdown 后离线状态；验证：稳定暂停状态不无条件重写文本。
- [x] 6.5 实现 UI 订阅所有链及按钮监听的有主释放；验证：disable、unload、reload 后旧控件不能修改新 runtime 或已 disposed EventBus。
- [x] 6.6 创建场景 EventSystem 并使用 `InputSystemUIInputModule`；验证：项目保持 Input System only，运行时代码无旧 `Input` API。
- [x] 6.7 仅在必要时从 TextMeshPro `3.0.7` 官方 Essential Resources 导入最小资源；验证：记录来源、授权、目录、文件大小与所有 `.meta`，不导入 Examples & Extras 或额外字体。
- [x] 6.8 实现 `RuntimeScenePolicy` 精确 allowlist：自定义类型仅允许在批准层级，标准 UGUI/TMP/EventSystem 仅在 DebugCanvas/EventSystem 子树；验证：没有宽泛 `MonoBehaviour` 或任意 Hearthvale 类型豁免。

## 7. Editor 场景集成与工具兼容

- [x] 7.1 创建幂等 Editor 安装工具，通过 Unity Editor API 创建或复用 `Village/WorldRuntime`、`Village/DebugCanvas`、`Village/EventSystem`、配置资产和引用；验证：重复执行不删除、覆盖或重复创建。
- [x] 7.2 幂等创建或复用 `Village/Lighting/NightLights` 下两盏固定命名 Point Light，并将配置、Bootstrap、DayNightCycle、方向光、局部灯数组、Debug UI、Canvas 文本与按钮引用完整保存到 Village 场景；验证：关闭并重开场景后所有引用非空、无重复且类型正确。
- [x] 7.3 修改 `VillageArtVillageBuilder` 的运行时组件 preflight，仅接受精确 allowlist，同时保留原有美术、材质、碰撞、道路、SafetyBoundary 和摄像机所有权检查；验证：重复 Build Art Village 不改动运行时子树和配置引用。
- [x] 7.4 修改 `VillageArtVillageValidator`，使用同一精确 allowlist，检查总灯光数为 4、恰好两盏启用 Directional Light（主光与 NightFill）和精确两盏批准 Point Light 的路径/类型/引用；NightFill 必须 enabled、Directional、无阴影且强度固定 `0.3`，保留 `RenderSettings.sun`、Soft Shadows、Trilight、fog 关闭、唯一主摄像机、FOV 45、固定斜俯视与零摄像机控制器检查，移除运行时动态主光参数/局部灯 enabled 强度/环境色冻结断言；验证：合法场景通过，缺失批准灯、任何额外 Directional/Point/Spot/Rect Light、错误路径或未批准脚本失败。
- [x] 7.5 正确增加 Editor asmdef 对 Core、World、Presentation 的依赖，不引入运行时对 Editor 的反向引用；验证：Unity 编译成功且 asmdef 依赖图无循环。

## 8. 既有测试与 Validator 回归

- [x] 8.1 更新 PlayMode `VillageSmokeTests`，以精确 allowlist 替换“Village 内无任何 MonoBehaviour”，并保留原有区域、材质、碰撞、出生点、唯一主方向光和主摄像机检查；验证：合法场景通过，临时未批准脚本及错误层级被报告具体对象。
- [x] 8.2 更新或新增 `VillageArtToolingTests`，验证第二次 Build 不改变含 World Runtime 的正式场景对象计数、运行时引用和既有美术签名；验证：Build 回归与幂等测试通过。
- [x] 8.3 按实际冲突最小更新 `VillageLayoutTests`，保留地图、道路、碰撞、空间锚点、Prefab、材质、URP、Build Settings 与第三方资产检查；验证：仅放宽与动态灯光直接冲突的断言，其他回归不被弱化。
- [x] 8.4 增加 allowlist 与 Validator 独立 EditMode 测试，覆盖批准类型/层级、非批准 Hearthvale 类型、非批准层级和运行时动态灯光参数；验证：不允许宽泛组件豁免。
- [x] 8.5 运行完整 EditMode 测试套件；验证：保存 NUnit XML 与日志，实际统计通过/失败/跳过，任何失败修复后重跑。
- [x] 8.6 运行完整 PlayMode 测试套件；验证：保存 NUnit XML 与日志，实际统计通过/失败/跳过，任何失败修复后重跑。

## 9. PlayMode 集成、重载与失败路径

- [x] 9.1 增加 Village 运行时 PlayMode 测试，覆盖默认 08:00 初始化、真实 `unscaledDeltaTime` 推进、暂停/恢复、1x/2x/4x、UI 文本同步、主方向光与两盏局部灯随权威 snapshot 更新、NightFill 固定不变，以及唯一 Runtime owner/UI/DayNight 实例；验证：PlayMode 通过。
- [x] 9.2 增加四个预览时刻 PlayMode 测试，覆盖 `PREVIEW` 与时 Preview 文本、权威时间不变、正常边界事件计数不变、预览替换和 Exit Preview 恢复；验证：PlayMode 通过。
- [x] 9.3 增加实际按钮事件路径测试，通过 `Button.onClick.Invoke()` 或等价 UI 事件路径操作 Pause/Resume、1x/2x/4x、四个预览和 Exit Preview；验证：不只直接调用业务方法。
- [x] 9.4 增加 Village 单场景卸载/重载 PlayMode 测试，覆盖旧订阅失效、无重复 UI/时钟、主光/NightFill/两盏局部灯及 RenderSettings 完整基线恢复、新场景正常推进；验证：旧 EventBus 发布不能触达新 UI。
- [x] 9.5 增加初始化失败 PlayMode 测试，使用缺失配置或关键引用的测试夹具，确认无部分激活订阅、无伪造运行值、日志含对象路径/字段名；验证：不通过关闭全局日志或静默异常。
- [x] 9.6 增加不支持 additive 组合的 PlayMode 测试，确认第二个场景存在时 Bootstrap 推进前失败且不创建竞争 owner；验证：显式 unsupported-combination 诊断可见。

## 10. 场景、截图与最终审计

- [x] 10.1 关闭并重开 Village，检查 WorldRuntime、DebugCanvas、EventSystem、配置资产和全部序列化引用；验证：无 Missing Reference，AssetDatabase 全量刷新成功，场景 GUID 与 Build Settings 不变。
- [x] 10.2 执行 Village Validator 并保存实际报告；验证：退出 0，保留原有区域、道路净宽、建筑净距、出生点、材质、纹理、Prefab、空间锚点与 SafetyBoundary 结果。
- [x] 10.3 连续执行 Build Art Village 回归和幂等性验证；验证：第二次执行不删除、覆盖或重复创建运行时对象/资产/引用，场景 SHA-256 稳定。
- [x] 10.4 审计最终 Git diff、未跟踪文件、`.meta` 完整性、场景 GUID、Build Settings、包 manifest/lock 与 ProjectSettings；验证：无 API Key、凭证、数据库、存档、日志或临时截图进入提交候选，Unity/依赖版本未升级，Enter Play Mode Options 未修改。
- [ ] 10.5 生成实际 Unity Game View 截图：Day 1 08:00、00:00、06:00、12:00、18:00、暂停与视觉预览；验证：每张图明确标注实际权威游戏时间与视觉预览时间，Preview 状态显示 `PREVIEW`，且夜间截图使用本轮最低补光与局部灯修复后的版本。
- [ ] 10.6 在 Unity Editor Game View 实际点击 Pause/Resume、倍率和预览按钮，观察 23:59 至 00:00 午夜连续性；验证：Console 无异常，不以 batch mode 或直接业务方法替代按钮交互验收。
- [x] 10.7 在完成自动化后停止并报告，等待用户人工验收；当时未执行 Archive、commit 或 push，且最终报告列出修改文件、实际验证、未验证项、已知限制与建议下一步。用户随后于 2026-12-09 另行明确授权带 carryover 警告归档。
- [x] 10.8 生成仓库外源码审核报告 `D:\codes\Unity\Hearthvale-WorldRuntime-Review\.md`，包含所有新增 Core 源码、Bootstrap/DayNightCycle/RuntimeDebugUI/WorldTimeConfig 原文、asmdef、时间/EventBus/生命周期测试源码、Builder/Validator 修改摘要、验证结果、限制及变更清单，且不收集凭证或敏感信息。

## 11. 夜间最低可见度与局部照明补充

- [x] 11.1 扩展 `WorldTimeConfig` 与正式配置资产，增加可验证的 `LocalLightIntensity` 采样：00:00 `1.00`、06:00 `0.20`、08:00 `0`、12:00 `0`、18:00 `0.35`；同步提高 00:00 Trilight 最低补光，保持 08:00 原方向光与环境基线不变；验证：配置校验拒绝非有限或超出 `0..1` 的值，资产与默认值一致；最终 EditMode `117/117` 通过。
- [x] 11.2 扩展 `DayNightCycle` 以验证并驱动恰好两盏批准 Point Light，按保存基线强度乘采样系数设置实际强度与 enabled，Preview 共用同一局部灯表现，Shutdown 恢复每盏灯完整基线；同时验证固定 NightFill 并保持其 enabled、Directional、无阴影与强度 `0.3`；验证：EditMode 覆盖 00/06/08/12/18、Preview 进出和重复 Shutdown 幂等，最终 EditMode `117/117` 通过。
- [x] 11.3 扩展 `WorldRuntimeVillageInstaller` 幂等创建或复用固定 NightFill、Bonfire 与 Lantern，配置 NightFill 为 enabled、Directional、无阴影、强度 `0.3`，配置两盏 Point Light 暖色/range/无阴影/初始 disabled 并写入 `localLights`，保留场景保存和 `.meta` 引用稳定；验证：连续安装不重复、不删除已有批准灯，Build Art Village 两次前后场景 SHA-256 均为 `FC196BB3F2AB4D95660857FAA1B1361CE33A7C5F712DB287B8E3901DDAA58CB5`。
- [x] 11.4 扩展 Village Validator 和 Policy 测试，精确要求四灯结构并拒绝缺失批准灯、错误路径/类型、任何额外 Directional/Point/Spot/Rect Light 和宽泛 Light 豁免；验证：合法四灯结构通过，所有结构变异失败并报告对象，最终 EditMode `117/117` 通过。
- [x] 11.5 扩展 `WorldRuntimeSceneIntegrityTests`、`DayNightCycleTests` 与 `WorldTimeRuntimeTests`；验证：关闭重开保留主光、NightFill 与两盏局部灯的完整引用，配置采样、固定 NightFill、局部灯插值与基线恢复覆盖实际通过；场景关闭重开专项测试 1/1 通过。
- [x] 11.6 扩展 PlayMode 集成测试，通过实际 Preview/Exit Preview/Pause 按钮路径验证 00:00 开灯、12:00 关灯、退出预览恢复权威表现、重载恢复局部灯基线；验证：最终 PlayMode 7/7 通过，0 失败。
- [x] 11.7 重跑 Unity 编译、全部 EditMode/PlayMode、Village Validator、Build Art Village 两次 SHA、场景关闭重开、`.meta`/GUID/Git 范围与 OpenSpec strict validation；验证：编译退出 0、EditMode `117/117`、PlayMode `7/7`、Validator Builder 前后 PASS、场景 SHA-256 稳定为上述值，Unity/依赖版本和 Enter Play Mode Options 未改变；证据见 `docs/evidence/phase1-world-runtime/AUTOMATED_VALIDATION.md`。
- [ ] 11.8 更新 Game View 证据说明，区分权威时间、视觉预览时间、暂停和倍率，并在用户提供新版夜间截图后完成人工视觉检查；验证：旧全黑截图仅保留为修复前证据，不作为验收结果。

## 12. NightFill 四灯补充与归档授权

- [x] 12.1 新增 `Village/Lighting/NightFill`，作为始终启用、Directional、无阴影且固定强度 `0.3` 的补光；Preview 与权威表现均不修改其固定参数；验证：`DayNightCycleTests`、场景完整性测试和 PlayMode 覆盖其固定行为与重载恢复。
- [x] 12.2 将 `RuntimeScenePolicy`、`VillageArtVillageBuilder` 与 `VillageArtVillageValidator` 统一为精确四灯契约：主光、NightFill、Bonfire、Lantern；任何额外 Directional/Point/Spot/Rect Light、错误路径或错误类型均拒绝；验证：Policy/Validator 回归与合法场景通过。
- [x] 12.3 重跑最终验证；验证：Unity 编译退出 0，EditMode `117/117`、PlayMode `7/7`、Validator Builder 前后 PASS（1698 Transforms）、Builder 两次 SHA-256 均为 `FC196BB3F2AB4D95660857FAA1B1361CE33A7C5F712DB287B8E3901DDAA58CB5`。
- [x] 12.4 记录 PlayMode 证据限制：NUnit XML 为 `7/7` 通过；原 PlayMode 进程未正常退出而被手动停止，补加 `-quit` 的后续进程正常退出但测试未重新执行，不将最后一次进程退出描述为已重跑测试成功。
- [x] 12.5 记录用户于 2026-12-09 明确授权归档；`10.5`、`10.6`、`11.8` 的人工截图、实际按钮交互与最终夜间视觉验收仍未完成，作为归档后 carryover 警告保留。
## Workflow follow-up

- 用户已于 2026-12-09 明确授权将 `phase1-world-runtime` Delta 同步到正式 Specs 并归档 Change；人工 Game View 与按钮交互验收保留为 carryover 警告，不得伪报完成。
- 本轮不创建 `phase1-player-controller` 或 `phase1-camera-system` Change。
- 保留 Phase 1 原有退出条件，包括居民/观察模式切换和 Windows 构建验证。
- 仅在用户明确授权后执行 Git commit 与 push；本任务清单不包含该授权。
