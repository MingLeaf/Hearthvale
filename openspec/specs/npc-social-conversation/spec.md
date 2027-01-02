# npc-social-conversation Specification

## Purpose

规定 NPC↔NPC 成对短对话的确定性世界规则与可观察行为：谁在何时发起、找谁、是否接受、说什么、说多久、如何结束与恢复日程，以及玩家对正在对话中的 NPC 的接入限制；其选择层与台词层作为可替换 seam，本轮仅用离线确定性规则实现。

## Requirements

### Requirement: Autonomous NPC-to-NPC conversations occur without player input

正式 Village 中两名 NPC SHALL 能自发开始并完成一段成对短对话，全程不依赖玩家输入、真实模型、网络或 API Key。该行为 MUST 在玩家处于居民或观察（含上帝视角）模式且无任何玩家操作时照常发生；NPC MUST NOT 因该功能主动向玩家发起对话，玩家 MUST NOT 被自动邀请或加入。

#### Scenario: Conversation happens in observer mode with no input

- **WHEN** 相机处于观察模式稳定态、玩家没有任何输入，且满足条件的两名 NPC 靠近
- **THEN** 两名 NPC 自动开始并完成一段成对短对话，双方历史都出现对应记录，整个过程不需要玩家操作

#### Scenario: Conversation happens in resident mode when the player is idle

- **WHEN** 相机处于居民模式、玩家静止不操作，且满足条件的两名 NPC 靠近
- **THEN** 两名 NPC 同样自动开始并完成对话，不依赖玩家点击或移动

#### Scenario: Player is never invited or joined

- **WHEN** 任意 NPC↔NPC 对话开始、进行与结束
- **THEN** 玩家不会被自动邀请或加入对话，也不会出现指向玩家的自动对话请求

### Requirement: Pairing selection is deterministic and proximity-gated

普通配对选择层 SHALL 仅把同时满足以下条件的 NPC 对视为候选：双方都静止驻留（`Doing` 且非导航中）、都无玩家有效绑定、待处理轮次或其他社交占用、双方均无已受理且未结算的赴约请求、双方冷却已过、且水平距离 ≤ `4m`（XZ，邀请时复检）。普通配对 MUST 最近优先，`NpcId` 作 tie-break，每 5 模拟秒或到达驻留时评估。摸鱼预选不限距离，抵达当前 XZ ≤4 米后才可发邀。摸鱼发起时 MUST 按发起者对候选者的 w=ln(max(1,好感)) 确定性加权抽取，不按最近重选，评估 MUST 低频或事件驱动而非每帧轮询；相同世界快照 MUST 产生相同配对与发起者，且不引入新的动机系统。

#### Scenario: Nearest eligible pair starts a conversation

- **WHEN** 普通配对时一名 NPC 与两名以上同样合格的 NPC 都满足距离、驻留、空闲与冷却条件
- **THEN** 系统按最近优先、`NpcId` tie-break 确定性选出唯一一名对象并开始对话

#### Scenario: Non-stationary NPCs are excluded

- **WHEN** 一名候选 NPC 正处于导航中（非 `Doing` 驻留）
- **THEN** 该 NPC 不进入候选，不会被选为发起者或对象

#### Scenario: Distance, busy, and cooldown gate candidates

- **WHEN** 两名 NPC 距离大于阈值，或任一方已在对话中，或任一方仍在冷却期
- **THEN** 该对不开始新的对话

#### Scenario: Same snapshot yields the same pairing

- **WHEN** 以完全相同的世界快照、位置、驻留状态与冷却重复评估选择
- **THEN** 两次得到相同的配对对象与发起者，不因帧时序或字典顺序而变化

#### Scenario: Selection is not evaluated every frame

- **WHEN** 世界在无相关状态变化下连续推进多个稳定帧
- **THEN** 选择评估按低频节拍或事件触发发生，而不是每帧轮询，也不产生逐帧分配

#### Scenario: RS01 Accepted requests exclude both sides of new pairings

- **WHEN** 一名本来满足距离、需求、驻留和冷却条件的 NPC，处于赴约等待释放、行走或停留，且接着进入请求终态
- **THEN** 赴约期间不能成为新配对的发起人或对象；终态后恢复正常候选规则，已存在的邀请或活跃会话不会被赴约打断

#### Scenario: Weighted talk is bounded and offline

- **WHEN** 摸鱼触发 talk，提供自身为零的五人好感行，存在自身、休息、睡眠、行走、冷却、玩家或社交忙碌、赴约、原地摸鱼休息或超距者
- **THEN** 排除除超距外的上述不可用者，距离本身不影响权重。仅对合格者按稳定 ID 顺序累计权重抽样，全零时均匀选，空集返回 null 不抛错，不调用模型或导航。

