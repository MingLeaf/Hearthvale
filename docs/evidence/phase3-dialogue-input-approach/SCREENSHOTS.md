# SCREENSHOTS — phase3-dialogue-input-approach

- 性质：**自动截图，非人工验收。** 由 Unity Play Mode + MCP `execute_code` 驱动正式 Village 的真实 `DialogueInput`/`SendButton`/`HistoryButton`/`PlayerApproachController` 后 `ScreenCapture.CaptureScreenshot` 采集；未向 Editor 注入键盘。
- 采集环境：Unity 2022.3.62f3c1，Input System only，正式场景 `Assets/_Project/Scenes/Village.unity`，Editor Play Mode（未保存场景，`sceneDirty=False`）。

## 1. auto-free-input-reply.png
- 内容：选中米拉，玩家已置于交谈距离内，向 `DialogueInput` 写入并点击 `发送` 提交自由文本 `你好，今天过得怎么样？`。
- 主面板历史：`[D1 08:55] 你（自由输入）> 你好，今天过得怎么样？` 与 `[D1 08:56] 米拉（MOCK · MockLLMProvider · 意图：继续）> …`。
- 验证点：自由输入来源标注 `自由输入`；`MOCK · MockLLMProvider · 意图：继续` 由模型按文本判定；中文无豆腐块。

## 2. auto-history-panel.png
- 内容：米拉累计 6 条历史后打开独立历史面板。
- 历史面板标题 `米拉的完整历史（6 条）`，正文列出全部 6 条（含时间、来源、`MOCK`/意图）；主面板同期保持最近 3 条 + `… 更早 3 条`。
- 验证点：独立面板完整历史 vs 主面板折叠；`关闭` 按钮；中文渲染正常、无严重裁切。

## 3. auto-approach-status.png
- 内容：玩家与米拉相距约 14m（居民模式）点击发送，状态行显示 `正在接近 米拉…`，玩家角色自动朝米拉行走。
- 验证点：超出交谈距离后进入自动接近，状态行可见；同一帧采集状态文本已更新。

## 4. auto-approach-success.png
- 内容：另一轮自动接近（欧文）到达后自动提交并收到回复：`[D1 11:11] 你（自由输入）> 你好，欧文。` 与 `欧文（MOCK · MockLLMProvider · 意图：继续）> …`。
- 验证点：到达后 Provider 仅调用一次并显示 Mock 回复；状态清空。

> 说明：截图为自动采集用于回归证据，最终游戏内交互仍以负责人人工验收为准。

## 5. auto-observer-placeholder.png（人工验收后修订新增）
- 观察稳定态：输入框不可交互、placeholder 显示“观察模式不能对话”，`DialogueStatus` 为空（不再显示模式原因），历史区只读、不与长文案重叠。自动截图、非人工验收。

## 6. auto-tree-approach.png（人工验收后修订新增）
- 玩家被置于米拉附近一条含 4 个拐点（≥2 次转弯）的真实 NavMesh 路径起点，点击发送后状态行显示“正在接近 米拉…”，场景周围为岩石与大树。用于说明树/锐角绕行修复后的接近表现。自动截图、非人工验收。
