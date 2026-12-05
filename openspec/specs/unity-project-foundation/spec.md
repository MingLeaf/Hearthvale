# unity-project-foundation Specification

## Purpose

规定 Hearthvale Unity 客户端的工程基线、依赖与资源配置，使后续游戏功能能够在固定引擎版本、URP 渲染和 Input System 输入上稳定开发与验证。

## Requirements

### Requirement: Engine baseline is preserved
工程 SHALL 继续使用 Unity `2022.3.62f3c1`，不得升级引擎、重建工程或变更目标平台。

#### Scenario: Project opens on the agreed editor version
- **WHEN** 开发者使用 Unity `2022.3.62f3c1` 打开 `D:\codes\Unity\Hearthvale`
- **THEN** 工程正常加载，版本文件仍记录 `2022.3.62f3c1`，且没有要求升级或重建工程的阻断提示

### Requirement: Required dependencies resolve
工程 SHALL 解析 Universal Render Pipeline `14.0.12`、Input System `1.14.2`、UGUI `1.0.0`、TextMeshPro `3.0.7` 和可用的 Test Framework，并将实际解析版本写入包锁文件。

#### Scenario: Manifest resolves without package errors
- **WHEN** Unity Package Manager 解析工程依赖
- **THEN** 上述包均成功解析，Console 中没有未解决的包或版本冲突错误，`Packages/packages-lock.json` 与实际解析版本一致

### Requirement: Deferred dependencies remain absent
本 Change SHALL NOT 安装 AI Navigation、SQLite、Newtonsoft.Json 或后续阶段专用依赖。

#### Scenario: Foundation dependency set stays bounded
- **WHEN** 检查 `Packages/manifest.json` 和包锁中的直接依赖
- **THEN** 不存在 `com.unity.ai.navigation`、SQLite、Newtonsoft.Json 或其他本 Change 未声明的直接依赖

### Requirement: URP is the active render pipeline
工程 SHALL 创建有效的 URP Pipeline Asset 与 Universal Renderer Asset，并将它们配置到 Graphics 与 Quality 设置中。

#### Scenario: Rendering uses a valid URP asset
- **WHEN** 工程完成导入并启动 Village 场景
- **THEN** Graphics 自定义渲染管线不为空，当前 Quality 级别引用有效的 URP Asset，且该 Asset 使用 Universal Renderer，场景不以 Built-in 管线渲染

### Requirement: Input System is the active input backend
工程 SHALL 使用 Input System 作为活动输入方案，且基础工程 SHALL NOT 依赖旧输入 API。

#### Scenario: New input backend is enabled
- **WHEN** 检查 Player Settings 的 Active Input Handling 并重新打开工程
- **THEN** 设置指向 Input System，编辑器完成所需重启后无旧输入后端冲突错误，Test Framework 仍可运行

### Requirement: Source control project settings are correct
工程 SHALL 保持 Force Text 序列化和 Visible Meta Files，并确保新增 Unity 资源均有有效 `.meta` 文件与稳定 GUID。

#### Scenario: Text assets and metadata are complete
- **WHEN** 检查 `ProjectSettings/EditorSettings.asset`、新增资源及其 `.meta`
- **THEN** 序列化模式为 Force Text，版本控制模式为 Visible Meta Files，所有新增场景、材质、渲染设置和测试资源均有对应 `.meta`

### Requirement: New first-party assets use the project root
所有本 Change 新增的自研 Unity 资源 SHALL 位于 `Assets/_Project/` 下，且不得创建无实际用途的空目录、占位类或预建框架。

#### Scenario: Asset organization follows ownership boundary
- **WHEN** 审查本 Change 新增的 `Assets/` 内容
- **THEN** 场景、URP 设置资产、材质和测试均位于 `Assets/_Project/` 的职责目录内，不存在没有资产或用途的空目录

### Requirement: Foundation verification is runnable
工程 SHALL 提供适用于本 Change 的 EditMode 或 PlayMode 验证，覆盖依赖、渲染管线、输入配置、场景加载和资源引用，而不以测试数量替代有效验收。

#### Scenario: Foundation verification suite passes
- **WHEN** 在已解析依赖的工程中运行相关 EditMode 与 PlayMode 测试
- **THEN** 测试通过，并能明确检测 URP Asset 引用、活动输入后端、Village 场景可加载及关键资源引用有效性

#### Scenario: Compilation or setup failure is visible
- **WHEN** 包解析、脚本编译或工程配置无效导致基础验证无法执行
- **THEN** 验收记录明确标记失败阶段与错误，不以任务勾选、跳过测试或占位实现声明完成

### Requirement: Downloaded art archives stay local and untracked
项目根目录的 `download/` SHALL 由 `.gitignore` 忽略；本 Change SHALL NOT 解压、导入、删除或修改其中的第三方美术资源。

#### Scenario: Downloaded archives remain outside version control
- **WHEN** 检查 `download/`、Git 索引和忽略规则
- **THEN** `/download/` 被仓库根目录忽略，目录中的压缩包没有出现在已跟踪文件或待提交变更中，且本 Change 未改动这些归档文件

#### Scenario: Existing tracked archive blocks Apply
- **WHEN** 发现 `download/` 下已有文件被 Git 跟踪
- **THEN** 停止相关 Git 操作并报告具体文件，等待人工确认，不删除文件、不重写索引、不修改 Git 历史
### Requirement: Generated caches stay out of version control
工程 SHALL 继续忽略 Unity 生成缓存、本地用户状态、日志和构建输出。

#### Scenario: Working tree contains only source-controlled project artifacts
- **WHEN** 工程完成导入、测试和 Play Mode 验证后检查 Git 状态
- **THEN** `Library/`、`Temp/`、`Logs/`、`UserSettings/` 和构建缓存没有被加入版本控制，纳入状态的文件均为工程源码、配置、资源或必要 `.meta`