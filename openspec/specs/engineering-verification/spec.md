# engineering-verification Specification

## Purpose

规定 Hearthvale 的 Unity 自动化验证如何产出可复现证据、隔离场景状态、区分环境提示与业务失败，并提供可操作诊断，防止后续改动重复同类排障并误判验收结果。

## Requirements

### Requirement: Automated verification produces reproducible evidence

Unity 自动化验证 SHALL 记录可复现的命令或菜单操作、Unity 基线、结构化结果文件、通过/失败计数及相关日志路径；验收证据 MUST 足以让另一名开发者从同一工程版本重新执行并审计同一结论。

#### Scenario: Successful verification is replayable

- **WHEN** 一次 Unity 自动化验证被记录为最终通过证据
- **THEN** 证据包含实际命令或菜单操作、Unity 版本、结构化结果路径、通过/失败计数及适用的场景或资源上下文，另一名开发者可按记录重新执行并复核结果

#### Scenario: Incomplete evidence cannot establish acceptance

- **WHEN** 验收记录只有控制台摘要、口头结论或缺少可定位的结果文件与执行方式
- **THEN** 该记录不得作为最终通过依据，验证者必须补齐可复现信息并重新执行适用检查

#### Scenario: Rerun result differs from recorded evidence

- **WHEN** 同一工程基线的重新执行产生不同通过计数、失败项或结果状态
- **THEN** 验证者必须报告差异并重新确认最终基线，不得将相互矛盾的记录合并为一次通过结果

### Requirement: Unity batch diagnostics distinguish environment warnings from failures

Unity 批处理验证 SHALL 将 `-nographics` 的 Null GfxDevice 和许可证环境提示与编译或测试失败分开分类，并依据结构化测试结果和进程结果判定验收；预期异常或日志断言只有未被结构化结果确认时才能计为失败。

#### Scenario: Null graphics warnings accompany passing tests

- **WHEN** `-nographics` 批处理产生 Null GfxDevice 或许可证环境提示，但编译成功且结构化测试结果为全部通过
- **THEN** 环境提示被记录为非阻断诊断，不被错误转化为业务失败，测试结论仍以完整结果文件和计数为准

#### Scenario: Compilation or test failure is not hidden by logs

- **WHEN** 结构化结果显示编译错误、失败测试或非预期错误
- **THEN** 验证失败，报告指向对应源码、测试名称或对象，不得因日志中存在零散通过文本而声明通过

#### Scenario: Expected exception is separated from unexpected failure

- **WHEN** 测试过程记录预期异常、日志断言或错误输出，但结构化测试结果确认用例通过
- **THEN** 该输出按预期路径记录；未被用例结果确认的异常仍必须作为失败或未验证项报告

### Requirement: Editor tests isolate and restore scene state

会创建、打开、加载或修改 Unity 场景的 Editor 测试 SHALL 从明确的测试前置状态开始，并在结束时关闭其拥有的临时场景、清理临时资源并恢复原 active scene 与场景集合；无法建立隔离状态时 MUST 失败并报告前置条件。

#### Scenario: Passing test restores scene state

- **WHEN** Editor 测试打开或新建场景后正常结束
- **THEN** 测试拥有的临时场景被关闭，active scene、场景数量和可观察场景路径恢复到测试前基线

#### Scenario: Failing test still performs cleanup

- **WHEN** Editor 测试在场景加载或断言过程中失败
- **THEN** 清理仍关闭测试拥有的场景并恢复原 active scene，后续测试不会继承额外场景、未保存临时场景或残留对象

#### Scenario: Ambient unsaved scene blocks isolation

- **WHEN** 当前 Editor 状态包含无路径或未保存场景，导致 additive 场景操作无法安全执行
- **THEN** 测试失败并报告 active scene、场景数量和前置条件，不通过修改或关闭不属于测试的未知场景来强行继续

### Requirement: Validation failures expose actionable context

自动化验证失败 MUST 报告失败检查项、相关对象或资源路径、适用字段或配置键、适用 owner，以及定位所需的活动场景和场景状态；错误不得被静默降级为警告、通过关闭日志隐藏或被异常吞掉。

#### Scenario: Scene rule reports the failing object

- **WHEN** 场景布局、Prefab 契约、资源引用或空间规则检查失败
- **THEN** 失败结果包含检查项、对象层级路径或资源路径、字段或规则值，以及适用时的 owner，足以直接定位并复现问题

#### Scenario: Ownership conflict reports both sides

- **WHEN** Editor 工具发现目标位置或资源存在未知所有权或冲突内容
- **THEN** 诊断区分期望所有权、实际所有者与冲突状态，并停止覆盖或删除，不将冲突报告为普通跳过

#### Scenario: Diagnostic lacks locator

- **WHEN** 某失败只报告泛化错误而无法指出对象、资源、字段或场景状态
- **THEN** 该结果不得被视为完整诊断，验证必须保持失败并补充可定位信息
