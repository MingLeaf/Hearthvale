# phase2-npc-roster-behavior — Isolation List

隔离方式：测试 setup 阶段在运行时禁用其余 NPC 的 RoutineDriver 或 CharacterController；用例结束由场景重载恢复，不写回场景或资产。
不改生产摆放、不削弱断言、不跳过测试。

| 受影响既有测试 | 隔离操作 | 说明 |
|---|---|---|
| NpcNavigationPlayModeTests.FullDebugTestRouteReachesTwentyOneAnchorsAndBothBridges | 禁 5 driver + 禁 4 新 agent CC | 21 锚点 + 双桥断言不变 |
| NpcNavigationPlayModeTests.FarmFieldWorkToMarketStall01ArrivesAcrossBridge2Landing | 禁 4 driver + 禁 CC | 米拉精确断言 |
| NpcNavigationPlayModeTests.CameraModeSwitchDoesNotResetNpcNavigationOrClock | 禁 4 driver + 禁 CC | 米拉精确断言 |
| NpcNeedsUtilityPlayModeTests.FormalVillageRunsNeedsUtilityDayLoop | 禁 4 driver | 米拉日循环 |
| NpcNeedsUtilityPlayModeTests.HighFatigueStartingDayReturnsToWorkSameDay | 禁 4 driver | 米拉日循环 |
| NpcNeedsUtilityPlayModeTests.TavernEntranceApproachCanReachBothSeats | 禁 4 driver + 禁 CC | 座位到达 |
| NpcNeedsUtilityPlayModeTests.FullTavernSeatingFallsBackToEntrance | 禁 4 driver + 禁 CC | 满座回退 |
| NpcNeedsUtilityPlayModeTests.PauseFreezesNeedsAndMovementWithoutFailure | 禁 4 driver + 禁 CC | 暂停 |
| NpcNeedsUtilityPlayModeTests.ExternalDebugOverrideIsDetectedAndRecoversAtNextDecisionPoint | 禁 4 driver + 禁 CC | 外部覆盖 |
| NpcNeedsUtilityPlayModeTests.LongFrameAtNeedsUtilityMovementFailsSafely | 禁 4 driver + 禁 CC | 长帧 |
| NpcNavigationRobustnessPlayModeTests.* | 禁 4 driver + 禁 CC | 鲁棒性系列 |
| NpcDefectVisualCaptureTests.* | 禁 4 driver + 禁 CC | 视觉采集 |

## 21 锚点路线
- 处理方式：测试 setup 禁用全部 5 份 RoutineDriver + 禁用 4 名新 NPC 的 CharacterController
- 断言不变：21 锚点 + 双桥到达

## 酒馆修订后的测试隔离

| 测试 | 隔离操作 | 说明 |
|---|---|---|
| NpcNeedsUtilityPlayModeTests.BranCompletesWorkTavernFallbackAndHomeCycle | 仅启用 BlacksmithBran RoutineDriver；临时禁用其他 4 名 agent 的 CharacterController | 隔离验证布兰完整日循环；保留布兰自身 CC 与真实碰撞/导航；不修改生产摆放 |
| NpcNeedsUtilityPlayModeTests.OwenWorksSixteenToTwoThirtyAndRestsOtherwise | 仅启用 TavernKeeperOwen RoutineDriver；临时禁用其他 4 名 agent 的 CharacterController | 隔离验证分钟班次；保留欧文自身 CC |
| NpcNeedsUtilityPlayModeTests.FiveNpcTavernContentionInvariantsHold | 不隔离，5 名 agent 全部启用 | 真实运行 5 人争抢、共享入口及最多 3 次有界 NPC 绕行；断言不变量与至少一次真实绕行，不依赖逐人座位映射 |
