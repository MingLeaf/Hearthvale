# Spec Delta

## MODIFIED Requirements

### Requirement: Offline Mock provider is deterministic, replaceable, and truthfully identified

系统 SHALL 通过可替换的 Provider 契约发起对话生成，玩家对话默认启用离线确定性 Mock，仅显式选择真实模式才可按配置访问 DeepSeek 或 Ollama。Mock 和 NPC↔NPC 同步台词来源 MUST NOT 发起真实网络请求、读取 API Key 或伪装为真实 LLM。每个 Provider 结果 MUST 暴露稳定的 Provider 标识及来源类型（Mock 或外部 Provider），供历史与 UI 原样标注。Provider 请求 MUST 携带玩家本次发言文本（自由输入或快捷短语固定台词）与可选的快捷选项提示，且不得由提示决定意图。Mock Provider MUST 支持测试注入延迟/阻塞、超时、取消协作、异常和非法输出，并按脚本顺序产生确定性结果。

#### Scenario: Default Mock dialogue is offline and deterministic

- **WHEN** 两个全新运行实例以相同身份、相同玩家输入文本和相同调用顺序使用默认 Mock Provider
- **THEN** 两次返回的原始结果序列相同，整个过程不创建网络客户端、不读取 API Key，且结果来源标记为 Mock

#### Scenario: Mock behavior is injectable for failure paths

- **WHEN** 测试为 Mock Provider 依次配置阻塞后完成、抛出不可用异常、返回非法载荷和返回合法载荷
- **THEN** Provider 按配置顺序逐次产生对应行为；阻塞调用仅在测试释放或取消后结束，取消令牌被协作观察，未配置的额外调用可见失败而不是静默返回成功

#### Scenario: Provider source is never misrepresented

- **WHEN** 消费者读取任一成功或失败结果
- **THEN** 结果包含稳定 Provider 标识与 Mock/外部来源类型；Mock 结果明确标注为 Mock，外部结果标注实际服务，未调用服务的调度或配置失败只标明对应阶段，不伪造调用来源

### Requirement: Asynchronous scheduling is bounded, main-thread safe, and lifecycle complete

对话请求 SHALL 由纯 C# 调度器在后台执行，并通过所有者线程显式排空完成队列交付结果。正式 UI 默认限制为最多 `2` 个并发 Provider 调用、最多 `8` 个排队请求，单请求自接受到终态采用真实时间总预算，Mock 默认 `5` 秒，真实模式默认 `30` 秒且可配置，覆盖排队、所有传输、回退、校验与修复；队列满时 MUST 立即返回可见的 `QueueFull` 失败。后台线程 MUST NOT 调用任何 Unity 对象、UI 回调或对话历史写入；稳定帧 MUST NOT 发起 Provider 调用。

#### Scenario: Concurrency and queue limits are enforced

- **WHEN** 测试同时提交 11 个均阻塞的请求且并发上限为 2、排队上限为 8
- **THEN** 任意时刻最多 2 个 Provider 调用处于活动状态，按接受顺序最多再排队 8 个，第 11 个立即以 `QueueFull` 失败，且不覆盖或丢弃已接受请求

#### Scenario: Timeout produces one terminal outcome without blocking the owner

- **WHEN** 一个已接受请求在可注入时钟推进到配置的总截止点后仍未完成，或多个请求同时阻塞
- **THEN** 每个到期请求只产生一次 `Timeout` 终态、取消底层调用，未开始的任务不再运行，未退出的调用继续占用并发槽直到实际退出；所有者线程在等待期间仍可正常渲染与推进帧，不会同步等待 Provider

#### Scenario: Cancellation reaches queued and running work

- **WHEN** 调用方取消一个排队请求或一个已开始执行的请求
- **THEN** 排队请求不再启动，运行请求收到取消令牌并以 `Cancelled` 终态结算；取消幂等，迟到成功结果不会再被交付为成功

#### Scenario: Exceptions are classified and never swallowed

- **WHEN** 单服务或回退链的最后一个 Provider 抛出已分类不可用异常、任意其他异常，或返回无法满足契约的内容
- **THEN** 结果分别标记为 `ProviderUnavailable`、`UnexpectedFailure` 或 `InvalidOutput`，不崩溃主线程、不静默当作成功，且失败原因可被历史记录

#### Scenario: Disposal cancels outstanding work and suppresses delivery

- **WHEN** 所有者在请求排队或运行期间销毁调度器
- **THEN** 所有未完成请求被取消、队列被清空，Dispose 幂等；释放后任何后台完成都不得进入完成队列或触发所有者回调

