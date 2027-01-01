# Design

## Context

基线 `5c1991d`，规划日期 2026-12-31，已获批准，2027-01-01 增补本地配置、传输安全与模型复测。动机见 proposal.md。ROADMAP 允许提出真实 Provider，真实集成须独立验收。D-033、D-034、D-036 分别确定了离线调度、自由输入和共享历史，以下现状描述以变更前为准。

当前 `NpcSimulationCoordinator.Awake → EnsureDialogueRuntime` 直接创建 Mock，`EnsureConversationDirector` 另建 `MockNpcConversationLineSource`。面板 `ResolveRuntime` 优先借用 Coordinator，缺引用时自建 Mock。`DialogueRuntime.SubmitUtterance` 在排队前创建 pending，`DialogueConversationStore.BeginRequest` 直接按旧 pending 写取代取消。`LLMProviderResponse` 只有 RawContent，调度器成功、校验失败和 `CreateFailure` 都取固定实例标识。`DialogueFailureText.ForMessage` 将不可用写成“Mock 服务不可用”。仅替换构造函数会让回退、取消及错误归属失真。

## Goals / Non-Goals

让同一条合法玩家请求只产生一个终态，在单个预算内追踪每次真实调用。保持 `Presentation → Hearthvale.LLM → Core`，LLM 层继续 `noEngineReferences`。请求链路无世界写权限，`leave` 只记录。继续由现有输入、居民模式、距离和忙碌双检决定是否提交。

NPC↔NPC 仍走独立同步 Mock，未来若替换该来源须另提异步 Change。无记忆、RAG、Embedding、私人认知访问、好感度、世界快照外发、存档恢复、工具调用、委托执行、流式输出、密钥 UI、微调、其他供应商或新后端。

## Decisions

### D1 场景持有配置快照和共享运行时

- Coordinator 在 Awake 首次装配时在主线程取得 Application.persistentDataPath，纯 C# 工厂在线程池一次读取配置，所有者只在完成后装配运行时，卸载后不回调或创建客户端，固定本场景的模式、可用端点、模型、凭据和超时。相同场景禁用再启用复用配置快照，重建已释放的运行时和客户端。重建不依赖下一次非暂停社交 tick，暂停中也能重新对话。新场景重新取快照。无每帧读取、启动探测或运行时切换。
- 面板借用共享实例，Update 识别替换后重新绑定，OnDisable/OnDestroy 只释放自己拥有的实例。缺 Coordinator 的独立面板路径也用同一工厂与自身生命周期快照，避免硬编码 Mock 掩盖配置错误。两处已有测试替换入口保留，替换前先释放旧所有者资源。
- `DialogueRuntime` 拥有工厂创建的路由与 HTTP 资源。`ShutdownBoundRuntime → DisposeDialogueRuntime`、测试替换和独立面板释放均先封闭提交和交付、取消队列与在途调用，再一次性释放客户端及其 handler、清空历史。每次发送独占请求、响应、流和子令牌源并在退出时释放。排队取消也回收注册。外部注入的借用资源由测试夹具释放。无静态单例、每句新建客户端或双重释放。

### D2 环境变量与用户本地配置

逐字段按非空环境变量 > `Application.persistentDataPath/llm.local.json` > 默认值解析。路径与示例见 README。配置是最多 64 KiB 的 UTF-8 平面 JSON 对象（可带 BOM），缺文件、空白字段或 null 逐项回落。文件损坏或不可读且需要该文件时，拒绝请求，只提示固定配置名，不输出文件内容、路径、值或异常。显式环境 mock 直接离线，可在坏文件时回滚。文件是明文，依赖用户目录权限。仓库只保存无密钥 `llm.config.example.json`，忽略 `*.local.json` 和 `.env*`。自动化注入假文件与假环境。

先解析模式，按需读取，未选择真实链路时即使机器有 Key 也不读取它。模式去首尾空白并忽略大小写，空白视为未设。测试注入键值读取器，禁止枚举进程环境。

