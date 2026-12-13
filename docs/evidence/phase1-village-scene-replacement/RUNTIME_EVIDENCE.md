# Runtime Evidence

- Scene: `Assets/_Project/Scenes/Village.unity`; GUID: `48d50c9e36743b5478872439d8aacf31`.
- FullScene renderer bounds: `(50.486,28.282,-29.005)` size `(1286.763,126.968,1229.779)`.
- Main light path: `Village/Lighting/Directional Light`; fixed local rotation: `(50.000,330.000,0.000)`.
- NightFill: enabled=`True`, intensity=`0.30`, shadows=`None`.
- Bonfire: enabled=`False`, intensity=`1.80`, range=`25.00`.
- Lantern: enabled=`False`, intensity=`1.20`, range=`20.00`.
- The five time captures sample `WorldTimeConfig` on the formal scene after disabling Runtime components in the temporary edit session; they are visual evidence, not authoritative time events or human UI clicks.
- Main light direction is fixed in runtime and configuration; day/night is driven by color, intensity, Trilight ambient and local lights.
- Supported debug scales are `1x/2x/4x/10x`; the user confirmed every scale took effect in the actual Game View.
- Pause/Resume, all four Preview controls and Exit Preview were exercised by the user and accepted.
- The user confirmed Bonfire and Lantern are visible at midnight.
- Full Runtime regression: EditMode 98 passed / 26 ignored / 0 failed; PlayMode 7 passed / 0 failed. Interactive Test Runner results are recorded in `TEST_RESULTS.md`; XML export was explicitly waived by the user.
