# Player Calibration and Resource Measurements

> 最终结果：EditMode 146 total / 120 passed / 0 failed / 26 ignored；PlayMode 19 total / 18 passed / 0 failed / 1 Explicit。用户于 2026-12-14 确认全部人工验收通过。

- Change: `phase1-player-controller`
- Date: 2026-12-13 (Asia/Shanghai)
- Unity: `2022.3.62f3c1`
- Source: Quaternius `Worker_Male.fbx`, Generic Avatar
- Machine-readable values: `ASSET_MEASUREMENTS.json`

## Character Import

| Metric | Measured value |
| --- | --- |
| Source FBX bytes | 2,259,980 |
| Source FBX SHA-256 | `66319EBF1151FFADA21B43F59896B962133F823BB9F4DFF647DBD1A644DB6A34` |
| Source raw Bounds size (out-of-repo inspection) | `1.784779, 3.390919, 1.388595` m |
| Source raw Bounds center | `0.005757, 1.620053, 0.188710` m |
| Avatar name | `Worker_MaleAvatar` |
| Avatar valid / human | `true / false` |
| Skeleton bone count | 23 |
| Source animation clip count | 17 |

The raw model is approximately 3.39 m high. Scale and foot offset are confined to `Village/Player/Visual`; the Player root remains unit scale.

## Final Player Prefab Visual

| Metric | Measured value |
| --- | --- |
| Player root scale | `1, 1, 1` |
| Visual scale | `0.53, 0.53, 0.53` |
| Visual local Y offset | `0.04 m` |
| Prefab Bounds size | `0.945933, 1.797187, 0.735955` m (rest measurement) |
| Prefab Bounds min Y | `0.000034 m` |
| Sampled Idle Bounds size | `1.0006, 1.7873, 0.8683` m |
| Sampled Walk Bounds size | `0.9889, 1.8064, 0.8141` m |
| Sampled Run Bounds size | `0.9790, 1.7050, 1.2449` m |

The formal-scene front/footing render shows the character facing its `+Z` movement forward direction with soles aligned to the supporting path. The source Face material geometry is on the model's positive-Z side, so no additional Visual yaw correction is used. See `screenshots/player-front-footing.png`.

## CharacterController

| Parameter | Applied value |
| --- | ---: |
| Height | `1.80 m` |
| Radius | `0.32 m` |
| Center | `(0, 0.90, 0) m` |
| Step Offset | `0.30 m` |
| Slope Limit | `45°` |
| Skin Width | `0.03 m` |
| Motor Substep | `0.05 s` |
| Min Move Distance | `0` |
| Gravity | `-28 m/s²` |
| Grounded vertical stick | `-2 m/s` |

These values are stored in `Assets/_Project/Configs/PlayerMovementConfig.asset`; CharacterController is the sole horizontal movement/collision authority.

## Locomotion

| Parameter | Applied value |
| --- | ---: |
| Walk target speed | `2.1 m/s` |
| Sprint target speed | `4.8 m/s` |
| Acceleration | `14 m/s²` |
| Deceleration | `20 m/s²` |
| Turn speed | `540 °/s` |
| Animator Speed damping | `0.08 s` |
| WorldClock pause | freezes player movement, gravity, turning, collision advancement and Animator playback |
| WorldClock scale | multiplies player simulation delta and Animator playback by `1/2/4/10` |

## Automated Runtime Measurements

The explicit graphics-enabled PlayMode capture used the actual formal Player, input actions and CharacterController:

| Result | Measured value |
| --- | ---: |
| Idle start speed | `0.0000 m/s` |
| Walk maximum actual speed | `2.1074 m/s` |
| Run maximum actual speed | `4.8096 m/s` |
| Final stopped actual speed | `0.0000 m/s` |
| Animator Speed at measured movement | equal to actual speed samples |
| Unique rendered frames | `33 / 33` |
| Same real-time distance at 1x | `0.3685 m` |
| Same real-time distance at 2x | `0.8939 m` |
| Same real-time distance at 4x | `1.9458 m` |
| Same real-time distance at 10x | `5.1023 m` |

Evidence:

- `runtime-frames/FRAME_MANIFEST.tsv`
- `runtime-frames/frame-000.png` through `frame-032.png`
- `player-walk-run-stop.gif`

## Validation Limits

- These measurements prove automated spawn, unblocked movement, walk/run speed, animation actual-speed coupling, representative blocker collision, control disable/restore, WorldClock-driven pause/scale behavior and scene reload.
- The required manual continuous traversal of both bridges, every functional area, all 17 anchors, stairs/slopes/seams, and water/cliff/SafetyBoundary interaction was completed by the user on 2026-12-14 and is authoritative in `FINAL_ACCEPTANCE.md`.
- Any manual collision defect must be recorded before applying a local proxy/configuration repair.