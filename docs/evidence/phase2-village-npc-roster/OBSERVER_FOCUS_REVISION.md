# Observer One-Shot Camera Focus — Scope Revision (D11) Evidence

日期：2026-12-26
Change：`phase2-village-npc-roster`（工作区重开，未提交、未 push）
范围修订：D11 观察模式点击 NPC 头像/条目一次性对焦（见 proposal/design/specs 的 D11）。

## 1. 范围与边界

- 仅 `CameraMode.Observer` 且 `Phase==StableObserver` 生效；Resident 点击只展开详情不改相机；进入/返回观察过渡期间点击忽略。
- 对焦一次性：Pivot = 点击时刻 NPC 世界位置 + 居民目标高度（`ResidentFollowHeight`），复用 `CameraSystemConfig` Resident yaw/pitch/distance，不新增相机参数、不新增模式分支；只对焦一次、不跟随。
- 安全求解：`ObserverCameraMath.TryCreateFocusPose`（纯数学，地图边界 clamp X/Z）→ `CameraRigController.TryFocusObserver`（复用 `ResolveObserverPivot` 地图/地面高度 + 最终位置碰撞校验，必要时 `ObserverCollisionLiftMaxHeight` 内抬升）；无安全解保持最后安全位姿并返回原因。
- 依赖方向：`CameraSystemController.TryRequestObserverFocus(Vector3 worldPoint, out reason)` 显式命令，只接收世界坐标，不反向依赖 NPC 领域；由 `NpcRosterView` 接线。
- 恢复：聚焦位姿成功后成为最后观察位姿，退出再进入恢复（D-026）。
- unscaled 时间；不触碰 WorldClock/Resident 相机/玩家/NPC 行为；旧 `NpcNavigationPanel` 保持 CanvasGroup 隐藏、`RuntimeDebugUI` 保留。

## 2. 代码改动文件

- `Assets/_Project/Scripts/Presentation/Camera/ObserverCameraMath.cs`：新增纯数学 `TryCreateFocusPose(Vector3 worldPoint, CameraSystemConfig config, out ObserverCameraPose pose)`。
- `Assets/_Project/Scripts/Presentation/Camera/CameraRigController.cs`：新增 `TryFocusObserver(ObserverCameraPose, out string)` 与常量 `FocusLiftStep`（纯增量，未改 TickObserver/抬升逻辑）。
- `Assets/_Project/Scripts/Presentation/Camera/CameraSystemController.cs`：新增 `TryRequestObserverFocus(Vector3, out string)`（校验初始化/模式/相位，成功更新 `_lastObserverPose`）。
- `Assets/_Project/Scripts/Presentation/Npc/NpcRosterView.cs`：新增 `CameraSystemController cameraSystem`、`TMP_Text focusStatusText`；点击条目回调 `OnEntryActivated` → `Select` + 仅 Observer Stable 时 `TryRequestObserverFocus`；小字显示聚焦状态/失败原因；`TryGetWorldPosition` 读取米拉/静态居民位置。
- `Assets/_Project/Editor/Navigation/VillageNpcRosterInstaller.cs`：面板创建 FocusNote 小字并接线 `cameraSystem`/`focusStatusText`（幂等）。
- `Assets/_Project/Scenes/Village.unity`：仅新增 `NpcRosterPanel/Body/FocusNote` 子对象并接线 `cameraSystem`/`focusStatusText`（最小 diff：137 插入 / 0 删除）。
- `Assets/_Project/Tests/EditMode/CameraSystemCoreTests.cs`：新增 3 个 `TryCreateFocusPose` 数学测试。
- `Assets/_Project/Tests/PlayMode/NpcRosterObserverFocusPlayModeTests.cs`：新增 5 个观察对焦 PlayMode 测试。

## 3. 测试结果（以 CLI batchmode 为准，2026-12-26）

> 权威口径为本机 Unity 2022.3.62f3c1 CLI `-batchmode -runTests` 生成的 NUnit XML（Editor 关闭后运行，独占工程锁）。原始 XML + SHA-256 见 §5。此前在交互式 Editor 内经 MCP `run_tests` 得到的 JSON 仅作为过程记录保留（§5），本文件所有通过/失败数字以 CLI XML 为准。

- 定向 EditMode `CameraSystemCoreTests`：12 total / 12 passed / 0 failed（含 3 个新增 `TryCreateFocusPose` 数学测试）。
- 全量 EditMode（CLI）：**240 total / 214 passed / 0 failed / 26 skipped**（基线 237/211/0/26，新增 3 个焦点数学测试全部通过；26 skipped 为既有 `[Explicit]`/Ignored 采集用例）。
  - XML：`.ai-tools/test-results/phase2-village-npc-roster-cli-editmode.xml`，SHA-256 `B062C5539D322282686BCFB1E8A692960FC54B68649C614B0DD123CEFF99AA00`。
- 定向 PlayMode `NpcRosterObserverFocusPlayModeTests`：5 total / 5 passed / 0 failed（该 5 例包含在全量 PlayMode 内）。
- 全量 PlayMode（CLI，正式采用 v2）：**84 total / 83 passed / 0 failed / 1 skipped — Passed**（1 skipped 为既有 Ignored；83/83 有效用例全通过）。
  - XML：`.ai-tools/test-results/phase2-village-npc-roster-cli-playmode-v2.xml`，SHA-256 `C6D6286240F9D607598231D11D34DAD56F96F232FC15DA8A984835735C07A085`。

### 3.1 此前 MCP 后台下的两条相机失败在 CLI 下已通过（环境差异，非代码）

