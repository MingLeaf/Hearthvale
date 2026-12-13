# World Runtime Game View 验收证据

## 当前状态

- 状态：`ARCHIVED WITH CARRYOVER`（Change 已按用户明确授权归档；最终人工 Game View 截图与按钮点击验收仍为 `PENDING`）
- 归档授权：用户于 2026-12-09 明确要求验收并归档，并知悉人工截图与按钮交互仍可作为归档后 carryover；不得将未执行的项目伪报为通过。
- 现有 `GameView_Day1_0800.png`、`GameView_Midnight_0000.png`、`GameView_Midnight_2359.png`、`GameView_Paused.png`、`GameView_Preview_*.png`、倍率截图与 `_current.png` 均早于最终 NightFill 四灯实现，只能作为历史辅助证据，不得作为最终视觉验收结果。
- 最终版七张截图仍未提供：08:00、00:00、06:00、12:00、18:00、暂停与 Preview。
- 最终 Game View 中 Pause/Resume、倍率、四个 Preview 与 Exit Preview 的实际鼠标点击仍未完成；PlayMode 的 `Button.onClick.Invoke()` 已覆盖事件绑定与业务路径，但不能替代人工点击。
- 23:59 至 00:00 的实际灯光旋转与场景明暗连续性仍需人工观察，不得仅比较 Euler 数字。

## 时间语义

- `AUTHORITATIVE | Day N | HH:mm | Nx`：唯一权威游戏日期、时间和倍率。
- `PREVIEW | HH:00`：视觉预览时刻，只影响昼夜表现，不修改权威时间、暂停状态或倍率。
- `PREVIEW | OFF`：视觉表现恢复为当前权威时间对应状态。
- 暂停时权威时间停止消费 real delta；退出 Preview 后仍应显示暂停中的权威时间。
- `NightFill` 是始终启用的固定方向补光，Preview 不改变其 enable、类型、阴影或强度。

## 最终截图清单

| 文件 | 必须显示的 UI 状态 | 验收重点 |
| --- | --- | --- |
| `GameView_Final_Day1_0800.png` | `AUTHORITATIVE | Day 1 | 08:00`、`PREVIEW | OFF` | 保持原有温暖明亮的日间基线 |
| `GameView_Final_0000.png` | 权威时间为午夜、`PREVIEW | OFF` | 环境仍基本可辨识，NightFill、篝火和提灯提供基本补光与局部暖光 |
| `GameView_Final_0600.png` | 权威时间为约 06:00、`PREVIEW | OFF` | 清晨可见，局部灯按低强度采样工作 |
| `GameView_Final_1200.png` | 权威时间为约 12:00、`PREVIEW | OFF` | 正午明亮，局部灯关闭或不可见贡献 |
| `GameView_Final_1800.png` | 权威时间为约 18:00、`PREVIEW | OFF` | 黄昏可见，局部灯按采样逐步补光 |
| `GameView_Final_Paused.png` | `Resume` 按钮、权威时间保持不变 | 暂停未隐式改变视觉时间或倍率 |
| `GameView_Final_Preview.png` | 明确显示 `PREVIEW | HH:00`，同时可见 `AUTHORITATIVE` 行 | 权威时间与视觉预览时间清楚区分 |

## 人工按钮验收

1. 实际点击 Pause，确认按钮变为 Resume，等待期间权威时间不推进。
2. 实际点击 1x、2x、4x，确认活动倍率与时间推进比例。
3. 实际点击 00:00、06:00、12:00、18:00，确认 `PREVIEW | HH:00` 更新，权威时间继续独立推进。
4. 实际点击 Exit Preview，确认 `PREVIEW | OFF` 并立即恢复当前权威时间对应的视觉表现。
5. 观察 23:59 到 00:00 的太阳/方向光实际旋转和场景明暗连续性，不只比较 Euler 数字。
6. 检查 Console 无异常，并提交上述七张最终截图。

## 归档后补验要求

- 上述七张最终截图与人工按钮验收完成后，在本文件补充实际观察结果与文件路径。
- 若人工验收发现阻断性视觉或交互问题，应创建新的修正 Change，不得改写本次已归档规格掩盖实现缺口。