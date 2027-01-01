# 玩家对话真实 Provider 接入报告

2026-12-31 至 2027-01-01 · 基线 `5c1991d` · `phase3-real-llm-provider`

## 验收边界

负责人已批准默认模型变更和阶段性 Apply。完成 1.1–4.6、5.1、5.2 后，负责人于 2026-12-31 针对 5.3 反馈“测试通过”。已记为人工确认。2027-01-01 增补的配置与安全任务 1.5、1.6 已完成。分项结果见下文。2027-01-01 负责人验收通过，已归档并同步两份正式规格和 ROADMAP。Phase 3 仍在进行。自动化输出和构建记录见 [TEST_RESULTS.md](TEST_RESULTS.md)。

## 实现与变更文件

下表路径均相对仓库根。新增 9 个 C# 文件各附 Unity 生成的同名 `.meta`。

| 位置 | 文件 | 改动 |
|---|---|---|
| `Assets/_Project/Scripts/LLM/` | 新增 `LocalDialogueConfig.cs`、`DialogueProviderSettings.cs`、`ChatCompletionsClient.cs`、`ExternalDialogueProviders.cs` | 生命周期配置、HTTP 传输、双服务及配置失败。显式 deepseek/auto 才读取密钥。禁重定向和 Cookie，按请求附加鉴权。只取首条 content，限制外层 64 KiB |
| 同上 | `LLMDialogueScheduler.cs`、`LlmContracts.cs`、`DialogueRuntime.cs`、`DialogueConversationStore.cs` | 单调总预算包含排队，实际来源独立记录，取代保留旧请求来源，排队拒绝标明阶段。取消在途并释放资源。保留原结构化校验及最近台词去重 |
| `Assets/_Project/Scripts/Presentation/` | `Navigation/NpcSimulationCoordinator.cs`、`Npc/NpcDialoguePanelController.cs` | 共享与独立运行时的所有权、暂停重启、双历史视图的实际来源和失败提示、字面显示及稳定帧缓存 |
| `Assets/_Project/Tests/EditMode/` | 新增 `DialogueProviderSettingsTests.cs`、`ChatCompletionsTests.cs`、`DialogueFailoverTests.cs` | 内存配置、传输契约、错误与脱敏、受控计时、并发和取消 |
| `Assets/_Project/Tests/PlayMode/` | 新增 `OfflineDialogueTestRun.cs`、`ExternalDialoguePlayModeTests.cs` | 场景加载前隔离、假服务 UI 与生命周期、作用域恢复 |
| 开源配置 | `.gitignore`、`llm.config.example.json` | 忽略本地配置和 .env*，提供默认 Mock、Key 为空的完整字段示例 |
| 项目说明 | `README.md`、`docs/TDD.md`、`docs/DECISIONS.md`（D-037）、`docs/AI/Architecture.md` | 配置、时限、隐私、线程、验证、故障与回滚 |
| `openspec/changes/archive/2027-01-01-phase3-real-llm-provider/` | `.openspec.yaml`、`proposal.md`、`design.md`、`specs/llm-dialogue-provider/spec.md`、`specs/village-npc-roster-ui/spec.md`、`tasks.md` | 延续规划文件，微调 design、玩家对话 Delta 和任务，按实际进度勾选 |
| `docs/evidence/phase3-real-llm-provider/` | `APPLY_REPORT.md`、`TEST_RESULTS.md`、`mock-main.png`、`mock-history.png` | 另含 `MANUAL_VERIFICATION.md` 与 `manual/` 下 16 张截图 |

默认不配置时玩家保持 Mock 5 秒，NPC 间仍用原同步 Mock。显式真实服务默认总时限 30 秒。auto 有两个可用候选时 DeepSeek 最多使用出队余量的一半。传输或外层错误切换不消耗修复，内层错误仅允许一次修复，回退单向，最多三次 HTTP。失败不静默切 Mock。系统只保留安全分类与本地摘要。对话历史保留玩家发言和校验后的台词，不保存原始协议报文。

