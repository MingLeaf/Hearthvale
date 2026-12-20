# Phase 2 NPC Runtime & Navigation — Test Results and Acceptance Ledger

- Change: `phase2-npc-runtime-navigation`
- 最终回归日期: 2026-12-20 (Asia/Shanghai，人工验收确认)
- 人工验收确认（2026-12-20）：用户确认 NPC 运行与桥边修复人工 Play Mode 验收通过；Task 9.6 已勾选。
- 基线（`APPLY_BASELINE.md`）：HEAD `20fbcecc3c734e213464c07a6675a31a5c99e86e`；Phase 1 recorded baseline EditMode `140 passed / 0 failed / 26 ignored`，PlayMode `31 passed / 0 failed / 1 Explicit skipped`，Village Validator `0 errors`。

## 00. 桥边 HeightMesh 修复轮结果（2026-12-18）

本轮修复用户人工 Play Mode 反馈的“地图上部分点位（桥边）卡住 NPC”。根因与修复细节见 `APPLY_REPORT.md` 0.8 与 `NAVIGATION_BAKE_AND_RECOVERY.md` 第 4 节。

| 验证 | 实际结果 | 结果文件 / 证据 |
|---|---|---|
| 本地 NavMesh 重烘焙（HeightMesh=true） | exit 0；`sources=895, walkable=5, blockers=794, modifiers=96, vertices=9384, triangles=4248`；manifest `buildHeightMesh=true` | `.ai-tools/logs/local-navmesh-heightmesh-bake.log`；生成物在 ignored `Assets/_Project/Navigation/Generated/` |
| Unity MCP 高度复核 | 故障点 `(-2.401, 0.058, 0.081)` 的 `SamplePosition.y`：`0.2127 -> 0.0502`；支撑面约 `0.0123`；差约 `0.038m < 0.20m`；`hasHeightMeshData=true` | MCP 会话查询（2026-12-18） |
| EditMode 定向 `VillageNavigationTests` | 5 total / 5 passed / 0 failed；含新增 `PreciseHeightMeshKeepsBridge2EastLandingStandable` | `.ai-tools/test-results/village-navigation-heightmesh-editmode.xml`（SHA-256 `BE340CBC…5652F`） |
| PlayMode 定向桥边回归 | 1 total / 1 passed / 0 failed；`FarmFieldWorkToMarketStall01ArrivesAcrossBridge2Landing`（4.62 s） | `.ai-tools/test-results/bridge2-landing-playmode.xml`（SHA-256 `A148D6F2…DBD9D`） |
| EditMode 全量 | **186 total / 160 passed / 0 failed / 26 ignored**，7.306 s | `.ai-tools/test-results/editmode-heightmesh-final.xml`（SHA-256 `A88CDD0C…DB8404`） |
| PlayMode 全量 | **53 total / 52 passed / 0 failed / 1 Explicit skipped**，106.089 s | `.ai-tools/test-results/playmode-heightmesh-final.xml`（SHA-256 `03AA1EF7…00D9D4`） |
| Village Navigation Validator | exit 0；`errors=0; anchors=19; bridges=2` | `.ai-tools/logs/navigation-validation-heightmesh.log` |
| Windows Development Build | 成功；`147002813 bytes, 00:00:09.0563568`；构建前 NavMesh/Validator 检查通过 | `.ai-tools/logs/build-windows.log` |
| Windows Build 启动 smoke | 进程存活 ≥12 s；日志有 `CameraSystemController` 初始化；未见 Exception/Error | `.ai-tools/logs/build-smoke-heightmesh-player-2.log` |
| Repository/meta/secrets audit | exit 0；PASS：every Assets entry has a matching `.meta` file；PASS：no obvious credential, database, or local secret files | `scripts/ai/check-repository.ps1`（2026-12-18 运行） |

