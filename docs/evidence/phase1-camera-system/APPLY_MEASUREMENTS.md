# Camera System Apply Measurements

Measurement source: live Unity Editor query of the formal `Village.unity` plus Village Validator. No historical `80 x 80 m` values were reused.

## Formal map and collision

- Combined formal collision bounds: min `(-106.41, -6.45, -132.45)`, max `(116.59, 35.69, 107.89)`.
- Combined collision size: approximately `223 x 42 x 240 m` before object filtering.
- Ground collision bounds: min `(-97.03, -7.19, -110.63)`, max `(96.47, 0.00, 74.31)`.
- Trees: 527 colliders, max Y `35.69 m`.
- Large obstacles: 64 colliders, max Y `1.22 m`.
- Cliffs: 66 colliders, max Y `2.08 m`.
- Bridges: 2 colliders, max Y `1.43 m`.
- Buildings: 20 colliders, max Y `13.78 m`.
- Props: 38 colliders, max Y `1.98 m`.
- Formal collision total used by current validator: 737 colliders under 7 collision roots.
- Safety boundary: 4 BoxColliders.

## Player and Camera

- Player CharacterController height `1.8 m`, radius `0.32 m`, center Y `0.9 m`.
- Camera projection: perspective, FOV `45`, near `0.3`, far `650`.
- Resident: follow height `1.15`, yaw `320`, pitch `47`, distance `14`, minimum distance `3`.
- Observer: pitch `25..70`, distance `8..220`.
- Observer zoom: raw mouse wheel is normalized at `120` units per detent; smooth time `0.14 s`.
- Observer overview: pivot `(0, 1.5, -18)`, yaw `320`, pitch `50`, distance `220`.
- Observer pivot bounds are `x=-92..91`, `z=-105..69`, selected inside the measured formal map.
- Transition: duration `0.9 s`, arrival tolerance `0.12`, blocked hard limit `2.5 s`.
- Collision probe radius `0.28`, padding `0.12`, recovery smooth `0.18`.
- Occlusion fade alpha `0.24`, fade `0.18 s`, release delay `0.12 s`.

## UI and scene metrics

- ModePanel: 660 x 142 at anchored position `(24, 24)`.
- Village Validator: 2130 transforms, 1176 renderers, 800 colliders, 17 anchors, 0 errors.
- Unique runtime roots: one Camera, one AudioListener, one EventSystem, one WorldBootstrap, one Player, one CameraSystemController, one RuntimeModeUI.

## Game View evidence

- Editor Game View captures: `980 x 552`.
- Windows build capture: `1038 x 614` including window chrome.
- The final implemented values above are recorded; full human visual acceptance remains pending.