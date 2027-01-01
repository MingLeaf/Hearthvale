# 验证记录 · phase3-real-llm-provider

Windows · Unity 2022.3.62f3c1 · URP 14.0.12 · 基线 `5c1991d`。本文件保留首轮记录，2027-01-01 的复测单独统计。真实模型与离线验证分别记录，逐句结果和截图见 [APPLY_REPORT](APPLY_REPORT.md)。

## 2026-12-31 首轮验证

负责人确认 5.3 `deepseek-flash` 通过，平台未说明，负责人人工确认，无截图。首轮 Ollama 直连可对话，发生一次口语告别误判。以下首轮结果仅作为历史基线。

### Planning 阶段原始输出

2026-12-31 调整 D2、D3、D4、模型可用性风险、玩家对话 Delta 和任务 1.1、1.4、5.3。默认模型统一为 `deepseek-flash`，保留 `DEEPSEEK_MODEL` 覆盖。proposal 未含旧模型名。以下两项退出码均为 0，随后按负责人指示进入 Apply。

```text
> openspec validate phase3-real-llm-provider --type change --strict
Change 'phase3-real-llm-provider' is valid
> openspec validate --all --strict
✓ spec/camera-system
✓ spec/dialogue-approach
✓ spec/engineering-verification
✓ spec/llm-dialogue-provider
✓ spec/npc-daily-routine
✓ spec/npc-needs-utility
✓ spec/npc-runtime-navigation
✓ spec/npc-social-conversation
✓ change/phase3-real-llm-provider
✓ spec/player-controller
✓ spec/runtime-debug-ui
✓ spec/third-party-art-assets
✓ spec/unity-project-foundation
✓ spec/village-greybox
✓ spec/village-npc-roster-ui
✓ spec/village-presentation
✓ spec/world-time-runtime
Totals: 17 passed, 0 failed (17 items)
```

### 首轮 Unity 全量结果