- 新增/修改测试：`VillageNavigationTests.PreciseHeightMeshKeepsBridge2EastLandingStandable`、`NpcNavigationPlayModeTests.FarmFieldWorkToMarketStall01ArrivesAcrossBridge2Landing`；原有 19 锚点/双桥/桥边负向/全路线测试均保留并通过。
- HeightMesh 修复轮仅修改烘焙配方、manifest/校验、安装器与场景的对应开关及回归测试，未放宽 `SupportHeightTolerance` 或 `MaxVerticalDeviation`；该轮当时未 Archive/提交，最终收尾已完成正式 Specs 同步、Archive 与 push，最新状态见 §7。

## 0. 人工验收缺陷修复轮结果（2026-12-17）

本轮只修复用户人工 Play Mode 发现的两个阻断缺陷，不扩大范围。

### 0.1 摄像机目标异常 — 根因与验证

- 根因：正式场景和 NPC Prefab 的绑定正确（`CameraSystemController.Player` 与 `CameraRigController.followTarget` 都是 `Village/Player`；NPC 无玩家/摄像机组件，运行时不写摄像机）。问题来自 Editor 证据采集工具 `NpcNavigationEvidenceCapture` 的残留生命周期：采集过程切 Observer 并把视角稳定到 NPC；若 Play Mode 被人工停止而非采集脚本完整退出，`SessionState` 活动标志残留，下一次 Play Mode 继续跟随 NPC。
- 修复：`NpcNavigationEvidenceCapture` 增加 `PlayObserved` 守卫；检测到 Play Mode 已由用户停止时清除活动/待采集/NPC-follow 状态并注销 `EditorApplication.update`。未改 Camera System 核心契约，未每帧强写 followTarget。
- 定向测试：`ResidentCameraKeepsPlayerTargetWhileNpcMovesStopsAndReplans`、`ResidentCameraTracksPlayerWhilePlayerAndNpcMoveTogether`、`ResidentCameraRebindsToNewPlayerAfterSceneReload`、`CameraModeSwitchDoesNotResetNpcNavigationOrClock` 全部通过（详见 0.4）。

### 0.2 NPC 朝向与移动异常 — 根因与验证

- 根因（原始 Apply）：`NpcNavigationRuntime.MoveAlongPath` 在每个子步内旋转与位移同时发生；初始锚点 yaw 90° 与首段路径 heading 约 -103° 相差约 193°，开局会在约 0.54 s 转身期间倒走/侧滑。缺陷修复轮加入“转向到位（8° 容差）后才位移”的门控，并核实 Worker_Female 模型自身面朝 +Z（左脚 -X、脚尖/膝盖 pole target +Z），因此 `Visual` 必须保持 identity。本轮早先又误设 `VisualYawOffsetDegrees=180°`，因朝向测试位移参数反向而假通过；现已恢复 0° 并修正测试方向。
- 修复：`VillageNpcInstaller.VisualYawOffsetDegrees` 恢复 0°；撤销无必要的 Prefab 完全展开，保留 Worker_Female 嵌套实例；视觉轴向只挂在 `Visual` 子节点，逻辑根保持 identity 语义；保留 `MoveAlongPath` 的“转向后才移动”门控。
- 定向测试：`NpcVisualForwardTracksActualMovementThroughStraightAndCornerSegments` 修正位移方向、恢复明显拐点/方向变化硬断言，并覆盖暂停/恢复、重新规划、1x/10x。实测日志：`stable=3206 corners=5 turns=1 secondLegCorners=3 secondLegTurns=1 maxLogicalVisual=0.00 maxVisualActual=7.66`。
- 结论：稳定帧视觉前向与真实水平位移夹角最大 7.66°，逻辑根与视觉模型夹角恒为 0.00°；到达后 `Speed=0` 且 Animator 正常播放 Idle。

### 0.3 连续帧视觉证据

