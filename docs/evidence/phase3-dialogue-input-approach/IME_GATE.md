# Editor Play Mode IME Gate — 通过（第 2 次人工探针，Editor 最小探针）

- 日期：2026-12-28
- Change：`phase3-dialogue-input-approach`
- 阶段：Apply 前置门（tasks 1.2）
- Unity：2022.3.62f3c1，Input System only
- 结论：**Editor Play Mode 最小 `TMP_InputField` 门通过（第 2 次人工探针；负责人反馈第 1 次输入有误，已作废）。** 实测：点击选中无异常、ASCII `hello` 上屏、回车提交 1 次、中文 `你好` 上屏、退格生效、`再见` 追加不提交、点击空白失焦；Console 无异常。观察：TMP 内部 `compositionString` 恒空，拼音以普通文本经 `onValueChanged` 短暂进入 `text`（`n → ni → nih → ni → n → 空 → 你 → 你好`），无 TMP 组合下划线；第 1 次操作中“候选确认回车可能触发提交”作为 UX 风险保留。Windows Development Build 的 IME 门按 tasks 6.6 在场景接线后执行，尚未进行。 负责人已确认接受两条观察为已知限制（2026-12-28）：(a) 组合文本走普通文本路径，只从 onSubmit / 发送按钮提交，不加组合检测或禁发防护；(b) 候选确认回车可能触发 onSubmit 并失焦，不做 IME 适配。两条写入 APPLY_REPORT 的已知限制/风险。
- 状态：未进入 tasks 2+，未修改实现、场景、资产或正式 Specs。

## 复核更正（2026-12-28）

1. **异常来源不是 `TMP_InputField` 路径**：`System.InvalidOperationException` 来自探针代码直接读取 `UnityEngine.Input.mousePosition`，不是 TMP 输入框读取输入时抛出。
2. **TMP 3.0.7 在 `ENABLE_INPUT_SYSTEM` 下不走 legacy 鼠标**：`Input.GetKeyDown(KeyCode.Mouse0)` 位于 `TMP_InputField.cs` 的 `#else` 分支（约 1516 行），本工程走 Input System 分支；TMP 只通过 `currentInputModule.input` 访问 `compositionString` / `imeCompositionMode` / `compositionCursorPos`。实测这些访问不抛异常，`compositionString` 恒为空。
3. **ASCII 未上屏属于探针/工具问题**：CUA 向 Unity Editor 发键请求超时，期间 Unity 窗口无响应且焦点丢失；这不能证明 TMP 可用或不可用，因此原结论更正为 INCONCLUSIVE。

## 已确认事实（初次探针）

- `ProjectSettings/ProjectSettings.asset`：`activeInputHandler: 1`
- `ProjectFoundationSettingsTests.ActiveInputHandlerIsInputSystemOnly` 断言 `activeInputHandler == 1`
- Input System `1.14.2`：`EventSystem.current.currentInputModule` 为 `InputSystemUIInputModule`；运行时 `currentInputModule.input` 类型为 `UnityEngine.EventSystems.BaseInput`
- 选中最小 `TMP_InputField` 本身未抛异常，`isFocused == true`
- `UnityEngine.Input.imeCompositionMode` 读取/设置成功（`On`）
- `UnityEngine.Input.compositionString` 读取返回空字符串，未抛异常
- `UnityEngine.Input.compositionCursorPos` 读取为 `(0.00, 0.00)`
- 直接读取 `UnityEngine.Input.mousePosition` 会抛 `InvalidOperationException`（探针自身操作，非 TMP 路径）
- 临时对象只在 Play Mode 内存中创建，退出 Play Mode 后销毁，未保存场景

## 第 1 次人工探针（2026-12-28，负责人反馈输入有误，已作废，仅保留原始记录）

> 本节为第 1 次人工操作记录，负责人反馈“输入有误”，已作废；其“需负责人确认”由下方第 2 次有效操作取代。

### 探针设置

