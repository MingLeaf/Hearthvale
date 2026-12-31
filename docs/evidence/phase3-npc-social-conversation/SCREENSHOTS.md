# Phase 3 · NPC↔NPC Social Conversation — Screenshots

- 类型：**自动截图、非人工验收**（由自动化 PlayMode 捕获流程生成，供证据参考；人工 Game View 验收仍待负责人执行）。

## npc-npc-history-panel-auto.png

- 路径：`docs/evidence/phase3-npc-social-conversation/npc-npc-history-panel-auto.png`（1280×720，265,703 bytes）
- 内容：选中“米拉”→ 打开“米拉 的完整历史（2 条）”面板，显示两条 NPC↔NPC 记录：
  - `[D1 08:00] 米拉（NPC 对话 · 对方：布兰 · 意图：继续）> 今天集市上人不少，你也去看看？`
  - `[D1 08:00] 布兰（NPC 对话 · 意图：离开）> 好，收工后一起去。回头见。`
- 证明：历史面板只读显示 NPC↔NPC 记录，且包含 **对方名（布兰）、来源“NPC 对话”、意图（继续/离开）、权威时间（D1 08:00）**；同屏可见 `NpcRosterPanel` 详情（FATIGUE/SOCIAL/ACTIVITY）与 `MODE | RESIDENT`。
- 生成方式（自动、非人工）：临时 PlayMode 捕获用例在暂停世界中向共享 `DialogueRuntime` 追加两条镜像 NPC↔NPC 记录 → 选中米拉 → 打开历史面板 → 将历史面板所属 Canvas 临时切为 `ScreenSpaceCamera` 并用主相机渲染到 `RenderTexture` 输出 PNG（batchmode 下 `ScreenCapture.CaptureScreenshot` 不落盘，故用 RenderTexture 渲染路径）。捕获用临时用例在生成后已移除；最终代码与 137 项 PlayMode 全量结果一致。


## npc-status-above-history-auto.png

- 路径：`docs/evidence/phase3-npc-social-conversation/npc-status-above-history-auto.png`（1280×720，272,358 bytes）
- 内容：`NpcRosterPanel/Body` 中 `DialogueStatus` 显示“正在接近 米拉…”单行，位于 `History` 首行上方，二者不重叠；History 显示两条 NPC↔NPC 记录。
- **自动截图、非人工验收**：由临时 PlayMode 捕获用例（Canvas→ScreenSpaceCamera + RenderTexture，batchmode 下 `ScreenCapture` 不落盘）生成，生成后临时用例已移除；最终代码与 `playmode-status-layout.xml` 一致。


## npc-status-above-tall-history-auto.png

- 路径：`docs/evidence/phase3-npc-social-conversation/npc-status-above-tall-history-auto.png`（1280×720，279,160 bytes）
- 内容：`DialogueStatus` 显示“接近失败：被阻挡，无法继续前进。”单行，位于 3 条各两行 `History` 记录上方，历史自框顶向下渲染（Top 对齐 + Ellipsis），不再向上溢出覆盖状态行。
- **自动截图、非人工验收**：临时 PlayMode 捕获用例（Canvas→ScreenSpaceCamera + RenderTexture；batchmode 下 `ScreenCapture` 不落盘）生成后已移除；与 `playmode-status-layout2.xml` 一致。