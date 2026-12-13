# third-party-art-assets Specification

## Purpose

规定 Hearthvale 在导入和使用第三方美术资源时必须保留可审计的来源、授权、版本标识与使用记录，并确保只纳入场景实际需要且可被 Unity 正确引用的源文件。

## Requirements

### Requirement: Used third-party resources have auditable provenance

每套纳入正式世界使用的第三方美术资源 SHALL 在项目内记录包 ID、显示名、作者、版本、Unity 兼容基线、获取来源、许可证或适用条款、免费获取事实、再分发限制、文件数量、字节数及实际使用范围。免费获取 MUST NOT 被记录为 CC0 或公开再分发许可；若源包没有内嵌许可证文本，记录 MUST 指向可复核的权威条款，不得伪造许可证文件或仅依赖口头说明。

#### Scenario: Auditor traces the OccaSoftware package to its source

- **WHEN** 审核正式 Village 使用的 Low Poly Fantasy Village 资源
- **THEN** `docs/THIRD_PARTY_ASSETS.md` 一致记录 `com.occasoftware.low-poly-fantasy-village`、版本 `0.1.0`、作者 OccaSoftware、Unity `2022.3` 基线、Asset Store 权威获取来源、Standard Unity Asset Store EULA 条款入口、Extension Asset 属性、免费获取事实、再分发限制和正式场景使用范围

#### Scenario: Auditor traces an imported asset to its source

- **WHEN** 审计正式场景引用的任一 OccaSoftware 场景、FBX、材质、纹理或 Prefab
- **THEN** 可从 `docs/THIRD_PARTY_ASSETS.md` 找到对应的包 ID、作者、版本、来源、许可依据和隔离目录，并可复核导入文件与正式使用范围之间的对应关系

#### Scenario: A package has no embedded license text

- **WHEN** 导入包中不存在明确许可证文件
- **THEN** 文档记录权威商店清单或许可条款入口、用户确认的免费获取事实和适用的 Standard Unity Asset Store EULA；明确免费获取不等于 CC0 或允许公开再分发，若无法建立可复核授权依据，资源不得提交到公开仓库并报告阻塞

#### Scenario: A source package has no explicit version number

- **WHEN** 源包内容没有可独立读取的版本文件，但 Unity Package Manager 清单提供包 ID 与版本 `0.1.0`
- **THEN** 文档以该清单和权威获取来源记录版本，明确它不是项目自行推测的版本；若清单缺失或来源无法复核，则停止正式入库并报告待确认项

#### Scenario: Package version or source becomes ambiguous

- **WHEN** 包 ID、版本、作者或来源之间出现冲突
- **THEN** 文档明确保留冲突事实并停止正式入库，不以推测值补齐，也不覆盖用户已导入资源

### Requirement: Third-party import scope is selective

Apply SHALL 将正式世界使用的第三方美术放在批准的隔离第三方根目录，并保留作者完整场景所需的 FBX、纹理、材质、Prefab、Demo Scene 与 `.meta`；正式集成资源、碰撞代理、锚点和运行时对象 MUST 位于 `Assets/_Project/`，不得写入或混入第三方源目录。

#### Scenario: Imported files match the approved selection

- **WHEN** 审核 `Assets/ThirdParty/OccaSoftware/LowPolyFantasyVillage/` 的导入内容
- **THEN** 每个文件都能映射到已批准的 Low Poly Fantasy Village 完整场景依赖、明确场景用途或必要的授权与来源记录；无关包、缓存、重复导出和其他演示工程不进入版本控制

#### Scenario: Full-scene package is retained as an atomic source

- **WHEN** 正式集成需要作者完整场景 FBX 或其相互依赖的材质、纹理和 Prefab
- **THEN** 文档逐项说明这些文件为何必须保留，并在隔离第三方根目录中维持原作者目录关系和引用，不为了减少文件数而破坏完整场景

#### Scenario: Formal integration remains project-owned

- **WHEN** 审核正式场景中的包装层级、Collider 代理、安全边界、17 个锚点、Camera、Lighting、World Runtime 和 Debug UI
- **THEN** 这些内容均可追溯到 `Assets/_Project/` 的自研资源，不存在向第三方 Demo Scene 直接写入正式玩法组件的路径

#### Scenario: Imported files exceed the approved source set

- **WHEN** 第三方根目录中出现与完整场景无关的新增包、缓存、重复导出或演示工程
- **THEN** 文档和 Git 范围审计报告差异，在人工批准前不扩大入库范围，也不删除用户已有文件

### Requirement: Original source archives remain unchanged

原始 `download/` 压缩包 SHALL 继续由仓库根忽略规则排除，Apply 不得删除、重命名、重新打包或修改其内容。

#### Scenario: Original archives survive Apply
- **WHEN** Apply 完成静态导入和 Git 状态检查
- **THEN** 四个原始压缩包仍位于 `download/`，其 SHA-256 与 Proposal 调查记录一致，且没有被 Git 跟踪或暂存

### Requirement: Imported third-party assets retain Unity metadata

