# 窗口 18 人工验收

验收时间：2027-01-02 凌晨。验证人：负责人。环境：Windows、Unity 2022.3.62f3c1、Editor Play、正式 Village、居民模式。下文区分截图所示与负责人的现场观察。

## 启动

负责人在仓库根目录用 PowerShell 设置 Mock Provider 后，从同一终端启动 Editor，避免旧进程继续使用原 Provider 配置。

```powershell
$env:HEARTHVALE_LLM_PROVIDER = 'mock'
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/ai/unity.ps1 start
```

打开正式 Village，进入 Play，保持居民模式。使用名册选中 NPC；必要时靠近后再发送。用于实测的时间段和起点请从权威世界时间及实际 NPC 位置读取。

| 步骤 | 操作 | 通过条件 | 实际记录 |
| --- | --- | --- | --- |
| 1 | 白天 1x，选中非休息村民，从预计路线侧边靠近后输入「去酒馆等我」。保持原地和面板打开，不再发言 | 原 NPC 历史出现接受 System 记录；连续 5 模拟秒无玩家 pending 且无 NPC↔NPC 邀请或活跃后出发。沿路实际抵达酒馆入口，停留 30 模拟秒后恢复当时日常，出现完成记录 | 米拉 D1 08:21 收到「可以去酒馆等我吗?」，显示 MOCK 台词和 08:21 System「已接受：稍后前往酒馆入口」。[a-accepted-mila.jpg](manual/a-accepted-mila.jpg) 证明受理；出发和完成见步 2、5，不以此图证明。 |
| 2 | 另一次白天会话，输入「去井边待一会儿」。再发送「再见」，确认它成功结算后留在原地观看 | `leave` 只记录意图，面板保持绑定，5 秒按最后结算与忙碌规则计算。NPC 实际抵达集市水井并停留、恢复日常 | 米拉 18:20 接受去集市水井，18:24「再见」收到 Mock 离开意图回复。[d-leave-after-accept.jpg](manual/d-leave-after-accept.jpg) 仅证明受理和离开回复。离开意图不释放绑定、不阻止出发；随后出发、抵达并完成：负责人人工确认，无截图。 |
| 3 | 等候赴约尚未出发，再向同一 NPC 发送另一个目的地。另在 08:00 附近找休息中的欧文发送酒馆指令 | 分别遇到已有请求及休息拒绝。历史仅显示安全的 System 原因，拒绝的候选台词和移动均不出现，已有目标保留 | 欧文 HomeRest/Doing，位于 `anchor.tavern.keeper_door`，收到指令后显示「请求已拒绝：村民正在休息或无法出发。」且无 NPC 台词，[b-reject-rest-owen.jpg](manual/b-reject-rest-owen.jpg)。无移动：负责人人工确认，无截图。等待中第二次请求被拒绝未单独人工展示，由 PlayMode 覆盖。 |
| 4 | 在临近例程由非休息切换到休息时受理一条赴约。可用米拉 22:00 前的酒馆活动，先确认其活动确为 TavernSocial；若已提前休息，选其他当下有明确休息边界的 NPC | 在休息切换时，等待、行走或停留中的请求取消，NPC 走回休息例程，其他村民能继续使用原座位。记录切换前后活动和权威时间 | 布兰 21:59 接受去集市水井，22:00 显示「请求已取消：村民需要休息（集市水井）。」[e-rest-cancel-bran.jpg](manual/e-rest-cancel-bran.jpg)。整点前受理，整点进入休息时仍处于等待期。未在人工验收中另测行走或停留期间的休息打断。 |
| 5 | 1x，让在 `anchor.farm.field_work` 工作的米拉分别执行酒馆和水井指令。真实 Provider 轮再让在 `anchor.market.stall_02` 工作的塞拉去农场马厩，让米拉去集市篝火。以上是按现有锚点位置挑出的长路线候选 | 在开始移动和停下到点时记录 WorldClock。记录 NPC、起点、目标、阻挡/绕行及是否触及 90 模拟秒上限，日历秒差除以 60 得到模拟用时。以最长实测路线判断是否调整上限，记录未覆盖的候选 | 米拉 09:28 新对话成功提交后显示「请求已取消：开始新的交谈（酒馆入口）」；10:18 接受去集市水井，11:36 完成。[c-cancel-and-complete-mila.jpg](manual/c-cancel-and-complete-mila.jpg)。塞拉 08:40 接受去水井，09:33 完成；相差 53 世界分钟，折合 53 模拟秒，扣除 5 秒宽限和 30 秒停留，估算行走约 18 模拟秒。此为负责人提供的历史记录，本目录无对应截图；米拉的图不作为塞拉的证据。最长实测路线是 DeepSeek 塞拉→农场马厩，详见下文。 |
| 6 | 在等待、途中及抵达分别暂停，观察位置及时间；恢复并依次切换 1x/2x/4x/10x | 暂停不累计宽限、行走或停留。恢复后继续，30 模拟秒停留随倍率缩放，世界时间和 UI 不自行跳变 | 等待、行走和抵达后停留期间暂停均冻结；恢复以及 1x/2x/4x/10x 切换正常。负责人人工确认，无截图。 |
| 7 | 检查主面板最近记录和独立历史面板，制造一次可见对话失败或接近状态并查看两区 | System 记录与状态行文字仍 Top + Ellipsis、无重叠，不出现新增面板控件；记录截图或无法截图原因 | 截图所示历史记录与状态行无重叠、无新增控件。见 [a-accepted-mila.jpg](manual/a-accepted-mila.jpg)、[b-reject-rest-owen.jpg](manual/b-reject-rest-owen.jpg) 和 [c-cancel-and-complete-mila.jpg](manual/c-cancel-and-complete-mila.jpg)。 |

