# Tasks

## 1. Specification Alignment

- [x] 1.1 将 `world-time-runtime` 的控制状态事件 Requirement 改为 `WorldTimeControlChanged`，说明不可变 post-change snapshot 同时携带暂停状态和倍率。验证：Delta Requirement 与现有正式 Requirement 名称一致，旧事件名仅作为历史差异记录保留在 Proposal/Design。
- [x] 1.2 分别定义 Pause、Scale、重复命令不发布和 exactly-once 可观察场景。验证：每个 Requirement 至少三个 Given/When/Then 可验证 Scenario，Proposal/Design/Spec 不引入代码修改或新事件类型。

## 2. Evidence and Validation

- [x] 2.1 审计 `TimeContracts.cs`、`WorldTimeController.cs`、`RuntimeDebugUI.cs` 和 `WorldTimeRuntimeTests.cs`，确认事件 payload、唯一生产订阅者、实际变化才发布和 UI 可观察性。验证：证据列出源码路径/行号、订阅者清单和现有测试名称，不把未修改行为写成新实现。
- [x] 2.2 运行 `openspec validate --changes phase1-world-time-event-spec-alignment --strict` 与 `openspec validate --all --strict`。验证：退出码 0，Change 与正式 Specs 无格式或 delta 冲突。

## Workflow follow-up

- Archive this approved spec-alignment Change and sync the formal `world-time-runtime` specification; no code implementation is required.
- Create one local commit with message `docs: align world time control event specification`.
- Do not modify or archive the existing historical `phase1-world-runtime` evidence, and do not execute Git push.
