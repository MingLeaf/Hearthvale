# Riverbank Collision Fix

Date: 2026-12-14 (Asia/Shanghai)
Base HEAD: `dc6fd14c63b066de548caa050c59b04db9a4103c`
Scene: `Assets/_Project/Scenes/Village.unity` (GUID `48d50c9e36743b5478872439d8aacf31`)
Unity: `2022.3.62f3c1`

## Status

Local riverbank collision replacement applied through Unity MCP and saved to the formal Village scene. Automated static and PlayMode regression checks pass. The user completed real multi-route traversal, both bridges, six areas and all 17 anchors on 2026-12-14 and confirmed PASS.

## Root Cause

The previous `bank-east-*` and `bank-west-*` colliders were generated from the `water` BoxCollider AABB rather than the actual terrain shoreline. Their outer faces matched the water AABB faces:

- East outer face: `x = 8.643`
- West outer face: `x = -17.549`

Ground-collider sampling showed the actual channel edges were substantially inset, causing the air walls to cut through the Tavern/Smithy approach area while leaving real shoreline access open.

## Applied Change

- Kept the `water` collision proxy unchanged and enabled.
- Reused the existing nine bank objects and added further segments under `Village/Environment/Collision/Water`.
- Final structure: 37 `bank-east-*` segments and 37 `bank-west-*` segments.
- Each segment is an enabled, non-Trigger `BoxCollider`, with no Renderer, Rigidbody, MeshFilter, or runtime script.
- Segment defaults: thickness `0.5 m`, height `7.413864 m`, center Y `-1.206932`, adjacent overlap `0.5 m`.
- Walls follow sampled shoreline points from `z=-108` to `z=72`.
- Only two intentional openings remain:
  - South bridge: `z -45.65 .. -40.90`
  - North bridge: `z -3.30 .. 1.60`
- The previous three east-only access gaps at approximately `z=-9.73`, `z=21.30`, and `z=32.07` are now closed at the actual water line.

Applied scene SHA-256 after save:

`601FBD8064C84A0F4DE9EF35E77CDDE4F9C952E99DC0E029DE036E7D14E8B8E2`

## Verification

- Unity MCP `manage_scene validate`: 0 scene issues.
- Targeted EditMode test `VillageLayoutTests.StaticCollisionAndSafetyBoundaryValidationPasses`: 1/1 passed.
- Final full EditMode: 146 total, 120 passed, 0 failed, 26 ignored.
- Final full PlayMode: 19 total, 18 passed, 0 failed, 1 Explicit graphics capture.
- Targeted PlayMode `CharacterControllerCannotCrossRebuiltRiverBankAtFormerEntryGaps`: 1/1 passed using real `CharacterController` sweeps at the three former east entry gaps.
- Physics probe across every new wall segment: 74/74 segments produced a `bank-*` hit.
- Bridge corridor probes: no bank-wall hit at either bridge center; bridge collider remains present.
- Former obstruction probes at Smithy Entrance, Smithy Workbench, and Tavern Entrance now return no hit before the anchor-side approach point.

Structured result artifact:

- `docs/evidence/phase1-player-controller/riverbank-test-results.json`

## Final Manual Verification

- Tavern/Smithy approach and riverbank traversal: PASS.
- Both bridges in both directions: PASS.
- Former river-entry locations and both complete banks: PASS.
- All 17 anchors and six functional areas: PASS.
- Authoritative record: `FINAL_ACCEPTANCE.md` and `MANUAL_ACCEPTANCE.md`.

## Installer Caveat

Do not run `Hearthvale/Village Replacement/4.1-4.5 Install and Validate Collision` until its water-bank generation logic is updated. The current installer deletes and recreates the old AABB-based walls.

## Map Boundary Audit

The formal scene already has a closed map perimeter under `Village/Environment/SafetyBoundary`; no duplicate walls were added.

| Segment | Center | BoxCollider size | Purpose |
|---|---:|---:|---|
| North | `(1.900, 18.000, 58.500)` | `(229.501, 40.000, 20.000)` | User-fitted north mountain cover |
| South | `(-0.283, 18.000, -99.640), Y 349.150°` | `(229.501, 40.000, 20.000)` | User-fitted south mountain cover |
| East | `(93.200, 18.000, -16.100), Y 3.490°` | `(20.000, 40.000, 220.941)` | User-fitted east mountain cover |
| West | `(-68.800, 18.000, -18.160)` | `(5.000, 40.000, 220.000)` | User-fitted west mountain cover |

The four final walls use the user-approved rotated/fitted transforms above. They remain enabled, non-Trigger BoxColliders with no Renderer, Rigidbody or runtime script and overlap pairwise at all corners.
