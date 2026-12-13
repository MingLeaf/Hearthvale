# Proposal

## Why

`phase1-village-art-integration` 的排障过程暴露出可复用的工程风险：空间净距曾被错误地依赖 Visual Bounds 判断；第三方模型的尺度、Pivot、朝向和 URP 材质通道需要逐项实测；Editor 构建必须证明幂等与所有权边界；Unity 批处理日志中的预期异常和 `-nographics` 提示也容易被误判为业务失败。当前正式 Specs 已覆盖多数结果约束，但尚未把若干验证方法与诊断要求统一写成可长期审计的工程回归护栏。

本提案把这些经验沉淀为项目规格和工程经验库，避免后续 Change 重复花费时间定位同类问题。它不改变游戏玩法、运行时行为、场景美术或资源选型。

## What Changes

- 新增 `engineering-verification` 能力，规定 Unity 自动化验证的可复现证据、测试夹具隔离和可诊断失败要求。
- 修改 `village-presentation`，补充第三方模型适配和 URP 材质语义映射的正式验收要求：
  - 模型进入 Prefab 或场景前必须以 Unity 内单位参考检查尺度、Bounds、Pivot、朝向和材质槽。
  - 异常模型应记录排除或受控补偿原因，不得通过任意缩放掩盖导入问题。
  - BaseColor、ORM、法线和 Alpha Clipping 必须按 URP Lit 语义映射；不得直接错接 Fantasy ORM/Unreal 法线。
- 新增 `docs/ENGINEERING_LESSONS.md`，以“症状、根因、修复、验证、防回归规则、正式 Spec 映射”记录已关闭问题和当前 Change 的开放经验。
- 将工程经验文档定位为可操作经验库，不作为正式 Requirements 的替代品；未来持续约束仍以 OpenSpec Specs 为准。
- 不修改历史归档；不回填已归档 Change 作为新事实；不把 `phase1-world-runtime` 未验收的排障结论写成已归档规格。

明确不做：

- 不改变 Village 场景、Prefab、材质、美术资源、地图边界或截图。
- 不实现玩家控制、摄像机控制、NPC、NavMesh、时钟、EventBus、存档或其他玩法系统。
- 不升级 Unity、URP、Input System，不新增第三方依赖，不启用 Git LFS。
- 不修改 `download/` 中的原始压缩包，不导入 Character Pack。
- 不创建通用工程框架、通用测试平台或复杂诊断系统。

## Capabilities

### New Capabilities

- `engineering-verification`: 规定 Unity EditMode/PlayMode 与 Editor 自动化验证的可复现证据、场景隔离、失败诊断和预期异常处理方式。

### Modified Capabilities

- `village-presentation`: 增加第三方候选模型的尺度、Pivot、朝向与材质适配验证要求，并明确 URP 通道及 Alpha Clipping 的语义边界。

## Impact

- 文档：新增 `docs/ENGINEERING_LESSONS.md`，更新正式 `village-presentation` 规格。
- 测试与工具：可能增加针对验证证据、场景夹具清理和模型适配记录的轻量 EditMode 契约测试；不改变运行时程序集和游戏行为。
- 场景与资源：预计不修改 `Village.unity`、Prefab、材质、贴图或第三方源文件；若 Apply 发现新证据要求必须改动场景，停止并重新审核。
- 兼容性：保持 Unity `2022.3.62f3c1`、URP `14.0.12`、Input System `1.14.2` 与现有场景 GUID；无数据或存档格式影响。
- 回滚：可逆地移除新增规格与经验文档；不涉及运行时迁移。一个未完成的 `phase1-world-runtime` 仅作为当前开放经验来源，不被本 Change 修改或替代。