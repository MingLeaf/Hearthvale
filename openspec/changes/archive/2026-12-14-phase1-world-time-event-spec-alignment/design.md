# Design

## Context

当前正式 Spec 与实现差异已经由外部架构审核确认：

- Spec：`SimulationPauseChanged`、`TimeScaleChanged`
- 实现：`WorldTimeControlChanged`
- Payload：不可变 `WorldTimeSnapshot`
- 发布位置：`WorldTimeController.PublishControlChange`
- 生产订阅者：`RuntimeDebugUI`
- 测试：`WorldTimeRuntimeTests.ControlEventsOnlyPublishForActualStateChanges` 与 PlayMode 时间按钮测试

## Goals / Non-Goals

**Goals:**

- 用现有统一事件满足暂停和倍率变化的唯一、可观察契约。
- 不修改任何运行时 C#。
- 保持向后可验证行为与当前 UI 消费方式。

**Non-Goals:**

- 不重新设计 WorldClock、EventBus 或时间控制器。
- 不新增重复事件、兼容桥或伪事件。
- 不改变暂停、倍率、时间推进或 EventBus 异常语义。

## Decisions

### 保留统一 `WorldTimeControlChanged`

`WorldTimeSnapshot` 同时包含 `IsPaused` 和 `TimeScale`。消费者保存上一个快照后，能够识别 Pause 或 Scale 的具体变化；现有 UI 直接使用新快照刷新两者。独立事件类型没有当前消费者或额外安全收益，会增加 API 与维护面，因此不引入。

`WorldTimeController` 只在 `WorldClock.SetPaused` / `SetTimeScale` 返回 `true` 时调用发布路径，重复命令不产生事件，满足 exactly-once 要求。

## Risks / Trade-offs

- [未来消费者只希望接收 Pause 或只希望接收 Scale] → 在具体需求 Change 中引入明确订阅过滤或新接口，不在本次预建。
- [消费者必须自行保存上一快照] → 当前 snapshot 已包含完整状态，且现有唯一消费者不需要额外事件分类。

## Migration Plan

1. 修改 `world-time-runtime` Delta。
2. 审计源码、订阅者和测试证据。
3. 执行 strict validation。
4. Archive 并同步正式 Spec。
5. 创建独立本地提交。
