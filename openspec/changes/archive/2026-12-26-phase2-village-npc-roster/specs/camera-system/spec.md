# Spec Delta

## ADDED Requirements

### Requirement: Observer camera can one-shot focus on an external world point

观察相机 SHALL 支持经外部显式请求对焦到某个世界点位：仅当相机处于观察模式且已完成进入过渡（`CameraMode.Observer` 且 `Phase==StableObserver`）时，系统 MUST 以该世界点位加上居民相机目标高度作为观察 Pivot，复用现有 `CameraSystemConfig`/`CameraRigController` 的 resident 偏航、俯仰、距离与目标高度参数生成观察位姿，不得新增或另造相机参数。该对焦 MUST 只生效一次、不跟随目标移动。对焦位姿 MUST 经现有观察安全求解（地图边界 clamp、碰撞/抬升/最终路径验证）；不存在安全解时 MUST 保持最后安全位姿并在结果中返回失败原因。对焦 MUST 使用不缩放时间，且不得改变 Resident 相机、过渡契约、世界时间或玩家/ NPC 行为。

#### Scenario: Explicit focus request recenters the observer camera on the world point

- **WHEN** 相机处于观察模式 StableObserver，外部显式请求对焦到某世界点位（如某 NPC 的位置）
- **THEN** 相机以该点位（加居民目标高度）作为观察中心重新取景，且仅在本次生效；此后该世界点对应实体移动时相机保持不动（不跟随）

#### Scenario: Focus reuses resident framing parameters

- **WHEN** 观察相机按外部请求对焦到某世界点位
- **THEN** 生成的观察位姿使用现有 resident 偏航、俯仰、距离与目标高度参数（不新造参数），使观察相机相对 Pivot 的位移与 Resident 相机对同一目标点的取景一致

#### Scenario: Focus is rejected outside stable observer mode

- **WHEN** 相机处于 Resident 模式，或正处于进入/返回观察的过渡阶段，外部请求对焦
- **THEN** 系统拒绝该请求、不改变相机位姿、不扰动 Resident 跟随或进行中的过渡，并返回明确原因

#### Scenario: Unsafe focus keeps the last safe pose and reports failure

- **WHEN** 对焦位姿在地图边界与观察抬升上限内不存在无碰撞的安全相机位置
- **THEN** 相机保持最后验证的安全位姿、不穿模、不瞬移，并向调用方返回失败原因

#### Scenario: Focus pose becomes the restored observer view

- **WHEN** 观察相机对焦到某世界点位后切回 Resident 模式，随后再次进入观察模式
- **THEN** 相机恢复到最后一次聚焦的观察位姿（偏航、俯仰、距离与观察中心），与既有“再次进入观察恢复最后有效观察视图”的语义一致
