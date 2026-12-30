# Spec Delta

## ADDED Requirements

### Requirement: RuntimeScenePolicy narrowly exempts runtime-generated TMP helper objects

`RuntimeScenePolicy` SHALL 允许 TMP 3.0.7 在运行时生成且带 `HideFlags.DontSave` 的 `TMP_SubMeshUI`、`TMP_SelectionCaret` 与 `LayoutElement` 辅助对象出现在已批准 UI 路径下，且仅当同一 GameObject 上确实存在 `TMP_SubMeshUI` 或 `TMP_SelectionCaret` 时才豁免；任何被序列化进场景（不带 `DontSave`）的同类型组件或孤立 `LayoutElement` MUST 仍被拒绝。该豁免 MUST NOT 扩大 `StandardUiTypes` 白名单，也 MUST NOT 允许其它未批准运行时 MonoBehaviour。场景改动 MUST 仅经 Unity Editor/MCP 并保留既有 GUID。

#### Scenario: Runtime-generated TMP helper objects are accepted

- **WHEN** TMP 在运行时于已批准 UI 路径下创建带 `HideFlags.DontSave` 的 `TMP_SubMeshUI`、`TMP_SelectionCaret` 或同对象的 `LayoutElement`
- **THEN** `RuntimeScenePolicy` 通过且不报告未批准运行时 MonoBehaviour

#### Scenario: Serialized same-type components and orphan LayoutElement are rejected

- **WHEN** 场景中序列化保存了不带 `DontSave` 的 `TMP_SubMeshUI`/`TMP_SelectionCaret`/`LayoutElement`，或存在不与 TMP 辅助对象同对象的孤立 `LayoutElement`
- **THEN** `RuntimeScenePolicy` 拒绝该场景并报告未批准组件

#### Scenario: Standard UI type whitelist is not widened

- **WHEN** 检查 `RuntimeScenePolicy.StandardUiTypes`
- **THEN** 仍只包含已批准的类型，未新增 `LayoutElement` 或布局组白名单