- 交互式 Editor 经 MCP `run_tests` 后台运行时，`CameraSystemPlayModeTests.ObserverCameraClearsFormalBuildingWallWithoutStuckOrPenetration` 与 `CaptureObserverCameraBuildingResponseFrames` 曾失败（观察相机越障，`pos≈(-39.3,11.2,-26.1) lift≈3.6`），与 clean baseline `0c226cb` 在 MCP/后台环境的既定失败签名一致。
- 在 CLI 全速 PlayMode（正式 v2）下这两条**均通过**，全量 83/83 有效用例通过。说明该失败是 MCP 后台运行时相机无法在实时帧率下越过建筑的**环境固有**问题，与本 Change（`TryFocusObserver`/`FocusLiftStep` 均为纯增量，不改 `TickObserver`/抬升/碰撞路径）无关。
- 结论：**本 Change 引起的失败 = 0**。

### 3.2 全量 PlayMode 首跑的既有输入偶发（非本 Change 引入）

- 第一次 CLI 全量 PlayMode（`phase2-village-npc-roster-cli-playmode.xml`）：84 total / 82 passed / 1 failed / 1 skipped，唯一失败为 `CameraSystemInputHandoffPlayModeTests.HeldKeysFocusTextAndMouseInputTransferWithoutDuplicateControl`（"TMP text focus suppresses observer input Expected True But was False"）。
- 该例在 CLI 隔离（`inputhandoff-isolation.xml`，1/1）通过，且全量重跑 v2 通过（83/83）；历史 `playmode-targeted-input.xml`（2026-12-21，早于本 Change）亦记录同类波动 → 判定为既有相机/输入偶发，不放宽/不删除/不跳过其断言。
- 正式采用 v2 全绿结果。

### 3.3 新增/相关测试全部通过

- 观察对焦 PlayMode 5 例全通过：`ObserverSelectionFocusesOnClickedNpcAndSwitchesBetweenNpcs`、`ResidentSelectionExpandsDetailWithoutMovingCamera`、`ClickDuringObserverTransitionIsIgnored`、`FocusedObserverCameraDoesNotFollowAndStaysClear`、`ExitingAndReenteringObserverRestoresFocusedPose`。
- 既有 `NpcRosterPlayModeTests`（名册/NEEDS/ACTIVITY/村民切换/旧面板隐藏）在本次全量 PlayMode 中通过。
- EditMode 名册/相机/Validator 相关测试通过（24+ 现有 + 3 新增）。

## 4. 人工验收（老大，2026-12-26 通过）

1. 进入 Play Mode，`V` 或模式按钮切到 Observer（StableObserver）。
2. 逐个点击五名 NPC 的头像/条目：镜头一次性切到该 NPC，视角方向与该村民处 Resident 视角一致；点击另一 NPC 时镜头切到对应位置。
3. 只对焦一次、不跟随：米拉移动后镜头保持不动。
4. 不穿模：聚焦后相机不进入建筑/地面。
5. 切回 Resident，点击 NPC 头像/条目：只展开详情，相机不切换对焦位姿。
6. 退出 Observer 再进入：恢复最后聚焦位姿。
7. 小字 `FocusNote` 正常显示中文“观察聚焦：已对焦 <名>”或失败原因。

> 老大 2026-12-26 在 Unity Game View 人工复验通过：一次性对焦、视角同 Resident、不跟随、不穿模、Resident 不切、退出再进恢复。**无人工截图，验收为人工 Game View 观察**（未用自动头像/截图冒充）。对应 tasks 7.8 已勾选。

## 5. 原始结果落盘与 SHA-256

权威 CLI NUnit XML（`.ai-tools/test-results/`，Git 忽略，本机缓存）：
- `phase2-village-npc-roster-cli-editmode.xml` — SHA-256 `B062C5539D322282686BCFB1E8A692960FC54B68649C614B0DD123CEFF99AA00`
- `phase2-village-npc-roster-cli-playmode-v2.xml` — SHA-256 `C6D6286240F9D607598231D11D34DAD56F96F232FC15DA8A984835735C07A085`
- `phase2-village-npc-roster-cli-playmode.xml`（首跑，含既有输入偶发）— SHA-256 `A6A81394889B4A830B6A5951E717B9A1182901C10E3AA3CDE8C46CB75206511F`
- `inputhandoff-isolation.xml`（既有输入偶发隔离通过）— SHA-256 `3AB28F8E2BDCF2A2766B16666A38A4BADA7227AA547AD89AE093C77A223384F1`

过程记录（MCP 后台，JSON，非权威，仅留档）：
- `phase2-village-npc-roster-focus-editmode.json` / `phase2-village-npc-roster-focus-playmode.json` 及 `.sha256`。

各文件 SHA-256 见同目录 `.sha256` 文件与最终汇报。

## 6. 退出 Play Mode NRE 结论（2026-12-26）

- 现象（此前 MCP 跑测后）：退出 Play Mode 时 Console 报 `NullReferenceException at UnityEditor.TestTools.TestRunner.PlaymodeLauncher+BackgroundWatcher.OnPlayModeStateChanged (com.unity.test-framework@1.1.33/PlaymodeLauncher.cs:113)`，栈全在 Test Framework / UnityEditor 包内部。
- 复现实验：重启 Unity Editor（2022.3.62f3c1，全新进程），**未先跑任何测试**，打开 Village 场景后手动进 Play Mode（约 12s）再退出；Console（清空后）仅有 2 条正常 Log（`[CameraSystemController] Initialized mode=Resident`、`AI environment: Unity MCP HTTP bridge connected`），`Editor.log` grep `NullReferenceException`/`PlaymodeLauncher`/`BackgroundWatcher` **无任何命中**。
- 结论：**未复现**。判定为 MCP 跑测后 Test Framework（`PlaymodeLauncher+BackgroundWatcher`）在编辑器内的残留，**Editor-only，非项目代码**，重启编辑器即消失。未修改任何包或工程设置。