在仓库根目录执行以下命令。子进程移除服务选择、DeepSeek Key 与模型变量，未设置系统级配置。测试只用内存读取器、假传输、门控 Provider 和 Mock。PlayMode 覆盖工厂先于 Village 加载，跨重载生效，测试结束恢复。没有发起真实 LLM 调用或连接本机 Ollama。该结论依据测试接线、受控请求断言与日志复核，不包含对 Unity 授权等进程通信的抓包。

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/ai/unity.ps1 test-editmode
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/ai/unity.ps1 test-playmode
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/ai/unity.ps1 build-windows
```

| 最终全量 | 总数 | 通过 | 失败 | 跳过 | 不确定 | XML 耗时 | 退出码 |
|---|---:|---:|---:|---:|---:|---:|---:|
| EditMode | 456 | 430 | 0 | 26 | 0 | 17.7982215 s | 0 |
| PlayMode | 143 | 142 | 0 | 1 | 0 | 919.2762705 s | 0 |

- 本机 XML 为 `.ai-tools/test-results/flash-recheck-edit.xml` 与 `.ai-tools/test-results/flash-recheck-play.xml`，对应日志为 `.ai-tools/logs/flash-recheck-edit.log` 和 `.ai-tools/logs/flash-recheck-play.log`。保留标准输出文件 `editmode-results.xml` 与 `playmode-results.xml`。这些本机文件由 Git 忽略。
- 标准脚本没有筛选入口，定向复核使用全量 XML 中的夹具结果。EditMode 的 ChatCompletionsTests 29/29、DialogueProviderSettingsTests 24/24、DialogueFailoverTests 9/9、LlmDialogueSchedulerTests 8/8、DialogueRuntimeTests 14/14、LlmDialogueDomainTests 57/57。覆盖请求与解析、错误及回显、排队预算、拒绝来源、响应读取取消、回退与修复取消、释放和非协作调用。
- PlayMode 的 ExternalDialoguePlayModeTests 4/4、DialogueApproachPlayModeTests 17/17、DialogueInputAndHistoryPlayModeTests 11/11、NpcDialoguePlayModeTests 7/7、NpcSocialConversationPlayModeTests 9/9。假传输下实际运行共享/独立面板、暂停启停、双视图来源、回退与双失败、稳定帧、跨场景取消与测试隔离。批处理没有产生可用的假回退截图，以断言和 XML 为准。
- EditMode 根结果为 `Skipped:Ignored`，跳过来自 VillageArtToolingTests 7 项和 VillageArtValidatorRuntimePolicyTests 19 项。PlayMode 跳过 PlayerRuntimeEvidenceCaptureTests 1 项。所有新增用例均执行，无新增跳过。
- 早期 `flash-compile.xml` 418/391/1/26（总数/通过/失败/跳过），QueuedRequestTimeoutDoesNotWaitForAConcurrencySlot 暴露排队计时任务已完成、延续尚未执行的竞态。在启动调用前检查计时任务完成态，保留原断言。后续 `flash-http.xml` 444/418/0/26、`flash-edit.xml` 448/422/0/26、`flash-play.xml` 142/141/0/1。补测时测试流引用旧成员名引起 CS0119，见 `.ai-tools/logs/flash-readgate-error.log`。该轮编译失败无有效新 XML，已更正为 ReadGate。确认 Unity 已退出且遗留空锁可独占后移至本机缓存，重新运行上表两套全量。
- 批处理日志含本机 Licensing 握手与令牌更新提示。编译期间旧 CS0414 来自 NpcNavigationRuntime、CS0219 来自 VillageNpcRosterInstaller、CS0618 来自 VillageArtImportContractTests。PlayMode 的无效 farClipPlane、缺失 worldTimeConfig 和双场景错误属于旧负向测试预期，最终未见新增编译错误或未预期测试失败。

### 首轮 Windows Development Build 与默认 Mock

- 构建进程退出 0，日志 `.ai-tools/logs/flash-build.log` 显示 `Build Finished, Result: Success.`。Unity 报告 162,787,829 字节，耗时 00:00:09.1627729。产物 `Builds/Windows/Hearthvale.exe` 为 666,624 字节，SHA-256 为 `FA01CCDBAA5F74C777609235B99BA8988285B2BF0754445E85BBA268B2E61EB7`。本次 Managed/Hearthvale.LLM.dll 的 SHA-256 为 `84B619F49284FBB5E62839E2766C4D7D8E7622A7E4E94D3790E5F687B29A59BE`。
- 构建目录 482 个文件扫描合成标记、独立密钥格式和完整鉴权值模式，未发现匹配。LLM 程序集含指定默认模型名。扫描仅作防误带检查。框架序列化和传输在 EditMode 假 handler 下验证，Windows 已编译并可启动。负责人未说明 5.3 所用平台。
- 清除 Player 子进程的全部七项配置，窗口化 1600×900 启动，日志 `.ai-tools/logs/flash-smoke.log` 确认 Resident。选择米拉，点击打招呼，看到自动接近，D1 08:53 获得继续回复，D1 09:18 告别得到离开回复。主面板显示最近 3 条与更早 1 条，历史显示完整 4 条，来源均为 `MOCK · MockLLMProvider`。关闭 Player 后退出码 0，未见运行时异常、鉴权头或敏感标记。
- [默认 Mock 主面板](mock-main.png) 与 [默认 Mock 独立历史](mock-history.png) 均来自该 Player。独立历史浮窗在此分辨率下覆盖主面板右缘，左上调试时间层在名册后可见，分别打开和关闭查看。未改场景或 UI 布局。截图只证明离线行为。

### 首轮仓库与范围

全量后定向恢复旧证据的 100 个已跟踪文件，额外生成的 frame-11.png 移到本机忽略缓存。恢复 Unity 自动写入的 NotoSansSC-Regular SDF.asset 与 Hearthvale-URP.asset。未改正式 Specs、ROADMAP、场景、Prefab、依赖或 ProjectSettings。Unity 进程已退出，项目锁已释放。

`powershell -NoProfile -ExecutionPolicy Bypass -File scripts/ai/check-repository.ps1` 的资源 meta 与敏感文件检查通过，8 个新 GUID 均唯一，`git diff --check` 通过。变更清单见 [APPLY_REPORT.md](APPLY_REPORT.md)。离线验收后为 25/30，负责人确认 5.3 后为 26/30，保留 5.4–5.7。

### Apply 阶段原始输出

两项退出码均为 0。

```text
> openspec validate phase3-real-llm-provider --type change --strict
Change 'phase3-real-llm-provider' is valid
> openspec validate --all --strict
✓ spec/camera-system
✓ spec/dialogue-approach
✓ spec/engineering-verification
✓ spec/llm-dialogue-provider
✓ spec/npc-daily-routine
✓ spec/npc-needs-utility
✓ spec/npc-runtime-navigation
✓ spec/npc-social-conversation
✓ change/phase3-real-llm-provider
✓ spec/player-controller
✓ spec/runtime-debug-ui
✓ spec/third-party-art-assets
✓ spec/unity-project-foundation
✓ spec/village-greybox
✓ spec/village-npc-roster-ui
✓ spec/village-presentation
✓ spec/world-time-runtime
Totals: 17 passed, 0 failed (17 items)
```

## 2027-01-01 配置、传输安全及意图提示复测

与首轮相同的 Unity 标准脚本和版本。对每个命令单独移除子进程的七项服务变量。测试工厂在读文件和环境前接管，使用内存环境和假文件、假 HTTP 及 Mock。真实服务只在单独启动的 Windows Player 验收中使用。没有对 Unity 授权通信做抓包。

- 首次 EditMode `qwen-config-edit.xml` 共 482 项，453 通过、3 失败、26 跳过。Unity 框架 JSON 读取器对尾逗号、缺右花括号过于宽松，现先检查平面对象完整性。第三项为新增测试误将敏感台词回显当成可回退情况，已按既有保护规则验证回显直接拒绝，再以独立的 401 请求验证回退和鉴权隔离。未改变业务重试规则或真实意图期望。
- 修正后 `qwen-recheck-edit.xml` 共 482 项，456 通过、0 失败、26 跳过。`qwen-recheck-play.xml` 共 143 项，142 通过、0 失败、1 跳过。补充 Windows UTF-8 BOM 兼容性和超时覆盖用例后再次构建并回归。测试脚本无独立筛选参数，相关夹具从全量 XML 单独核对。

### 追加默认值修订前的 Windows Development Build

- `powershell -NoProfile -ExecutionPolicy Bypass -File scripts/ai/unity.ps1 build-windows` 成功。Windows x64，Village 首场景，159,632,825 字节，8.0218704 秒。日志 `.ai-tools/logs/qwen-final-build.log`。
- `Builds/Windows/Hearthvale.exe` 为 666,624 字节，SHA-256 `FA01CCDBAA5F74C777609235B99BA8988285B2BF0754445E85BBA268B2E61EB7`。本次 `Hearthvale.LLM.dll` 的 SHA-256 为 `A589B5A5E53589246209E51E0897EAEBD3343248C6431067D67D99BC212C971D`。
- 482 个构建文件检查合成测试标记、完整鉴权值与常见密钥格式，以及是否夹带私有文件，未见匹配。这是防误带检查，真实密钥未用作扫描模式。

### 2027-01-01 修订前的回归记录

补测 BOM 后 `.ai-tools/test-results/qwen-final-edit.xml` 483 / 457 / 0 / 26，`qwen-final-play.xml` 143 / 142 / 0 / 1（依次为总数、通过、失败、跳过）。当时的本地模型在本机连续出现 30 秒超时，已由负责人更换。此前未完成的请求和超时均不计入新模型意图成绩。没有沿用先前的真实运行结果证明本次通过。

## 2027-01-01 最终默认模型 qwen2.5:3b

按负责人批准修订 14 个文件中的模型引用，包含纯 C# 默认值、3 个测试文件中的默认值和 404 提示、无密钥示例、README、TDD、AI 架构、D-037、提案、设计、LLM Delta、任务及 Apply 报告。README 同步显存充足时的覆盖方法。该次修订未调整提示词、评分、超时、重试或其他规则。

标准脚本依次执行 `test-editmode`、`build-windows`、`test-playmode`。最终新文件均以 `q3-` 为前缀。Unity 全量自动化与另行启动的 Player 真实验收分别记录。

### 最终构建

Windows Development Build 成功，159,632,825 字节、7.3645797 秒，日志 `.ai-tools/logs/q3-build.log`。产物 `Builds/Windows/Hearthvale.exe` 为 666,624 字节，SHA-256 `FA01CCDBAA5F74C777609235B99BA8988285B2BF0754445E85BBA268B2E61EB7`。本轮 `Hearthvale.LLM.dll` SHA-256 `1DE54E47256572A2D51CB0F952C3C8E554161ECCDB903CEAA278AA61A2599830`，确认编入新默认模型。扫描 482 个文件未命中合成标记、常见密钥格式、完整鉴权值或本地配置文件。

## 2027-01-01 · 5.4–5.6 人工验收与回归索引

负责人在 Windows Development Build 完成 [人工验收与截图核对](MANUAL_VERIFICATION.md)。Ollama 实测五条告别均离开、四条非告别均继续，DeepSeek 复测及 401 回退通过。双失败、恢复、缺模型和显式 Mock 回滚符合预期。重复告别校验失败及出戏台词保留为已知限制。自动化与人工验收分别计数。

下表沿用默认模型改为 `qwen2.5:3b` 后的全量回归。此后无源码改动，本次只整理证据、任务与检查结果，未重跑 Unity。如源码变更须重新执行回归。

| 本机 XML | 总数 | 通过 | 失败 | 跳过 | 根节点结果 |
|---|---:|---:|---:|---:|---|
| `.ai-tools/test-results/q3-edit.xml` | 483 | 457 | 0 | 26 | Skipped:Ignored |
| `.ai-tools/test-results/q3-play.xml` | 143 | 142 | 0 | 1 | Passed |