- `defect-fix/01-camera-player-static-npc-nearby.gif`：24 帧，玩家静止、NPC 在南桥附近移动；manifest 每帧 `camera_target=Player`，相机位置最大变化 < 0.1 m，NPC 与玩家距离 22.6 m -> 12.1 m。
- `defect-fix/02-camera-player-and-npc-moving.gif`：24 帧，Player + NPC 同时移动；manifest 每帧 `camera_target=Player`，相机与 Player 距离稳定约 8.8 m，始终远离 NPC。
- `defect-fix/03-npc-walk-turn-arrive.gif`：35 帧，Debug 路线最后一段 `SmithyEntrance -> WoodlandEdgeWork`，经中央木桥和 >40° 拐点抵达；`logical_yaw == visual_yaw == actual_yaw`（稳定段 0.00°），包含到达后 Idle 帧。
- 每帧 PNG 与 `manifest.tsv` 保留在对应子目录；GIF 由已保存帧离线合成，无新增第三方依赖。

### 0.4 缺陷修复轮实际回归

| Suite | Total | Passed | Failed | Skipped/Ignored | Result file | SHA-256 |
|---|---:|---:|---:|---:|---|---|
| EditMode | 185 | 159 | 0 | 26 ignored | `.ai-tools/test-results/editmode-defectfix-final.xml` | `5E2F400861AFFEC9B0A28C49591166D34CA3A3FFE6859DB69A5C9AE6F65E3AFE` |
| PlayMode | 52 | 51 | 0 | 1 Explicit skipped | `.ai-tools/test-results/playmode-defectfix-final.xml` | `6560818EB966B211D6D7BBDAAC74AE20A693A9BD4B6AF1FC5E2E9815F06DA8EE` |

- 定向新增/加强测试均通过：摄像机目标保持、Player/NPC 同时移动、场景重载重绑、NPC 视觉前向转弯、暂停/比例尺。
- `VillageNavigationValidator`：`errors=0; anchors=19; bridges=2`（`.ai-tools/logs/navigation-validation-defectfix.log`）。
- `check-repository.ps1`：PASS（meta 完整、无敏感文件）。
- 未重跑 Windows Build：本轮未修改 Windows 运行时核心契约，按“不重复已有效且未受修改影响的耗时验证”要求保留旧构建结果；人工验收前如需最新产物可另行构建。

## 1. Final test metrics

| Suite | Command | Total | Passed | Failed | Skipped/Ignored | Duration | Result file | SHA-256 |
|---|---|---:|---:|---:|---:|---:|---|---|
| EditMode | Unity batch `-runTests -testPlatform EditMode` | 185 | 159 | 0 | 26 (Ignored) | n/a | `.ai-tools/test-results/editmode-defectfix-final.xml` | `5E2F400861AFFEC9B0A28C49591166D34CA3A3FFE6859DB69A5C9AE6F65E3AFE` |
| PlayMode | Unity batch `-runTests -testPlatform PlayMode` | 52 | 51 | 0 | 1 (Explicit skipped) | 101.512 s | `.ai-tools/test-results/playmode-defectfix-final.xml` | `6560818EB966B211D6D7BBDAAC74AE20A693A9BD4B6AF1FC5E2E9815F06DA8EE` |

