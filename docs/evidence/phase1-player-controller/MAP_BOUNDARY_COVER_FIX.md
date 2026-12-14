# Map Boundary Mountain Cover

Date: 2026-12-14 (Asia/Shanghai)
Status: **User manually adjusted and accepted**
Scene SHA-256: `601FBD8064C84A0F4DE9EF35E77CDDE4F9C952E99DC0E029DE036E7D14E8B8E2`

## Final Approved Geometry

| Segment | Position | Y rotation | BoxCollider size |
|---|---:|---:|---:|
| North | `(1.900, 18.000, 58.500)` | `0.000°` | `(229.501, 40.000, 20.000)` |
| South | `(-0.283, 18.000, -99.640)` | `349.150°` | `(229.501, 40.000, 20.000)` |
| East | `(93.200, 18.000, -16.100)` | `3.490°` | `(20.000, 40.000, 220.941)` |
| West | `(-68.800, 18.000, -18.160)` | `0.000°` | `(5.000, 40.000, 220.000)` |

- All four remain enabled, non-Trigger BoxColliders with only Transform + BoxCollider.
- The manually fitted rotated walls overlap pairwise at all four corners; validation no longer assumes an axis-aligned ground-AABB rectangle.
- The installer now emits these exact user-approved transforms and sizes on a clean rebuild.
- User reported the manual adjustment passed acceptance on 2026-12-14.

## Verification

- `SafetyBoundaryMatchesApprovedManualMountainCover`: PASS.
- `StaticCollisionAndSafetyBoundaryValidationPasses`: PASS.
- `StaticValidationFailsClosedForBoundaryGap`: PASS.
- Full EditMode: 146 total, 120 passed, 0 failed, 26 ignored.
- Full PlayMode: 19 total, 18 passed, 0 failed, 1 existing explicit capture skip.

Evidence:

- `occlusion-fade/map-boundary-east-final.png`
