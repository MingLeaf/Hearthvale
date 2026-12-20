# Spec Delta

## Purpose

保留 Hearthvale 相机系统对居民与观察模式的既有一致行为，并补充观察模式下被建筑等障碍阻挡时的安全响应：不允许穿模，同时不再原地卡住。

## MODIFIED Requirements

### Requirement: Observer mode supports independent bounded camera control

观察模式 SHALL 允许摄像机脱离玩家并独立控制：WASD 相对当前偏航在平面上移动观察中心，Left Shift 加速移动，按住右键并移动鼠标旋转视角，滚轮缩放。水平移动方向 MUST NOT 因俯仰角变化而异常；俯仰角、缩放距离、观察中心和摄像机位置 MUST 受基于正式地图实际范围的限制。摄像机 MUST NOT 进入地面或建筑内部，最远缩放在批准视野下 SHALL 能合理覆盖正式村庄。

#### Scenario: Planar movement is independent of pitch

- **WHEN** 观察摄像机保持相同偏航但改变俯仰角，然后按 W、A、S、D 移动
- **THEN** 相同按键在修改前后产生相同的水平世界移动方向，不因俯仰角产生垂直漂移或速度突变

#### Scenario: Rotation and zoom are clamped

- **WHEN** 用户持续旋转鼠标或滚动滚轮直到边界
- **THEN** 俯仰角和缩放距离停在配置范围内，画面没有翻转、倒置、无限缩放或数值跳变

#### Scenario: Observer center stays inside the formal map

- **WHEN** 用户持续向任一地图边缘移动观察中心
- **THEN** 观察中心停在根据当前正式 Village 实际范围配置的边界内，不沿用旧 `80 × 80 m` 约束，也不无限移出地图

#### Scenario: Observer camera avoids geometry

- **WHEN** 用户在建筑旁、树林、悬崖、桥或地形附近旋转和近距离缩放
- **THEN** 摄像机碰撞处理保持镜头在地面与建筑之外，不出现穿模、黑屏或失去观察中心；若存在安全滑动或抬升路径，镜头越过障碍并继续响应输入

#### Scenario: Maximum zoom covers the formal village

- **WHEN** 用户从局部观察位置滚动到批准的最大缩放并调整到总览预设
- **THEN** 正式村庄的主要可玩区域、六个功能区与 17 个空间锚点所在范围能在合理取景中被整体辨认，而不是只覆盖小片局部

## ADDED Requirements

### Requirement: Observer camera recovers from blocked movement without penetrating geometry

当观察相机被批准障碍阻挡时，系统 SHALL 在不穿入地面或建筑的前提下，优先沿障碍表面水平切向滑动；正对墙体或滑动无有效进展时，MUST 在配置上限内平滑抬升相机以越过障碍顶部并继续原方向移动。所有候选 MUST 经最终路径碰撞验证；不存在安全解、查询饱和或到达抬升上限时 MUST 保持最后验证安全位姿，不穿模、不瞬移、不无限抬升。自动抬升 MUST 是受 `observerCollisionLiftMaxHeight` 约束的临时碰撞偏移，不得改写用户请求的观察中心、偏航、俯仰或缩放，并在离开观察模式或障碍解除后平滑回落/清零。

#### Scenario: Observer camera slides along a blocking wall

- **WHEN** 观察相机高度低于建筑高度，用户以斜向输入推进使相机路径被建筑外墙阻挡，且沿墙切向滑动路径安全
- **THEN** 相机沿墙面切向滑动并继续产生有效位移，不进入建筑或地面，观察中心保持在地图边界内且滑动位移不超过原始输入对应的位移

#### Scenario: Observer camera rises over a blocking building

- **WHEN** 观察相机高度低于建筑高度，用户沿正对建筑方向持续推进，且在配置的 `observerCollisionLiftMaxHeight` 内存在高于屋顶的安全抬升路径
- **THEN** 相机先平滑抬高至可越过障碍的安全高度，再沿原方向继续水平移动；每帧相机都不进入建筑或地面，观察中心仍保持在画面取景参考中；障碍离开相机路径后抬升平滑回落

#### Scenario: Observer collision response fails safe

- **WHEN** 障碍顶部被遮挡、到达抬升上限、候选路径超出地图边界或碰撞查询饱和，配置边界内不存在安全滑动/抬升路径
- **THEN** 相机保持最后已验证安全位姿或当前安全位置，不穿入建筑、不穿地、不瞬移、不无限抬升；输入停止或障碍移开后能够恢复正常响应

#### Scenario: Collision lift is transient and bounded

- **WHEN** 自动抬升生效期间用户继续平移、旋转、缩放或切换模式，随后返回居民模式、卸载场景或重新加载 Village
- **THEN** 用户请求的观察位姿参数仍保持在配置范围内，实际碰撞抬升不超过 `observerCollisionLiftMaxHeight`；抬升状态在退出后清零，再次进入观察模式不继承旧抬升