- 仅 Play Mode 内存对象，未保存场景：`IME_GATE_Root`（ScreenSpaceOverlay Canvas，sortingOrder 30000，GraphicRaycaster）+ 全屏 `Image` 背景（raycastTarget=true）+ `IME_GATE_InputField`
- `IME_GATE_InputField`：单行 `TMP_InputField`，Text/Placeholder 使用 `Assets/_Project/Fonts/NotoSansSC-Regular SDF.asset`，`richText=false`，`characterLimit=0`，初始 `text=""`，未自动聚焦
- 场景内既有 `EventSystem`：`InputSystemUIInputModule`，`deselectOnBackgroundClick=1`
- 记录方式：`onSubmit` / `onEndEdit` / `onValueChanged` 监听 + `EditorApplication.update` 采样 `compositionString` / `m_IsCompositionActive` / `isFocused` / `Application.isFocused`，只写入 `[IME_GATE]` 日志与屏幕状态行；不读取 `UnityEngine.Input.mousePosition` 等成员；未用 CUA 注入键盘
- 人工操作：负责人在 Unity Editor Game 视图用真实键鼠完成，回复“敲完了”
- 截图：`manual-ime-gate-before.png`（操作前）、`manual-ime-gate-after.png`（操作后）

### 人工操作清单

1. 点击输入框
2. 输入 `hello` 并回车
3. 切换中文输入法，输入 `你好` 并选候选上屏
4. 退格一次
5. 再输入 `再见`，不回车
6. 点击空白处失焦

### 最终读取结果（退出 Play Mode 前，MCP `execute_code`）

- `TMP_InputField.text` = `"再见"`（长度 2）
- `TMP_InputField.textComponent.text` = `"再见\u200B"`（TMP 末尾零宽字符）
- `isFocused` = `false`；`EventSystem.currentSelectedGameObject` = `null`；`Application.isFocused` = `false`（负责人已切回聊天窗口）
- `placeholder.enabled` = `false`（文本非空）
- 屏幕状态行：`Submit 次数: 3 | 最近 Submit: [再见] | EndEdit 次数: 4 | 最近 EndEdit: [再见]`
- `richText` = `false`，`characterLimit` = `0`，`lineType` = `SingleLine`
- 场景：`Village.unity`，`sceneDirty = false`；退出 Play Mode 后 `IME_GATE_Root` / `IME_GATE_InputField` 均为 `null`（已销毁）

### 逐项结果（客观日志）

| 检查项 | 结果 | 依据 |
| --- | --- | --- |
| ASCII 是否上屏 | 是 | `onValueChanged`：`[h] → [he] → [hel] → [hell] → [hello]`；`onSubmit [hello]`；`onEndEdit [hello]` |
| 中文是否上屏 | 是 | `onValueChanged`：`[你] → [你好]`；随后 `[再] → [再见]` |
| 拼音组合是否可见 | 待人工确认 | TMP 内部 `compositionString` 全程为空、`m_IsCompositionActive` 恒 `False`（无 composition 变化日志）；拼音组合/候选窗是否在 OS 输入法窗口可见需负责人确认 |
| 回车是否提交 | 是（次数异常，需确认） | `onSubmit` 共 3 次：`[hello]`、`[你好]`、`[再见]`；每次后触发 `onEndEdit` 且 `focus=False`（TMP 单行回车提交后失焦） |
| Backspace 是否生效 | 未观察到生效 | 日志中 `[你好]` 之后未出现文本减少（如 `[你]`）的 `onValueChanged`；疑似提交后已失焦、退格未作用到输入框，需负责人确认当时是否已失焦 |
| 是否失焦 | 是 | 最终 `isFocused=false`、`selected=null`；第二次 `onEndEdit` 来自 `OnDeselect`（点击空白处，`deselectOnBackgroundClick=true`） |
| Console 异常原文 | 无 | `read_console` 按 `error`/`warning` 过滤返回 0 条；全量 24 条日志中无异常或警告原文 |

### 观察到的完整事件序列（Console 原文，`[IME_GATE]` 22 条）

