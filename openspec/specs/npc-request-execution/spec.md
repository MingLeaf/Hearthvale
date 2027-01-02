# npc-request-execution Specification

## Purpose

让玩家向当前正交谈的村民提出前往村内公开地点的临时请求，由游戏验证并执行。玩家可以从真实移动、原地停留、回归日常以及对话历史中的结算看到请求结果。

## Requirements

### Requirement: Only the current player conversation can offer a public destination

玩家只有通过当前对话对象的合法自由文本轮次才能提出赴约请求。补话、评估、快捷短语及 NPC 间台词 MUST NOT 提议或拒绝赴约。游戏 SHALL 将 `go_to` 与允许地点键映射到明确的公开锚点，且校验锚点在当前场景中的身份与类别。Provider 输出 MUST NOT 自行决定 NPC、坐标、持续时长或直接发出世界命令。

#### Scenario: RE01 Public place keys resolve to a single approved anchor

- **WHEN** 针对当前对话对象解析规范的 `go_to` 候选，分别传入 `tavern`、`market_well`、`market_bonfire`、`smithy`、`farm_stable`
- **THEN** 键依次只解析为 `anchor.tavern.entrance`（Tavern）、`anchor.market.well`（Market）、`anchor.market.bonfire`（Market）、`anchor.smithy.entrance`（Smithy）、`anchor.farm.stable_entrance`（Farm）。类别或归属不符、住宅、农舍入口、老板侧门和任意原始锚点 ID 均无法受理

#### Scenario: RE02 A stale response cannot start a request

- **WHEN** 发生同 NPC 新轮次取代、取消、超时、重复完成、切换 NPC 使原对话绑定失效或旧场景结果迟到，且旧结果含有合法地点候选
- **THEN** 旧结果不创建任何请求，不为旧目标发令，不改投当前 NPC。切换前已经受理的记录仍只属于原 NPC

#### Scenario: RE14 Capability isolation

- **WHEN** 上述无能力入口返回地点候选或婉拒字段
- **THEN** 拒绝该输出，不接受赴约，不开启拒约计费窗口。

### Requirement: The game visibly rejects ineligible requests without committing a promise

游戏 SHALL 在预检可达、NPC 可执行且没有既有请求时才受理，并于成功台词呈现之前给出裁决。状态拒绝 SHALL 用中性系统结果替代含候选的 NPC 回复。好感值 MUST NOT 作为硬拒条件。合法显式婉拒和游戏状态拒绝均 SHALL 按同一再找窗口结算。非法候选 SHALL 按对话结构修复规则结算。

#### Scenario: RE03 Rest, lost bindings and an unreachable destination are rejected

- **WHEN** 规范候选抵达时 NPC 正回家休息、睡眠或离休，或者运行时/目标锚点失效、站立不合法或没有完整路径，即使模型台词是「好，我这就去」
- **THEN** 原 NPC 会话显示中性拒绝及安全原因，未处理的承诺台词不出现，NPC 沿原日常，导航命令、revision 与占用不因预检而改变

#### Scenario: RE04 A second offer cannot overwrite a waiting request

- **WHEN** 等待释放的 NPC 又收到一个出自当前对话的合法候选
- **THEN** 第二个候选明确拒绝，原目标仍是唯一受理请求，新目标不产生导航命令

#### Scenario: RE15 Refusal is not a technical failure

- **WHEN** 分别收到合法 requestDeclined:true、已有请求时的第二个合法提议、普通闲聊、未通过校验或过期的提议
- **THEN** 前者发布婉拒，第二种仅发布中性拒绝，均不开新请求，未结束则从拒绝时开 60 秒窗；兼有 leave 时只开结束冷却后的窗。其余不因拒约开窗。

#### Scenario: RE16 Low affinity permits valid offers

- **WHEN** 好感为 0 但当前有效轮次产生合法可达候选且无状态冲突
- **THEN** 照常受理，即便同时 leave 也先结算候选再释放绑定。

### Requirement: An accepted NPC travels, waits in simulation time and returns to routine

请求 SHALL 等玩家对话释放及既有 NPC 社交结束，再抢占日常导航；沿实际导航抵达同一锚点后停留 30 模拟秒，随后回归当时应执行的日常。计时 SHALL 仅随权威模拟帧推进。

#### Scenario: RE05 A conversation releases before departure

- **WHEN** 当前轮受理赴约，其后对话保持绑定，或因距离、切换、隐藏/禁用面板或失去对话权限而失效
- **THEN** 只有连续 5 模拟秒无该 NPC 的玩家轮次 pending 且无 NPC↔NPC 邀请/活跃才出发。绑定失效只取消尚未结算的轮次，5 秒规则照常适用；玩家可原地观看赴约，有效 `leave` 释放绑定且不撤销已受理的请求。仅面板保持打开不阻碍出发

#### Scenario: RE06 Offline village interaction reaches the public anchor

