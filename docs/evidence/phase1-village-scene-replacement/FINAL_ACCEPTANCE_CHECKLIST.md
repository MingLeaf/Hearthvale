# Final Acceptance Checklist

> STATUS: COMPLETED. The user completed the required Unity checks, including the corrected Tavern wall-lantern placement, and explicitly accepted the result. Per the user request, no additional 8.4 screenshots are required.

本文件只列出 `phase1-village-scene-replacement` 尚需人工 Unity 执行的项目。已经通过的定向 Builder、Validator、Layout、PlayMode 与 Runtime 测试无需重复。

## 1. 当前代码重新验证

1. 执行 `Tools/Hearthvale/Validate Village`。Validator 现在会把最新报告写入本目录的 `VILLAGE_VALIDATION_REPORT.md`。
2. 在 Test Runner 运行完整 EditMode 套件，记录总数、通过、失败、跳过和耗时。
3. 停止 PlayMode、清空遗留临时场景后，运行完整 PlayMode 套件，记录同样的统计。
4. 若 Test Runner 可导出 XML 或日志，放入 `docs/evidence/phase1-village-scene-replacement/logs/`。

## 2. 最终 Game View 截图（8.4 用户豁免）

8.4 用户明确免除了新增截图要求，因此本轮不生成也不把新截图作为 8.4 通过门槛。既有截图仍只作为第 1–7 组历史证据保留。

放入 `docs/evidence/phase1-village-scene-replacement/screenshots/`：

- `village-overview.png`
- `resident-near-ground-temporary.png`（注明临时取景，不是 Player Controller）
- `market.png`
- `farm.png`
- `smithy.png`
- `tavern.png`
- `residences.png`
- `woodland.png`
- `time-00-00.png`
- `time-06-00.png`
- `time-08-00.png`
- `time-12-00.png`
- `time-18-00.png`
- `night-bonfire-lantern.png`

检查并记录：

- 五个时间点主光方向一致，白天为暖橙黄，午夜为深蓝且最低限度可读。
- 午夜 Bonfire 与 Lantern 可见。
- 没有粉色材质、缺失贴图、整屏不可读黑屏或 Console 错误。

## 3. Runtime UI 人工交互

在实际 Game View 点击并记录 Console 无异常：

- Pause / Resume
- `1x` / `2x` / `4x` / `10x`
- Preview `00:00` / `06:00` / `12:00` / `18:00`
- Exit Preview
- `23:59` 至 `00:00` 的颜色、强度和环境光连续过渡，主光方向不跳变

截图或操作记录放入 `screenshots/`，建议文件名使用 `runtime-ui-*.png`。不得用直接调用 `Button.onClick.Invoke()` 代替人工点击证据。

## 4. 实际 Scene View 空间证据

必须从 Unity Scene View 手工截图；旧的自动 Camera.Render 图片没有真实 Gizmos，不能使用。

- `formal-scene-colliders.png`：显示地面、道路、建筑、水、桥和主要障碍 Collider。
- `formal-scene-safety-boundary.png`：显示四段不可见安全边界。
- `formal-scene-anchors.png`：能辨认 17 个锚点及区域关系。

在截图中或旁边注明这些是静态空间验证，不代表 CharacterController 移动或 NavMesh/NPC 寻路已通过。

## 5. 工程重开

1. 关闭并重新打开 Unity `2022.3.62f3c1` 工程。
2. 打开 `Assets/_Project/Scenes/Village.unity`。
3. 检查 Console 没有编译错误、缺失脚本、缺失资源、URP Shader 错误、重复 Runtime 或缺失引用。
4. 检查 Edit > Project Settings > Editor Build Settings 只有正式 Village，且位于首位并启用。
5. 回报重开结果；可附 Console 和 Build Settings 截图。

## 6. Git 与归档边界

- 归档与 push 仅按用户本次明确授权执行。
- 不清理或回滚用户已有无关未提交改动。
- 历史 Validator 覆盖文件不得混入本 Change 提交。
