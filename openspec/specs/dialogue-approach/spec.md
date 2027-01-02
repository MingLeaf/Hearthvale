# dialogue-approach Specification

## Purpose
规定居民模式下玩家与 NPC 对话前的接近行为：距离足够时立即提交；否则玩家角色经导航校验自动走近有效停靠点，期间可被手动输入、切换模式或切换目标中断，目标移动最多重算一次，不可达、阻挡或超时以可见失败结束且不无限重试。玩家向正在或即将参与 NPC↔NPC 对话的目标提交时，MUST 在启动接近前拒绝，并在到达回调时再次校验。

## Requirements

### Requirement: Dialogue can only be initiated in stable resident mode with player control

只有相机处于居民模式稳定态且玩家控制可用时，玩家才可发起 NPC 对话。观察模式或相机模式过渡期间，快捷短语按钮、自由输入框与发送按钮 MUST 禁用，并经输入框占位符显示可见原因（观察稳定态“观察模式不能对话”、过渡“相机切换中，暂时不能对话”、控制不可用“玩家控制当前不可用”，三者 MUST NOT 写入对话框状态行）；点击头像或条目 MUST 只展开详情并按既有规则对焦；NPC MUST NOT 主动向玩家开启新会话，只有玩家先开口且绑定有效的会话才允许有限补话。历史按钮与历史面板在观察模式下 MUST 保持只读可用。

#### Scenario: Observer mode disables dialogue initiation with a visible reason

- **WHEN** 相机处于观察模式稳定态，玩家查看 NPC 面板
- **THEN** 四个快捷短语按钮、输入框与发送按钮均不可交互，输入框占位符显示“观察模式不能对话”、对话框状态行不含模式原因，点击头像或条目只展开详情并触发既有的一次性对焦

#### Scenario: Transition disables dialogue initiation

- **WHEN** 相机正在进入或返回观察模式的过渡期间，玩家查看 NPC 面板
- **THEN** 对话入口禁用并显示可见原因，不提交任何对话请求，也不改变进行中的相机过渡

#### Scenario: NPCs never start a conversation with the player

- **WHEN** 玩家没有已打开且有效的交谈，静止、移动或世界时间推进任意时长
- **THEN** 任何 NPC 都不主动向玩家发起对话，不出现向玩家自动发起的请求或伪造玩家发言，NPC 间镜像仍可正常出现

### Requirement: Dialogue submits immediately when the player is within talk distance

通过模式、忙碌、会话及冷却检查后，居民模式下玩家与目标 NPC 的水平面距离（忽略高度差）≤ 交谈距离（默认 `2.5 m`，可配置）时，点击快捷短语或发送合法自由文本 MUST 立即提交对话请求，MUST NOT 启动自动接近或移动玩家。

#### Scenario: In-range interaction submits without moving the player

- **WHEN** 通过入口检查的玩家站在目标 NPC 水平距离 `2.5 m` 内，点击任一快捷短语或发送合法自由文本
- **THEN** 对话请求立即提交，玩家位置不因该次交互改变，面板显示待处理与随后的回复或失败

#### Scenario: Height difference does not block in-range dialogue

- **WHEN** 入口可用且玩家与目标 NPC 水平距离在交谈距离内但存在台阶或坡度造成的高度差
- **THEN** 仍按水平距离判定为可交谈并立即提交，不启动自动接近

#### Scenario: Cooldown blocks even a nearby send

- **WHEN** 玩家距刚结束交谈的村民不足 2.5 米，在 15 模拟秒冷却内按回车或点快捷短语
- **THEN** 可见固定冷却原因，不走路、不提交、不写历史、不扣分。

### Requirement: Out-of-range dialogue triggers a bounded automatic approach

通过模式、忙碌、会话及冷却检查后，居民模式下距离大于交谈距离时，点击快捷短语或发送合法自由文本 MUST 启动自动接近：系统以 `NavMesh.CalculatePath` 规划到目标 NPC 附近有效停靠点的路径，停靠点 MUST 通过现有站立校验与路径段校验且位于交谈距离内；玩家 MUST 仅经 `CharacterController` 沿路径移动，不传送、不穿模、不进入不可行走区域；到达交谈距离后复检仍通过才 MUST 提交原对话请求。寻路 MUST 仅在开始与批准的重算时执行，不得每帧寻路。

#### Scenario: Out-of-range request walks the player into range and then submits

- **WHEN** 入口可用且玩家与目标 NPC 距离大于交谈距离且存在可达停靠点，玩家点击快捷短语或发送合法自由文本
- **THEN** 面板显示正在接近，玩家沿校验通过的路径走近，进入交谈距离并通过复检后自动提交原对话请求并显示待处理与后续回复

#### Scenario: No reachable docking point fails visibly without moving the player

- **WHEN** 目标 NPC 附近不存在通过站立与路径段校验的停靠点，或 NavMesh 路径不是完整路径
- **THEN** 面板显示可见失败原因（如不可达），玩家位置保持不变，不传送、不吸附、不提交对话请求