#### Scenario: RS02 Weighted selection is global but invitations require proximity

- **WHEN** 同一合格对象分别处于 3.999、4、4.001 米，或邀请后距离扩大
- **THEN** 三者均可被 talk 选中。普通配对与实际发邀只允许前两者，最后一者须先走近。复检超距拒绝。垂直高度不计。由 3.999 移至 4 米仍可接受，移至 4.001 米须拒绝。即使仍在 4 米内，受邀者进入冷却也须拒绝。

### Requirement: Conversation pursuit excludes rest and requires an unmet social need

候选活动 MUST 排除休息与离开类状态：`LeaveRest` 与 `HomeRest` 的 NPC MUST NOT 发起或加入对话，仅非离开且非休息的 `Doing`（如工作、酒馆社交）可参与。普通配对 MUST 至少一方当前 `Social` ≤ 可配置的 `SocialSeekThreshold`（默认 `70`，越高越接近满足）；仅一方达标时由其发起，双方都达标时仍取较小 `NpcId` 发起。摸鱼的 65% 主动分支 MUST 由摸鱼者发起且免此需求门槛，仅从 Work/Doing 出发，离岗后允许在邀请距离内停步交谈，受邀者仍须驻留。该门槛 MUST NOT 修改 Needs/Utility 的评分、衰减或占用规则。

#### Scenario: Resting or sleeping NPCs never converse

- **WHEN** 一名 NPC 处于 `HomeRest`（在家休息/睡眠）或 `LeaveRest` 的 `Doing`
- **THEN** 该 NPC 不会被选为发起者或对象，也不与任何人开始对话

#### Scenario: Socially satisfied pairs do not converse

- **WHEN** 普通配对时一对本已接近且非冷却中的 NPC 双方 `Social` 都高于 `SocialSeekThreshold`
- **THEN** 他们不会开始新的 NPC↔NPC 对话

#### Scenario: Unmet social need determines the initiator

- **WHEN** 普通配对时一对合格 NPC 中仅一方 `Social` ≤ 阈值
- **THEN** 由该方发起；若双方都 ≤ 阈值，仍取较小 `NpcId` 一方发起，结果确定

#### Scenario: Social gate never changes needs rates

- **WHEN** 一段 NPC↔NPC 对话发生并结束
- **THEN** 不存在对话专用的需求速率，Needs 仅按既有集成规则随时间变化，Utility 评分与占用规则不变

#### Scenario: Slack initiative alone bypasses social need

- **WHEN** 在岗摸鱼者和一名可交谈对象的 Social 均超过 70
- **THEN** 聊天分支仍可邀请，普通评估不能凭此发起。

### Requirement: Invitation handshake has bounded timeout and simple accept/reject

发起者邀请后 MUST 原地等待；受邀者 MUST 按确定性简单规则接受或拒绝（如正在离开/回家或已忙碌则拒绝）。邀请 MUST 在`10` 模拟秒内无应答时超时取消；明确拒绝 MUST 仅使发起者对受邀者 −1，超时或撤销不扣。摸鱼邀请失败立即恢复当前日常，不重邀。

#### Scenario: RS03 Travel does not reserve the target

- **WHEN** 唯一目标在 4 米外，随后变忙、休息、离开、进入冷却、赴约、失效或被其他对话占用
- **THEN** 邀请前放弃赶路，不扣分不改选。若仍合格，进入 4 米时只发一次邀请，10 秒应答从发邀计。

#### Scenario: Eligible invitee accepts and conversation starts

- **WHEN** 发起者邀请一名仍满足距离、驻留、空闲与冷却条件的受邀者
- **THEN** 受邀者接受，双方进入一段 2 人对话，发起者不再继续等待

#### Scenario: Leaving invitee rejects

- **WHEN** 受邀者正在离开或回家等关键状态而无法留下交谈
- **THEN** 受邀者拒绝，双方不进入对话且不写台词、不进入 hold，仅发起者对受邀者 −1

#### Scenario: Unanswered invitation times out

- **WHEN** 邀请在`10` 模拟秒内未得到接受或拒绝
- **THEN** 邀请超时取消，普通发起者恢复原 Routine，摸鱼者恢复当前日常，双方不计分，双方历史都不产生对话台词记录

#### Scenario: Cooldown rejection is not a filtered candidate