#### Scenario: Completions are delivered only on the owner thread

- **WHEN** Provider 在后台线程完成一个请求
- **THEN** 后台只写入线程安全完成队列；只有所有者线程显式排空时才执行历史提交与 UI 更新，后台线程不访问 Unity 对象

### Requirement: Invalid output receives at most one repair attempt and failures stay explicit

仅结构化解析或校验失败 MAY 触发一次自动修复重试，单请求最多 `2` 个逻辑生成轮次（首次与修复），单服务最多调用两次，`auto` 可额外进行一次单向服务切换，全链最多三次实际调用；重试 MUST 使用同一总超时预算和通用校验错误反馈，不得向 Provider 增加记忆、好感度或完整历史。修复台词仍非法时 MUST 以 `InvalidOutput` 可见失败结算，不发布非法台词、不伪造正常模型回复，也不使用冒充正常回复的固定兜底。不可用与传输超时 MUST NOT 触发同服务重发，只有 `auto` 中 DeepSeek 失败且尚有余量时才允许换用 Ollama。总超时、取消、释放和意外程序异常 MUST NOT 自动重试或回退，允许调用方稍后发起新请求。

#### Scenario: One repair recovers invalid output

- **WHEN** 第一轮取得的非空台词校验失败，修复轮次在同一超时预算内返回合法响应
- **THEN** 只提交第二次的合法台词一次，请求记录尝试次数 2，第一次非法文本不出现在界面或历史

#### Scenario: Second invalid output becomes explicit failure

- **WHEN** 首次和修复轮次都返回非法台词，或修复重试触及原始总超时
- **THEN** 请求以一次 `InvalidOutput` 或 `Timeout` 终态失败并显示原因，不追加 NPC 成功台词，不产生固定告别或任何看似模型成功的回复

#### Scenario: Transport-like failure is not silently retried

- **WHEN** 单服务模式的 Provider 第一次即抛出不可用异常、返回超时或被取消
- **THEN** Provider 只被调用一次，结果以对应失败分类可见结算；用户可再次点击对话选项发起新的请求

## ADDED Requirements

### Requirement: Player provider configuration is explicit and fixed for the scene

系统 SHALL 逐项按非空环境变量、仓库外 `Application.persistentDataPath/llm.local.json`、默认值的优先级解析配置。字段为 provider、deepseekApiKey、deepseekModel、deepseekBaseUrl、ollamaHost、ollamaModel、timeoutSeconds。模式 `HEARTHVALE_LLM_PROVIDER`，支持 `mock`、`deepseek`、`ollama`、`auto`。场景启动时固定选择与配置，缺省或空白为 mock，未知模式 MUST 可见失败。真实模式 `HEARTHVALE_LLM_TIMEOUT_SECONDS` 默认 30 秒，可设为 1–300 的整数。配置错误 MUST NOT 使本地模拟或 NPC↔NPC 对话停止。

#### Scenario: Local settings merge per field without blocking Unity

- **WHEN** 文件指定 ollama 和时限，环境仅覆盖模型，或文件缺失、字段为空白
- **THEN** 后台一次读取，不阻塞主线程。各项独立覆盖，缺失和空白回落，默认模型为 `qwen2.5:3b`，未选择服务则为 mock

#### Scenario: Invalid local JSON fails safely

- **WHEN** 需要的文件损坏、不可读或含非法字段类型
- **THEN** 配置失败只显示固定配置名，不回显文件内容、路径、密钥或原始异常，不发错误请求。环境显式 mock 可直接回滚

#### Scenario: Unconfigured and explicit Mock ignore ambient credentials

- **WHEN** 未设模式或指定 mock，机器上已有 Key 和真实服务地址
- **THEN** 使用默认 5 秒的离线 Mock，不读 Key、不创建网络客户端、不探测端点

#### Scenario: Single providers never silently switch

- **WHEN** 显式 deepseek 缺少非空 `DEEPSEEK_API_KEY`，或显式 ollama 无法连接
- **THEN** 前者零 HTTP 调用且提示缺失配置名，后者仅尝试 Ollama，两者均显示服务不可用且不转用其他服务或 Mock

#### Scenario: Invalid configuration is reported safely

- **WHEN** 模式未知、真实时限为零、非整数或超过 300，或指定的单服务地址非法
- **THEN** 玩家收到带配置键名的安全失败，错误值不回显，不发起错误请求，NPC 本地行为继续