## 5.3 负责人验收单（人工确认通过）

以下为首轮负责人复现清单。首轮未附平台、分项记录、截图或日志。后续 Windows 构建复测单独列出。

1. 通过系统用户环境变量安全设置 `DEEPSEEK_API_KEY`，不要在命令历史、聊天或截图中暴露值。用 `setx HEARTHVALE_LLM_PROVIDER deepseek` 锁定服务。默认模型为 `deepseek-flash`，如有旧覆盖值，用 `setx DEEPSEEK_MODEL deepseek-flash`。确认基址无意外覆盖。完全退出并重启 Hub 与 Editor，或从新终端启动本次 Windows Player。
2. 进入 Village 居民模式，靠近空闲 NPC，自由输入“今天村里有什么新鲜事？”。确认收到自然中文回答，主面板与独立历史均显示 `PROVIDER · DeepSeek`、正确游戏时间与继续意图。再输入“我先回家了，再见。”，核对离开意图（leave）。检查 Console、Player.log 与历史无凭据和原始报文。
3. 记录实际来源、模型、平台与现象。确认通过可记人工验收，未提供截图时注明。其他模型成功或 Ollama 回退不能代替本项。

### 2026-12-31 首轮人工反馈

| 项目 | 平台 | 结果 |
|---|---|---|
| 5.3 deepseek-flash 中文自由输入与告别 | 负责人未说明运行平台 | 负责人人工确认，无截图。按“测试通过”记人工通过，没有独立分项记录 |
| 5.4 旧 Ollama 直连 | 负责人未说明运行平台和实际模型版本 | 聊天正常。“那先这样吧，回见！”应为 leave，实际 continue。该反馈未覆盖真实回退 |

### 2027-01-01 负责人追加要求

对之前的告别误判按模型能力问题处理。Ollama 默认改为 `qwen2.5:3b`，允许显式覆盖。中文 system 明确玩家结束交谈时为 leave，否则 continue，增加 leave JSON 示例。语义错误但合法的枚举仍由模型负责，不使用关键词、额外意图字段或额外重试。九句验收标准固定为 5 条 leave 和 4 条 continue 全部正确。DeepSeek 保留 `deepseek-flash`，单独复测。

本地文件由场景所有者传入 `Application.persistentDataPath`，在后台按需读取 `llm.local.json`。逐字段采用非空环境变量、本地文件、默认值。仓库只提供 [无密钥示例](../../../llm.config.example.json)，实际文件在用户目录中明文保存，依赖用户权限。文件缺失允许回落，需要读取但损坏时拒绝发送，显式环境 mock 可跳过文件。配置错误仅显示固定名称。DeepSeek 只接受 HTTPS 或明确的 localhost/127.0.0.1 HTTP 代理，禁止用户信息、查询、片段和重定向。配置、重启与回滚步骤见 [README](../../../README.md#玩家对话配置)。

## 2027-01-01 · 5.4–5.6 人工验收与回归索引

负责人在 Windows Development Build 完成 [人工验收与截图核对](MANUAL_VERIFICATION.md)。Ollama 实测五条告别均离开、四条非告别均继续，DeepSeek 复测及 401 回退通过。双失败、恢复、缺模型和显式 Mock 回滚符合预期。重复告别校验失败及出戏台词保留为已知限制。自动化与人工验收分别计数。

下表沿用默认模型改为 `qwen2.5:3b` 后的全量回归。此后无源码改动，本次只整理证据、任务与检查结果，未重跑 Unity。如源码变更须重新执行回归。

| 本机 XML | 总数 | 通过 | 失败 | 跳过 | 根节点结果 |
|---|---:|---:|---:|---:|---|
| `.ai-tools/test-results/q3-edit.xml` | 483 | 457 | 0 | 26 | Skipped:Ignored |
| `.ai-tools/test-results/q3-play.xml` | 143 | 142 | 0 | 1 | Passed |
