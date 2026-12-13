# Design

## Context

Village Art 的最终实现已经通过人工视觉验收并归档，其空间、模型、材质与 Editor 幂等经验有可定位证据；`phase1-world-runtime` 仍处于未验收状态，其排障记录只能作为开放经验，不能当作已成立规则。参见 `proposal.md` 与两份 Delta Specs。

当前可直接引用的主要证据包括：

- `docs/evidence/phase1-village-art-integration/ModelChecks/MODEL_PREVIEW_CHECK.md`
- `docs/evidence/phase1-village-art-integration/MaterialChecks/MATERIAL_PREVIEW_CHECK.md`
- `docs/evidence/phase1-village-art-integration/BUILD_EVIDENCE.md`
- `Logs/village-art-current-editmode.xml`、`Logs/village-art-safety-boundary-editmode.xml`、`Logs/village-art-safety-boundary-playmode.xml`
- `Logs/world-runtime-*.xml` 与对应的 Unity 批处理日志

正式约束仍由 OpenSpec Specs 管理。经验文档用于解释“为什么”、保留排障过程、给出证据入口和提醒未来验证者，不替代 Requirements，也不改写已归档 Change。

## Goals / Non-Goals

**Goals:**

- 让同类 Unity 场景、资源导入、Editor 自动化和测试排障可被快速检索、复核与复用。
- 将可长期验收的护栏写入正式 Spec，把一次性症状、根因和修复上下文留在工程经验库。
- 明确 Closed / Open 生命周期、证据路径和测试映射，避免把未验收结论写成事实。
- 用现有测试与证据优先证明约束；只在存在真实自动化缺口时增加范围有限的测试。

**Non-Goals:**

- 不重新修复 Village Art，不改变场景、Prefab、材质、美术资源、GUID 或截图。
- 不完成或宣称通过 `phase1-world-runtime`，不替其作技术决策。
- 不建立通用测试平台、通用诊断框架或复杂文档生成系统。
- 不修改历史归档，不新增依赖，不改变 Unity、URP 或 Input System 版本。

## Decisions

### 1. 正式 Spec 与二级经验库分层

正式 Specs 只保留可长期验证的行为护栏；`docs/ENGINEERING_LESSONS.md` 保留症状、根因、修复方式、实际验证、限制与来源链接。示例和一次性日志不进入 Requirement 正文。

选择这一方案是因为 Requirement 需要稳定、可测试，而排障上下文会随证据和理解更新。替代方案是把完整排障故事写入 Specs，但会造成规范膨胀和语义混杂；只写独立经验文档则无法形成可执行回归约束。

### 2. 经验条目采用稳定 ID 与 Closed / Open 生命周期

每个条目至少包含：

- 稳定 ID、状态、适用范围和最后验证基线。
- 症状或复现信号。
- 已证实的根因；未证实时写“候选根因/待验证”，不得虚构。
- 修复方式或当前处理。
- 实际执行的验证和证据路径。
- 防回归规则。
- 对应正式 Requirement 与现有测试/人工检查映射。
- 已知限制或未验证项。

只有实际修复且最终验证通过并获得适用的验收结论时，条目才可标为 `Closed`。仍在活动 Change 中观察、修复未完成或尚未验收的问题标为 `Open`，并写明所属 Change。替代方案是只记录日期或只写“已修复”，但这无法表达证据强度和生命周期。

### 3. 开放经验与历史事实分离

`phase1-world-runtime` 相关问题统一标记为 `Open / phase1-world-runtime`，保留症状、尝试和当前证据，但明确不构成本 Change 的验收结论。Village Art 相关条目可标为 `Closed`，并引用已归档 Change 与最终通过证据。

历史归档保持只读；经验文档可以反向链接归档，但不能在归档目录中追加“后来发现”的事实。替代方案是修改历史 Proposal/Tasks，但那会破坏当时决策与验收证据的时序。

### 4. Unity 批处理诊断以结构化结果为主

验收证据同时记录实际命令、Unity 基线和结构化测试结果。`-nographics` 产生的 `Forcing GfxDevice: Null`、Null GfxDevice 探针/视频解码或许可证环境提示作为非阻断诊断显示，但不得仅凭日志关键词将结果改写为失败或通过。编译错误、失败用例和非预期异常以结构化结果中的状态、计数与源码/测试定位为准；预期异常和 `LogAssert` 单独说明。