| 环境变量 / JSON 字段 | 未设置时 | 解析和使用 |
|---|---|---|
| `HEARTHVALE_LLM_PROVIDER` / `provider` | `mock` | `mock` 离线，`deepseek` / `ollama` 各自固定，`auto` 允许单向回退。未知值可见配置错误，零请求 |
| `DEEPSEEK_API_KEY` / `deepseekApiKey` | 无 | 仅 deepseek / auto 读取。空白视为缺失，拒绝非法头值。显式 deepseek 缺 Key 可见失败，auto 缺 Key 直接 Ollama |
| `DEEPSEEK_BASE_URL` / `deepseekBaseUrl` | `https://api.deepseek.com` | HTTPS 根地址（仅字面 127.0.0.1 / localhost 可用 HTTP），去尾斜杠后追加 `/chat/completions`，显式带 `/v1` 的基址也只追加一次 |
| `DEEPSEEK_MODEL` / `deepseekModel` | `deepseek-flash` | 负责人指定，允许显式覆盖，无自动改名 |
| `OLLAMA_HOST` / `ollamaHost` | `http://127.0.0.1:11434` | HTTP(S) 服务根地址，去尾斜杠后追加 `/v1/chat/completions` |
| `OLLAMA_MODEL` / `ollamaModel` | `qwen2.5:3b` | 支持模型名与标签，404 提示使用本次安全模型名 |
| `HEARTHVALE_LLM_TIMEOUT_SECONDS` / `timeoutSeconds` | 真实模式 `30` 秒 | 真实模式接受十进制整数 1–300，空值用默认。Mock 保留 `LLMDialogueOptions` 的 5 秒。测试可用显式短时限和假时钟 |

端点须为合法绝对地址，禁止用户信息、查询、片段、重定向和重复端点路径。模型名禁止控制字符及命令元字符，提示只插入经校验的标识。无效时限或模式使玩家链路可见失败，端点或模型无效只禁用该候选并说明配置键名，auto 可继续下一候选。配置故障不阻断村庄初始化和 NPC 社交。没有 Key 时不读取 DeepSeek 的其他参数，单服务不依赖另一侧配置。

### D3 共用非流式协议，分离外层与台词

`DeepSeekProvider` 和 `OllamaProvider` 各实现 `ILLMProvider`。同一运行时共用一个可注入 `HttpMessageHandler` 的 Chat Completions 客户端，每次 `GenerateAsync` 至多一次异步 POST。仅 DeepSeek 的单条请求加 `Authorization: Bearer <DEEPSEEK_API_KEY>`，不用共享默认头。Ollama 始终无鉴权头。关闭自动重定向和 Cookie，不绕过 TLS 校验。

| 部分 | 拟定契约 |
|---|---|
| 请求 | `application/json`、UTF-8，`model` 为所选模型（DeepSeek 默认 `deepseek-flash`），`messages` 依次为 system / user，`stream=false`，`temperature=0.3`，两端均省略 `stop`，无 tools 或历史消息 |
| 中文 system | “你扮演村民。只回答本次发言，用中文说一句话，不承诺已执行行动。只输出一个 JSON 对象，恰含 text 和 intent。text 为 1–200 个文本元素，不带名字前缀、括号、星号动作或控制字符。玩家在告别/结束对话时 intent 必须为 leave，否则 continue。不要输出解释或代码围栏。” 示例 `{"text":"你好。","intent":"continue"}` 和 `{"text":"再见。","intent":"leave"}`。按模型能力问题处理过往误判，不加关键词覆盖或额外判定，不改校验、修复 |
| 中文 user | 以转义后的数据字段传入 NPC 显示名、职业、玩家本次发言、可选快捷提示、尝试序号和可选通用校验码。提示不决定意图。修复不回传原输出。不得附 NpcId、请求标识、时间、历史、最近台词、记忆、好感度、Needs、位置或任何世界快照 |
| 成功响应 | 仅从 2xx JSON 的 `choices[0].message.content` 取非空字符串，保留原文作为 RawContent。忽略其他元数据，拒绝缺项、错型、空白、损坏、截断或超限外层，禁止拼接、剥围栏或取其他 choice 冒充成功 |
| 内层 | 继续由 `DialogueResponseValidator` 校验原始 ≤4,096 字符、仅 text/intent、无多余或重复键、合法意图，Trim 后仅清一次匹配名字及半角/全角冒号，1–200 个 Unicode 文本元素，拒绝动作括号、星号和控制字符。同 NPC 最近 3 条成功自身台词按既有规范化完全去重，列表仅供本地校验 |