#### Scenario: Scene lifetime fixes the configuration

- **WHEN** 场景启动时选中 ollama、时限 25 秒，随后环境变为 deepseek 并反复打开面板
- **THEN** 原场景仍仅用 Ollama 和 25 秒预算，重建场景后才可读取新的进程环境，旧客户端已释放

#### Scenario: Autonomous lines remain offline under real player settings

- **WHEN** 任一真实模式下玩家没有发言且两名 NPC 进行社交对话
- **THEN** NPC 台词仍由同步确定性 Mock 生成，不因社交请求网络或读取凭据，双方镜像历史与中性失败文案不变

### Requirement: Both external providers use a minimal non-streaming chat contract

真实玩家对话 MUST 使用 UTF-8 JSON POST，携带 model、中文 system 和 user 两条 messages、`stream=false`、`temperature=0.3`，不含 stop 或工具。仅取成功响应首个 `choices[0].message.content` 的非空字符串，按既有平面 `{"text":"...","intent":"continue|leave"}` 契约严格校验，意图必须二选一。外层错误和内层非法内容 MUST NOT 作为台词提交。

#### Scenario: Only explicit local proxies may use cleartext DeepSeek

- **WHEN** DeepSeek 基址使用 HTTP，或含用户信息、查询、片段，或返回重定向
- **THEN** 基址 MUST 使用 HTTPS，仅允许字面 `127.0.0.1` 或 `localhost` 作为 HTTP 主机。用户信息、查询或片段均拒绝，不跟随重定向

#### Scenario: Intent remains a model decision

- **WHEN** 玩家自由发言或使用快捷短语
- **THEN** system 同时给出 continue 和 leave 的 JSON 示例，说明玩家告别或结束对话时必须 leave，否则 continue。不得追加意图提示字段、关键词覆盖或语义重试

#### Scenario: DeepSeek request uses its selected model and per-request authentication

- **WHEN** 选择 DeepSeek 并配置 Key，先使用默认值，再在新场景覆盖 `DEEPSEEK_BASE_URL` 和 `DEEPSEEK_MODEL`
- **THEN** 默认以 `deepseek-flash` 向 `https://api.deepseek.com/chat/completions` 发送，仅本请求使用 Bearer 鉴权。覆盖后使用指定模型和去尾斜杠的基址追加 `/chat/completions`，不重复路径

#### Scenario: Ollama request never inherits cloud headers

- **WHEN** 直接调用 Ollama 或从已鉴权的 DeepSeek 切到 Ollama
- **THEN** 默认以 `qwen2.5:3b` 向 `http://127.0.0.1:11434/v1/chat/completions` 发送，无 Authorization。覆盖 `OLLAMA_HOST` 和 `OLLAMA_MODEL` 时请求指定主机下的 `/v1/chat/completions` 和对应模型

#### Scenario: The prompt has only the current turn and generic repair feedback

- **WHEN** 已有混合历史的 NPC 收到带引号的中文自由文本或快捷短语，并发生修复
- **THEN** 中文提示只含固定输出约束、该 NPC 显示名及职业、本次发言、可选快捷提示、尝试号和通用反馈码。玩家文本作为数据保真传递，提示不决定意图，两轮均无旧输出、最近台词、记忆、好感度、其他 NPC 或世界快照

#### Scenario: Malformed envelopes cannot supply dialogue

- **WHEN** 单服务返回空体、非 JSON、缺失或空 choices、首项缺少 message、content 为空白或错型、外层损坏或超限
- **THEN** 一次 `InvalidOutput` 可见失败，不选后续 choice，不截取片段，不在该服务上重复请求

#### Scenario: Only strictly valid inner content is committed

- **WHEN** 首项为非空字符串但含代码围栏、超 4096 字符、额外动作字段、非法意图、清理后不在 1–200 文本元素内、控制符、括号、星号动作或最近三条自身重复
- **THEN** 原内容被拒绝，仅允许一次修复。合法回复按既有规则清理名字前缀并记录，`leave` 不触发任何世界指令

### Requirement: Auto fails over once within the original deadline

`auto` SHALL 对每个新的玩家请求优先使用已配置 Key 的 DeepSeek，无 Key 时直达 Ollama。两者可用时 DeepSeek 的子时限为出队剩余预算的一半。DeepSeek 不可用、子超时或响应非法时，只要请求仍有效且有时间，MUST 切换到 Ollama，不能返回 DeepSeek。仅内层校验失败可消耗全链唯一修复机会。最终失败 MUST 可见，MUST NOT 降级 Mock。

