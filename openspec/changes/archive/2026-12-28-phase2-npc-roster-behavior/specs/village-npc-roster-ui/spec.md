# Spec Delta

## MODIFIED Requirements

### Requirement: Player-facing Chinese NPC roster panel is read-only

正式 Village SHALL 提供 UGUI + TMP 中文 NPC 面板（默认可见，提供中文“村民”按钮切换显隐），包含五名 NPC 的头像、中文名与中文职业；点击头像或条目 MUST 展开该 NPC 的只读详情。面板数据 MUST 只读现有来源：五名 NPC 统一来自 `NpcSimulationCoordinator.Agents`、各自的 `NpcRoutineDriver` 与 `NpcNavigationRuntime`；`NpcDefinitionAsset` 仅保留身份/职业/初值字段，不再作为面板模拟值来源，`NpcStaticResident` 已删除。面板 MUST NOT 新增第二可变业务状态源、直接写 Transform 或伪造 NPC 行为。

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

- **WHEN** Coordinator、NavigationRuntime 或某名 NPC 的 `NpcRoutineDriver` 不可用
- **THEN** 对应字段显示明确的不可用/原因状态，不显示伪造的数值、活动或成功状态

### Requirement: Detail shows truthful live needs and activity for all five NPCs

NPC 面板详情 SHALL 对五名 NPC 统一显示 NEEDS 两栏 `FATIGUE` 与 `SOCIAL`（范围 0–100，两位小数）与 ACTIVITY。五名 NPC 均为完整 agent，MUST 全部显示来自对应 `NpcRoutineDriver` 的真实需求、活动、阶段、目标锚点与失败/OK 状态；MUST NOT 再显示 `STATIC` 分支或把 `NpcDefinitionAsset.InitialFatigue/InitialSocial` 当作面板模拟值。`NpcDefinitionAsset.InitialFatigue/InitialSocial` 字段继续保留入库但不再驱动面板展示。MUST NOT 显示 `N/A`/`--` 或伪造活动变化。

#### Scenario: Mira shows live needs and activity

- **WHEN** 玩家展开米拉详情且她的活动驱动已绑定
- **THEN** NEEDS 的 `FATIGUE` 与 `SOCIAL` 显示当前两位小数值，ACTIVITY 显示真实活动、阶段、目标锚点与最近失败/OK 状态，并随权威模拟时间更新

#### Scenario: Static residents show configured needs with STATIC marker

- **WHEN** 玩家展开布兰、塞拉、欧文或托马斯的详情
- **THEN** 四名新 NPC 已升级为完整 agent，其 NEEDS/ACTIVITY 与米拉一样显示真实 `NpcRoutineDriver` 数据，不再出现 STATIC 标记或静态初值展示

#### Scenario: Stable detail does not churn

- **WHEN** 显示精度下的需求、活动、位置与状态在连续帧内未变化
- **THEN** 面板不重复格式化或改写相同文本，不逐帧分配新的状态字符串
