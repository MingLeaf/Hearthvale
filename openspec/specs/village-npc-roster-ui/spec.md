# village-npc-roster-ui Specification

## Purpose
玩家可见的五名 NPC 名册与详情面板：列出五名 NPC 的头像、中文名与中文职业，展开只读详情（身份、位置与状态、统一 FATIGUE/SOCIAL 需求、ACTIVITY），并提供本轮不接行为的对话选项占位与只读空对话历史。数据只读现有运行时来源，不新增可变业务状态源。

## Requirements

### Requirement: Player-facing Chinese NPC roster panel is read-only

正式 Village SHALL 提供 UGUI + TMP 中文 NPC 面板（默认可见，提供中文“村民”按钮切换显隐），包含五名 NPC 的头像、中文名与中文职业；点击头像或条目 MUST 展开该 NPC 的只读详情。面板数据 MUST 只读现有来源：米拉来自 `NpcSimulationCoordinator.Agents`、`NpcRoutineDriver` 与 `NpcNavigationRuntime`；四名静态居民来自各自 `NpcStaticResident` 与 `NpcDefinitionAsset`（身份、初始疲劳/社交初值）及其 Transform。面板 MUST NOT 新增第二可变业务状态源、直接写 Transform 或伪造 NPC 行为。

#### Scenario: Roster panel is visible by default and toggled by the 村民 button

- **WHEN** 正式 Village 进入 Play Mode 且玩家查看 Game View
- **THEN** 中文 NPC 面板默认可见；玩家点击中文“村民”按钮后可在显示/隐藏之间切换，`RuntimeDebugUI` 与时间/模式控制保留不变

#### Scenario: Five NPCs are listed with portraits and Chinese identity

- **WHEN** 玩家查看 NPC 面板
- **THEN** 面板列出五名 NPC，每项包含独立头像 PNG、中文显示名与中文职业（米拉/农夫、布兰/铁匠、塞拉/商人、欧文/酒馆老板、托马斯/樵夫）

#### Scenario: Selecting a portrait or row expands details

- **WHEN** 玩家点击任意 NPC 的头像或条目
- **THEN** 该 NPC 详情被展开，显示中文名、中文职业、稳定 `NpcId`、当前位置与状态；切换到另一 NPC 时详情随之切换，不保留上一个 NPC 的数据

#### Scenario: Missing or invalid runtime data is visible

- **WHEN** Coordinator、NavigationRuntime、米拉的活动驱动或某名静态居民的定义数据不可用
- **THEN** 对应字段显示明确的不可用/原因状态，不显示伪造的数值、活动或成功状态

### Requirement: Detail shows truthful needs, activity and static status

NPC 面板详情 SHALL 对五名 NPC 统一显示 NEEDS 两栏 `FATIGUE` 与 `SOCIAL`（范围 0–100，两位小数）与 ACTIVITY。米拉 MUST 显示来自真实 `NpcRoutineDriver` 的需求、活动、阶段、目标锚点与失败/OK 状态；其余四名 SHALL 显示其 `NpcDefinitionAsset` 配置的初始疲劳/社交值（默认 `10.00` / `60.00`）并明确标注 `STATIC`（不随时间变化、非模拟值），ACTIVITY 显示 `IDLE` / `NOT ACTIVE` / `STATIC`，MUST NOT 显示 `N/A`/`--` 或伪造活动变化。

#### Scenario: Mira shows live needs and activity

- **WHEN** 玩家展开米拉详情且她的活动驱动已绑定
- **THEN** NEEDS 的 `FATIGUE` 与 `SOCIAL` 显示当前两位小数值，ACTIVITY 显示真实活动、阶段、目标锚点与最近失败/OK 状态，并随权威模拟时间更新

#### Scenario: Static residents show configured needs with STATIC marker

- **WHEN** 玩家展开布兰、塞拉、欧文或托马斯的详情
- **THEN** NEEDS 的 `FATIGUE` 与 `SOCIAL` 显示其定义资产配置的初始值（默认 `10.00` / `60.00`），并明确标注 `STATIC`（不随时间变化、非模拟值），ACTIVITY 显示 `IDLE`、`NOT ACTIVE` 与 `STATIC`，位置与状态不随时间变化，且不显示 `N/A`/`--`

