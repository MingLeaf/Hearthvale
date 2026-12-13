# Spec Delta

## ADDED Requirements

### Requirement: Third-party models are validated before placement

第三方模型 MUST 在进入 Prefab 或场景前，于 Unity 中对照 `1 m` 单位参考实测尺寸、Bounds、Pivot、落地接触、正面朝向和材质槽；异常模型 MUST 记录排除原因或受控补偿方式，不得仅以任意缩放掩盖导入适配问题。

#### Scenario: Candidate model has measured placement evidence

- **WHEN** 某第三方模型被选为建筑、植被、家具或道具
- **THEN** 适配证据记录源路径、实际 Bounds、尺度、Pivot 或落地偏差、正面朝向、材质槽和采用的补偿，且在 Prefab 或场景中的使用与该记录一致

#### Scenario: Model scale or pivot is unsuitable

- **WHEN** 模型明显小于或大于目标用途，或 Pivot、地面接触和 Bounds 偏移无法通过合理摆放修正
- **THEN** 模型被排除并记录原因；确需使用时只能在 Prefab 或实例层施加有明确范围与复核结果的受控补偿，不得通过任意全局缩放掩盖问题

#### Scenario: Model facing differs from authored direction

- **WHEN** 模型真实正面或入口方向与约定轴向不一致
- **THEN** Prefab 根或摆放朝向按实测结果校正，入口和交互锚点依据实际可达侧布置，并通过场景检查确认没有背向道路或落入实体

### Requirement: URP material channels retain semantic meaning

URP Lit 材质 MUST 仅在导入纹理语义与目标通道一致时建立引用；BaseColor、切线空间法线、ORM 通道和 Alpha Clipping MUST 按 URP Lit 语义映射，不确定或不受支持的纹理不得以文件名相似为依据直接接线。

#### Scenario: Unsupported ORM and normal sources remain unconnected

- **WHEN** Fantasy 资源仅确认 BaseColor 可用，而 ORM、法线打包或 Unreal 法线约定未完成适配验证
- **THEN** 材质仅映射已确认的 BaseColor，未支持通道保持未连接并在材质证据中记录，不将原始 ORM 或 Unreal 法线直接接入 URP Lit

#### Scenario: Foliage transparency uses alpha clipping

- **WHEN** 树叶、草花或松针纹理包含镂空 Alpha
- **THEN** 正式材质启用 URP Lit Alpha Clipping，使用经视觉检查的 Cutoff、正确 Color Space 与适用的 Render Face，且场景中没有因不透明背景或错误双面设置产生的明显花屏

#### Scenario: Material semantic mismatch is detected

- **WHEN** 纹理包含未知通道、错误法线空间或与 URP Lit 槽位不兼容的数据
- **THEN** 该映射被拒绝或先转换为已记录且可复核的语义，不得以无说明的通道接线、缺失纹理或粉色材质完成导入