````text
[IME_GATE] composition=[] active=False text=[]
[IME_GATE] focus=True selected=IME_GATE_InputField
[IME_GATE] appFocused=False
[IME_GATE] appFocused=True
[IME_GATE] onValueChanged text=[h] isFocused=True
[IME_GATE] onValueChanged text=[he] isFocused=True
[IME_GATE] onValueChanged text=[hel] isFocused=True
[IME_GATE] onValueChanged text=[hell] isFocused=True
[IME_GATE] onValueChanged text=[hello] isFocused=True
[IME_GATE] onSubmit text=[hello]
[IME_GATE] onEndEdit text=[hello]
[IME_GATE] focus=False selected=IME_GATE_InputField
[IME_GATE] onValueChanged text=[你] isFocused=True
[IME_GATE] onValueChanged text=[你好] isFocused=True
[IME_GATE] onSubmit text=[你好]
[IME_GATE] onEndEdit text=[你好]
[IME_GATE] onValueChanged text=[再] isFocused=True
[IME_GATE] onValueChanged text=[再见] isFocused=True
[IME_GATE] onSubmit text=[再见]
[IME_GATE] onEndEdit text=[再见]
[IME_GATE] onEndEdit text=[再见]
[IME_GATE] focus=False selected=null
````

### 需负责人确认

1. 输入 `你好` / `再见` 选候选时是否用了回车确认？日志显示 3 次 `onSubmit`（`hello` / `你好` / `再见`），若候选确认回车同时被 TMP 当作提交并失焦，需作为 UX 风险纳入 design（例如提交后清空/输入法组合期间忽略 Return）。
2. 第 4 步 Backspace 是否实际按下？按下时输入框是否已失焦（回车提交后 TMP 默认失焦并全选，再次点击后输入会替换原文本，因此最终文本为 `再见` 而非 `hello你好...`）。
3. 拼音组合/候选窗在屏幕上是否可见（TMP 内部 `compositionString` 恒空，推测由 OS 输入法窗口显示；TMP 自身无组合下划线预览）。

## 第 2 次人工探针（2026-12-28，有效）

负责人反馈第 1 次“输入有误”，重新进入 Editor Play Mode，用同一最小探针重做（日志前缀 `[IME_GATE#2]`，探针对象重建，初始 `text=""`、未自动聚焦）。

### 探针设置（与第 1 次相同）

- `IME_GATE_Root`（ScreenSpaceOverlay Canvas，sortingOrder 30000）+ `IME_GATE_InputField`（单行 `TMP_InputField`，Noto Sans SC SDF，`richText=false`，`characterLimit=0`，初始 `text=""`）
- 场景内既有 `EventSystem`：`InputSystemUIInputModule`，`deselectOnBackgroundClick=1`
- 记录：`onSubmit` / `onEndEdit` / `onValueChanged` + `EditorApplication.update` 采样 `compositionString` / `m_IsCompositionActive` / `isFocused` / `Application.isFocused`，前缀 `[IME_GATE#2]`；不读取 `UnityEngine.Input.mousePosition` 等成员；未用 CUA 注入键盘
- 人工操作（负责人执行后回复“已经完成”）：
  1. 点击输入框
  2. 输入 `hello` 并回车一次
  3. 再点击输入框 → 中文输入 `你好`（选候选用空格/数字键/鼠标，勿回车）
  4. 退格一次
  5. 输入 `再见`，不回车
  6. 点击空白处失焦
- 截图：`manual-ime-gate-run2-before.png`、`manual-ime-gate-run2-after.png`

### 最终读取结果（退出 Play Mode 前，MCP `execute_code`）

- `TMP_InputField.text` = `"你再见"`（长度 3）
- `textComponent.text` = `"你再见\u200B"`
- `isFocused` = `false`；`EventSystem.currentSelectedGameObject` = `null`；`Application.isFocused` = `false`
- `placeholder.enabled` = `false`
- 屏幕状态行：`Submit 次数: 1 | 最近 Submit: [hello] | EndEdit 次数: 2 | 最近 EndEdit: [你再见]`
- 场景：`Village.unity`，`sceneDirty = false`；退出 Play Mode 后 `IME_GATE_Root` / `IME_GATE_InputField` 均为 `null`（已销毁）

### 逐项结果