- PlayMode skipped test: `Hearthvale.Tests.PlayMode.PlayerRuntimeEvidenceCaptureTests.CaptureAutomatedWalkRunAndStopFrames`（**Explicit** 跳过，与 Phase 1 基线一致；见下文说明）。
- 结果 XML 为 NUnit 3 XML；SHA-256 用 `Get-FileHash <xml> -Algorithm SHA256` 计算。
- EditMode 新增/更新计数与 Phase 1 最终（166 total）相比 +19 passed：`NpcAgentsDomainTests` 9、`NpcAssetContractTests` 4、`VillageNavigationTests` 4、`RuntimeScenePolicyTests` 新增 `ApprovedNpcAndNavigationHierarchyPasses` / `NpcAndNavigationTypesAtWrongPathsFail` 2（以及旧测试按 19 锚点/NPC 更新后仍全部通过）。
- PlayMode +13（32 → 45）：`NpcNavigationPlayModeTests` 13 个测试全部通过：
  1. `FormalVillageInitializesOneFarmerAtFarmFieldWork`
  2. `MoveToAnchorMovesArrivesAndPlaysIdleNotWalk`
  3. `PauseFreezesPositionRotationAnimationAndResumesWithoutJump`
  4. `ScaleChangesEntitySimulationAndSameSimTimeHasComparableMovementRate`
  5. `PauseIsNotAnErrorAndLongOrInvalidFrameFailsBeforeAnyMovement`
  6. `DisableReenableAndSessionRebuildRebindWithoutConsumingStaleState`
  7. `NavMeshUnavailableStopsConsumptionAndValidLocalDataRebinds`
  8. `DebugUiButtonsDriveMoveCancelAndDevelopmentTestRoute`
  9. `PlayerContactBlocksNpcAndFailsAfterBoundedReplan`
  10. `StandingChecksRejectBridgeEdgeRiverbankAndBuildingCornerInPlayMode`
  11. `BridgeDeckStepRisersRemainValidWhileBridgeEdgesStayRejected`
  12. `FullDebugTestRouteReachesNineteenAnchorsAndBothBridges`
  13. `CameraModeSwitchDoesNotResetNpcNavigationOrClock`

## 2. Validation commands (actual)

| Check | Command | Result |
|---|---|---|
| Local NavMesh bake | Unity `-batchmode -nographics -quit -executeMethod Hearthvale.Editor.Navigation.VillageNavMeshBaker.BakeFromCommandLine` | exit 0; `sources=895, walkable=5, blockers=794, modifiers=96, vertices=9384, triangles=4248` |
| Local NavMesh + 19 anchors + 2 bridges | Unity `-batchmode -nographics -quit -executeMethod Hearthvale.Editor.Navigation.VillageNavigationValidator.ValidateFromCommandLine` | exit 0; `errors=0; anchors=19; bridges=2`; 19 anchors COMPLETE; `bridge` & `bridge2` W->E/E->W `PathComplete crossesOwnBridge=True` |
| OpenSpec strict (change) | `openspec validate phase2-npc-runtime-navigation --type change --strict` | exit 0; `Change 'phase2-npc-runtime-navigation' is valid` |
| OpenSpec strict (all) | `openspec validate --all --strict` | exit 0; `Totals: 10 passed, 0 failed (10 items)` |
| Repository/meta/secrets audit | `powershell -NoProfile -ExecutionPolicy Bypass -File scripts/ai/check-repository.ps1` | exit 0; PASS every Assets entry has `.meta`; PASS no obvious credential/db/secret files |
| Windows Development Build | `powershell -NoProfile -ExecutionPolicy Bypass -File scripts/ai/unity.ps1 build-windows` | exit 0; build log `Windows development build succeeded: D:\codes\Unity\Hearthvale\Builds\Windows\Hearthvale.exe (146752549 bytes, 00:00:06.3000909)`; prebuild local NavMesh + Validator passed |

## 3. Validation evidence during Apply (intermediate fixes)

- `NpcNavigationSpaceValidator.TryEvaluateStanding` 初版按中心 raycast 高层支撑面判定；PlayMode 全量运行暴露石桥板间 3 cm 台阶立面（78°）偶发导致 `NoSupportSurface`/`SupportHeightMismatch` → `InvalidStandingSurface`，并使 `FullDebugTestRouteReachesNineteenAnchorsAndBothBridges` 在全量套件中失败。根因：石桥 `bridge`/`bridge2` 为阶梯式石板网格，NavMesh 在 45° 坡度与 0.30 climb 下覆盖台阶，但中心垂直 probe 偶尔命中台阶立面。
  - 修复：保留“必须实际承载面一致”的严格规则；仅当中心命中可走 Collider 的陡面且其高度在 NavMesh 容差内、且 0.08 m 环向探针找到坡度合法且与陡面高差 ≤ stepOffset(0.30) 的承载面时才接受。回归测试 `BridgeDeckStepRisersRemainValidWhileBridgeEdgesStayRejected`：两桥各 12 个“NavMesh 覆盖 + 原始坡度 >45.5°”台阶探针，`rejected=0`，桥边仍拒绝。修复后两次完整 PlayMode（45 tests）均 0 failed。
