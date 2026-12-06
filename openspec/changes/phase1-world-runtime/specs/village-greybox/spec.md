# Spec Delta

## MODIFIED Requirements

### Requirement: Scene contains no deferred gameplay systems

Village SHALL permit only the approved World Runtime hierarchy and allowlisted runtime components for world initialization, authoritative time control, day-night presentation and runtime debug UI. It SHALL NOT implement player movement, dual-mode camera, NPCs, Utility AI, behavior trees, NavMesh, persistence or other later gameplay systems.

#### Scenario: Foundation scene remains gameplay-neutral
- **WHEN** 检查 Village 场景对象、Prefab 和脚本
- **THEN** 静态美术、基础 Collider、灯光、固定摄像机、普通空间锚点和 Editor 验证内容保持原结构，场景仅额外包含本 Change allowlist 批准且有明确职责的 World Runtime 与调试 UI 组件

#### Scenario: Unapproved runtime system is rejected
- **WHEN** Village 中出现玩家控制器、摄像机控制器或双模式逻辑、NPC、Utility AI、行为树、NavMesh、Rigidbody、Animator、持久化或其他未批准运行时组件
- **THEN** 场景验证失败并报告具体对象与组件，不以“存在任意运行时脚本”作为放宽条件

#### Scenario: Fixed camera remains controller-free
- **WHEN** 检查 `Village/Camera/VillageCamera`
- **THEN** 摄像机仍是唯一启用的主摄像机、保持固定斜俯视模式且不包含输入、跟随、切换或控制器脚本

#### Scenario: Runtime components are removable without scene-art loss
- **WHEN** 移除本 Change 增加的 World Runtime 根、配置引用和调试 UI
- **THEN** 原建筑、道路、Prefab 实例、空间锚点、SafetyBoundary、灯光对象和固定摄像机取景仍可独立保留并恢复