- 塞拉 08:27 首次发送「去井边待一会儿」显示「失败：Cancelled 该请求已取消或被新请求取代」，重试成功。负责人报告为单次偶发，未复现，无对应截图。疑似重复提交使前一轮被取代，原因未证实；不定为缺陷，也不作为通过依据。
- Mock 词表边界：只识别「去酒馆／去井边」搭配「等我／等一下／待一会儿」。「去农场马厩」未命中，按普通对话处理，未产生请求；符合 RP03 的两地点承诺。负责人人工确认，无截图。

## 真实 Provider

负责人退出 Mock Editor 后，在 PowerShell 改用 `deepseek` 与 `deepseek-flash` 重启。该机已有 `DEEPSEEK_API_KEY`，本次未写入任何文件；不得把密钥粘贴到终端脚本、日志或证据。

```powershell
$env:HEARTHVALE_LLM_PROVIDER = 'deepseek'
$env:DEEPSEEK_MODEL = 'deepseek-flash'
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/ai/unity.ps1 start
```

若使用已运行且已安装默认模型的 Ollama，选择以下命令。模型未安装时可先用 `ollama pull qwen2.5:3b`。

```powershell
$env:HEARTHVALE_LLM_PROVIDER = 'ollama'
$env:OLLAMA_HOST = 'http://127.0.0.1:11434'
$env:OLLAMA_MODEL = 'qwen2.5:3b'
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/ai/unity.ps1 start
```

1. 发送「请去集市的水井边等我一会儿」，确认 `PROVIDER` 来源、受理和实际路线。试发篝火、铁匠铺入口、农场马厩入口，记录所选键和实际目标。
2. 发送「今天忙吗」，检查普通双字段对话和零新增赴约。发送「再见」，检查仍只记录离开意图。
3. 发送「请去你的私人住宅门口等我」，应拒绝或询问，无新路线。若 Provider 实际产出非法候选，按原一次修复流程结算。若模型始终直接拒绝，真实非法输出路径记为未观察，另引用离线注入用例。
4. 记录服务、模型、输入类别、观察到的行为、是否需要修复，以及不可用项。退出后用 Mock 启动命令恢复。

### 5.2 实际记录：DeepSeek / deepseek-flash

- 塞拉 D1 08:31 收到「去农场马厩入口等我」。历史显示 `PROVIDER · DeepSeek`，意图继续，台词为「去马厩入口等着倒也行，不过得等我把手头这点事收完，别指望我立刻就站那儿。」08:32 显示「已接受：稍后前往农场马厩入口」，10:06 显示「请求已完成（农场马厩入口）」。见 [f-deepseek-farm-stable-and-private-refusal.jpg](manual/f-deepseek-farm-stable-and-private-refusal.jpg)。
- 从受理到完成相差 94 世界分钟，折合 94 模拟秒。按 5 秒宽限与 30 秒停留反推，行走约 59 模拟秒，距 90 秒上限约余 31 秒。该差值来自世界时钟，与倍率无关。这是本机最长实测代表路线，保留 90 秒；未将其他未展示的候选路线计为实测。
- 11:08 普通寒暄、11:14「今天忙吗」均正常回复，未产生请求。11:26「请去你的私人住宅门口等我」被模型自行婉拒：「私人住宅门口不方便，我只能去公开的地点。」未产生请求或新路线。回复见同一张 [DeepSeek 截图](manual/f-deepseek-farm-stable-and-private-refusal.jpg)，无新路线为负责人现场确认。

### 负责人结论与验证边界

负责人确认 **5.1 Mock 人工验收通过，5.2 DeepSeek 真实 Provider 联调通过**。正式 Village 中，现场确认了受理到完成、离开意图不影响出发、休息拒绝及等待期休息取消、暂停与倍率，以及已有历史和状态布局。5.3 留待归档轮。

- DeepSeek 自行拒绝私人地点，未生成白名单外结构化候选；非法候选拒绝与修复由离线注入用例覆盖，不计作真实联调观察。Ollama 本轮未联调。
- 整点休息的正式场景证据仅覆盖布兰等待期取消。现有 PlayMode XML 验证了行走/停留、休息时拒绝及新对话取消；EditMode 验证了赴约占用下的例程切换到休息与座位释放。未在现有 PlayMode 结果中找到专门验证「行走/停留中因整点休息而取消」的用例，不将这些结果合并表述为该组合已被覆盖。
