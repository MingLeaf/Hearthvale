# Tasks

## 1. 人工批准与基线冻结

- [ ] 1.1 取得人工对 Proposal、Specs、Design 的批准，并明确接受本 Change 暂不包含 ROADMAP 中的居民移动与观察模式摄像机；验证：在 Change 工作记录中保存批准结论、批准日期与范围确认，未获批准时不得开始后续任务。
- [ ] 1.2 记录 Apply 前 Git 基线，包括分支、HEAD、工作区状态、相对 upstream 差异和 Change 外未提交文件；验证：在 Apply 证据文件中保存 `git status --short`、`git rev-parse HEAD`、`git rev-list --left-right --count origin/main...HEAD` 的原始输出。
- [ ] 1.3 冻结 Village 与工程基线，包括场景 GUID `48d50c9e36743b5478872439d8aacf31`、唯一 Build Settings 场景、场景根层级、唯一主摄像机、唯一方向光、灯光局部变换及 `RenderSettings` 值；验证：通过只读场景检查脚本输出上述对象路径与值，并与人工批准的基线证据逐项比对。
- [ ] 1.4 执行现有 EditMode 与 PlayMode 基线测试并保存 NUnit XML 和日志；验证：两个测试平台均以成功退出码结束，实际通过/失败/跳过数量写入证据，不使用历史计数替代本轮结果。
- [ ] 1.5 在开始实现前重新执行 `openspec validate phase1-world-runtime --strict` 与 `openspec validate --all --strict`；验证：两条命令均退出 0 且无 warning，否则停止 Apply 并修正规划文档。

## 2. Core 程序集与世界时间模型

- [ ] 2.1 创建 `Hearthvale.Core` Assembly Definition，目录为 `Assets/_Project/Scripts/Core/`，设置 `noEngineReferences: true`；验证：Unity 编译成功，且 asmdef 中不存在 Unity 模块引用或对 World、Presentation、测试程序集的依赖。
- [ ] 2.2 实现只读 `WorldTimeSnapshot`、时间边界结果、允许倍率常量和时间事件契约，包含 Day、Hour、Minute、Second、FractionalSecond、TotalGameSeconds、IsPaused 与 TimeScale；验证：EditMode 测试覆盖默认 Day 1、08:00、1x、未暂停及 snapshot 字段一致性。
- [ ] 2.3 实现纯 C# `WorldClock`，从 Day 1 00:00 起使用单一 `double` 总游戏秒、Kahan 补偿累计和推进前分钟索引扫描；验证：EditMode 测试覆盖小数累计不丢余量、单次与多次推进等价、结果在批准容差内。
- [ ] 2.4 实现跨分钟、整点、午夜和多日边界生成，单次长推进逐边界返回且顺序为 Minute、Hour、Day；验证：EditMode 测试断言每个跨越边界恰好一次、午夜共享边界顺序正确、多日和长帧无跳过。
- [ ] 2.5 实现纯 C# `WorldTimeController` 的 `Advance`、`SetPaused`、`SetTimeScale` 和只读 snapshot 门面，暂停时不消费 real delta，恢复后不补算；验证：EditMode 测试覆盖暂停冻结、恢复不追赶、1x/2x/4x 推进比例及切换倍率不跳时。
- [ ] 2.6 实现非法输入拒绝：负值、NaN、无限 real delta 及非 1/2/4 倍率在状态变化和事件发布前失败；验证：EditMode 测试断言抛出可观察异常或返回明确失败，snapshot 与订阅事件计数均不变。
- [ ] 2.7 让测试程序集引用 `Hearthvale.Core`，将新增纯 C# 测试放入现有 EditMode 测试程序集；验证：Unity EditMode 测试运行新增用例全部通过，且无测试程序集拆分或空程序集。

## 3. 强类型 EventBus

