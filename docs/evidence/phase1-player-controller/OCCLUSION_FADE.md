# Player Occlusion Fade

Date: 2026-12-14 (Asia/Shanghai)
Scene: `Assets/_Project/Scenes/Village.unity`
Component: `Village/Camera/VillageCamera` → `TemporaryPlayerFollowCamera`
Scene SHA-256: `601FBD8064C84A0F4DE9EF35E77CDDE4F9C952E99DC0E029DE036E7D14E8B8E2`

## Behavior

- Two finite-distance rays are cast from the temporary camera world position to the player's head and torso.
- Accepted collision sources are building/prop proxies in landmarks, tree proxies, large-obstacle proxies and bridge proxies.
- Tree canopies and leaves without matching collision geometry are detected through `Tree*`/Leaf/Canopy Renderer bounds along the same camera-to-head/torso segment.
- A hit proxy is mapped to the matching visible Renderer under `Village/AuthorLayout/Visual/FullScene` by name and nearest world bounds center.
- Occluders fade to alpha `0.24` over `0.18 s`; after `0.12 s` without a hit they fade back.
- Runtime URP Lit material clones are created only while a renderer is fading. Original shared materials, render queue and shadow casting mode are restored after release, disable or destroy.
- Camera rotation, FOV, input ownership and player authority are unchanged.
- Ground, water, cliffs and SafetyBoundary renderers are not faded.

## Automated Verification

- `CameraRaycastFadesVisualTreeCanopyWithoutPhysicsCollider`: PASS.
- `FormalVillageCanopyFadesWhenRayMissesTrunkCollider`: PASS; the formal Village tree fades when the ray crosses canopy bounds without hitting the trunk capsule.
- Full PlayMode: 19 total, 18 passed, 0 failed, 1 existing explicit evidence skip.
- Full EditMode: 146 total, 120 passed, 0 failed, 26 existing audited ignores.
- No new Console errors after the final targeted formal-scene test.

## Evidence

- `occlusion-fade/formal-tree-unfaded.png`
- `occlusion-fade/formal-tree-faded.png`

The faded screenshot shows the player becoming visible through the large foreground tree while the tree material is in the URP transparent queue.

## Scope Limits

- This remains the temporary `phase1-player-controller` camera adapter. It is not the formal Camera System.
- The next Camera System Change must decide whether to retain, replace or remove occlusion fading and must own its final policy.
