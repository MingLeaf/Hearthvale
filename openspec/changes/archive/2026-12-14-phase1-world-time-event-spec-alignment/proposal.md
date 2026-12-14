# Proposal

## Why

正式 `world-time-runtime` Spec 要求暂停和倍率分别发布 `SimulationPauseChanged` 与 `TimeScaleChanged`，但已经验收并运行的实现只发布统一 `WorldTimeControlChanged`。实现与正式规格因此存在可观察事件契约差异，后续消费者可能按错误类型订阅。

本 Change 仅修正规格与证据，不修改 WorldClock、EventBus 或 WorldTimeController 核心实现。

## What Changes

- 将正式控制状态事件要求对齐为现有 `WorldTimeControlChanged`。
- 明确事件 payload 为受控 pause/scale 命令提交后的不可变 `WorldTimeSnapshot`。
- 明确消费者可从快照的 `IsPaused`、`TimeScale` 以及前后状态识别实际变化。
- 保留“仅实际状态变化时发布一次”的既有行为。
- 分别记录 Pause 与 Scale 的可观察场景，并确认现有订阅者和测试。
- 不新增 `SimulationPauseChanged`、`TimeScaleChanged` 或重复事件类型。

## Capabilities

### New Capabilities

无。

### Modified Capabilities

- `world-time-runtime`: 将控制状态事件名和 payload 语义与现有统一控制事件实现对齐。

## Impact

- 文档/正式 Specs：`world-time-runtime` Delta 与正式规格同步。
- 代码：无修改。
- 测试：复用现有 `WorldTimeControlChanged` 单元和 UI 集成测试；本 Change 增加规格追踪与验证记录。
- 依赖、场景、Prefab、存档格式：无变化。
