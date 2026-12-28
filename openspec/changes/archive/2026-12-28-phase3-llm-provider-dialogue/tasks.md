# Tasks

## 1. 纯 C# 程序集、契约与确定性 Mock

- [x] 1.1 确认人工已批准本 Change 的 Proposal/Design/Specs/Tasks 且批准范围未变化；用 `git status --short`、`openspec list` 与 `docs/ROADMAP.md` 复核工作树和活跃 Change，批准前不得修改实现文件
- [x] 1.2 新增 `Assets/_Project/Scripts/LLM/Hearthvale.LLM.asmdef`、程序集测试可见配置和 `Assets/_Project/Scripts/LLM/` 基础文件，并在 Presentation/EditMode/PlayMode 测试 asmdef 中加入引用；用程序集合同测试验证 `noEngineReferences=true` 且只引用 `Hearthvale.Core`
- [x] 1.3 实现不可变 Provider 请求/响应、来源类型、固定对话选项映射、失败分类、请求关联元数据与 `ILLMProvider` 契约，确保 Provider 请求只含显示名、职业、选项/固定玩家台词、尝试序号和通用校验反馈；以 EditMode 合同测试验证不含历史/记忆/好感度/其他 NPC/世界快照
- [x] 1.4 实现确定性 `MockLLMProvider` 的四个固定选项默认模板、Provider 实例内循环变体和 `continue`/`leave` 行为；以 EditMode 测试验证相同调用序列输出一致、Mock 来源可识别、询问不承诺委托、告别只返意图
- [x] 1.5 为 `MockLLMProvider` 增加仅测试使用的有序脚本注入（门控/延迟、超时协作、异常、非法载荷、合法载荷与脚本耗尽失败）；以 EditMode 测试验证按序消费、取消协作和额外调用可见失败
- [x] 1.6 运行 `Hearthvale.LLM` 契约与 Mock 定向 EditMode 测试，记录总数/通过/失败/跳过/耗时与日志路径；修复本组首个因果错误后重跑至通过

## 2. 结构化解析、一次修复与每 NPC 内存历史

- [x] 2.1 实现无第三方 JSON 依赖的平面 `{text,intent}` 解析与校验器，覆盖 4,096 原始上限、精确字段/类型/意图、名字前缀清理、1–200 文本元素、控制/换行、ASCII/中文括号与星号动作拒绝；以 EditMode 表驱动测试覆盖每个校验错误码
- [x] 2.2 实现同一 NPC 最近三条成功 NPC 台词的规范化完全重复检测（大小写不敏感、忽略空白/标点/符号，不做语义相似度）；以 EditMode 测试验证重复、窗口外记录和语义不同文本
- [x] 2.3 实现校验失败的一次修复流水线：仅解析/校验错误可发起第二次 Provider 调用，共用同一超时预算并附加通用反馈；以 EditMode 测试验证首次修复成功只提交一次、二次非法为 `InvalidOutput`、Provider 不可用/超时/取消/意外异常不自动重试
- [x] 2.4 实现每 NPC 隔离的 `DialogueConversationStore` 与不可变消息模型（唯一 ID、说话者、文本、意图、来源 Provider/类型、权威时间和失败字段，最多 64 条）；以 EditMode 测试验证两 NPC 隔离、上限淘汰、失败不是 NPC 发言和空状态
- [x] 2.5 在纯 C# 测试中复现点击、替代取消与完成提交状态转移，验证每次新请求只产生一个 pending、旧修订/旧请求/重复结果不提交、Provider 输入仍不含历史；运行定向 EditMode 并记录结果

## 3. 异步调度器、主线程边界与生命周期