- [ ] 3.1 实现实例级 `TypedEventBus` 的 `Subscribe<TEvent>(Action<TEvent>)`、`Publish<TEvent>` 与 `IDisposable` 句柄，不使用静态注册表、字符串主题或事件继承扫描；验证：EditMode 测试覆盖具体类型路由、无关类型不触发及无全局实例 API。
- [ ] 3.2 记录 EventBus owner managed thread，并拒绝后台线程的 Subscribe、Publish 与取消操作；验证：EditMode 线程测试断言后台发布不调用订阅者且产生可观察错误。
- [ ] 3.3 实现发布时不可变快照、发布期间新增下一轮生效、发布期间取消当前快照仍执行但句柄立即失活；验证：EditMode 测试分别记录调用顺序和发布后订阅状态。
- [ ] 3.4 实现同类型相同 delegate 重复订阅拒绝且保留原订阅，派发按订阅顺序执行；验证：EditMode 测试断言重复调用报错且 handler 只调用一次。
- [ ] 3.5 实现同步重入的 depth-first 顺序，内层发布完整结束后恢复外层快照；验证：EditMode 测试记录 A1、B1、B2、A2 顺序并断言无排队延迟。
- [ ] 3.6 实现监听器异常隔离和带事件/订阅诊断的 `IEventErrorReporter`；当 reporter 自身失败时，完成全部监听器分发后聚合抛出；验证：EditMode 测试覆盖单个监听器失败不影响其余监听器、全部失败均上报及 reporter 失败可见。
- [ ] 3.7 实现 EventBus 与订阅句柄的幂等 Dispose，清理并失活全部订阅；验证：EditMode 测试重复 Dispose 不抛错，旧句柄不再生效，新 EventBus 实例不接收旧实例事件。

## 4. World 配置、采样与时序生命周期

- [ ] 4.1 创建 `Hearthvale.World` Assembly Definition，仅依赖 `Hearthvale.Core` 与 Unity Engine 模块，禁止引用 Presentation；验证：Unity 编译成功且 asmdef 依赖方向符合 `World -> Core`。
- [ ] 4.2 实现 `WorldTimeConfig` ScriptableObject，包含初始 Day/Hour/Minute、基础流速、支持倍率、太阳方向、颜色、强度、Trilight、环境强度与阴影参数；验证：EditMode 测试断言默认初始时间 Day 1、08:00 与 60 游戏秒/现实秒。
- [ ] 4.3 实现配置验证，拒绝越界日期时间、非正或非有限流速、缺失/空 Gradient 或 AnimationCurve、不连续循环端点以及缺失灯光/场景引用；验证：EditMode 参数化测试覆盖每类非法配置并断言激活前失败、无替代硬编码值。
- [ ] 4.4 实现无状态昼夜采样函数，以归一化 `0..1` 日进度返回方向、颜色、强度和 Trilight 值，并保证归一化 0 与 1 连续；验证：EditMode 测试覆盖 00:00、06:00、12:00、18:00 结果互异、端点连续和 08:00 基线。
- [ ] 4.5 创建默认 `WorldTimeConfig` 资产及其 `.meta`，保存批准初始参数与人工调色后的默认渐变/曲线；验证：AssetDatabase 加载成功、GUID 稳定、配置通过全部验证测试且未被写入忽略目录。
- [ ] 4.6 实现 `WorldBootstrap` 的 `Awake` 校验与单实例激活：成功时创建唯一 EventBus、`WorldTimeController` 和 DayNight 驱动，失败时输出对象路径/字段名并清理已创建订阅；验证：PlayMode 或 EditMode 测试覆盖有效配置只激活一次、缺失引用不推进且无半激活对象。
- [ ] 4.7 实现 `WorldBootstrap.Update` 使用 `Time.unscaledDeltaTime` 推进，不读取或修改 `Time.timeScale`；验证：PlayMode 测试在 `Time.timeScale` 变化时仍按未缩放时间推进，且 clock 推进比例符合配置。
- [ ] 4.8 实现 `OnDisable`/`OnDestroy` 幂等清理 controller、EventBus、子订阅与实例引用，并恢复捕获的灯光和 `RenderSettings` 基线；验证：Unity 测试连续执行两次关闭无异常，场景重载不保留旧实例状态。

## 5. DayNightCycle 昼夜表现

- [ ] 5.1 实现 `DayNightCycle` 仅读取 `WorldTimeController` 的权威 snapshot，并更新现有 `Village/Lighting/Directional Light` 的局部旋转、颜色和强度以及 Trilight 环境值；验证：PlayMode 测试推进同一 snapshot 得到配置采样值，且方向光仍唯一、`RenderSettings.sun` 仍绑定该灯。
- [ ] 5.2 在首次驱动前捕获灯光变换、颜色、强度、`RenderSettings` ambient 与 reflection 基线，关闭或卸载时恢复；验证：PlayMode 测试比较驱动前后基线，关闭后数值在批准容差内恢复。
- [ ] 5.3 实现暂停时仅按 snapshot 采样、不自行累计时间；验证：PlayMode 暂停后推进真实时间，灯光与环境值保持不变，恢复后从当前权威时间继续。
- [ ] 5.4 实现视觉预览覆盖：仅接受 00:00、06:00、12:00、18:00，不修改 clock、pause、scale，不发布时间事件；非法预览时间可见拒绝并保持当前表现；验证：PlayMode 测试记录预览前后 snapshot 与边界事件数，并验证 Exit Preview 立即恢复权威采样。
- [ ] 5.5 确保午夜与跨日表现连续，不新增第二盏灯、GI、天气、粒子或后处理体积；验证：PlayMode 测试推进 23:59 至 00:01 断言采样差值在批准容差内，场景检查仍只有一个启用方向光。

