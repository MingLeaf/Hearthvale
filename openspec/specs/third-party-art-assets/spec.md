# third-party-art-assets Specification

## Purpose

规定 Hearthvale 在导入和使用第三方美术资源时必须保留可审计的来源、授权、版本标识与使用记录，并确保只纳入场景实际需要且可被 Unity 正确引用的源文件。

## Requirements

### Requirement: Used third-party resources have auditable provenance

每套纳入版本控制的第三方美术资源 SHALL 在项目内保留许可证文本，并记录来源、作者、压缩包文件名、压缩包 SHA-256、可确认的版本标识及实际使用范围。

#### Scenario: Auditor traces an imported asset to its source
- **WHEN** 审核任一已导入的第三方模型或纹理
- **THEN** `docs/THIRD_PARTY_ASSETS.md` 与对应 `Assets/ThirdParty/` 目录中的许可证能够一致说明其来源、作者、压缩包、摘要和使用项目，不依赖未记录的口头信息

#### Scenario: A source package has no explicit version number
- **WHEN** 压缩包内不存在明确版本号
- **THEN** 文档明确标记“无明确版本号”，并以原始文件名、Standard 标识（如适用）和 SHA-256 作为可复核身份，不虚构版本

### Requirement: Third-party import scope is selective

Apply SHALL 只导入当前村庄场景所需且已在选用清单中列出的 FBX、纹理和许可证文件，不得将四套资源整体复制到 `Assets/ThirdParty/`。

#### Scenario: Imported files match the approved selection
- **WHEN** 审核 `Assets/ThirdParty/Quaternius/` 的新增内容
- **THEN** 每个模型和纹理都能映射到已批准的选用清单及明确场景用途，未使用的整包模型、示例工程和无关导出格式不在版本控制中

### Requirement: Original source archives remain unchanged

原始 `download/` 压缩包 SHALL 继续由仓库根忽略规则排除，Apply 不得删除、重命名、重新打包或修改其内容。

#### Scenario: Original archives survive Apply
- **WHEN** Apply 完成静态导入和 Git 状态检查
- **THEN** 四个原始压缩包仍位于 `download/`，其 SHA-256 与 Proposal 调查记录一致，且没有被 Git 跟踪或暂存

### Requirement: Imported third-party assets retain Unity metadata

所有纳入 `Assets/ThirdParty/` 的文件 SHALL 保留稳定 GUID、有效 `.meta` 和 Unity 可解析的资源引用；不得手工重写或拼接 Unity YAML。

#### Scenario: Project reopens with valid third-party references
- **WHEN** Unity `2022.3.62f3c1` 保存并重新打开工程
- **THEN** 已导入第三方模型、材质和纹理没有缺失脚本、缺失资源、重复 GUID 或损坏引用错误，引用关系由 Unity Editor 生成或更新

### Requirement: Imported binary size is reviewed before Git inclusion

Apply SHALL 在纳入版本控制前测量选定源文件与预计 Git 增量；未经人工批准，不得加入超过 100 MiB 的单文件，也不得自行启用 Git LFS。

#### Scenario: Resource volume is reported with measured values
- **WHEN** Apply 准备将第三方资源纳入 Git
- **THEN** 报告列出实际文件数量、源文件字节数、最大文件与预计 Git 增量，并说明是否需要后续 LFS 审批，不把压缩包大小当作 Git 体积

#### Scenario: An oversized asset is proposed
- **WHEN** 任一待加入资源导致单文件超过 100 MiB 或 Git 增量明显超出批准预算
- **THEN** 停止该文件入库并报告审批选项，不使用占位资源或擅自启用 LFS 绕过检查