外层拟用框架 `DataContractJsonSerializer` 和限定 DTO，配合字段类型及完整 JSON 检查，响应流累计上限 64 KiB，超限拒绝，不能截断成合法响应。内层平面解析器不承担嵌套协议。现有 EditMode 检查程序集只依赖 Core。TDD 的 Newtonsoft.Json 未安装表述与锁文件存在差异，`Packages/packages-lock.json` 已有间接解析的 `3.2.1`，manifest 未直接声明。本方案不借用工具包传递依赖，不引入 SDK 或新包。实施先验证框架序列化、错型拒绝及 Windows 构建兼容性，若需新增依赖须另报审核。

### D4 参考项目的适用范围

只读对照 `D:\codes\FindWork\ai-town-main\convex\util\llm.ts`。沿用 `getLLMConfig` 中 Ollama 的 HOST 默认值和 MODEL 覆盖方式（本项目默认 qwen2.5:3b）、无 Key、兼容路径与非流式首条 content 提取。本项目 DeepSeek 默认模型为 `deepseek-flash`。参考按环境选择云服务或默认 Ollama，此处由显式模式控制出网，避免开发机环境触发收费。参考将 `<|eot_id|>` 加入流式读取的停词列表，非流式没有自动写回请求体，本方案省略 stop 以免截断 JSON。不同于其 404 按错误文本触发 `/api/pull`，这里只提示人工拉取，避免未授权下载、占盘和突破时限。也不移植 TS、Convex、Embedding、请求正文日志或 429/5xx 退避重发。

### D5 单向回退和一次修复

调度器工作线程持有每请求独立的候选顺序、当前位置和尝试号。保留单 Provider 构造入口，把它视为单候选。回退选择放在现有验证点旁，避免包装 Provider 再次解析内层、取用最近历史或共享“上次成功者”。所有路径都经 `Task.Run → ILLMProvider.GenerateAsync → 校验 → TryFinalize`，无第二个队列。

```mermaid
flowchart TD
  S[接受并开始总计时] --> M{固定模式}
  M -->|mock 或显式单服务| A[选该服务]
  M -->|auto 有可用 Key| D[选 DeepSeek]
  M -->|auto 缺 Key| O[选 Ollama]
  A --> G[在剩余预算内调用]
  D --> G
  O --> G
  G -->|传输失败或无有效外层| F{auto 且仍在 DeepSeek}
  F -->|是 保持尝试号| O
  F -->|否| X[一次可见系统失败]
  G -->|取到非空 content| V{结构化校验}
  V -->|通过| Y[实际来源的一条回复]
  V -->|失败| R{还有修复机会}
  R -->|否| X
  R -->|是 尝试号改为 2 并附校验码| B{auto 且仍在 DeepSeek}
  B -->|是| O
  B -->|否 留在当前服务| G
  S -.任一步总超时或取消.-> T[终止并取消 不再回退]
  T -->|当前请求| X
  T -->|已释放或过期| Z[丢弃迟到结果]
```