- [x] 3.1 实现 FIFO 队列、默认并发上限 2、排队上限 8 和第 11 个请求即时 `QueueFull`；以 EditMode 门控测试验证活动调用数、排队顺序和拒绝不覆盖已接受请求
- [x] 3.2 实现从请求被接受起算的 5 秒总超时与可注入 `ILLMDelay`（生产 `Task.Delay`、测试手动触发），覆盖排队与修复尝试；以 EditMode 测试验证到期只结算一次、取消底层调用且无需真实睡眠
- [x] 3.3 实现排队/运行取消、异常分类（不可用/意外/非法输出等）和幂等 Dispose，确保后台仅入完成队列、所有者为唯一排空线程且每帧最多取 4 条；以 EditMode 测试验证取消令牌、迟到结果、Dispose 后零交付和非所有者排空拒绝
- [x] 3.4 验证超时/取消/Provider 完成竞争时首个终态获胜，非协作 Provider 在真正退出前保持并发槽占用；以 EditMode 确定性门控测试覆盖先后顺序与队列超时可见性
- [x] 3.5 运行 `Hearthvale.LLM` 相关全部 EditMode 测试，记录总数/通过/失败/跳过/耗时与 XML/日志路径；修复本组发现的第一因果错误后再继续

## 4. Presentation 控制器、精确策略与场景接线

- [x] 4.1 从 `NpcRosterView` 移除禁用对话按钮、内部历史列表、硬编码空状态及对应序列化字段，仅保留名册/详情/观察对焦，并暴露当前选中 NPC 身份的最小只读解析；同时明确初始 `historyText = "暂无对话记录"` 与四个按钮 `interactable` 由 `NpcDialoguePanelController.OnEnable` 负责。改写 `NpcRosterContractTests` 中对应占位断言：不删除测试，新增/更新为控制器启用后按钮可交互、历史初始空状态、四按钮标签顺序且无自由文本；运行名册/策略定向测试确认无回归
- [x] 4.2 新增 `NpcDialoguePanelController`，在主线程绑定四个既有 Button、创建会话运行时、提交请求并每帧有界排空完成队列；实现 selected/revision/pending 缓存、最新 3 个显示位置、`MOCK`/Provider/意图/失败/重试文本与场景卸载 Dispose，稳定帧不拼接或写 TMP
- [x] 4.3 为控制器增加测试程序集可见的 Provider/延迟/参数替换与只读历史/计数观察点，不暴露正式运行 API；以测试验证注入不改变默认正式 Mock 路径
- [x] 4.4 在 `RuntimeScenePolicy` 中加入 `NpcDialoguePanelController -> Village/DebugCanvas/NpcRosterPanel` 精确路径并更新 `RuntimeScenePolicyTests`/`NpcRosterContractTests`，以负向测试验证错误路径和额外未批准组件被拒绝
- [x] 4.5 通过 Unity Editor/MCP 仅修改 `Assets/_Project/Scenes/Village.unity` 的现有 `NpcRosterPanel`：挂载控制器并绑定名册、只读世界时间/身份源、历史文本和四个既有按钮；刷新并读取 Console，确认无编译错误、无 Missing Script/引用且未改 Prefab/字体/头像/项目设置
- [x] 4.6 运行场景合同与策略定向测试，确认按钮中文顺序仍为“打招呼/闲聊/询问/告别”、按钮在有效身份与时间下可交互、无自由文本输入、Noto Sans SC 绑定不变、旧 `NpcNavigationPanel` 仍隐藏；同步 `NpcRosterContractTests` 的按钮 `interactable==false` 旧断言，并检查 `NpcRosterPlayModeTests.FormalVillageHasFiveAgentsAndHiddenLegacyPanel` 不依赖旧禁用状态（若有则改为新语义），记录实际结果

## 5. PlayMode 对话、并发、隔离与行为回归