#### Scenario: DeepSeek success and missing Key have distinct paths

- **WHEN** auto 有 Key 且 DeepSeek 成功，或 auto 无 Key 且 Ollama 成功
- **THEN** 前者只调 DeepSeek，后者只调 Ollama，各只提交一条实际服务回复，无缺 Key 的虚构 HTTP 错误

#### Scenario: A transport or envelope failure preserves the repair budget

- **WHEN** DeepSeek 发生网络错误、401、402、429、5xx、其他非成功状态、空体或外层非法，随后 Ollama 首次返回非法台词
- **THEN** 调用顺序为 DeepSeek 第 1 轮、Ollama 第 1 轮、Ollama 第 2 轮修复。仅最后合法台词可提交，否则显示一次最终失败，无第四次调用

#### Scenario: An invalid DeepSeek utterance uses the fallback as its only repair

- **WHEN** DeepSeek 首项非空 content 未通过结构化校验
- **THEN** Ollama 仅收到第 2 轮与通用校验码，若仍非法即以 `InvalidOutput` 结束，无额外修复或固定台词

#### Scenario: A provider timeout leaves time for fallback

- **WHEN** 总预算 30 秒，排队 6 秒，DeepSeek 再耗时 12 秒到达子时限并协作退出
- **THEN** 取消该次传输，Ollama 至多使用剩余 12 秒，迟到的 DeepSeek 不得获胜，排队与切换不重置总时限

#### Scenario: A terminal outcome prevents further calls

- **WHEN** 在排队、发送、读取、回退或修复中总预算耗尽、调用方取消、同 NPC 被新请求取代或场景释放
- **THEN** 在途收到取消，未开始的调用不再启动，当前有效终态最多提交一次，已释放或过期的结果不写历史，非协作任务退出前不释放并发槽

#### Scenario: Concurrent requests keep independent provenance

- **WHEN** 两名 NPC 同时收到玩家请求，一条由 DeepSeek 成功，另一条回退至 Ollama 并先完成
- **THEN** 历史按原 NPC 分别记录 `External` 与 `DeepSeek` 或 `Ollama`，回退原因可识别，不因交错完成或下一次请求而改变

#### Scenario: Both services fail without fabricated replies or downloads

- **WHEN** DeepSeek 返回 401，Ollama 返回 404
- **THEN** 一条系统失败记录标明两段实际来源和安全状态，提示检查地址并手动 `ollama pull <model>`，不下载模型、不写成功台词，仍可手动重试

### Requirement: Credentials and service diagnostics stay private

系统 MUST 只把配置密钥用于指定 DeepSeek 请求的鉴权。源码、资产、版本库、发布包、日志、异常、失败原因、历史、UI 输出和证据 MUST NOT 包含 Key 或鉴权头。HTTP 错误仅可使用状态码和最多 80 字符的本地安全摘要，不记录请求体、服务正文或未清洗异常。

#### Scenario: Malicious echoes and exception messages are not exposed

- **WHEN** 假服务在错误正文、异常、额外 JSON 字段或合法台词中回显合成密钥或鉴权头
- **THEN** 所有可见结果、历史和诊断均无该标记或头值，含秘密的台词不发布，不把原文发给下一服务

#### Scenario: Credentials never follow redirects or switch providers

- **WHEN** 已鉴权请求收到指向另一主机的重定向，或 auto 转为 Ollama
- **THEN** 不跟随重定向发送凭据，Ollama 的请求头和消息均无 DeepSeek 密钥

### Requirement: Offline verification and live acceptance remain distinguishable

自动化验证 MUST 使用假传输或假 Provider，禁止访问真实网络或本机 Ollama。真实结果 MUST 另行人工记录，缺少真实环境的场景必须标为未验证。

#### Scenario: Automation ignores real machine settings

- **WHEN** 在已配置 auto 和 Key 的机器上运行现有与新增自动化测试并重载场景
- **THEN** 不读取真实本地文件或 Key，不连接外部或本机服务，测试仅观察受控请求与结果

#### Scenario: Live acceptance is attributable to each service

- **WHEN** 负责人分别检查真实自由输入、切断 DeepSeek 后的回退与双服务失败
- **THEN** 按实际模型与来源分别记录日期、平台、现象与可用的脱敏证据，接受负责人明确确认并标明无截图的情况，区分缺 Key 直达和尝试 DeepSeek 后回退，未执行项与 Mock 成功均不能作为真实通过证据