| 检查项 | 结果 | 依据 |
| --- | --- | --- |
| 选中是否抛异常 | 否（无异常） | `focus=True selected=IME_GATE_InputField`；Console error/warning 0 条 |
| ASCII 是否上屏 | 是 | `onValueChanged`：`[h] → [he] → [hel] → [hell] → [hello]` |
| 回车是否提交 | 是（1 次） | `onSubmit [hello]` → `onEndEdit [hello]` → `focus=False selected=IME_GATE_InputField` |
| 拼音组合是否可见 | 可见（作为输入框普通文本，经 `onValueChanged`） | `onValueChanged`：`[n] → [ni] → [nih] → [ni] → [n] → [] → [你] → [你好]`；TMP 内部 `compositionString` 恒空、`m_IsCompositionActive` 恒 `False`，无 TMP 组合下划线 |
| 中文是否上屏 | 是 | `onValueChanged`：`[你] → [你好]` |
| 退格是否生效 | 是 | `onValueChanged`：`[你好] → [你]` |
| 再次输入“再见”不回车 | 是（无额外提交） | `onValueChanged`：`[你再] → [你再见]`；期间无 `onSubmit` |
| 点击空白处失焦 | 是 | `onEndEdit [你再见]` → `focus=False selected=null`（`OnDeselect`） |
| Console 异常原文 | 无 | error/warning 过滤 0 条；全量日志无异常/警告原文 |

### 观察到的完整事件序列（Console 原文，`[IME_GATE#2]` 25 条）

