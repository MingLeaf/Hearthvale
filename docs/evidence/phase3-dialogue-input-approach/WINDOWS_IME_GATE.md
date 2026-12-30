# Windows Development Build IME Gate — 通过（负责人人工操作，tasks 6.6）

- 日期：2026-12-29（本地时间 UTC+8）
- Change：`phase3-dialogue-input-approach`
- 阶段：Apply，tasks 6.6（场景接线完成后的 Windows Development Build 中文 IME 实测门）
- Unity：2022.3.62f3c1，Input System only（`activeInputHandler: 1`）
- 结论：**6.6 通过（负责人人工操作）。** 负责人在构建产物窗口中手动完成全部 7 步并回复“完成，我觉得没问题了”；构建日志与 `Player.log` 无异常/Exception 堆栈；截图为 OS 截屏（未用 CUA 注入键盘/鼠标）。
- 已知限制（负责人 2026-12-28 已确认接受，沿用）：(a) 组合文本走普通文本路径，只从 `onSubmit`/发送按钮提交，不加组合检测/禁发防护；(b) 候选确认回车可能触发 `onSubmit` 并失焦，不做 IME 适配。

## 1. 构建记录

- 命令（统一命令，未手工拼 Unity CLI）：`scripts/ai/unity.ps1 -Action build-windows`
- 执行时间：2026-12-29 21:43:44 → 21:44:08（24.0 s，含脚本启动）
- 脚本结果：正常返回未抛错；build 日志结尾 `Build Finished, Result: Success.` / `Windows development build succeeded: D:\codes\Unity\Hearthvale\Builds\Windows\Hearthvale.exe (159557321 bytes, 00:00:09.9247577).`
- 构建日志：`.ai-tools/logs/build-windows.log`（545,127 bytes，mtime 2026-12-29 21:44:07）；`.ai-tools/logs/build-windows-stdout.log` / `.stderr.log` 均 0 bytes
- 产物路径：`D:\codes\Unity\Hearthvale\Builds\Windows\Hearthvale.exe`（`Hearthvale_Data/`、`UnityPlayer.dll`、`MonoBleedingEdge/` 等，目录 mtime 2026-12-29 21:44）
- 编译告警：仅 `Assets\_Project\Scripts\Presentation\Navigation\NpcNavigationRuntime.cs(32,24): warning CS0414: The field 'NpcNavigationRuntime._stuckSimulationSeconds' is assigned but its value is never used`（既有告警；该文件本 Change 未修改）；`error CS` 0 条

## 2. 启动记录

- 启动：`Start-Process Builds\Windows\Hearthvale.exe`，PID 7772，启动时间 2026-12-29 21:44:41；窗口标题 `Hearthvale`，`alive=True responding=True`（结束时仍存活、可响应）
- 启动后（未操作前）`Player.log`：45 行、无 Exception/Error；`[CameraSystemController] Initialized mode=Resident camera=(6.64, 11.48, -50.57) player=(0.51, 0.09, -43.26).`
- 启动截图：`windows-ime-gate-before.png`（2560x1440 OS 截屏；Hearthvale 窗口在左上，可见 `MODE | RESIDENT`、NPC 列表、米拉详情、`DialogueInput`、`发送`、`历史`、四个快捷短语按钮）
- `Player.log` 路径：`%USERPROFILE%\AppData\LocalLow\DefaultCompany\Hearthvale\Player.log`
- 说明：自动侧只做启动进程、把窗口置前与 OS 截屏，**未向 Editor/构建窗口注入键盘或鼠标**；7 步全部由负责人手动完成。

## 3. 7 步操作清单与结果