替代方案是扫描整个控制台日志并简单匹配 `error`/`exception`，但该方案会把 Unity 环境噪声和预期异常误判为业务失败，也无法发现 XML 中的真实失败。

### 5. Editor 场景测试显式拥有并恢复状态

测试在开始前记录 active scene、场景数量与路径，只关闭或修改由测试打开/创建的场景；清理放在无论断言成败都会执行的 `TearDown`/`finally` 路径中。遇到无路径或未保存且不属于测试的场景时，测试报告前置条件并失败，不静默关闭未知场景。

替代方案是每个测试直接 `NewScene(Single)`，其实现简单但会破坏调用者场景上下文，也无法在批处理或共享 Editor 会话中稳定组合。现有 `VillageArtToolingTests` 和 `VillageSmokeTests` 已体现“记录原 active scene、按需打开、清理后恢复”的方向，应把该行为作为审计基线。

### 6. 失败诊断必须可定位且不可降级

场景和工具失败报告统一携带检查项、层级或资源路径、期望值与实际值、适用 owner、active scene 和场景数量。所有权冲突不得报告为普通跳过；无法生成定位信息的失败也不能计为完整通过。日志不得被关闭以消除噪声，异常不得被空 `catch` 吞掉。

替代方案是只报告测试名或泛化错误消息，但在 1,669 个 Transform 的场景和多个 Additive Scene 组合中不足以复现，尤其无法区分多场景污染与工具所有权冲突。

### 7. 先映射现有证据，再评估新增测试

优先把新 Requirement 映射到现有测试、工具验证和人工证据，例如：

- 道路净距、Visual Bounds 与实际 Collider 分离：`VillageLayoutTests`。
- Prefab 结构、Collider 与锚点：`VillagePrefabContractTests`。
- Editor 构建幂等、冲突中止与 SafetyBoundary：`VillageArtToolingTests`。
- 场景加载和引用恢复：`VillageSmokeTests` 与最终 PlayMode XML。
- 模型/Bounds/Pivot/材质槽：Model Check 和 Material Check 证据。
- 批处理环境提示与最终计数：Village Art 最终 EditMode/PlayMode XML。

只有在审计发现某条可自动化护栏没有对应检查时，才增加范围有限的 EditMode 契约测试。不新建通用验证框架，不为文档内容硬编码“通过”。

## Risks / Trade-offs

- [经验文档随实现变化而过时] → 每个条目记录最后验证基线；正式 Spec 与其测试映射变化时同步审计，无法确认的内容降为 Open 或未验证。
- [证据文件被移动或清理导致链接失效] → 使用仓库相对路径并在 Apply 中逐条验证存在性；关键结论同时引用测试名称或生成命令。
- [Open 条目被误当作正式规则或完成证明] → 状态和所属 Change 置于条目顶部，正文明确“不构成验收”，正式约束只以 Specs 为准。
- [日志分类规则过拟合当前环境] → 以结构化结果为判定源；环境提示只做显式分类，不使用宽泛的 `error` 关键词全局忽略。
- [测试清理反而关闭用户或调用者的场景] → 仅处理测试拥有的场景，先记录后恢复；未知未保存场景作为前置失败，不静默修改。
- [新增 Specs 被理解为要求重构现有实现] → Apply 只审计证据并补必要测试；除非发现真实缺陷，不改变运行时、场景或美术实现。

## Migration Plan

1. 新增经验库并录入 Closed Village Art 条目、批量诊断条目及 Open World Runtime 条目。
2. 将每条经验映射到正式 Requirement 与测试/证据；仅对确认真实缺口增加轻量 EditMode 契约检查。
3. 运行相关 EditMode/PlayMode 测试、文档路径审计和 OpenSpec strict validation。
4. 人工审核通过后归档 Delta Specs；本 Change 不涉及数据迁移或运行时回滚。
5. 若需回滚，删除新增经验文档和 Change Delta 即可；不触碰已归档场景、资源和历史规格。
