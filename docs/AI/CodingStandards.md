# Hearthvale AI 编码规范

## 1. 通用原则

- 优先可运行的 MVP 纵向闭环，不提前建设未知需求的抽象。
- 遵循 SOLID、KISS、YAGNI；边界稳定后再引入 Assembly Definition。
- 核心规则、解析、评分、状态机和记忆算法优先写成纯 C#。
- MonoBehaviour 只负责 Unity 生命周期、输入、表现和引擎适配。
- 依赖方向必须指向抽象，不允许 Gameplay 或 Cognition 反向依赖 UI、场景和 Prefab。

## 2. C# 风格

- 类型、方法、字段、属性、事件和文件名使用英文。
- public 和 protected 成员使用 PascalCase；private 字段使用 camelCase。
- 接口以 I 开头；异步方法以 Async 结尾并接受 CancellationToken（适用时）。
- 避免一个类承担输入、决策、世界写入、动画和 UI 多种职责。
- 将时间、随机数、Provider、Repository 和访问权限显式注入，便于测试。
- 不添加无行为占位类、空目录或不存在的未来模块。

## 3. 权威世界

- 世界状态只能由确定性游戏规则和执行器修改。
- LLM 输出是候选意图或计划，不是事实，也不是命令。
- 动作流程必须包含解析、Schema、NPC 身份、模式、前置条件和过期检查。
- 失败必须返回结构化原因，供 UI、日志和记忆引用。
- 重复请求、跨 NPC 冒用、过期计划和非法动作必须拒绝。

## 4. 异步、网络与持久化

- 禁止在 Unity 主线程执行网络请求、耗时文件 I/O 或 SQLite 查询。
- 异步任务必须有所有者、超时、取消、异常分类和生命周期清理。
- 回调到 Unity 主线程时必须验证世界版本和请求版本。
- LLM 不可用时，Utility AI 与 Behavior Tree 的本地日常行为必须继续运行。
- Embedding 记录模型标识和维度，不与对话模型耦合。
- NPC 私人记忆只通过授权认知接口访问。

## 5. 事件和生命周期

- 强类型 EventBus 只发布明确契约事件。
- 订阅必须可取消或可 Dispose；Domain Reload、场景卸载和 Play Mode 退出不得残留回调。
- Editor 自动连接和 Play Mode 初始化必须幂等。
- OnEnable/OnDisable 必须成对管理输入、事件、动画和协程。

## 6. Unity 序列化与资源

- 尊重 .meta 和 GUID；不手工重写或删除。
- 项目自有资源放 Assets/_Project；第三方放 Assets/ThirdParty。
- 场景、Prefab、ProjectSettings 和第三方源码修改必须有批准范围。
- 新 Renderer 使用 URP Lit 或批准的 URP 方案，避免 Built-in Standard 和粉色材质。
- 通过 Unity Editor 修改对象引用，避免直接拼接 YAML。
- 每次资源变更检查 Missing Script、Missing Reference、shader 和 texture import。

## 7. 测试

- 纯规则和边界：EditMode。
- MonoBehaviour、输入、物理、动画、场景、渲染和持久化集成：PlayMode。
- 测试应验证行为和可观察结果，不绑定无关实现细节。
- 新增 Bug 修复优先添加能在修复前失败的回归测试。
- 不允许删除或静默跳过失败测试。

## 8. 安全与日志

- 不硬编码 API Key、令牌、私人记忆和本地绝对敏感路径。
- 日志只输出任务 ID、状态、耗时和错误分类等必要信息。
- 不输出完整请求头、Prompt 中私人内容、数据库或存档内容。
- 证据中不包含密钥、玩家私人数据或运行时存档。
- 运行时数据库、存档、日志和构建产物保持 Git 忽略。

## 9. AI 生成代码验收

- AI 必须实际编译、运行、测试和读取 Console。
- AI 修改必须与批准 Change 和用户当前指令可追溯。
- 未验证项必须明确列出，不能以推测替代结果。
- 工具失败时修复环境或报告阻塞，不得伪造成功。