所有进入隔离第三方根目录的资源 SHALL 保留稳定 GUID、有效 `.meta` 和 Unity 可解析引用；如 Apply 需要整体迁移当前导入目录，迁移 MUST 通过 Unity Editor 或保持 `.meta` 同资源配对的方式完成，不得手工重写或拼接 YAML。

#### Scenario: Project reopens with valid third-party references

- **WHEN** Unity `2022.3.62f3c1` 保存并重新打开工程
- **THEN** 场景 FBX、模型、材质和纹理没有缺失脚本、缺失资源、重复 GUID 或损坏引用错误，正式场景仍引用同一批准资源

#### Scenario: Resource directory changes location

- **WHEN** 为满足第三方资源隔离而在 Apply 中迁移完整导入目录
- **THEN** 迁移前后场景 GUID `a6c782db10356fe4a93dd4985d7c143a`、源 FBX GUID `8e590819e6512cd4687400d3587d8f0e` 与相关资源 GUID 保持不变，并记录旧路径、新路径和 Unity 重载结果

### Requirement: Imported binary size is reviewed before Git inclusion

Apply SHALL 在纳入版本控制前测量选定源文件与预计 Git 增量；未经人工批准，不得加入超过 100 MiB 的单文件，也不得自行启用 Git LFS。

#### Scenario: Resource volume is reported with measured values
- **WHEN** Apply 准备将第三方资源纳入 Git
- **THEN** 报告列出实际文件数量、源文件字节数、最大文件与预计 Git 增量，并说明是否需要后续 LFS 审批，不把压缩包大小当作 Git 体积

#### Scenario: An oversized asset is proposed
- **WHEN** 任一待加入资源导致单文件超过 100 MiB 或 Git 增量明显超出批准预算
- **THEN** 停止该文件入库并报告审批选项，不使用占位资源或擅自启用 LFS 绕过检查

### Requirement: Third-party authored scene remains a pristine reference

作者原始 Demo Scene SHALL 保持为只读参考和完整布局来源；正式可玩版本 MUST 通过自研集成层在 `Assets/_Project/Scenes/Village.unity` 中使用作者场景内容，不得把运行时组件、碰撞代理、锚点、安全边界或 gameplay 配置写入 Demo Scene。

#### Scenario: Source demo is compared after integration

- **WHEN** Apply 完成后审计 `Samples/Demo/Scene/Village.unity` 与作者源资产
- **THEN** 源场景的相机、灯光、完整场景实例、引用和资源内容没有被正式集成覆盖，Demo 仍可独立打开用于对照

#### Scenario: Formal scene loses the author layout

- **WHEN** 正式场景的布局、比例、建筑或环境关系与用户已验收的作者场景发生未说明变化
- **THEN** 验收失败并报告差异；不得以“功能需要”为由静默改图，必要调整须单独记录理由和视觉证据

### Requirement: Public-distribution basis and Git scope are reviewed before inclusion

Apply SHALL 在提交前审计获取来源、Standard Unity Asset Store EULA、再分发限制、完整文件计数、字节数、最大文件和预计 Git 增量，并为当前未跟踪的 `Assets/Low Poly Fantasy Village/` 建立精确 `.gitignore` 与可复现本地导入说明。未经明确再分发授权，MUST NOT 把受限原始资源或包含实际资产数据的派生文件提交到公开仓库，MUST NOT 启用 Git LFS 或提交超过 `100 MiB` 的单文件。

#### Scenario: Free acquisition is not treated as redistribution permission

- **WHEN** 审核 OccaSoftware 资源的获取与许可记录
- **THEN** 报告确认资源免费获取、适用 Standard Unity Asset Store EULA，但没有把“免费”解释为 CC0、公有领域或公开再分发授权

#### Scenario: Restricted source remains outside public Git

- **WHEN** 未取得明确再分发授权且准备审计 Git 范围
- **THEN** 当前 `Assets/Low Poly Fantasy Village/` 及其迁移后的受限原始资源保持未跟踪，`.gitignore` 使用精确路径规则，不通过宽泛规则隐藏项目所有权资源，也不暂存原包或包含实际资产数据的派生文件

#### Scenario: Local import remains reproducible

- **WHEN** 开发者在新工作树或重新安装环境恢复正式场景依赖
- **THEN** 文档记录包 ID、显示名、作者、版本 `0.1.0`、获取来源、目标路径 `Assets/ThirdParty/OccaSoftware/LowPolyFantasyVillage/`、必要场景/FBX GUID、依赖和迁移步骤，可重新导入本地资源并恢复正式场景引用

#### Scenario: Git inclusion scope is measured and approved

- **WHEN** Apply 完成资源迁移与 Git 范围审计
- **THEN** 报告记录约 `244` 个文件、`21,206,814` 字节、最大文件约 `18.2 MB` 的实际测量值、精确忽略规则、未跟踪清单和允许提交的项目自有文件范围；无单文件超过 `100 MiB`，未启用 LFS，未暂存无关或受限文件