- **WHEN** 抽样时对方已冷却，或有效邀请后受邀者在复检时进入冷却
- **THEN** 前者被排除且不扣。后者明确拒绝只扣发起方一次，反向不扣，不产生成功历史。

### Requirement: Active conversation is two-person, bounded, and simulation-time paced

激活的对话 MUST 恰好为 2 名 NPC；双方 Routine MUST 暂停决策与移动（最小 hold）。对话 MUST 按权威模拟时间每 `1.5` 模拟秒交替一轮，每轮先按说话者意愿掷骰；命中时离线 Mock 以真实原因提前 leave，未命中保留默认零基 `leaveTurnIndex=4`，并在达到配置的回合上限（通常 `4–6` 轮，默认 6）、累计达到 `20` 模拟秒、或台词判定 `leave` 时结束；暂停 MUST 冻结推进，`1x/2x/4x/10x` MUST 按同一倍率缩放，MUST NOT 建立第二时钟。

#### Scenario: Turns advance on simulation time and alternate

- **WHEN** 一段对话处于进行中且世界未暂停
- **THEN** 双方按约每 `1.5` 模拟秒交替交换一条台词，多句不拆轮，序列稳定可预期

#### Scenario: Maximum turn count ends the conversation

- **WHEN** 对话实际轮数达到配置上限（通常 `4–6` 轮）而尚未因其他条件结束
- **THEN** 对话在该上限处结束，双方解除 hold，按当前 Routine 恢复

#### Scenario: Maximum duration ends the conversation

- **WHEN** 对话累计达到 `20` 模拟秒而尚未因其他条件结束
- **THEN** 对话按配置时长上限结束，双方解除 hold，按当前 Routine 恢复

#### Scenario: Mock leave intent ends the conversation

- **WHEN** 某句台词判定为 `leave`
- **THEN** 对话在该句记录后结束，双方解除 hold，按当前 Routine 恢复

#### Scenario: Pause freezes and multiplier scales the cadence

- **WHEN** 对话进行中世界被暂停、随后以某批准倍率恢复
- **THEN** 暂停期间不推进任何台词，恢复后按所选倍率同比例缩放台词推进，不出现跳步或第二时钟

#### Scenario: Both routines are held during the conversation

- **WHEN** 一段对话处于进行中
- **THEN** 双方不发起 Routine 决策、不移动、不重新提交导航，直到对话结束

#### Scenario: Early exits do not erase upper bounds

- **WHEN** 分别让首轮命中、全程未命中、禁用提前告别并设四轮上限，或让时长上限与下一次发言同刻到达
- **THEN** 分别在首轮、第 5 轮、第 4 轮、20 秒到期发言前结束。失效或例程转换可更早释放关联双方。

### Requirement: Conversation end resumes routine and applies cooldown

对话结束（正常、`leave` 或失败）时双方 MUST 立即退出 hold，双方恢复 Routine，按当前权威时间与需求重新决策且 MUST NOT 被强制送回原锚点；两名参与者 MUST 进入 `5` 模拟秒的冷却后才能再次参与 NPC↔NPC 对话。双方均有成功发言并以有效 leave、轮数或时长正常结束时 MUST 双向各 +1，同一无序对 60 模拟秒内最多一次。结束 MUST NOT 改变 Needs/Utility 规则或锚点占用语义。

#### Scenario: Routines resume and re-decide after conversation

- **WHEN** 一段对话结束
- **THEN** 双方立即退出 hold，立即按当前时间与需求重新评估 Routine，不强制返回对话前的锚点

#### Scenario: Cooldown prevents immediate re-pairing

- **WHEN** 一对 NPC 刚刚结束对话且仍处于冷却期，即使再次靠近
- **THEN** 系统不会立即让他们开始新对话，直到冷却结束

#### Scenario: Failure also resumes routines

- **WHEN** 对话因台词非法、失败或结束条件以非正常路径终止
- **THEN** 双方同样退出 hold、按当前 Routine 恢复并进入冷却，不卡在对话状态

#### Scenario: Rewards have an independent clock

- **WHEN** 正常奖励后 4.999 秒、5 秒复查配对，60 秒内再次正常结束，满 60 秒换发起人正常结束
- **THEN** 不足 5 秒均不能与任何 NPC 配对，满 5 秒可配对。60 秒内不重复奖励，满 60 秒双方各 +1。单方早退、外部打断、台词失败均不奖，已 Active 者仍有 5 秒冷却。

### Requirement: Each NPC-to-NPC line is recorded to both isolated histories

