# World Runtime 自动化验证证据

- 记录日期：2026-12-09（Asia/Shanghai）
- Change：`phase1-world-runtime`
- 分支：`main`
- 当前 HEAD：`816cb580b03eba700c841f6eda7dcd1050334083`
- 用户指定基线：`de161bab7b735bb1950d783df726b5684874e7b1`（已确认是当前 HEAD 的祖先）
- 归档授权：用户于 2026-12-09 明确授权同步 Specs 并归档；未完成的人工 Game View 视觉与按钮点击验收继续作为 carryover 警告保留。

## 结果摘要

| 验证 | 结果 | 证据 |
| --- | --- | --- |
| Unity 最终源码编译 | 退出码 `0`，无 C# 编译错误 | `Logs/world-runtime-nightfill-compile-fixed.log` |
| EditMode 全量 | `117/117` 通过，`0` 失败，`0` 跳过 | `Logs/world-runtime-nightfill-final-editmode-02-results.xml`、`Logs/world-runtime-nightfill-final-editmode-02.log` |
| PlayMode 全量 | `7/7` 通过，`0` 失败，`0` 跳过 | `Logs/world-runtime-nightfill-final-playmode-results.xml`、`Logs/world-runtime-nightfill-final-playmode.log` |
| PlayMode 进程退出 | 测试进程原实例未正常退出并被人工停止；追加 `-quit` 的后续进程正常退出，但未重新执行测试 | `Logs/world-runtime-nightfill-final-playmode-clean.log`；不得将该进程描述为已重跑测试 |
| Village Validator | `PASS`，`Errors: 0`；1698 Transforms、292 Renderers、203 Colliders、4 SafetyBoundary Colliders | `docs/evidence/phase1-village-art-integration/VILLAGE_VALIDATION_REPORT.md` |
| Build Art Village 回归 | 两次退出码 `0`；Created/Primitive/Migrated/Removed 均为 `0` | `Logs/world-runtime-nightfill-builder-pass-1.log`、`Logs/world-runtime-nightfill-builder-pass-2.log` |
| Builder 幂等 | 场景 SHA-256 稳定为 `FC196BB3F2AB4D95660857FAA1B1361CE33A7C5F712DB287B8E3901DDAA58CB5` | 本地 SHA-256 审计 |
| 场景 GUID | `48d50c9e36743b5478872439d8aacf31`，未改变 | `Assets/_Project/Scenes/Village.unity.meta` |
| 配置 GUID | `22c0587ea65229b4895fc801f43ab3e3`，未改变 | `Assets/_Project/Configs/WorldTimeConfig.asset.meta` |
| `.meta` 完整性 | Missing=`0`，Orphan=`0` | 本地 Assets 全量审计 |
| Unity/依赖版本 | Unity `2022.3.62f3c1`；URP `14.0.12`；Input System `1.14.2`；TMP `3.0.7`；UGUI `1.0.0`；无版本变更 | `ProjectSettings/ProjectVersion.txt`、`Packages/manifest.json` 与 Git diff |
| Enter Play Mode Options | `m_EnterPlayModeOptionsEnabled: 0`、`m_EnterPlayModeOptions: 3`，未修改 | `ProjectSettings/EditorSettings.asset` 与 Git diff |
| 输入兼容 | 未发现旧 `Input.Get...`、`UnityEngine.Input` 运行时 API；EventSystem 使用 `InputSystemUIInputModule` | `Assets/_Project` 源码与场景扫描 |
| TMP 资源范围 | 仅加载官方 Essential Resources；未包含 Examples & Extras 或额外字体 | `Assets/TextMesh Pro/`、`TMP_RESOURCES.md` |
| OpenSpec strict validation | `phase1-world-runtime` 与 `--all --strict` 均通过 | 命令退出码均为 `0` |
| 文本范围检查 | 排除 Unity 自动序列化场景 YAML 后，源文件与文档 whitespace 检查通过；场景 YAML 的尾随空格为 Unity 序列化格式，不手工重写 | `git diff --check -- . ':(exclude)Assets/_Project/Scenes/Village.unity'` |
| 敏感信息扫描 | 未发现高置信度 API Key、Access Token、Client Secret、密码或私钥模式 | 源码与交付文档扫描 |

## 最终四灯与夜间照明范围

- 正式场景精确包含四盏灯：
  - `Village/Lighting/Directional Light`：唯一 `RenderSettings.sun`，Soft Shadows，初始 Day 1 08:00 Euler `(50, 330, 0)`、颜色 `(1, 0.93, 0.82)`、强度 `1.25`、shadow strength `0.72`。
  - `Village/Lighting/NightFill`：始终启用 Directional、No Shadows，固定强度 `0.3`；Preview 不修改该灯。
  - `Village/Lighting/NightLights/Bonfire Light`：无阴影暖色 Point Light，08:00 初始禁用。
  - `Village/Lighting/NightLights/Lantern Light`：无阴影暖色 Point Light，08:00 初始禁用。
- `RuntimeScenePolicy`、`VillageArtVillageBuilder` 与 `VillageArtVillageValidator` 要求恰好两盏启用的 Directional Light 与两盏 Point Light，并拒绝任何额外 Directional/Point/Spot/Rect Light、错误路径或错误类型。
- 00:00 Trilight 最低环境补光为 Sky `(0.18, 0.22, 0.32)`、Equator `(0.20, 0.19, 0.17)`、Ground `(0.10, 0.10, 0.12)`。
- `LocalLightIntensity` 采样为 00:00 `1.00`、06:00 `0.20`、08:00 `0`、12:00 `0`、18:00 `0.35`。
- 本地灯使用保存的完整基线，运行时只驱动实际强度和 enabled；Preview 共用同一视觉表现，Shutdown 恢复基线。
- 本轮“基本全局光照”采用 Trilight 环境光、固定 NightFill 与实时局部点光，不包含 Lightmap 烘焙、Light Probe、Reflection Probe 或完整 GI 架构。

## 尚未完成的人工验收（归档 carryover）

- `GameView_Final_Day1_0800.png`、`GameView_Final_0000.png`、`GameView_Final_0600.png`、`GameView_Final_1200.png`、`GameView_Final_1800.png`、`GameView_Final_Paused.png`、`GameView_Final_Preview.png` 这七张最终版截图仍未完成。
- 现有截图早于最终 NightFill 四灯实现，不得作为最终验收证据。
- 最终 Game View 中 Pause/Resume、倍率、四个 Preview 与 Exit Preview 按钮的实际鼠标点击验收仍未完成；PlayMode 的 `Button.onClick.Invoke()` 路径不等同于人工点击。
- 23:59 至 00:00 的实际旋转/明暗连续性、Console 异常检查和源码人工审核仍需在归档后补验。
- 自动化和静态 Validator 不能替代午夜视觉连续性、灯光观感和源码人工审核。