| 步 | 操作 | 结果 | 依据 |
| --- | --- | --- | --- |
| ① | 点击 NPC 条目展开详情 | 通过 | 截图：负责人点选的是**布兰**（清单允许“米拉或任一 NPC”），详情显示 `身份: 布兰 / 铁匠 / npc.blacksmith.bran`、`位置: (11.84, 0.03, -6.76) | 状态: Arrived`、`FATIGUE 79.23 | SOCIAL 0.00`、`ACTIVITY: Work 阶段: Doing 目标: anchor.smithy.anvil_work None` |
| ② | 点击输入框 `DialogueInput`，确认有焦点/光标 | 通过 | 负责人确认；后续输入均进入该输入框 |
| ③ | 输入 `hello` 上屏 → 退格一次（`hell`）→ 回车提交，观察玩家行、MOCK 回复、输入框清空 | 通过 | 负责人确认；截图历史区出现 `… 更早 1 条`（折叠的玩家行）与布兰回复 `[D1 14:33] 布兰（MOCK · MockLLMProvider · 意图: 继续）> 哦，我听着呢。我是布兰，一名铁匠。你刚才说的我记下了。`；输入框为空（占位 `输入对话…`） |
| ④ | 切中文输入法输入“你好”拼音并选候选上屏 | 通过 | 负责人确认“没问题”；拼音字母以普通文本短暂出现在框内、系统候选窗可见、无下划线预览，属已接受限制；上屏为“你好” |
| ⑤ | 退格一次（剩“你”）→ 再输入“再见”选候选上屏但不回车 | 通过 | 负责人确认；第 ⑥ 步提交的玩家行文本为 `你再见`（= 剩余的“你” + “再见”），证明未回车提交且内容保留在输入框中 |
| ⑥ | 点击“发送”按钮，观察 MOCK 回复、输入框清空、来源为自由输入 | 通过 | 截图历史区：`[D1 15:03] 你（自由输入）> 你再见` → `[D1 15:03] 布兰（MOCK · MockLLMProvider · 意图: 离开）> 好，那就先到这里。再见。`；输入框清空显示占位 `输入对话…`；来源标注 `自由输入`；`再见` 按文本判定为 `离开` 意图 |
| ⑦ | 点击空白处失焦，按 W/A/S/D 确认角色移动；再点输入框后按 W，确认角色不动且框内出现 `w`（可退格删掉）；观察是否卡死/异常 | 通过 | 负责人确认；结束时截图输入框为空（占位 `输入对话…`，`w` 已退格删除）；进程 `responding=True`，`Player.log` 无异常 |

补充观察（来自最终截图 `windows-ime-gate-after.png`）：

- 主面板历史区按设计只显示最近 3 条 + `… 更早 1 条`；3 条为：布兰 MOCK 回复（意图: 继续）、`你（自由输入）> 你再见`、布兰 MOCK 回复（意图: 离开）。
- `意图: 离开` 与 `意图: 继续` 均由模型（Mock）按输入文本判定，而非按钮 hint：`你再见` 含告别词“再见”→ leave；此前的 `hell` → continue。
- 中文全链路渲染正常（`你再见`、`布兰`、`意图: 离开`、`好，那就先到这里。再见。` 均正常显示，无豆腐块/缺字）。
- 发送后输入框清空并恢复占位文本 `输入对话…`；`发送`/`历史` 按钮与四个快捷短语按钮保持可见可用。

## 4. 异常 / Console 原文

- 构建版没有 Unity Editor Console，唯一运行日志为 `Player.log`。
- 人工操作结束后 `Player.log`：110 行，10955 bytes，mtime 2026-12-29 21:58:44；`Exception|NullReference|MissingReference|Error` 扫描 0 条。
- 日志中新增的非异常条目（均为既有 NPC 导航运行日志，来自本 Change 未修改的 `NpcNavigationRuntime`）：
  - `Debug.Log` × 3：`[NpcNavigationRuntime] npc.merchant.sela detours around npc.tavernkeeper.owen ...`、`... npc.merchant.sela detours around npc.woodcutter.tomas ...`、`... npc.woodcutter.tomas detours around npc.tavernkeeper.owen ...`
  - `Debug.LogWarning` × 2：`[NpcNavigationRuntime] npc.woodcutter.tomas standing actual HorizontalDeviation corner=1/10 requested=(5.4007, 0.0300, 1.7937) nav=(5.2500, 0.0000, 1.7937) support=(5.4007, 0.0300, 1.7937) h=0.1507 v=0.0300 delta=0.0300 slope=0.00 yaw=328.5 state=Moving target=anchor.residence.east_c.entrance.` 与 `[NpcNavigationRuntime] npc.woodcutter.tomas trajectory issue OffNavMesh at (5.401, 0.030, 1.794), corner 1/10, target=anchor.residence.east_c.entrance.`
- 无与对话输入、IME、`TMP_InputField`、`MockLLMProvider`、`NpcDialoguePanelController`、`PlayerInputReader` 相关的异常或警告。

## 5. 证据文件

- `windows-ime-gate-before.png` — 操作前 OS 截屏（启动后、未操作；`MODE | RESIDENT`、米拉详情、`DialogueInput` 可见）
- `windows-ime-gate-after.png` — 操作后 OS 截屏（布兰详情、`你（自由输入）> 你再见`、布兰 MOCK `意图: 离开` 回复、输入框占位 `输入对话…`、`… 更早 1 条`）
- `.ai-tools/logs/build-windows.log` — 构建日志（`.ai-tools/` 被 Git 忽略，仅本机留档）
- `%USERPROFILE%\AppData\LocalLow\DefaultCompany\Hearthvale\Player.log` — 运行日志（本机留档）

## 6. 判定与后续

- **tasks 6.6：通过（负责人人工操作）**。进入 tasks 7.1 → 8.6。
- 后续完成状态：7.x PlayMode 迁移与新增行为测试、8.3 自动截图（自动截图、非人工验收）、全量 EditMode/PlayMode、以及人工复验两处修订均已完成并通过；见 `TEST_RESULTS.md` / `APPLY_REPORT.md`。