每次 NPC↔NPC 交换的每一句 MUST 写入双方各自隔离的内存对话历史，如实标注说话者（本 NPC / 其他 NPC）、对方标识、来源（NPC 对话）、意图（如有）、权威时间快照与来源 Provider；每 NPC 上限 `128`、仅内存、场景重载清空且不持久化 MUST 保持不变。失败或非法台词 MUST 以可见系统记录结算，MUST NOT 发布伪造台词；该失败记录的文本 MUST 为中性说明（如“NPC 对话中断：台词校验失败（原因）”），MUST NOT 含玩家对话的“可再次点击快捷短语或发送消息重试”提示，并 MUST 保留失败分类、原因、来源 Provider、对方与权威时间。

#### Scenario: Both histories receive the mirrored lines

- **WHEN** 米拉与布兰完成一段对话
- **THEN** 米拉与布兰各自的历史都包含这段对话的全部台词记录，且说话者与对方标注互相对应

#### Scenario: Provenance and time are truthful

- **WHEN** 检查任一 NPC↔NPC 记录
- **THEN** 该记录包含说话者（本 NPC 或其他 NPC）、对方标识、来源“NPC 对话”、意图（如有）与权威时间快照，不被显示成玩家发言或真实模型回复

#### Scenario: History bound and reload clearing are preserved

- **WHEN** 单个 NPC 记录超过 `128` 条，或 Village 卸载并重新加载
- **THEN** 超出上限只移除最旧记录；重载后所有 NPC 历史为空，NPC↔NPC 记录不可恢复

#### Scenario: Invalid or failed line is visible without fabrication

- **WHEN** 台词来源返回非法输出或失败
- **THEN** 双方历史出现可见系统失败记录，对话结束，不追加伪造的 NPC 台词

#### Scenario: Failure record text is neutral and never a player retry hint

- **WHEN** 一段 NPC↔NPC 对话因台词校验失败或其它失败结束并写入系统失败记录
- **THEN** 双方记录文本为中性说明（如“NPC 对话中断：台词校验失败（原因）”），不含“可再次点击快捷短语或发送消息重试”，并保留失败分类、原因、来源 Provider、对方与权威时间

#### Scenario: Same pair can converse repeatedly without mock line repetition failures

- **WHEN** 同一对 NPC 在冷却结束后连续进行至少 3 轮对话
- **THEN** 每轮每一句都由确定性 Mock 台词来源避开说话者最近自身台词后成功生成并写入双方历史，没有任何一轮在首句因重复最近台词而以失败记录结束

### Requirement: Player interaction with a busy NPC is rejected before approach and again on arrival

玩家仍可用现有面板与 NPC 对话；当目标 NPC 已参与或即将参与 NPC↔NPC 对话时，玩家提交 MUST 在启动自动接近前被拒；若提交时目标空闲但接近途中目标进入了 NPC↔NPC 对话，则到达回调 MUST 在真正提交前再次校验并以可见原因拒绝（保留草稿、不写历史、不打断该 NPC 对话）。所有拒绝 MUST NOT 启动/继续提交请求、MUST NOT 写历史，且 MUST NOT 改变正在进行的 NPC↔NPC 对话。历史面板 MUST 只读显示 NPC↔NPC 记录。

#### Scenario: Quick phrase to busy NPC is rejected before approach

- **WHEN** 目标 NPC 正在 NPC↔NPC 对话中，玩家点击任一快捷短语
- **THEN** 面板显示可见拒绝原因（如“{name}正在和{other}交谈，稍后再试”），不启动自动接近、不提交请求、不写历史，且该 NPC↔NPC 对话继续不受影响

#### Scenario: Free text to busy NPC is rejected before approach

- **WHEN** 目标 NPC 正在 NPC↔NPC 对话中，玩家发送合法自由文本
- **THEN** 面板显示可见拒绝原因，不启动自动接近、不提交请求、不写历史，且该 NPC↔NPC 对话继续不受影响

#### Scenario: Arrival rechecks a target that became busy during approach

- **WHEN** 玩家提交时目标空闲并开始自动接近，但接近途中目标进入了 NPC↔NPC 对话
- **THEN** 到达回调在提交前重校验并显示可见拒绝原因，保留玩家草稿、不写历史、不提交请求，且不打断该 NPC↔NPC 对话

#### Scenario: History panel shows NPC-to-NPC records read-only

- **WHEN** 玩家选中一名刚参与过 NPC↔NPC 对话的 NPC 并打开历史面板
- **THEN** 历史面板只读显示这些记录（含对方、来源、意图与时间），玩家不能通过历史面板加入或改变该对话
