# Player Controller Runtime Evidence

> 最终人工验收记录见 [FINAL_ACCEPTANCE.md](FINAL_ACCEPTANCE.md)。用户于 2026-12-14 确认全部验收通过；下列自动运行帧和 GIF 继续作为连续运行的补充证据。

- Scene: `Assets/_Project/Scenes/Village.unity`
- Scene GUID: `48d50c9e36743b5478872439d8aacf31`
- Unity: `2022.3.62f3c1`
- Player path: `Village/Player`
- Temporary camera path: `Village/Camera/VillageCamera`
- Camera offset: fixed world-space offset derived from `-VillageCamera.forward * 16 m`
- Camera rotation: fixed `47°, 320°, 0°`
- Camera FOV: `45`

## Automated Play Mode Sequence

`player-walk-run-stop.gif` is a 33-frame, 10 FPS animated GIF built from the explicit graphics-enabled Play Mode capture. It shows the actual formal Player, temporary main-camera framing, input-driven movement and Animator response.

Frame phases:

1. Idle: 4 frames.
2. Walk: 12 frames at up to `2.1074 m/s` actual speed.
3. Run: 12 frames at up to `4.8096 m/s` actual speed.
4. Stop: 5 frames, final actual speed `0.0000 m/s`.

Machine-readable positions, actual speeds, Animator speeds, camera transforms and SHA-256 per frame are in `runtime-frames/FRAME_MANIFEST.tsv`. All 33 frame hashes are unique.

This GIF is automated runtime evidence, not the user’s final manual traversal acceptance.

## WorldClock-Driven Player Measurements

The targeted PlayMode test confirms:

- Pause freezes player position, gravity/turning/collision advancement and Animator playback.
- `CurrentSimulationTimeScale` is `1/2/4/10` at the approved scales.
- Same real-time movement distances: `1x=0.3685`, `2x=0.8939`, `4x=1.9458`, `10x=5.1023 m`.
- PlayerMotor applies the scaled delta in `0.05 s` bounded substeps.
## Visual Stills

- `screenshots/player-idle-follow.png`: formal Player Idle sampled under the temporary follow framing.
- `screenshots/player-walk-state.png`: formal Player Walk sampled clip.
- `screenshots/player-run-state.png`: formal Player Run sampled clip.
- `screenshots/player-front-footing.png`: front/footing diagnostic showing the resident-facing direction and sole alignment.
- `PLAYER_SCREENSHOT_MANIFEST.tsv` records resolution, sampled state, bounds, camera parameters, FOV and hashes.

## Final Manual Acceptance

The user completed the actual Play Mode acceptance on 2026-12-14 and explicitly reported: **“全部验收通过”**. The authoritative field-by-field record is `MANUAL_ACCEPTANCE.md` and `FINAL_ACCEPTANCE.md`.

Confirmed scope:

- Both bridges continuously in both directions.
- Ground, roads, steps, slopes and terrain seams.
- Buildings, trunks, large obstacles, crates and benches.
- Water, cliffs and all four SafetyBoundary segments.
- Six functional areas and all 17 spatial anchors.
- Continuous walk, run, turn, stop, animation transition and foot contact quality.
- WorldClock Pause freeze and `1x/2x/4x/10x` scale-driven movement/animation.
- Building/tree occlusion fade and restoration.
- Scene reload and cleanup.