- `MaxProviderAttempts=2` 继续约束逻辑生成轮次，`AttemptCount` 表示初次生成和最多一次校验修复。仅收到可供校验的非空 content 且内层校验不通过才消耗修复。直接切换服务不重发同一供应商。单服务及 Mock 最多两次调用，auto 最多三次 HTTP，最多一次跨服务，最多一次修复。无并行竞速、循环或后台重试。
- 典型序列为 DeepSeek 首次成功，或 DeepSeek 401 → Ollama 首次非法 → Ollama 修复，或 DeepSeek 台词非法 → Ollama 修复。最后一种若再非法就可见失败。仅外层损坏时未得到台词，auto 从 Ollama 第 1 轮开始。已回退后不再访问 DeepSeek，新玩家请求重新按已固定顺序选择。
- 结束分类取最后实际失败，保留前一服务的安全分类以区分回退。不存在实际调用时仅标注配置或调度阶段。回退成功不额外写一条系统失败。

| 观察值 | 处理 |
|---|---|
| 缺 Key、地址无效、网络异常、非 2xx（含 401 鉴权、402 余额、429 限流、5xx 服务端错误） | `ProviderUnavailable`，auto 的 DeepSeek 可切 Ollama。404 仅 Ollama 提示 `ollama pull <model>` 并检查服务地址 |
| DeepSeek 子时限到期 | 只在 auto 有下一候选、根令牌有效且仍有余量时回退，记录本段 Timeout |
| 2xx 空、非 JSON、choices 为空、缺 message/content、content 非字符串或空白 | `InvalidOutput`，外层无可修复台词，auto 的 DeepSeek 直接切换 |
| 非空 content 含非法 JSON、非法意图或重复台词等 | 仅一次通用错误码修复，耗尽仍非法为 `InvalidOutput` |
| 总超时、显式取消、取代、释放、未知程序异常 | 分别按 Timeout、Cancelled、可见取代、释放抑制、UnexpectedFailure 结算，禁止启动回退或修复 |

### D6 真实时间和线程边界

- `TrySubmit` 接受时用单调真实时间建立截止点。`MonitorTimeoutAsync` 与各段使用同一时间基准，包含 FIFO 排队、传输、读取、校验、回退和修复，世界暂停与倍率不影响。排队前的自动接近仍按独立模拟时间。测试沿用 `ILLMDelay` 并可注入单调时间读数，避免依赖睡眠。
- auto 有两候选时，DeepSeek 独享出队剩余时间的一半作为子上限，余量留给 Ollama。例，30 秒中排队 6 秒，DeepSeek 最多 12 秒，若 1 秒时返回 401 则 Ollama 可用约 23 秒。只有一个候选时直接使用全部剩余时间。每次调用前后检查截止点、根取消和终态，已耗尽直接 Timeout。
- `HttpClient.SendAsync` 和响应读取传递关联 CancellationToken，使用异步等待和 `ConfigureAwait(false)`。独立客户端计时不得抢先覆盖调度器分类。先区分根取消/总超时，再区分子超时和无关异常。子超时取消旧传输，忽略迟到成功，等待该调用退出后才可切换。若不协作，总时限仍结算，原任务退出前保留槽位。不得在锁内等待网络或在主线程 Wait/Result。
- 保留并发 2、队列 8、满队列立即 QueueFull，原子首终态和后台只入完成队列。面板在所有者线程持有效快照时每帧最多排空 4 条，检查 RuntimeSessionId、NpcId、pending 修订号及 RequestId。切选中不重定向，连发可见取代，旧结果不二次入库。静止帧不发请求、不重建配置、客户端或历史字符串。

### D7 来源、历史与安全