#### Scenario: Approach does not pathfind every frame

- **WHEN** 自动接近持续多个稳定帧且目标未移动
- **THEN** 路径计算只在开始时发生一次，后续帧只推进拐角、判定距离与输出速度，不重复寻路也不重复格式化状态文本

#### Scenario: Cooldown blocks before planning

- **WHEN** 冷却中离目标较远且存在有效接近路线
- **THEN** 保留草稿，显示固定提示，寻路、移动、历史、提交及再找扣分次数均为零。

### Requirement: Automatic approach follows authoritative simulation time

自动接近的位移、超时与阻挡判定 MUST 由 WorldClock 权威模拟时间驱动：暂停时玩家 MUST 冻结且接近超时不前进；`1x/2x/4x/10x` 倍率下移动与超时按同一倍率缩放；MUST NOT 修改 `WorldClock`、暂停状态、时间倍率或全局 `Time.timeScale`。

#### Scenario: World pause freezes approach and its timeout

- **WHEN** 自动接近进行中世界被暂停并保持若干真实秒
- **THEN** 玩家位置不变，接近不判定超时也不提交对话；恢复后从原状态继续

#### Scenario: Higher simulation scale speeds up approach proportionally

- **WHEN** 同一接近路径分别在 `1x` 与 `4x` 下运行相同真实时长且未暂停
- **THEN** `4x` 下玩家走得更远且接近超时按模拟时间同比例推进，不建立第二时钟

### Requirement: Automatic approach is interrupted by player actions

自动接近期间，玩家手动移动输入（移动或冲刺）、切换观察模式、切换选中 NPC 或发起新的对话请求 MUST 立即取消当前接近并停止自动位移；取消 MUST 显示可见原因且 MUST NOT 提交被取消的对话请求；取消后玩家 MUST 立即恢复输入控制且不瞬移。本 Change MUST NOT 新增独立取消按钮。

#### Scenario: Manual movement input cancels approach and restores control

- **WHEN** 自动接近进行中玩家按下任一移动键或冲刺
- **THEN** 接近立即取消并显示可见原因，玩家不瞬移，随后角色按玩家输入移动，被取消的对话请求不提交

#### Scenario: Switching to observer mode cancels approach

- **WHEN** 自动接近进行中玩家通过 V 键或模式按钮请求切换模式
- **THEN** 接近立即取消并显示可见原因，相机按既有契约过渡，玩家不继续自动位移，被取消的对话请求不提交

#### Scenario: New dialogue request or selection change cancels the previous approach

- **WHEN** 自动接近进行中玩家点击新的快捷短语/发送新输入，或选中另一名 NPC
- **THEN** 旧接近立即取消并显示原因；新请求按最新优先重新判定距离与是否接近，不提交被取代的请求

### Requirement: Approach re-evaluates a moving target at most once

到达停靠点后若目标 NPC 已移动导致距离仍大于交谈距离，系统 MAY 基于当前位置与 NPC 新位置重新计算一次停靠点与路径；第二次到达后仍不在交谈距离、或重算失败 MUST 以可见失败结束，MUST NOT 继续重试或提交对话。

#### Scenario: Moving target triggers a single successful replan

- **WHEN** 玩家接近期间目标 NPC 走开，玩家到达原停靠点后距离仍大于交谈距离，但新位置存在可达停靠点
- **THEN** 系统重算一次路径并继续走近，到达新交谈距离后提交原对话请求

#### Scenario: Second arrival still out of range fails visibly

- **WHEN** 系统已重算一次并在第二次到达后距离仍大于交谈距离，或重算时不存在可达停靠点
- **THEN** 面板显示可见失败原因，停止自动位移，恢复玩家控制，不提交对话也不再次重算

### Requirement: Approach failures are visible, bounded, and recoverable

不可达、无有效停靠点、被阻挡（有界停滞窗口内无有效进展）、超时（默认 `30` 模拟秒，可配置）或 NavMesh 不可用 MUST 以可见原因失败，立即停止自动位移并恢复玩家控制；MUST NOT 无限重试、传送或吸附玩家；失败后玩家 MAY 再次发起对话重新开始接近。

#### Scenario: Blocked approach fails after a bounded window

- **WHEN** 自动接近中玩家被建筑、道具或其他碰撞体阻挡，在停滞窗口内有效进展比例低于阈值
- **THEN** 接近以可见的阻挡失败结束，玩家停在最后合法位置并恢复输入控制

#### Scenario: Sharp corner or tree does not cause endless spinning

- **WHEN** 自动接近路径包含树/障碍旁的锐角拐角，玩家因转向半径冲过拐角
- **THEN** 玩家越过拐角平面后立即推进到下一拐角（不转身追回旧拐角），并沿折线前瞻点转向；若无法取得有效净进展，则在停滞窗口内以 `Blocked` 结束，MUST NOT 持续绕行直到 30 秒超时