## 6. Presentation 程序集与 Runtime Debug UI

- [ ] 6.1 创建 `Hearthvale.Presentation` Assembly Definition，依赖 `Hearthvale.Core`、`Hearthvale.World`、UGUI、TextMeshPro 与 Input System；验证：Unity 编译成功且 Core、World 均不反向引用 Presentation。
- [ ] 6.2 在确认工程缺少 TMP Settings/Font Asset 后，从 TextMeshPro `3.0.7` 官方包最小导入 Essential Resources，仅保留运行时所需 Settings、LiberationSans SDF 字体及相关材质/着色资源；验证：记录实际导入文件、体积和 `.meta`，确认未导入 Examples & Extras、未新增外部 TTF/OTF 或包依赖。
- [ ] 6.3 实现 `RuntimeDebugUI` 状态文本 `Day N | HH:mm | Nx` 与 Pause/Resume、1x、2x、4x、Preview 00/06/12/18、Exit Preview 控件绑定；验证：PlayMode 测试在默认配置下读取到 `Day 1 | 08:00 | 1x`，控件可调用对应命令。
- [ ] 6.4 实现显示状态变化检测，仅在 day、minute、scale、pause 或 preview 显示状态变化时更新文本，暂停时 UI 仍可操作；验证：PlayMode 测试统计稳定暂停帧的文本赋值次数不增长，状态变化后各刷新一次。
- [ ] 6.5 实现 RuntimeDebugUI 在启用时订阅必要事件、禁用/销毁时释放句柄和对象引用，启动失败时不显示伪造运行值；验证：PlayMode 测试覆盖正常运行显示、失败启动无 stale UI、关闭后旧控件不再修改已释放运行时。
- [ ] 6.6 为 UI 可测试逻辑增加不依赖具体视觉布局的纯 C# 状态格式化/同步测试；验证：EditMode 测试覆盖 1x/2x/4x、午夜换日、暂停与预览标记文本，且无每帧字符串拼接路径。

## 7. Village 场景最小挂接

- [ ] 7.1 通过有限 Unity Editor 工具或 Inspector 在 Village 下创建唯一 `Village/WorldRuntime` 子树，包含 `WorldBootstrap`、`DayNightCycle`、`EventSystem`、`DebugCanvas`，并只序列化配置、现有方向光和 UI 引用；验证：只读场景检查输出精确层级与组件，配置引用可加载，场景 GUID 仍为 `48d50c9e36743b5478872439d8aacf31`。
- [ ] 7.2 在 `DebugCanvas` 下创建批准的最小 UGUI/TMP 控件并绑定 `RuntimeDebugUI`，在 `EventSystem` 上使用现有 `InputSystemUIInputModule`；验证：PlayMode 打开 Village 后按钮可交互、EventSystem 唯一、DebugCanvas 唯一且标准 UI 组件仅位于批准子树。
- [ ] 7.3 验证场景变更仅限运行时根、配置引用、DebugCanvas/EventSystem 与必要序列化字段，不修改建筑、道路、Prefab、材质、空间锚点、SafetyBoundary、摄像机局部变换或冻结美术；验证：Apply 前后场景对象/组件清单与对白名单外资源的 Git diff 均为空，人工复核 diff 无 Unity YAML 手工拼接。
- [ ] 7.4 检查所有新增资源均有稳定 `.meta`、场景引用无丢失脚本、Console 无 Missing Reference；验证：重新打开工程并加载 Village 后 Console 为零编译错误、零 Missing Script、零 Missing Reference，AssetDatabase 全量刷新成功。

## 8. Validator 与既有测试兼容演进