- 保留 `LLMProviderKind.External`，固定 `ProviderId` 为 `DeepSeek` / `Ollama`，类型映射为 `ExternalProvider`，原样显示 `PROVIDER · DeepSeek` 或 `PROVIDER · Ollama`。默认 `MOCK · MockLLMProvider` 不变。来源取自本地实际被调实例，不信任服务回传的 model 或文本。auto 等待中只显示策略，未调用时的拒绝显示调度/配置阶段，不能声称某模型已回复。
- 在 RequestEntry 原子记录当前候选和安全回退原因，生成不可变完成快照，包括超时、取消和异常。`BeginRequest` 取代旧 pending 前从调度器取得旧请求的最后来源快照（包括已完成待排空的情形），避免沿用策略名冒充实际 Provider。`DialogueCompletion → DialogueMessage` 携带真实来源与可选安全回退摘要，主历史和独立历史一致显示。双失败例如“DeepSeek 401 → Ollama 404，请检查地址或执行 ollama pull qwen2.5:3b”，只写一次系统记录。保留手动重试提示。面板按字面显示台词，避免富文本伪造标签。
- 主面板 3 个位置含 pending，超过显示更早条数，单 NPC 128 条仅内存，记录权威时间、意图及错误分类。`NpcConversation`、`OtherNpc`、对方标注、双方镜像、失败中性文案及 `ExternallyBusy` 不变。无数据库或认知查询。
- Key 仅用于 DeepSeek 单请求鉴权与本地防泄露检查。禁打印配置对象、URL、头、提示词、请求/响应、原始异常及 InnerException。错误在客户端边界转为固定分类与白名单短语，HTTP 仅状态码和最多 80 字符本地安全摘要，禁止直接截断服务正文。校验只保留错误码，不透传含未知字段名的解析原因。已配置凭据或鉴权头被输入或回显时在写历史/显示/转发前拦截，检查解码后的台词，敏感内容不进入修复反馈。日志只留请求编号、实际来源、状态、耗时、分类和安全摘要。不得将 Key 写入源码、资产、证据、版本库或发布包。

### D8 离线验证与真实联调隔离

EditMode 用内存环境与假文件、假 handler、门控 Provider 和受控延迟。PlayMode 测试在加载 Village 之前安装作用域工厂覆盖，默认构造 Mock，仅指定测试允许注入假传输，遗漏映射直接失败。覆盖整个测试程序集及重载，不依赖 Awake 之后才替换实例。清理时恢复工厂和场景。即使开发机已设置 auto 和真 Key，测试也不能读取或访问真实服务，包括 localhost。真实检查在测试运行器之外单独执行。

## Risks / Trade-offs

- [模型名可用性] → 默认 `deepseek-flash`（负责人指定），`DEEPSEEK_MODEL` 仍可覆盖。先以该默认模型完成真实中文对话验收，其他模型或回退成功均不能代替。
- [延迟和冷启动] → 旧 5 秒只保留给 Mock。真实默认 30 秒，半程分配可能提前放弃较慢的 DeepSeek，保留可配置总时限。长等待会延长已有 pending 对 NPC 配对的排除，结束后验证解除。
- [费用、限流与隐私] → 仅显式启用才发送当次玩家文本，auto 可能发给两个服务。自定义地址须由负责人确认可信，Ollama 远程 HTTP 存在明文风险。无探测、自动 pull、无限重发或密钥回显。
- [模型未安装、中文 JSON 不稳] → 404 给人工命令。格式失败限一次修复，失败展示安全原因。不会将自由文本包装成合法 JSON。
- [Editor 继承旧配置、测试误触网与密钥泄露] → 重启启动链，场景装配前覆盖测试工厂，使用合成标记检查错误、异常、UI、历史、日志、构建与证据。

## Migration Plan

1. 批准后在现有程序集内增量接线，先验证框架 API、再跑离线回归。默认无需任何配置，无场景、Prefab、存档或历史迁移。检查默认 Mock 与两个装配位置。
2. README、TDD 第 7、11–12 节、DECISIONS 新决策、docs/AI/Architecture.md 同步配置表、费用与隐私、启动读取、失败和回滚。保留 D-033/034 历史，注明玩家网络边界和预算的演进。D-036 社交台词未改变。ROADMAP 只按实际批准和验收进度更新。
3. Windows 示例只演示非秘密值，如 `setx HEARTHVALE_LLM_PROVIDER auto`、`setx HEARTHVALE_LLM_TIMEOUT_SECONDS 30`。由负责人在本机用户环境中安全设置 `DEEPSEEK_API_KEY`，不在命令历史或截图中展示。需要时显式设置 `DEEPSEEK_MODEL`。Ollama 未运行时执行 `ollama serve`，另开终端 `ollama pull qwen2.5:3b` 或对应模型。修改环境后完全重启 Unity Hub、Editor 或启动终端与 Player。仅重载场景可能仍继承旧进程环境。
4. 按下表人工验收。需要回滚时显式 `setx HEARTHVALE_LLM_PROVIDER mock` 或同时移除环境和文件中的服务选择并重启，复验离线、无外部调用和来源标注。若需撤回实现，仅回退获批的自研源码、测试与配套文档，无数据回填。