#### Scenario: Approach timeout fails visibly

- **WHEN** 自动接近在配置的模拟超时内未进入交谈距离且未触发其他终态
- **THEN** 接近以可见的超时失败结束，恢复玩家控制，不提交对话

#### Scenario: Failure allows a later retry

- **WHEN** 一次自动接近失败后玩家移动到更近位置并再次发起对话
- **THEN** 系统重新判定距离，满足条件时正常提交对话请求，不被上一次失败锁死

### Requirement: Automatic approach never mutates NPC or world authority

自动接近 MUST NOT 修改任何 NPC 的位置、Needs/Utility、活动、日程、导航状态、锚点占用或 Transform；MUST NOT 修改相机模式状态机、`WorldClock`、`WorldRuntimeSession` 或关闭 NPC/玩家 Collider。只有到达并成功提交后，游戏才可依照例程与赴约契约让摸鱼或赴约让路。到达后提交的对话请求仍遵守 `llm-dialogue-provider` 的权威世界隔离要求。

#### Scenario: Approach leaves all five NPCs untouched

- **WHEN** 目标没有摸鱼和赴约，固定其他模拟条件，自动接近并在到达后完成一次普通对话
- **THEN** 五名 NPC 的位置、Needs、活动、日程、导航状态、锚点占用与 Transform 保持不变，仅玩家实体发生经 CharacterController 的移动

#### Scenario: Approach cannot end slack

- **WHEN** 玩家仅开始接近摸鱼者随后取消
- **THEN** 不因接近改变摸鱼、关系、占用或日程。

### Requirement: Dialogue submission to a busy NPC is rejected before approach begins

当目标 NPC 正参与 NPC↔NPC 对话时，玩家在居民模式提交快捷短语或自由文本 MUST 在启动自动接近与提交对话请求之前被拒绝并显示可见原因；MUST NOT 启动自动接近、MUST NOT 移动玩家、MUST NOT 提交对话请求、MUST NOT 写历史，且 MUST NOT 改变正在进行的 NPC↔NPC 对话。该限制 MUST 同时适用于已处于交谈距离内与距离外两种情形。

#### Scenario: Out-of-range submission to a busy NPC does not start approach

- **WHEN** 玩家与正在 NPC↔NPC 对话的目标 NPC 距离大于交谈距离并提交快捷短语或自由文本
- **THEN** 面板显示可见拒绝原因，不启动自动接近、不移动玩家、不提交对话请求，目标 NPC 的对话继续

#### Scenario: In-range submission to a busy NPC does not submit

- **WHEN** 玩家与正在 NPC↔NPC 对话的目标 NPC 距离在交谈距离内并提交快捷短语或自由文本
- **THEN** 面板显示可见拒绝原因，不提交对话请求、不写历史，目标 NPC 的对话继续

#### Scenario: Ongoing NPC-to-NPC conversation is untouched by the rejection

- **WHEN** 玩家对一名正在 NPC↔NPC 对话中的 NPC 发起被拒的提交
- **THEN** 该 NPC↔NPC 对话的双方、台词序列、时长与结束条件均保持不变

### Requirement: Approach arrival re-validates the target before submitting

自动接近到达时、在真正提交对话请求之前，系统 MUST 再次校验目标 NPC 是否已参与 NPC↔NPC 对话、目标与会话代次是否仍有效及是否在玩家冷却中。若目标在接近途中变为忙碌，则 MUST 以可见原因拒绝、保留玩家草稿、MUST NOT 写历史、MUST NOT 提交请求，并 MUST NOT 打断目标 NPC 正在进行的 NPC↔NPC 对话；若目标仍空闲且其余检查均通过则按既有契约正常提交。

#### Scenario: Target becomes busy during approach and arrival rejects

- **WHEN** 玩家提交时目标空闲并开始自动接近，接近途中目标进入了 NPC↔NPC 对话，玩家到达
- **THEN** 到达回调再次校验并以可见原因拒绝，保留草稿、不写历史、不提交请求，且不打断该 NPC↔NPC 对话

#### Scenario: Target remains free and arrival submits normally

- **WHEN** 玩家自动接近到达时目标 NPC 仍空闲且无冷却、过期或其他冲突
- **THEN** 系统按既有契约正常提交原对话请求并显示待处理与后续回复或失败

#### Scenario: Arrival rejection restores player control

- **WHEN** 到达回调因目标忙碌而拒绝
- **THEN** 自动接近结束并恢复玩家输入控制，不瞬移、不重试、不进入新的自动接近

#### Scenario: Late arrival cannot reopen an ended session

- **WHEN** 到达回调指向已结束的会话或目标已进入冷却
- **THEN** 拒绝并恢复控制，显示原因，保留草稿，不写入、不发送、不计费；冷却后旧回调也不能启动新会话。