#### Scenario: Stable detail does not churn

- **WHEN** 显示精度下的需求、活动、位置与状态在连续帧内未变化
- **THEN** 面板不重复格式化或改写相同文本，不逐帧分配新的状态字符串

### Requirement: Conversation controls and history are explicit non-functional placeholders

NPC 面板 SHALL 提供中文对话选项按钮（至少“打招呼”“闲聊”“询问”“告别”）与只读对话历史区。本轮对话按钮 MUST 不调用 LLM、不产生 NPC 行为、不修改任何游戏状态，且 MUST 明确标注对话尚未接入或禁用；历史区初始 MUST 显示“暂无对话记录”，不得塞入假对话数据，不得持久化。

#### Scenario: Conversation buttons have no side effects

- **WHEN** 玩家点击任一对话选项按钮
- **THEN** NPC 位置、需求、活动、导航状态、锚点占用与面板历史均不发生变化，不产生 LLM 请求或行为命令

#### Scenario: Empty conversation history is shown

- **WHEN** 玩家打开任意 NPC 详情
- **THEN** 对话历史区显示只读空状态“暂无对话记录”；若存在最小内存历史模型，其初始条目为空且不写入存档

### Requirement: Chinese font and portrait assets render correctly in TMP

NPC 面板 SHALL 使用 Noto Sans SC Regular（SIL OFL 1.1）的 TMP 3.0.7 动态 SDF 字体资产，且字体文件与 OFL 许可证文本 MUST 入库。五张头像 MUST 为统一取景、统一光照、512×512 的项目自有 PNG，存于 `Assets/_Project/UI/Portraits/` 并保留 `.meta`。

#### Scenario: Chinese text renders without missing glyphs

- **WHEN** 在正式 Village 打开 NPC 面板并查看所有中文名、职业、状态与按钮
- **THEN** 文本使用 Noto Sans SC 动态 SDF 字体渲染，无 TMP 缺字警告、无豆腐块，字体文件与 OFL 文本均存在

#### Scenario: Portraits are consistent and complete

- **WHEN** 检查五张头像 PNG 与面板显示
- **THEN** 每张均为 512×512、无缺失材质、统一背景/取景/光照，五名 NPC 外观可区分，且 PNG 与 `.meta` 均存在


### Requirement: Observer mode selection requests a one-shot camera focus

NPC 面板在观察模式下点击某 NPC 的头像或条目时，SHALL 向相机系统发出一次性对焦请求，把观察相机对焦到该 NPC 的世界位置；仅在相机处于观察模式且完成进入过渡（StableObserver）时生效。在 Resident 模式下点击头像或条目 MUST 只展开该 NPC 详情、不改变相机；在观察进入/返回过渡期间点击 MUST 被忽略、不改变相机位姿。面板 SHALL 可在详情处以小字显示当前聚焦状态或失败原因，且不得为此新增大型按钮或伪造相机状态。

#### Scenario: Observer selection focuses the observation camera on the clicked NPC

- **WHEN** 相机处于观察模式 StableObserver，玩家点击某 NPC 的头像或条目
- **THEN** 观察相机一次性对焦到该 NPC 的世界位置（复用 Resident 取景参数），该 NPC 详情同时展开；点击另一 NPC 时相机切换到对应位置

#### Scenario: Resident selection only expands details without moving the camera

- **WHEN** 相机处于 Resident 模式，玩家点击某 NPC 的头像或条目
- **THEN** 该 NPC 详情展开，但相机不切换到观察对焦位姿、Resident 跟随与玩家视角不受影响

#### Scenario: Selection during observer transitions is ignored

- **WHEN** 相机正处于进入或返回观察模式的过渡阶段，玩家点击某 NPC 的头像或条目
- **THEN** 详情可按现有规则展开，但相机对焦请求被忽略、不改变进行中的过渡或最终位姿，也不显示误导性的成功状态