- **WHEN** 在正式 Village 用 Mock 对当前 NPC 输入「去酒馆等我」，完成该轮并释放对话
- **THEN** 玩家在既有历史看到接受，NPC 沿真实路径抵达酒馆入口、停留满 30 模拟秒，之后由当前例程恢复日常并出现完成记录，向原会话归属一次 +2（受净额和取值限制）。没有移动 NPC 的传送，也没有新 UI 对象

#### Scenario: RE07 Pause, scale and duplicate frames preserve elapsed time

- **WHEN** 等待、行走或停留期间暂停、恢复、切到 1x/2x/4x/10x，或者重复提交一个已消费模拟帧
- **THEN** 重复帧和暂停均不推进；首次抵达帧不计作停留；按有效模拟增量达到 30 秒的首帧才完成停留。暂停中完成的对话可受理，NPC 须在恢复且满足释放条件后才出发

#### Scenario: RE17 Completion is idempotent

- **WHEN** 同一完成结果重复到达，或另一次请求仅受理、行走失败或被取消
- **THEN** 只有真实完成计一次奖励，重入不再计分，其余无完成奖。

### Requirement: Higher-priority activity and navigation failure settle the request

已受理赴约 MUST 使摸鱼让路。正在进行的玩家和 NPC↔NPC 对话 SHALL 优先于赴约。进入休息、上下文失效或请求导航失败时 SHALL 可见地结算一次，在可用时交还日常控制。场景或运行时结束 SHALL 清除所有请求和旧结果。

#### Scenario: RE08 Existing social conversations retain priority

- **WHEN** 释放检查时 NPC 有既有邀请或活跃社交，或配对流程尝试加入处于等待、行走或停留阶段的另一个 NPC
- **THEN** 前者不会被请求移动或中断对话，后者不会成为新配对参与者。现有社交结束且其它条件成立后才能出发

#### Scenario: RE09 Player submission interrupts travel or dwelling

- **WHEN** 玩家在目标行走或停留期间经既有范围与忙碌校验成功向同一 NPC 提交一轮对话
- **THEN** 赴约在下一导航步前取消一次，终止请求拥有的移动或停留并恢复例程。仅自动接近、失败提交、切换选中或与另一 NPC 对话均不取消

#### Scenario: RE10 Rest interrupts any live request

- **WHEN** NPC 在等待、行走或停留时例程选择 HomeRest 或 LeaveRest，包含整点、活动结束或需求阈值的切换
- **THEN** 赴约在本次仲裁结束，休息导航优先恢复，原占用无泄漏，需求与例程快照不会被重复补算，赴约抵达不会被视为日常活动抵达

#### Scenario: RE11 Failed travel settles once within its budget

- **WHEN** 出发二次校验失败、路线后来不完整、运行中阻塞/失去导航上下文、导航 revision 被换掉或 90 模拟秒内未抵达
- **THEN** 请求一次失败或取消，不进入停留、不在原命令的内置重算之外反复发令，不撤销已经换成其他所有者的命令；可用时由当前日常接回。匹配的抵达与 90 秒上限同帧时以抵达为准

#### Scenario: RE12 Session teardown releases owned state

- **WHEN** 场景卸载、Coordinator 禁用或权威 session 替换，此时有正在运行的请求和另一个尚未返回的模型轮次
- **THEN** 请求占用、导航所有权、对话绑定与旧结果随旧实例清理。重复清理安全，重新进入场景不会执行旧请求或写入旧历史

#### Scenario: RE18 Only player submissions interrupt travel

- **WHEN** 分别触发补话、评估、接近失败和玩家成功提交
- **THEN** 仅最后一项能中断行走或停留。等待期间补话 pending 仍计入连续空闲检查，评估不计。

#### Scenario: RE19 Successful admission preempts a slack journey

- **WHEN** 摸鱼找人途中玩家成功提交或受理赴约
- **THEN** 立即让路，仅停止自有 revision，恢复当前例程并按原赴约规则继续。未成功的接近或提交不影响赶路，已发社交邀请和活跃对话仍优先。

### Requirement: Request outcomes stay visible and contain only safe status data

赴约结果 SHALL 通过原 NPC 的现有内存历史显示。系统状态和诊断 MUST 仅使用固定文案、白名单地点名、必要的稳定 ID、阶段或有限原因码。MUST NOT 附带玩家原文、模型原文、完整头部、凭证或私人认知。

#### Scenario: RE13 History remains isolated and diagnostics are sanitized

- **WHEN** 两个 NPC 有各自对话，用测试 Provider 注入非法地点、错误体和带敏感标记的诊断，并触发一次真实游戏拒绝或失败
- **THEN** 请求结果仅在原 NPC 现有历史显示，系统消息与日志均没有注入的标记或载荷片段。原有历史上限和 Top + Ellipsis 布局继续生效，无新增状态控件