````text
[IME_GATE#2] appFocused=True
[IME_GATE#2] composition=[] active=False text=[]
[IME_GATE#2] focus=True selected=IME_GATE_InputField
[IME_GATE#2] onValueChanged text=[h] isFocused=True
[IME_GATE#2] onValueChanged text=[he] isFocused=True
[IME_GATE#2] onValueChanged text=[hel] isFocused=True
[IME_GATE#2] onValueChanged text=[hell] isFocused=True
[IME_GATE#2] onValueChanged text=[hello] isFocused=True
[IME_GATE#2] onSubmit text=[hello]
[IME_GATE#2] onEndEdit text=[hello]
[IME_GATE#2] focus=False selected=IME_GATE_InputField
[IME_GATE#2] onValueChanged text=[n] isFocused=True
[IME_GATE#2] onValueChanged text=[ni] isFocused=True
[IME_GATE#2] onValueChanged text=[nih] isFocused=True
[IME_GATE#2] onValueChanged text=[ni] isFocused=True
[IME_GATE#2] onValueChanged text=[n] isFocused=True
[IME_GATE#2] onValueChanged text=[] isFocused=True
[IME_GATE#2] onValueChanged text=[你] isFocused=True
[IME_GATE#2] onValueChanged text=[你好] isFocused=True
[IME_GATE#2] onValueChanged text=[你] isFocused=True
[IME_GATE#2] onValueChanged text=[你再] isFocused=True
[IME_GATE#2] onValueChanged text=[你再见] isFocused=True
[IME_GATE#2] onEndEdit text=[你再见]
[IME_GATE#2] focus=False selected=null
[IME_GATE#2] appFocused=False
````

### 结论（Editor 最小探针）

- Editor Play Mode 最小 `TMP_InputField` 门：**通过**（ASCII、中文上屏、退格、回车提交、点击空白失焦均实测可用，Console 无异常）。
- 实测观察（两条均由负责人确认接受为已知限制，不扩范围）：
  1. **组合文本走普通文本路径**：Input System only 下 `TMP_InputField.compositionString` 恒为空、`m_IsCompositionActive` 恒 `False`；拼音字母在组合期间以普通字符经 `onValueChanged` 进入 `text`（`n → ni → nih → ni → n → 空`），随后被上屏字符替换。输入框内能看到拼音（普通文本，无 TMP 组合下划线）。**负责人裁定（2026-12-28）**：接受为已知限制；只从 `onSubmit` / 发送按钮提交，不加组合检测/禁发防护。
  2. **候选确认回车可能触发 onSubmit 并失焦**（来自已作废的第 1 次人工操作）：第 1 次日志出现 3 次 `onSubmit`（`hello` / `你好` / `再见`）且每次后失焦。**负责人裁定（2026-12-28）**：接受为已知限制，不做 IME 适配。
- 两条裁定须写入最终 APPLY_REPORT 的已知限制/风险。
- 本门仅覆盖 Editor Play Mode 最小探针；Windows Development Build 的 IME 实测按 tasks 6.6 在场景接线后用真实 InputRow 执行，尚未进行。
- 未进入 tasks 2+，未修改实现、场景、资产或正式 Specs。

## 原始探针记录（原文保留，不删改）

````text
# Editor Play Mode IME Gate — FAIL（阻塞）

- 日期：2026-12-28
- Change：`phase3-dialogue-input-approach`
- 阶段：Apply 前置门（tasks 1.2）
- Unity：2022.3.62f3c1，Input System only
- 结论：**FAIL，按 tasks 1.3 立即停止，未进入 tasks 2+，未修改实现/场景/资产。**

## 基线事实

- `ProjectSettings/ProjectSettings.asset`：`activeInputHandler: 1`
- `ProjectFoundationSettingsTests.ActiveInputHandlerIsInputSystemOnly` 断言 `activeInputHandler == 1`
- TextMeshPro `3.0.7`：`TMP_InputField.compositionString` / `imeCompositionMode` 走 `EventSystem.current.currentInputModule.input`
- Input System `1.14.2`：`InputSystemUIInputModule` 未设置 `inputOverride`；`EventSystem.current.currentInputModule.input` 运行时类型实测为 `UnityEngine.EventSystems.BaseInput`
- `BaseInput.compositionString` / `imeCompositionMode` 回落到 legacy `UnityEngine.Input`

## Editor Play Mode 最小输入框实测

临时对象（Play Mode 内创建，退出 Play Mode 后自动销毁，未保存场景）：

- Canvas（ScreenSpaceOverlay）+ `TMP_InputField`
- 文本与占位均使用 `Assets/_Project/Fonts/NotoSansSC-Regular SDF.asset`
- 单行、`richText = false`、`characterLimit = 0`
- 通过 `EventSystem.current.SetSelectedGameObject(...)` + `ActivateInputField()` 选中
- 截图：`editor-ime-gate-input-field.png`（可见输入框；截图为自动截图，非人工验收）

### 选中与输入结果

- 选中输入框：**未抛异常**；`EventSystem.current.currentSelectedGameObject` 为临时输入框，`TMP_InputField.isFocused == true`。
- 直接读取 `UnityEngine.Input`：
  - `imeCompositionMode` 读取/设置：成功（`On`）
  - `compositionString` 读取：返回空字符串，未抛异常
  - `compositionCursorPos` 读取：`(0.00, 0.00)`
  - `mousePosition` 读取：**抛出 `System.InvalidOperationException: You are trying to read Input using the UnityEngine.Input class, but you have switched active Input handling to Input System package in Player Settings.`**
- 用 OS 键盘输入（CUA `pressKey`）向已选中的最小输入框发送 ASCII：**CUA 请求超时**；随后读取 `TMP_InputField.text` 仍为初始值 `"Hello!"`（测试代码设置），`isFocused` 变为 `false`、`currentSelectedGameObject` 变为 `null`。
- 因无法确认任何 ASCII 上屏，**未继续记录拼音组合显示、候选上屏、退格、回车提交与失焦**；按门禁要求不得把未验证项写成通过。
- 失败期间 Unity 窗口出现无响应（`Responding=False`），停止测试并退出 Play Mode；退出后恢复响应，Console 仅见既有初始化日志与 MCP 断连警告，无额外可引用的 `InvalidOperationException` 堆栈（该异常为直接调用 `UnityEngine.Input.mousePosition` 时捕获返回，未写入 Console）。

## 门禁结论

Editor Play Mode 最小 `TMP_InputField` 门 **未通过**：无法证明 Input System only 下 ASCII 与中文 IME 组合输入、候选上屏、退格、回车提交和失焦可用。

按 tasks 1.3：

- 立即停止；
- 不进入 tasks 2+；
- 不悄悄退化为仅英文；
- 不切换输入后端；
- 不新增依赖。

需要负责人决策后续方案（例如批准输入适配方案或调整 Change 范围）后，才能继续 Apply。

````
