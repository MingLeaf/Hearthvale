# Tasks

## 1. 模型契约与校验

- [x] 1.1 扩展 `LlmContracts` 与 `DialogueResponseValidator`，为启用能力的自由文本轮次严格解析可选候选，保留旧 DTO 调用与原有双字段校验。验证 RP01。
- [x] 1.2 将允许地点和能力上下文贯穿 `DialogueRuntime`、`LLMDialogueScheduler` 与修复/回退；非法候选不发布台词也不绕过一次修复及原总预算。验证 RP02 和 RE02。
- [x] 1.3 扩展 `ChatCompletionsClient` 的自由文本提示与 `MockLLMProvider` 确定性规则；更新已不适用的 Mock 台词，保留来源标签、鉴权和普通告别路径。验证 RP03、提示最小化和无网络工作流。

## 2. 状态机与执行

- [x] 2.1 在 Agents 定义五个规范地点映射及类别/Kind 校验，验证正式场景锚点快照与禁止目标。覆盖 RE01。
- [x] 2.2 实现纯 C# 请求状态机，接收模拟帧和外部观测，验证每 NPC 单条、连续 5 模拟秒无玩家轮次 pending 且无社交邀请/活跃才出发、匹配命令抵达后的 30 秒停留、90 秒行走上限与单次终态。覆盖 RE04、RE05、RE07、RE11。
- [x] 2.3 在导航运行时复用站立与完整路线校验做无副作用预检，出发时沿用真实导航和现有有界重算；按目标与 revision 识别归属。覆盖 RE03、RE06、RE11。
- [x] 2.4 给 RoutineDriver/活动状态机接入显式短期中断与恢复，复用 `TryAdvanceTo` 与占用清理，禁止错误抵达或重复补算；覆盖休息优先、原座位释放和按当前例程恢复。覆盖 RE06、RE10。

## 3. Coordinator 与对话接线

- [x] 3.1 Coordinator 持有请求状态，消费 session/frame、处理有效帧前的休息与取消、导航步后的匹配结果及配对前的出发仲裁。覆盖 RE05、RE07、RE09–RE12。
- [x] 3.2 在当前对话入口绑定实际提交与目标世代，正式场景由 Coordinator 有界排空；在 pending 合法性核对后、历史提交前受理。绑定失效只取消尚未结算的玩家轮次；连续 5 模拟秒无玩家轮次 pending 且无社交邀请/活跃即出发。验证暂停、切换、隐藏/禁用、离开范围、失去居民模式与独立 runtime。覆盖 RE02–RE05。
- [x] 3.3 新配对结合 request-busy 信号，保留已存在的社交邀请、活跃会话与玩家双重拒绝。覆盖 RE08 和 RS01。
- [x] 3.4 复用每 NPC 历史呈现安全的请求接受、拒绝和终态，使用既有布局。覆盖 RE13。

## 4. 测试与回归

- [x] 4.1 EditMode 覆盖 RE01、RE02 的调度身份分支、RE04、RE05 的计时与 pending 分支、RE07 的纯时间分支、RE10/RE11 的纯中断与命令归属分支、RP01–RP03、RS01。运行修改后的 `llm-dialogue-provider` 原场景对应的 provider、scheduler、validator、历史、外部 HTTP stub 与生命周期回归；覆盖失败、超时、取消、限流、非法输出与过期。
- [x] 4.2 PlayMode 覆盖 RE02 的 UI 绑定分支、RE03、RE05 的面板/距离释放、RE06–RE13。运行现有 dialogue approach、对话输入/历史、社交、routine/Needs、导航及 WorldRuntime 回归。覆盖 `Dialogue execution never mutates the authoritative world or NPC simulation` 下的三项原有场景，以及历史隔离 requirement 下的 UI/重载场景。
- [x] 4.3 按 EditMode/PlayMode 的覆盖矩阵复核各增量 Scenario。兼容性场景使用对应旧测试或更新后的测试，保留断言强度。运行仓库统一验证与现有 Village 导航验证，记录编译错误/警告、实际测试总数、通过/失败/跳过及结果位置。

## 5. 证据与验收

- [x] 5.1 负责人按验收脚本在正式 Village 用离线 Mock 检查「去酒馆等我」「去井边待一会儿」、完成/拒绝及休息中断。玩家可原地观看赴约，`leave` 不释放绑定。以 1x 检查最远代表路线，另检查暂停、倍率及历史与状态行不重叠；记录截图或无法截图的缘由。
- [x] 5.2 通过人工配置委托本地安全环境验证至少一种真实 Provider 的当前轮候选、普通回复和无效候选处理，分别记录服务/模型与观察结果。若服务、凭据或人工窗口不可用，按实际情况列为未验证，Mock 不替代真实联调。
- [x] 5.3 在 `docs/evidence/phase3-npc-request-execution/` 记录自动结果与人工验收证据，不包含凭证、完整请求或敏感日志，验证临时测试对象/资源已清理。出具负责人复核记录后，再按独立归档轮同步 README、TDD、Architecture、DECISIONS、ROADMAP 和正式 Specs。