### 正式规格同步点

| 能力 | 核对结果与拟同步范围 |
|---|---|
| `llm-dialogue-provider` | 修改仅离线、固定 5 秒、最多两次调用及禁止重试的适用范围。新增配置、协议、安全和回退场景。保留原校验、意图、过期、隔离、权威规则与 NPC 同步 seam |
| `village-npc-roster-ui` | 原成功与自由文本场景强制 MOCK，改为按实际来源展示。原同一条款把观察禁用写入状态行，与专门禁用条款及 D-034 冲突，沿用已验收 placeholder 语义，不改交互 |
| `npc-social-conversation` | 离线、Mock、无需 Key 只约束 NPC 自主会话。无 Delta，回归双向历史和双重拒绝 |
| `dialogue-approach` | 只在合法到达后提交，接近的 30 模拟秒与模型的真实时间独立。无 Delta |
| `engineering-verification` | 继续执行场景隔离、结构化结果与可复现证据，诊断只列配置名。无 Delta |
| 其他正式能力 | 逐项检索 Mock、离线、网络、API Key、真实 LLM 和 Provider，未发现其他玩家链路冲突 |

### 测试矩阵（待执行）

| 层级 | 输入或故障 | 必须观察 |
|---|---|---|
| EditMode 配置 | 空/四模式/未知、缺 Key、空白、非法地址、时限边界、环境中途变更、文件缺失或损坏、字段优先级、HTTPS 与本地例外 | 读取键集合、候选顺序、默认与覆盖、无探测、错误可见 |
| EditMode 假 HTTP | 两种基址、尾斜杠、中文引号与反斜杠、快捷与自由输入、修复 | 精确路径、鉴权隔离、model/messages/stream/temperature、stop 缺省、最小字段、无历史 |
| EditMode 解析 | 正常、多 choice、空、非 JSON、缺字段、错型、超限、非法动作、重复和反馈 | 只接收首项字符串并经既有校验，畸形内容不入历史 |
| EditMode 路由 | 401/402/429/5xx、断网、子超时、空/非法、Ollama 404、双失败 | 顺序、轮次、调用上限、实际来源、单终态、无 pull/Mock |
| EditMode 竞态与安全 | 队列满、排队耗时、取消、超时、并发交错、迟到、伪密钥回显 | 不超预算、不串来源、不泄密、无隐式重试，槽位和资源回收 |
| PlayMode 假服务 | 两个装配点、暂停、慢响应、连发、切 NPC、独立历史、禁用重启与场景重载 | 帧推进、稳定帧计数不增长、旧调用取消、重载不残留，默认 Mock、社交及接近无回归 |
| 人工 Editor/Windows | 配好单服务，auto 正常、错误 Key 或断开 DeepSeek 且 Ollama 可用、双方不可用 | 自由文本真实回复，核对主面板和历史来源，证明实际回退和可见失败，无敏感信息 |

真实验收由负责人在 `docs/evidence/phase3-real-llm-provider/` 分项保存环境与版本、无密钥操作、实际模型、状态、可用截图与脱敏摘要。负责人确认通过即可记人工验收，记录日期、平台（未知则注明）、现象，缺图注明“负责人人工确认，无截图”。自动化记录命令、结构化结果路径、总数/通过/失败/跳过和日志位置。只有单个服务时仅确认实际覆盖项，缺少真实回退条件则标未验证，不据此通过整体验收。
