# Spec Delta

## ADDED Requirements

### Requirement: Runtime mode UI displays the active camera mode and controls

现有 `Village/DebugCanvas` UI SHALL 在保留权威时间、倍率和预览界面的同时，显示当前居民/观察模式、模式切换提示，以及两种模式各自的简洁操作说明。模式文本 MUST 只反映当前有效模式或切换状态，不得由 UI 独立推断或保存与模式控制不同的状态。

#### Scenario: Resident mode state is visible

- **WHEN** 正式 Village 运行时处于居民模式
- **THEN** UI 显示居民模式名称、`V` 或按钮切换观察模式的提示，以及 WASD 移动、Left Shift 跑步的操作说明，现有时间与预览信息仍可见

#### Scenario: Observer mode state is visible

- **WHEN** 正式 Village 运行时处于观察模式
- **THEN** UI 显示观察模式名称、返回居民模式的提示，以及 WASD 移动、Left Shift 加速、右键旋转、滚轮缩放的操作说明，现有时间与预览信息仍可见

#### Scenario: Transition state is visible and non-interactive

- **WHEN** 摄像机正在居民与观察模式之间过渡
- **THEN** UI 明确显示切换中，模式切换按钮不可提交重复请求，完成后的文本更新为新模式一次

#### Scenario: Mode text updates are bounded

- **WHEN** 模式保持稳定且没有有效状态变化
- **THEN** UI 不逐帧重写模式文本或重新分配操作说明字符串

#### Scenario: Camera initialization failure is visible and non-interactive

- **WHEN** Camera System 因无效配置或缺失引用无法建立有效控制
- **THEN** Mode UI 明确显示 Camera 不可用，模式按钮不可交互，居民/观察操作说明不伪装为可用，同时现有时间/预览 UI 仍显示 World Runtime 的真实状态
### Requirement: Runtime mode UI shares the keyboard mode request path

模式 UI 切换按钮 SHALL 与键盘模式切换入口调用同一模式请求语义，而不是直接修改摄像机 Transform、玩家控制或模式字段。UI 操作 MUST 通过实际 UGUI/Input System 事件路径执行，并保持 EventSystem 使用 `InputSystemUIInputModule`。

#### Scenario: Actual mode button switches modes

- **WHEN** PlayMode 验收通过实际 `Button.onClick` 路径激活模式切换按钮
- **THEN** 产生与按下 `V` 相同的模式请求，按钮在请求后显示正确的过渡或新模式状态

#### Scenario: UI does not bypass mode authority

- **WHEN** 模式按钮被快速重复激活或与键盘切换同时触发
- **THEN** 模式控制按同一防重复语义处理，不由 UI 直接创建第二摄像机状态或同时启用两套输入

### Requirement: Runtime mode UI lifecycle is scene-bound and duplicate-free

模式 UI SHALL 释放其按钮监听和模式状态订阅，并在场景卸载或摄像机系统关闭时停止更新。Village 卸载并重新加载后 MUST 只有当前场景的一个活动模式 UI，不得保留旧按钮、旧文本或旧模式事件。

#### Scenario: Reload creates one mode UI

- **WHEN** Village 在 PlayMode 中卸载并重新加载
- **THEN** 新场景只有一个活动模式 UI，且默认显示居民模式，不接收旧场景按钮或模式事件

#### Scenario: Shutdown removes interactive residue

- **WHEN** 摄像机系统或场景被禁用、关闭或卸载
- **THEN** 模式 UI 解除按钮监听和状态订阅，后续旧操作不能修改新场景模式
