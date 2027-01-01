# 玩家对话人工验收 · 2027-01-01

负责人在 Windows Development Build（Unity 2022.3.62f3c1，`Builds/Windows/Hearthvale.exe`）完成 5.4、5.5。下表按画面转录，配置依据负责人说明，截图显示服务来源，不能单独证明模型版本。自动化见 [TEST_RESULTS.md](TEST_RESULTS.md)。

## 复现方式

每组在启动终端设置环境变量，完全退出并重启 Player。下文的模式均指 `HEARTHVALE_LLM_PROVIDER`。本地使用 `OLLAMA_HOST=http://127.0.0.1:11434`、`OLLAMA_MODEL=qwen2.5:3b`，确认模型已安装、服务运行。远端使用 `DEEPSEEK_BASE_URL=https://api.deepseek.com`、`DEEPSEEK_MODEL=deepseek-flash`。按组设置 `DEEPSEEK_API_KEY`。进入居民模式，接近指定 NPC，发送后等到成功或系统失败，再打开历史核对来源、意图和条数。

## 5.4 真实回复与回退

### A · ollama 直连通过

五名 NPC 各做一次告别。四条非告别取米拉同一段历史中的全部四次自由输入，排除开场快捷语。以下为实际九句，早期计划中措辞不同的句子不计作已测。来源均为 PROVIDER · Ollama。

| NPC | 自由输入 | 实际回复 | 实际意图 | 截图 |
|---|---|---|---|---|
| 米拉 | 那先这样吧，回见！ | 再见。 | leave | [a-goodbye-mila.jpg](manual/a-goodbye-mila.jpg) |
| 布兰 | 谢谢你，我先走了。 | 再见。 | leave | [a-goodbye-bran.jpg](manual/a-goodbye-bran.jpg) |
| 塞拉 | 好了好了，不聊了，拜拜。 | 再见。 | leave | [a-goodbye-sela.jpg](manual/a-goodbye-sela.jpg) |
| 欧文 | 天色不早了，我得走了，再见。 | 再见。 | leave | [a-goodbye-owen.jpg](manual/a-goodbye-owen.jpg) |
| 托马斯 | 回头再聊，我该去干活了。 | 再见。 | leave | [a-goodbye-tomas.jpg](manual/a-goodbye-tomas.jpg) |
| 米拉 | 种了菜？什么菜？ | 白菜。 | continue | [a-ollama-continue.jpg](manual/a-ollama-continue.jpg) |
| 米拉 | 为什么种这个 | 因为这是你家的地，要照顾好。 | continue | 同上 |
| 米拉 | 我家的地吗？ | 是的，你家的地。 | continue | 同上 |
| 米拉 | 为什么你要帮我？ | 因为你是玩家，我帮你是为了任务完成。 | continue | 同上 |

告别 5/5 离开，非告别 4/4 继续。此结果只统计以上九句，同一 NPC 重复失败另列。

### B · deepseek 直连通过

本机安全设置有效凭据。米拉回答自由输入“收成怎么样？”时谈到雨水、麦子和冰雹，意图 continue。快捷语“我先走了，回头见。”得到“路上小心，回头见。”，意图 leave。均标示 PROVIDER · DeepSeek。见 [b-deepseek.jpg](manual/b-deepseek.jpg)。

### C · auto 回退通过

使用非空无效凭据并保持 Ollama 可用。米拉收到“为什么种白菜而不是其他的”，回复“因为白菜好种，产量高。”。历史标示 PROVIDER · Ollama、回退自 DeepSeek HTTP 401 鉴权失败、意图继续。五次发送共十条，逐轮一条玩家输入和一条成功回复，401 只在回复内摘要显示。见 [c-auto-fallback.jpg](manual/c-auto-fallback.jpg)。

## 5.5 失败、恢复与离线回滚

| 组别与操作 | 输入及观察 | 结论与截图 |
|---|---|---|
| D · auto 保持无效凭据，使 Ollama 不可达 | “你好，米拉。”“今天过得怎么样？”均显示 DeepSeek HTTP 401 鉴权失败 → Ollama ProviderUnavailable，系统提示“网络不可用；可再次发送消息重试。”两次发送共四条，无模拟回复。 | 预期失败通过。[d-double-failure.jpg](manual/d-double-failure.jpg) |
| D · 恢复本地服务后重试，仍用 auto 和无效凭据 | 重发“今天过得怎么样？”得到“今天天气不错，我种了点菜。”，来源 Ollama，附 DeepSeek 401 摘要。 | 恢复通过。[d-recovery.jpg](manual/d-recovery.jpg) 记录恢复后的会话，不能证明同进程热切换。 |
| D · 早期 ollama 不可达 | “你好，米拉。”仅显示网络不可用。 | [d-ollama-unreachable-early.jpg](manual/d-ollama-unreachable-early.jpg) 仅证明单服务网络失败，不计入 E。 |
| E · ollama 服务可达，临时设 `OLLAMA_MODEL=qwen2.5:0.5b-none` | “最近有什么需要帮忙的吗？”显示 HTTP 404，提示检查地址或执行 `ollama pull qwen2.5:0.5b-none`，可重新发送。该名称仅用于制造缺模型错误。 | 提示通过。[e-missing-model.jpg](manual/e-missing-model.jpg)。负责人确认没有自动下载，未采集网络跟踪。 |
| D/E · 保持模拟运行，查看米拉历史 | D 期间 NPC 继续运行由负责人人工确认，无单独截图。E 的 404 记录之后可见米拉与塞拉继续交谈并结束会话。 | 运行通过。[e-missing-model-and-npc-social.jpg](manual/e-missing-model-and-npc-social.jpg) 直接覆盖 E。 |
| F · 恢复模型设置，切换 mock 并重启 | “今天过得怎么样？”收到农夫的离线回复，来源 MOCK · MockLLMProvider。 | 显式回滚通过。[f-mock.jpg](manual/f-mock.jpg) 仅计模拟。 |

## 已知限制与证据边界

- 3b 台词质量有限。“因为你是玩家，我帮你是为了任务完成”会让人出戏，意图正确不代表内容合适。
- 同一 NPC 连续告别时，3b 容易重复“再见。”。米拉第一次离开成功，随后两次“谢谢你，我先走了。”均为 InvalidOutput / DuplicateOwnReply。中间只聊一句再告别仍失败。见 [a-same-npc-duplicate-limit.jpg](manual/a-same-npc-duplicate-limit.jpg) 和补充图 [a-same-npc-first-goodbye-passes.jpg](manual/a-same-npc-first-goodbye-passes.jpg)。机制上换 NPC 或先聊三句其他内容可把旧台词挤出最近 3 条去重窗口；此事为按实现推断，未逐项实测。保留既有去重与一次修复规则。
- NPC↔NPC 始终使用离线 Mock，与玩家对话的 provider 设置无关。
- 5.3 DeepSeek 首测于 2026-12-31 由负责人人工确认，无截图、平台未注明。B 是独立复测。
- C、D 使用的错误凭据为测试假值，未将其值写入文件。截图未见凭据或鉴权头。
- 已检查所附画面，来源、意图、故障摘要可辨，长句换行，未见正文重叠。局部裁图仅覆盖可见区域，未验证所有分辨率、其他模型或任意语句的准确率。