- `NpcMotor` 初版只记录 `OnControllerColliderHit` 的最后一个 Collider（会被地面命中覆盖），导致玩家阻挡时证据报告 `BlockedByObstacle`。修复：按单子步记录全部碰撞并按“相对位移方向的水平阻挡分量（排除近垂直地面法线）”选择最阻挡 Collider；`NpcNavigationPlayModeTests.PlayerContactBlocksNpcAndFailsAfterBoundedReplan` 与证据 `08-player-blocked.png` 记录 `BlockedByPlayer`（`state=Failed`）。
- 证据采集 Debug UI `[Status]` 曾包含中文显示名“米拉”，而默认 TMP 字体 LiberationSans SDF 不含 CJK 字形，Player 日志出现两次 `The character with Unicode value \u7C73 / \u62C9 was not found...` 警告并将字形渲染为 □。修复：Debug UI 状态行改用 ASCII `definition.Id` 与 `definition.Occupation`（中文显示名仍保留在 `NpcDefinitionAsset` 与领域测试）；最终构建启动日志不再出现该警告。
- Phase 1 PlayMode 套件中的 `PlayerOcclusionFadePlayModeTests` 会按其设计重写 `docs/evidence/phase1-camera-system/occlusion-fade/formal-tree-*.png`（这些文件在 Apply 基线时已是既有关联脏文件）；本次未修改其测试逻辑。

## 4. PlayMode skips / ignored explanation

- **PlayMode 1 skipped（Explicit）**：`PlayerRuntimeEvidenceCaptureTests.CaptureAutomatedWalkRunAndStopFrames` 为 Phase 1 显式跳过的交互式截图采集用例，需要人工在 Editor 交互启动；它不属于本 Change 的自动化断言集合。本 Change 的真实 Game View 证据由 `NpcNavigationEvidenceCapture.StartCapture` 采集（11 张 + manifest）及 Windows 构建 `12-windows-build-smoke.png` 覆盖。
- **EditMode 26 ignored**：与 Phase 1 基线 26 个 ignored 数量一致；本 Change 未移除或改写既有 `[Ignore]` 用例。

## 5. Windows Development Build + real launch smoke

- 输出：`Builds/Windows/Hearthvale.exe`（666,624 bytes，模板启动器）；构建总字节数 146,752,549（Unity 报告）/ 目录统计 146,768,952。
- 时间：最终构建 `Windows development build succeeded ... (146752549 bytes, 00:00:06.3000909)`；`Hearthvale.Presentation.dll` 时间 2026-12-16 02:07:47。
- 哈希：`Hearthvale.exe` SHA-256 `FA01CCDBAA5F74C777609235B99BA8988285B2BF0754445E85BBA268B2E61EB7`；`Hearthvale_Data/Managed/Hearthvale.Presentation.dll` `E2993B49256F780EEF4FFDF52A086DBC9C42A5F4476C59128F6582B8B515B55A`；`Hearthvale.Agents.dll` `18042D33AE43A9130E4274F3AE823B95100BCC64DC6CC9FD9B9198C3F5311271`。
- 实际启动：以 `-screen-fullscreen 0 -screen-width 1280 -screen-height 720 -logFile .ai-tools/logs/build-smoke-player-2.log` 启动构建产物 12+ 秒；进程存活、窗口标题 `Hearthvale`；日志 `[CameraSystemController] Initialized mode=Resident camera=(6.64, 11.48, -50.57) player=(0.51, 0.09, -43.26).`，无异常/错误、无 TMP 缺字警告；`screenshots/12-windows-build-smoke.png` 记录 Village 渲染、HUD 和 `NPC NAVIGATION | DEVELOPMENT DEBUG` 中 `npc.farmer.mira | Farmer | ... | STATE Idle`（确认 Registry/NavMesh/NPC 绑定成功、NPC 位于初始锚点 Idle）。
- 启动后已结束进程；`Builds/` 为本地构建产物（检查 `.gitignore` 状态：`git status` 不包含 Builds）。

