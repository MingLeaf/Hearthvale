# phase2-village-npc-roster — 视觉证据与截图说明

- Change: `phase2-village-npc-roster`
- 日期: 2026-12-25 (Asia/Shanghai)
- 重要: 本目录所有图像均为**自动生成、非人工验收**材料；人工 Game View 验收见 task 6.2（保持未勾，待老大签认）。

## 1. 头像（已生成，非人工验收）

- 位置：`portraits/`（正式入库副本见 `Assets/_Project/UI/Portraits/`，含 `.meta` 与 `PORTRAITS_MANIFEST.tsv`）。
- 生成：Editor 工具 `Assets/_Project/Editor/Navigation/NpcPortraitRenderer.cs` 打开正式 `Village.unity`，对 `Village/Npcs/<Name>` 场景实例用隔离相机（固定 FOV 30、统一距离/朝向、纯色背景、两盏方向光）渲染 512×512 PNG，幂等覆盖。
- 文件（SHA-256 见 `portraits/PORTRAITS_MANIFEST.tsv`）：`portrait_npc_farmer_mira.png`、`portrait_npc_blacksmith_bran.png`、`portrait_npc_merchant_sela.png`、`portrait_npc_tavernkeeper_owen.png`、`portrait_npc_woodcutter_tomas.png`。
- 已逐张目视检查：无缺失材质、无红脸/串色、无裁切，统一取景与背景，五人外观可区分。

## 2. 面板与五 NPC in-game Game View 截图 — 未自动截图的原因（技术限制说明）

本轮**不提供**自动生成的 NPC 面板 Game View 截图与五 NPC 场景内合照，原因如下（属技术限制，非规避验收）：

- NPC 名册面板 `Village/DebugCanvas/NpcRosterPanel` 位于 `DebugCanvas`（Screen Space - Overlay）下；`Camera.Render()` 到 `RenderTexture` **不包含** Overlay UGUI 画布，离线相机截图无法拍到面板。
- 本窗口 Unity 以 `-batchmode` 无头运行，`ScreenCapture.CaptureScreenshot` 依赖真实 backbuffer/Game View，无头下不稳定，无法可靠产出非黑屏面板图。
- 头像 PNG 已是"对五名 NPC 场景实例统一渲染"的机器产物，可作为五 NPC 外观的自动化视觉证据，但不能替代人工 Play Mode 整体验收。

## 3. 人工验收步骤（task 6.2，待签认）

1. Unity 打开 `Assets/_Project/Scenes/Village.unity`，进入 Play Mode。
2. 观察五名 NPC 分别在铁砧、集市 02 摊位、酒馆 keeper_post、林地边缘、农场作业位站立并播放 Idle；确认外观/比例/朝向/落地正常、彼此可区分。
3. 确认 `Village/DebugCanvas/NpcRosterPanel` 默认可见，点"村民"按钮可收起/展开（按钮常驻）。
4. 逐条点开详情：身份（中文名/职业/ID）、位置与状态、NEEDS 统一 `FATIGUE`/`SOCIAL`（米拉真实值；其余四人 `FATIGUE 10.00 | SOCIAL 60.00 | STATIC`）、ACTIVITY（米拉真实；四人 `IDLE / NOT ACTIVE / STATIC`）、对话按钮（打招呼/闲聊/询问/告别，禁用且点击无副作用）、历史区"暂无对话记录"。
5. 确认旧 `NpcNavigationPanel` 玩家不可见/不可点（CanvasGroup alpha=0），`RuntimeDebugUI` 仍在。
6. 截图存入本目录并人工签认。