- [ ] 8.1 更新 PlayMode `VillageSmokeTests`，将“Village 内无任何 MonoBehaviour”改为精确 allowlist：自定义代码仅允许 `WorldBootstrap`、`DayNightCycle`、`RuntimeDebugUI` 位于 `Village/WorldRuntime` 批准层级，标准 UGUI/TMP/EventSystem 组件仅允许 DebugCanvas/EventSystem 子树；验证：合法 Village 通过，临时插入未批准 MonoBehaviour 的测试夹具被拒绝并报告对象路径。
- [ ] 8.2 更新 `VillageArtVillageValidator`，保留唯一方向光、`RenderSettings.sun`、Soft Shadows、Trilight、fog 关闭、唯一主摄像机、FOV 45、固定斜俯视和零摄像机控制器检查，但移除运行时可变灯光旋转/颜色/强度/环境值的冻结断言；验证：Validator 对批准 Village 退出 0，对缺失灯、第二盏灯、控制器摄像机或未批准脚本仍失败。
- [ ] 8.3 按实际需要更新 `VillageLayoutTests` 等 EditMode 回归，保持地图尺寸、道路、碰撞、空间锚点、Prefab、材质、URP、Build Settings 与第三方资产约束不变；验证：仅修改与 World Runtime allowlist 或动态灯光直接冲突的断言，其他原有测试文件 diff 为空。
- [ ] 8.4 为 Validator 的 allowlist 和动态灯光行为增加独立 EditMode 测试，防止未来放宽成“任意 Hearthvale 类型”或“任意 MonoBehaviour”；验证：测试包含批准类型通过、非批准 Hearthvale 类型失败、非批准层级失败及动态灯光参数不再触发冻结错误。
- [ ] 8.5 运行现有 EditMode 与 PlayMode 完整套件，确认没有删除或弱化无关回归；验证：保存 NUnit XML 与日志，列出通过/失败/跳过实际数量，任何失败均修复后重跑。

## 9. PlayMode 集成与场景重载

- [ ] 9.1 增加 Village 运行时集成 PlayMode 测试，覆盖默认 08:00 初始化、真实 `unscaledDeltaTime` 推进、暂停/恢复、1x/2x/4x、UI 文本同步和灯光随权威 snapshot 更新；验证：测试在 Unity PlayMode 下通过，并断言只存在一个时钟、一个 EventBus、一个 DayNight 驱动和一个 Debug UI。
- [ ] 9.2 增加四个预览时刻的 PlayMode 测试，覆盖 `PREVIEW` 显示、权威时间不变、正常边界事件不发布、预览替换/退出恢复；验证：测试记录 snapshot、事件计数和灯光采样并全部符合 Spec。
- [ ] 9.3 增加 additive 加载、卸载、重新加载 Village 的 PlayMode 测试，覆盖旧订阅失效、无重复 UI/时钟、灯光与 `RenderSettings` 基线恢复及新场景正常推进；验证：重载后旧 EventBus 发布不能触达新 UI，场景中批准运行时实例计数各为 1。
- [ ] 9.4 增加初始化失败 PlayMode 测试，使用缺失配置或缺失关键引用的测试夹具，确认无部分激活订阅、无 UI 伪造运行值、Console 含对象路径/字段名诊断；验证：测试通过且不依赖关闭全局日志或静默异常。
- [ ] 9.5 在 Change 内记录 World Runtime 最小使用说明，包括配置位置、场景层级、调试 UI 控件、允许倍率和不进入存档的行为边界；验证：文档中的对象路径与最终场景一致，按文档操作可在 Unity Play Mode 中打开 Village 并观察时间推进。

## 10. 人工 Unity 验收与交付报告

- [ ] 10.1 在 Unity Editor Game View 实际检查 Village 初始 08:00 画面、1x/2x/4x、暂停/恢复、四个视觉预览、Exit Preview 和 23:59 至 00:00 午夜过渡；验证：保存实际截图或录屏路径与人工检查记录，Console 无异常，不用文档预期描述替代实测。
- [ ] 10.2 在单次 Unity 会话中重跑编译、全部 EditMode、全部 PlayMode、Village Validator 与场景重载检查；验证：记录每条命令、退出码、测试 XML 汇总和实际画面证据，失败项修复后重跑至全部通过。
- [ ] 10.3 检查最终 Git diff、未跟踪文件、`.meta` 完整性、场景 GUID、Build Settings、包 manifest/lock 与 ProjectSettings 是否仅含本 Change 批准修改；验证：保存 `git status --short` 与关键 diff 摘要，确认无 API Key、数据库、存档、日志或临时截图进入提交候选。
- [ ] 10.4 按仓库规范提交最终报告，至少列出修改文件、实际执行验证及结果、未验证项/遗留问题/风险和建议下一步，并明确本轮是否仍为 Proposal、是否已进入 Apply；验证：报告中的完成声明均能对应到本轮实际命令输出、测试 XML 或 Game View 证据。

## Workflow follow-up

- 仅在人工验收通过且获得归档批准后，将 `phase1-world-runtime` Delta 同步到正式 Specs 并归档 Change。
- 仅在用户明确授权后执行 Git commit 与 push；本任务清单不包含破坏性 Git 操作。
- 将 ROADMAP 中居民移动与观察模式摄像机作为后续独立 Change 处理，不在本 Change 中标记完成。