## 6. Unverified / limitations

- 无真实 GPU profiling / 帧耗时统计；无逐帧视频录制的脚滑量化。
- 5.0 模拟秒超限与非法 delta 由 PlayMode 受控注入测试（`ApplySimulationFrameForTests`）验证，真实挂起/极端长帧未在真实机器上人为制造（WorldClock 的既有行为未修改）。
- 19 个锚点与全部 4 个桥梁方向为静态 Validator + PlayMode 全路线实走（`FullDebugTestRoute...`）+ 截图证据，但 PlayMode 全路线测试为开发调试路线（DEBUG COMMAND ONLY），不代表自主 AI/Utility/Behavior Tree 已实现（明确不在本 Change 范围）。

## 7. 剩余任务补齐后的最终结果（2026-12-20）

以下为最终代码的仓库统一批处理结果，取代前文历史回归计数：

| Suite / 检查 | 命令 | Total | Passed | Failed | Skipped/Ignored | Duration | 结果文件 | SHA-256 |
|---|---|---:|---:|---:|---:|---:|---|---|
| EditMode | `scripts/ai/unity.ps1 test-editmode` | 210 | 184 | 0 | 26 Ignored | 15.3169981 s | `.ai-tools/test-results/editmode-results.xml` | `B791A805F7E0F115F40D70EDAAFD3CC884B8A0C376FDAC9B7C9EA90110A27BF7` |
| PlayMode | `scripts/ai/unity.ps1 test-playmode` | 62 | 61 | 0 | 1 Explicit skipped | 130.5332118 s | `.ai-tools/test-results/playmode-results.xml` | `6BEE4DF6684E5810818A440333BCB93E5FEE042B107939075CEB3BD421756A4C` |
| Windows Development Build | `scripts/ai/unity.ps1 build-windows` | — | 成功 | 0 | — | 6.4384127 s（Unity build time） | `.ai-tools/logs/build-windows.log` | 输出总计 147013257 bytes |

- PlayMode 唯一 skipped 仍为 `PlayerRuntimeEvidenceCaptureTests.CaptureAutomatedWalkRunAndStopFrames`（需非 `-nographics`，与既有基线一致）。
- 正式 `VillageNavigationValidator`：`errors=0; anchors=19; bridges=2`，19 Complete，bridge/bridge2 四向 Complete 且 crossesOwnBridge=True。
- 正式 `VillageArtVillageValidator.ValidateFormalScene()`：`Passed=True; errors=0; anchors=19`。
- 依赖诊断脚本：真实项目 PASS；missing-package / wrong-version / missing-agent-zero / invalid-agent-zero / valid-baseline 五组隔离自测 PASS。
- 安装器幂等：两次运行后 30 个资产哈希、2188 Transform、6808 Component、GUID、19 锚点层级与 git diff 均稳定。
- 构建前删除演练：缺失本地 NavMesh 时 `CommandLineBuild` 在任何 Player 构建前抛出含明确烘焙命令的 `BuildFailedException`；重建后检查通过，二次烘焙 manifest 文本一致。
- 长帧数值：10x、0.4100 s 真实阻塞 → 0.4119 s unscaled delta → 4.1192 模拟秒消费 → 7.282 m 位移；详细表见 `SIMULATION_TIME.md` 第 6 节。
- 正式 Specs 同步后的 Scenario 核对补齐：`NpcNavigationDebugView` 只在显示快照变化时格式化字符串；新增 `DebugViewSkipsStringFormattingWhileStableAndRefreshesOnChanges` 通过（0.277 s），空闲/暂停稳定帧及重复不可用帧不增加状态/目标格式化计数。
- 说明：长期运行的 MCP Editor 会话曾令既有观察相机用例超时；关闭 Editor 后的标准批处理以最终源码取得 **61 passed / 0 failed / 1 Explicit skipped**；最终证据采用批处理 XML。