- [x] 5.1 在正式 Village 完成按钮→回复 PlayMode 测试并改写既有占位断言：不删除 `NpcRosterPlayModeTests.DialogueButtonsAndSelectionHaveNoSideEffects`，将其更名为 `DialogueButtonsProduceRepliesWithoutNpcBehaviorSideEffects`，把“按钮禁用/固定空串/历史为 0”改为“按钮可交互、点击产生玩家行 + Mock 回复、仍不产生 NPC 行为副作用”；同步 `RosterPanelShowsFiveChineseEntriesWithPortraitsAndLiveDetail` 的旧禁用/空历史断言。对五名 NPC 点击四个固定选项，验证玩家固定台词、Mock 回复、`MOCK`/`MockLLMProvider` 来源、意图、世界时间，以及初始“暂无对话记录”被真实历史替换
- [x] 5.2 添加失败/重试 PlayMode 测试：注入不可用、两次非法输出、超时、队列满与同 NPC 连点取消，验证每次失败/取消只在对应 NPC 历史显示系统记录、不伪造 NPC 台词，且再次点击固定选项可成功重试
- [x] 5.3 添加并发与切换 PlayMode 测试：门控请求下连续点击只允许最新结果提交；米拉 pending 时切到布兰再释放请求，验证结果只写米拉、布兰不变且回选米拉可见
- [x] 5.4 添加场景重载 PlayMode 测试：请求未完成时卸载/重载 Village，再释放旧 Provider，验证新面板历史为空、无旧会话回调/旧文本和 Wrong NPC 写入
- [x] 5.5 添加行为隔离 PlayMode 测试：暂停世界并冻结/记录五名 NPC 的位置、Needs、Activity、导航状态、锚点占用、Transform 与权威时钟快照，执行成功/失败/取消/`leave` 后逐项断言不变；运行态再验证对话不产生日程/导航命令
- [x] 5.6 添加非阻塞与稳定帧测试：Provider 门控期间多帧仍推进世界且 UI 可切换，释放后才刷新；稳定 12+ 帧 Provider 调用次数、历史格式次数和 TMP 文本写入均不增长，且 Provider 不在每帧被调用
- [x] 5.7 2026-12-28 负责人人工 Game View 验收通过：四按钮可点、Mock 回复含来源/意图、按 NPC 隔离、连点最新优先、不干扰 NPC、中文正常、旧面板仍隐藏；无人工截图，验收为人工 Game View 观察；自动截图仍标注非人工验收
- [x] 5.8 由自动化在正式 Village Play Mode 抓取至少包含成功回复（含 MOCK 来源/意图）与失败或重试场景的 Game View 截图到 docs/evidence/phase3-llm-provider-dialogue/，在报告中明确标注为自动截图、非人工验收，并检查中文无豆腐块、历史区无严重裁切

## 6. 集成验证、证据与报告

- [x] 6.1 按项目统一命令运行定向与全量 EditMode/PlayMode（需要时关闭 Editor），读取 XML 并记录总数、通过、失败、跳过、耗时和结果路径；不得删除/跳过失败断言或清理 Console 掩盖错误
- [x] 6.2 运行 `VillageNavigationValidator`（21 锚点/双桥）、`VillageArtVillageValidator`（PASS/errors）、`check-repository` 与适用的 Windows Development Build + 启动 smoke，记录原始摘要和限制
- [x] 6.3 更新 `docs/AI/Architecture.md` 中当前运行架构/程序集/依赖方向（仅以实际落地代码为准），并在 `docs/evidence/phase3-llm-provider-dialogue/APPLY_REPORT.md`/`TEST_RESULTS.md` 记录已验证、未验证、风险和证据
- [x] 6.4 运行最终 `openspec validate phase3-llm-provider-dialogue --type change --strict` 与 `openspec validate --all --strict`，保存原始输出；确认未修改正式 Specs、未 Archive、未执行 Git add/commit/push
- [x] 6.5 审查 `git diff --stat`、`git diff --name-only` 与 Console：确认改动仅覆盖已批准范围，未触碰 `WorldClock`/`WorldRuntimeSession`/Player/Camera/导航位移/Needs/Agent 逻辑、第三方源码、未批准 Prefab/场景或敏感数据，并在最终报告中列出修改文件、实际验证和下一步

## Workflow follow-up

- 等待负责人人工验收并明确批准后，再同步正式 Specs、Archive 本 Change；本轮和 Apply 均不自动执行 Archive、Git add/commit/push。
- 获准归档同步时更新 `village-npc-roster-ui` 的正式 Purpose，移除“对话占位/只读空历史”旧表述；仅在人工确认实际验收结果后执行。
- 真实 Provider/API Key、自由输入、记忆/RAG、委托执行、存档与 Behavior Tree 留给后续独立 Change，不因本任务完成而提前实现。
