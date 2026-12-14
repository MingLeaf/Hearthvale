# Player Controller Manual Acceptance Script

Status: **PASS — 用户于 2026-12-14 确认全部人工验收通过**.

## Preconditions

- Open `Assets/_Project/Scenes/Village.unity` in Unity `2022.3.62f3c1`.
- Confirm one `Village/Player`, one `Village/Camera/VillageCamera`, one EventSystem and one WorldRuntime.
- Enter Play Mode and wait for the Player to settle at `Village/Spawn/PlayerSpawn`.
- Record the Unity Console, Game View and a continuous recording or timestamped frame sequence.

## Controls and Baseline

1. Without input, confirm Idle, grounded feet and no animation speed spike on the first frame.
2. Press/release W, A, S, D individually and in diagonals; confirm camera-relative movement and no diagonal speed increase.
3. Hold W and compare Walk with W + Left Shift Run.
4. Perform continuous turns and stop; check acceleration, deceleration, facing and animation transitions.
5. Disable/re-enable player control while W + Left Shift remain held; confirm no stale replay and movement resumes from current held keys without duplicate subscriptions.

## Traversal Route

1. From PlayerSpawn at `(0.507, 0.091, -43.260)`, approach the south bridge at Collider `Village/Environment/Collision/Bridges/bridge` (world center around `(-8.277, 0.109, -43.260)`).
2. Cross the south bridge in both directions and verify both ends connect to ground/path without snagging.
3. Move north along the east bank route to the second bridge at `Village/Environment/Collision/Bridges/bridge2` (center around `(-8.315, 0.096, -0.832)`).
4. Cross the second bridge in both directions and verify continuous entry/exit.
5. Traverse the normal ground and path network through Market, Farm, Smithy, Tavern, Residences and Woodland.
6. Check representative stairs, slopes and terrain seams visually and by movement; do not jump to bypass uncertain seams.
7. Approach all 17 anchors listed in `docs/evidence/phase1-village-scene-replacement/COLLISION_ANCHOR_MEASUREMENTS.tsv` and verify practical standing/interaction approach.

## Collision Blockers

- Buildings and large obstacles: attempt direct passage; confirm blocking and usable adjacent path.
- Tree trunks: attempt direct passage; confirm blocking without invisible excessive clearance.
- Crates and benches: confirm blocking where expected and passability around them.
- Water: attempt access from reachable banks; confirm the Player does not enter or fall through.
- Cliffs: attempt representative edges; confirm no fall-through or map escape.
- SafetyBoundary: attempt all four reachable sides; confirm no escape and no accidental reset/teleport.
- If a defect appears, record exact object path, approach direction, Player position, Player radius/height and result before changing anything.

## Visual Occlusion

- Move behind representative buildings, large trees and bridge-side geometry so the fixed camera ray to the player head/torso is blocked.
- Confirm the matching visible object becomes translucent, the player remains visible and the object returns to its original opaque material after moving clear.
- Confirm ground, water and cliffs are not incorrectly faded.

## World Runtime 同步

- Set Pause while moving; confirm world time and the player position/animation freeze. Resume and confirm movement continues from current input.
- Test `1x`, `2x`, `4x`, `10x` while moving; confirm real movement distance per real second and animation rate scale proportionally to the selected multiplier.
- Click Debug UI controls; confirm no Move/Sprint intent is injected.
- Resume and exit preview; confirm no player lifecycle or input duplication.

## Reload

- Note initial Player and camera state.
- Exit Play Mode, re-enter, and repeat one walk/stop check.
- Confirm exactly one Player/Camera/EventSystem, no Missing references, no duplicate input behavior and correct spawn.

## User Result

| Field | Result |
| --- | --- |
| Tester | User |
| Date | 2026-12-14 (Asia/Shanghai) |
| Unity version | 2022.3.62f3c1 |
| Continuous bridge route | PASS |
| Ground/paths/slopes/steps/seams | PASS |
| Buildings/trees/large obstacles/props | PASS |
| Water/cliffs | PASS |
| SafetyBoundary four-edge mountain cover | PASS（2026-12-14 用户手动调整并确认验收通过） |
| Six areas | PASS |
| 17 anchors | PASS |
| Animation feel/foot slide/loop seam | PASS |
| Pause freeze and scale-driven player behavior | PASS（2026-12-13 用户确认时间系统） |
| Riverbank air walls | PASS（2026-12-14 用户确认该部分验收通过） |
| Player occlusion fade | PASS（2026-12-14 用户接受正式场景前后截图与自动化结果） |
| Reload | PASS |
| Overall | PASS |