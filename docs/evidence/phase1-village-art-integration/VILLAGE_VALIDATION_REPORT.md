# Village Art Static Scene Validation

- Recorded at: 2026-12-06 17:40:32 +08:00
- Scene: `Assets/_Project/Scenes/Village.unity`
- Scope: static visual bounds and physical Collider geometry; this is not a NavMesh or runtime pathfinding validation.
- Result: PASS
- Errors: 0

## Metrics

| Metric | Actual |
| --- | ---: |
| Transforms | 1669 |
| Renderers | 292 |
| Distinct Materials | 31 |
| Distinct Textures | 12 |
| Distinct Meshes | 54 |
| Distinct Mesh Triangles | 116419 |
| Instanced Scene Triangles | 681432 |
| Prefab instances | 265 |
| Generated primitives | 15 |
| Spatial anchors | 17 |
| Trees | 110 |
| Colliders | 203 |
| Safety boundary Colliders | 4 |

## Checks

### PASS - Scene identity, load state, GUID and Build Settings

### PASS - Builder final-state contract

### PASS - Zones, owned art roots and ownership markers

### PASS - Generated Prefabs, primitives and transforms

### PASS - Missing component, mesh and material references

### PASS - Ground and roads measured from Colliders

### PASS - Invisible map safety boundary

### PASS - Static obstacle clearance measured from Colliders

### PASS - Spatial anchors and standing clearance

### PASS - URP renderers, materials and textures

### PASS - PlayerSpawn, lighting and fixed camera

### PASS - Deferred runtime gameplay components

## Visual and Collider Measurements

| Kind | Path | Visual Bounds | Collider Bounds |
| --- | --- | --- | --- |
| Prefab | `Village/Landmarks/Market/Art/HV_Market_Stand_SW` | center=(-6.00, 0.52, -6.00); size=(0.95, 1.05, 1.19) | center=(-6.00, 0.52, -6.00); size=(0.95, 1.05, 1.19) |
| Prefab | `Village/Landmarks/Market/Art/HV_Market_Stand_SE` | center=(6.00, 0.52, -6.00); size=(1.15, 1.04, 0.52) | center=(6.00, 0.52, -6.00); size=(1.15, 1.04, 0.52) |
| Prefab | `Village/Landmarks/Market/Art/HV_Market_Stand_NW` | center=(-6.00, 0.52, 6.00); size=(1.15, 1.04, 0.52) | center=(-6.00, 0.52, 6.00); size=(1.15, 1.04, 0.52) |
| Prefab | `Village/Landmarks/Market/Art/HV_Market_Stand_NE` | center=(6.00, 0.52, 6.00); size=(0.95, 1.05, 1.19) | center=(6.00, 0.52, 6.00); size=(0.95, 1.05, 1.19) |
| Prefab | `Village/Landmarks/Market/Art/HV_Market_Well` | center=(-11.50, 0.63, 9.20); size=(0.67, 1.25, 1.00) | center=(-11.50, 0.63, 9.20); size=(0.67, 1.25, 1.00) |
| Prefab | `Village/Landmarks/Market/Art/HV_Market_Bonfire` | center=(8.00, 0.18, 4.00); size=(0.41, 0.35, 0.36) | center=(8.00, 0.18, 4.00); size=(0.41, 0.35, 0.36) |
| Prefab | `Village/Landmarks/Market/Art/HV_Market_Crate_01` | center=(-3.80, 0.08, 8.30); size=(0.20, 0.16, 0.20) | center=(-3.80, 0.08, 8.30); size=(0.20, 0.16, 0.20) |
| Prefab | `Village/Landmarks/Market/Art/HV_Market_Crate_02` | center=(-5.20, 0.12, 8.70); size=(0.78, 0.24, 0.55) | center=(-5.20, 0.12, 8.70); size=(0.78, 0.24, 0.55) |
| Prefab | `Village/Landmarks/Market/Art/HV_Market_Crate_03` | center=(8.80, 0.21, 9.00); size=(0.88, 0.41, 0.81) | center=(8.80, 0.21, 9.00); size=(0.88, 0.41, 0.81) |
| Prefab | `Village/Landmarks/Market/Art/HV_Market_Barrel_01` | center=(-8.50, 0.43, -4.80); size=(0.66, 0.86, 0.66) | center=(-8.50, 0.43, -4.80); size=(0.66, 0.86, 0.66) |
| Prefab | `Village/Landmarks/Market/Art/HV_Market_Barrel_02` | center=(-8.20, 0.43, -5.60); size=(0.90, 0.86, 0.89) | center=(-8.20, 0.43, -5.60); size=(0.90, 0.86, 0.89) |
| Prefab | `Village/Landmarks/Market/Art/HV_Market_Bags` | center=(8.40, 0.05, -7.60); size=(0.34, 0.11, 0.32) | not measured |
| Prefab | `Village/Landmarks/Farm/Art/HV_Farm_House` | center=(-27.00, 1.87, 23.00); size=(2.55, 3.74, 3.93) | center=(-27.00, 1.87, 23.00); size=(2.35, 3.74, 3.62) |
| Prefab | `Village/Landmarks/Farm/Art/HV_Farm_Stable` | center=(-21.00, 1.37, 23.00); size=(5.17, 2.74, 3.66) | center=(-21.00, 1.37, 23.00); size=(4.76, 2.74, 3.37) |
| Prefab | `Village/Landmarks/Farm/Art/HV_Farm_Hay_01` | center=(-17.20, 0.09, 21.40); size=(0.14, 0.18, 0.14) | center=(-17.20, 0.09, 21.40); size=(0.14, 0.18, 0.14) |
| Prefab | `Village/Landmarks/Farm/Art/HV_Farm_Hay_02` | center=(-16.70, 0.09, 22.50); size=(0.15, 0.18, 0.16) | center=(-16.70, 0.09, 22.50); size=(0.15, 0.18, 0.16) |
| Prefab | `Village/Landmarks/Farm/Art/HV_Farm_Cart` | center=(-18.70, 0.40, 17.90); size=(1.00, 0.80, 0.64) | center=(-18.70, 0.40, 17.90); size=(1.00, 0.80, 0.64) |
| Prefab | `Village/Landmarks/Farm/Art/HV_Farm_Apple_Crate` | center=(-29.20, 0.12, 16.40); size=(0.78, 0.24, 0.55) | center=(-29.20, 0.12, 16.40); size=(0.78, 0.24, 0.55) |
| Prefab | `Village/Landmarks/Farm/Art/HV_Farm_Carrot_Crate` | center=(-28.00, 0.21, 16.00); size=(0.83, 0.41, 0.72) | center=(-28.00, 0.21, 16.00); size=(0.83, 0.41, 0.72) |
| Prefab | `Village/Landmarks/Farm/Art/HV_Farm_Empty_Crate` | center=(-29.10, 0.12, 15.20); size=(0.71, 0.24, 0.41) | center=(-29.10, 0.12, 15.20); size=(0.71, 0.24, 0.41) |
| Prefab | `Village/Landmarks/Farm/Art/HV_Farm_Barrel` | center=(-18.00, 0.43, 24.10); size=(0.66, 0.86, 0.66) | center=(-18.00, 0.43, 24.10); size=(0.66, 0.86, 0.66) |
| Prefab | `Village/Landmarks/Farm/Art/HV_Farm_Parcel` | center=(-16.40, 0.10, 24.20); size=(0.50, 0.19, 0.47) | center=(-16.40, 0.10, 24.20); size=(0.50, 0.19, 0.47) |
| Prefab | `Village/Landmarks/Farm/Art/HV_Farm_Fence_W1` | center=(-29.80, 0.20, 12.20); size=(0.03, 0.39, 0.95) | center=(-29.80, 0.20, 12.20); size=(0.10, 0.39, 0.95) |
| Prefab | `Village/Landmarks/Farm/Art/HV_Farm_Fence_W2` | center=(-29.80, 0.20, 14.00); size=(0.03, 0.39, 0.95) | center=(-29.80, 0.20, 14.00); size=(0.10, 0.39, 0.95) |
| Prefab | `Village/Landmarks/Farm/Art/HV_Farm_Fence_W3` | center=(-29.80, 0.20, 15.80); size=(0.03, 0.39, 0.95) | center=(-29.80, 0.20, 15.80); size=(0.10, 0.39, 0.95) |
| Prefab | `Village/Landmarks/Farm/Art/HV_Farm_Fence_W4` | center=(-29.80, 0.20, 17.60); size=(0.03, 0.39, 0.95) | center=(-29.80, 0.20, 17.60); size=(0.10, 0.39, 0.95) |
| Prefab | `Village/Landmarks/Farm/Art/HV_Farm_Fence_S1` | center=(-28.60, 0.20, 11.10); size=(0.95, 0.39, 0.03) | center=(-28.60, 0.20, 11.10); size=(0.95, 0.39, 0.10) |
| Prefab | `Village/Landmarks/Farm/Art/HV_Farm_Fence_S2` | center=(-26.80, 0.20, 11.10); size=(0.95, 0.39, 0.03) | center=(-26.80, 0.20, 11.10); size=(0.95, 0.39, 0.10) |
| Prefab | `Village/Landmarks/Farm/Art/HV_Farm_Fence_S3` | center=(-25.00, 0.20, 11.10); size=(0.95, 0.39, 0.03) | center=(-25.00, 0.20, 11.10); size=(0.95, 0.39, 0.10) |
| Prefab | `Village/Landmarks/Farm/Art/HV_Farm_Fence_S4` | center=(-23.20, 0.20, 11.10); size=(0.95, 0.39, 0.03) | center=(-23.20, 0.20, 11.10); size=(0.95, 0.39, 0.10) |
| Prefab | `Village/Landmarks/Farm/Art/HV_Farm_Fence_E1` | center=(-14.20, 0.20, 12.20); size=(0.03, 0.39, 0.95) | center=(-14.20, 0.20, 12.20); size=(0.10, 0.39, 0.95) |
| Prefab | `Village/Landmarks/Farm/Art/HV_Farm_Fence_E2` | center=(-14.20, 0.20, 14.00); size=(0.03, 0.39, 0.95) | center=(-14.20, 0.20, 14.00); size=(0.10, 0.39, 0.95) |
| Prefab | `Village/Landmarks/Farm/Art/HV_Farm_Fence_N1` | center=(-18.20, 0.20, 24.80); size=(0.95, 0.39, 0.03) | center=(-18.20, 0.20, 24.80); size=(0.95, 0.39, 0.10) |
| Prefab | `Village/Landmarks/Farm/Art/HV_Farm_Fence_N2` | center=(-16.40, 0.20, 24.80); size=(0.95, 0.39, 0.03) | center=(-16.40, 0.20, 24.80); size=(0.95, 0.39, 0.10) |
| Prefab | `Village/Landmarks/Smithy/Art/HV_Smithy_Blacksmith` | center=(21.00, 1.88, 15.20); size=(4.86, 3.75, 4.10) | center=(21.00, 1.88, 15.20); size=(4.47, 3.75, 3.78) |
| Prefab | `Village/Landmarks/Smithy/Art/HV_Smithy_Anvil` | center=(18.20, 0.28, 13.10); size=(1.08, 0.56, 0.40) | center=(18.20, 0.28, 13.10); size=(1.08, 0.56, 0.40) |
| Prefab | `Village/Landmarks/Smithy/Art/HV_Smithy_Anvil_Log` | center=(16.90, 0.54, 14.20); size=(1.17, 1.07, 1.11) | center=(16.90, 0.54, 14.20); size=(1.17, 1.07, 1.11) |
| Prefab | `Village/Landmarks/Smithy/Art/HV_Smithy_Workbench` | center=(16.00, 0.45, 15.80); size=(1.02, 0.89, 2.02) | center=(16.00, 0.45, 15.80); size=(1.02, 0.89, 2.02) |
| Prefab | `Village/Landmarks/Smithy/Art/HV_Smithy_Whetstone` | center=(24.60, 0.58, 12.70); size=(1.14, 1.17, 0.90) | center=(24.60, 0.58, 12.70); size=(1.14, 1.17, 0.90) |
| Prefab | `Village/Landmarks/Smithy/Art/HV_Smithy_WeaponStand` | center=(23.70, 0.55, 14.00); size=(0.98, 1.11, 1.39) | center=(23.70, 0.55, 14.00); size=(0.98, 1.11, 1.39) |
| Prefab | `Village/Landmarks/Smithy/Art/HV_Smithy_Metal_Bucket` | center=(15.70, 0.26, 11.20); size=(0.68, 0.51, 0.63) | center=(15.70, 0.26, 11.20); size=(0.68, 0.51, 0.63) |
| Prefab | `Village/Landmarks/Smithy/Art/HV_Smithy_Pickaxe` | center=(23.80, 0.78, 12.50); size=(1.07, 1.56, 0.44) | center=(23.80, 0.78, 12.50); size=(1.07, 1.56, 0.44) |
| Prefab | `Village/Landmarks/Smithy/Art/HV_Smithy_Axe` | center=(23.10, 0.54, 12.60); size=(0.38, 1.08, 0.18) | center=(23.10, 0.54, 12.60); size=(0.40, 1.08, 0.22) |
| Prefab | `Village/Landmarks/Tavern/Art/HV_Tavern_Inn` | center=(-21.00, 2.27, -15.00); size=(5.24, 4.54, 5.23) | center=(-21.00, 2.27, -15.00); size=(4.82, 4.54, 4.81) |
| Prefab | `Village/Landmarks/Tavern/Art/HV_Tavern_Table_01` | center=(-16.00, 0.41, -14.80); size=(2.97, 0.81, 1.48) | center=(-16.00, 0.41, -14.80); size=(2.97, 0.81, 1.48) |
| Prefab | `Village/Landmarks/Tavern/Art/HV_Tavern_Table_02` | center=(-18.70, 0.41, -20.00); size=(1.48, 0.81, 2.97) | center=(-18.70, 0.41, -20.00); size=(1.48, 0.81, 2.97) |
| Prefab | `Village/Landmarks/Tavern/Art/HV_Tavern_Chair_01` | center=(-18.50, 0.56, -15.20); size=(0.55, 1.12, 0.58) | center=(-18.50, 0.56, -15.20); size=(0.55, 1.12, 0.58) |
| Prefab | `Village/Landmarks/Tavern/Art/HV_Tavern_Chair_02` | center=(-13.95, 0.56, -17.60); size=(0.55, 1.12, 0.58) | center=(-13.95, 0.56, -17.60); size=(0.55, 1.12, 0.58) |
| Prefab | `Village/Landmarks/Tavern/Art/HV_Tavern_Stool_01` | center=(-15.80, 0.29, -13.50); size=(0.47, 0.59, 0.47) | center=(-15.80, 0.29, -13.50); size=(0.47, 0.59, 0.47) |
| Prefab | `Village/Landmarks/Tavern/Art/HV_Tavern_Stool_02` | center=(-17.10, 0.29, -13.70); size=(0.65, 0.59, 0.65) | center=(-17.10, 0.29, -13.70); size=(0.65, 0.59, 0.65) |
| Prefab | `Village/Landmarks/Tavern/Art/HV_Tavern_Cauldron` | center=(-23.40, 0.13, -12.80); size=(0.36, 0.25, 0.30) | center=(-23.40, 0.13, -12.80); size=(0.36, 0.25, 0.30) |
| Prefab | `Village/Landmarks/Tavern/Art/HV_Tavern_Banner` | center=(-23.60, 1.20, -13.00); size=(0.19, 2.39, 1.61) | center=(-23.60, 1.20, -13.00); size=(0.19, 2.39, 1.61) |
| Prefab | `Village/Landmarks/Tavern/Art/HV_Tavern_Lantern` | center=(-23.50, 0.67, -14.20); size=(1.30, 1.34, 0.36) | center=(-23.50, 0.67, -14.20); size=(1.30, 1.34, 0.36) |
| Prefab | `Village/Landmarks/Tavern/Art/HV_Tavern_Mug_01` | center=(-15.90, 0.16, -15.10); size=(0.33, 0.31, 0.25) | not measured |
| Prefab | `Village/Landmarks/Tavern/Art/HV_Tavern_Mug_02` | center=(-16.50, 0.16, -14.50); size=(0.41, 0.31, 0.39) | not measured |
| Prefab | `Village/Landmarks/Tavern/Art/HV_Tavern_Bottle` | center=(-16.80, 0.33, -15.50); size=(0.20, 0.66, 0.20) | not measured |
| Prefab | `Village/Landmarks/Tavern/Art/HV_Tavern_Pot` | center=(-19.20, 0.11, -13.10); size=(0.54, 0.22, 0.49) | center=(-19.20, 0.11, -13.10); size=(0.54, 0.22, 0.49) |
| Prefab | `Village/Landmarks/Residences/Art/HV_Residence_A` | center=(22.00, 2.12, -16.00); size=(3.32, 4.24, 2.68) | center=(22.00, 2.12, -16.00); size=(3.06, 4.24, 2.47) |
| Prefab | `Village/Landmarks/Residences/Art/HV_Residence_B` | center=(22.00, 1.87, -21.00); size=(3.93, 3.74, 2.55) | center=(22.00, 1.87, -21.00); size=(3.62, 3.74, 2.35) |
| Prefab | `Village/Landmarks/Residences/Art/HV_Residence_C` | center=(22.00, 1.31, -26.00); size=(2.65, 2.61, 2.42) | center=(22.00, 1.31, -26.00); size=(2.44, 2.61, 2.23) |
| Prefab | `Village/Landmarks/Residences/Art/HV_Residence_Barrel_A` | center=(20.00, 0.43, -18.20); size=(0.66, 0.86, 0.66) | center=(20.00, 0.43, -18.20); size=(0.66, 0.86, 0.66) |
| Prefab | `Village/Landmarks/Residences/Art/HV_Residence_Barrel_B` | center=(19.70, 0.43, -19.00); size=(0.88, 0.86, 0.88) | center=(19.70, 0.43, -19.00); size=(0.88, 0.86, 0.88) |
| Prefab | `Village/Landmarks/Residences/Art/HV_Residence_Bags` | center=(19.40, 0.05, -22.80); size=(0.33, 0.11, 0.31) | not measured |
| Prefab | `Village/Landmarks/Residences/Art/HV_Residence_Bench` | center=(20.00, 0.16, -28.50); size=(0.24, 0.32, 0.66) | center=(20.00, 0.16, -28.50); size=(0.24, 0.32, 0.66) |
| Prefab | `Village/Landmarks/Residences/Art/HV_Residence_Crate` | center=(19.80, 0.08, -13.00); size=(0.19, 0.16, 0.19) | center=(19.80, 0.08, -13.00); size=(0.19, 0.16, 0.19) |
| Prefab | `Village/Environment/Woodland/Art/HV_Tree_01` | center=(-35.00, 4.07, 34.00); size=(5.93, 8.14, 6.14) | center=(-35.00, 2.24, 34.00); size=(0.67, 4.48, 0.67) |
| Prefab | `Village/Environment/Woodland/Art/HV_Tree_02` | center=(-30.00, 3.54, 31.00); size=(7.34, 7.08, 7.42) | center=(-30.00, 1.95, 31.00); size=(0.71, 3.89, 0.71) |
| Prefab | `Village/Environment/Woodland/Art/HV_Tree_03` | center=(-25.00, 4.59, 35.00); size=(6.98, 9.17, 6.87) | center=(-25.00, 2.52, 35.00); size=(0.70, 5.04, 0.70) |
| Prefab | `Village/Environment/Woodland/Art/HV_Tree_04` | center=(-19.00, 4.15, 31.00); size=(3.85, 8.29, 3.70) | center=(-19.00, 2.28, 31.00); size=(0.49, 4.56, 0.49) |
| Prefab | `Village/Environment/Woodland/Art/HV_Tree_05` | center=(-12.00, 3.95, 35.00); size=(7.19, 7.90, 7.08) | center=(-12.00, 2.17, 35.00); size=(0.69, 4.35, 0.69) |
| Prefab | `Village/Environment/Woodland/Art/HV_Tree_06` | center=(-7.00, 3.05, 30.00); size=(4.61, 6.10, 4.44) | center=(-7.00, 1.68, 30.00); size=(0.50, 3.36, 0.50) |
| Prefab | `Village/Environment/Woodland/Art/HV_Tree_07` | center=(-5.20, 4.36, 36.50); size=(6.17, 8.72, 6.29) | center=(-5.20, 2.40, 36.50); size=(0.61, 4.80, 0.61) |
| Prefab | `Village/Environment/Woodland/Art/HV_Tree_08` | center=(5.00, 3.67, 31.00); size=(5.93, 7.34, 5.92) | center=(5.00, 2.02, 31.00); size=(0.56, 4.04, 0.56) |
| Prefab | `Village/Environment/Woodland/Art/HV_Tree_09` | center=(9.00, 4.57, 35.00); size=(8.35, 9.15, 8.76) | center=(9.00, 2.52, 35.00); size=(0.92, 5.03, 0.92) |
| Prefab | `Village/Environment/Woodland/Art/HV_Tree_10` | center=(15.00, 5.47, 30.00); size=(6.64, 10.93, 6.57) | center=(15.00, 3.01, 30.00); size=(0.64, 6.01, 0.64) |
| Prefab | `Village/Environment/Woodland/Art/HV_Tree_11` | center=(21.00, 3.00, 35.00); size=(5.12, 6.00, 5.28) | center=(21.00, 1.65, 35.00); size=(0.53, 3.30, 0.53) |
| Prefab | `Village/Environment/Woodland/Art/HV_Tree_12` | center=(27.00, 3.71, 31.00); size=(5.00, 7.41, 5.24) | center=(27.00, 2.04, 31.00); size=(0.61, 4.08, 0.61) |
| Prefab | `Village/Environment/Woodland/Art/HV_Tree_13` | center=(34.00, 4.51, 34.00); size=(5.32, 9.02, 5.68) | center=(34.00, 2.48, 34.00); size=(0.63, 4.96, 0.63) |
| Prefab | `Village/Environment/Woodland/Art/HV_Tree_14` | center=(35.00, 3.52, 26.00); size=(5.68, 7.03, 5.67) | center=(35.00, 1.93, 26.00); size=(0.53, 3.87, 0.53) |
| Prefab | `Village/Environment/Woodland/Art/HV_Tree_15` | center=(30.00, 3.91, 20.00); size=(5.74, 7.82, 6.26) | center=(30.00, 2.15, 20.00); size=(0.79, 4.30, 0.79) |
| Prefab | `Village/Environment/Woodland/Art/HV_Tree_16` | center=(35.00, 5.56, 13.00); size=(6.60, 11.12, 6.50) | center=(35.00, 3.06, 13.00); size=(0.65, 6.12, 0.65) |
| Prefab | `Village/Environment/Woodland/Art/HV_Tree_17` | center=(31.00, 3.15, 7.00); size=(5.67, 6.29, 5.56) | center=(31.00, 1.73, 7.00); size=(0.55, 3.46, 0.55) |
| Prefab | `Village/Environment/Woodland/Art/HV_Tree_18` | center=(35.00, 4.14, 4.80); size=(6.68, 8.28, 6.51) | center=(35.00, 2.28, 4.80); size=(0.68, 4.56, 0.68) |
| Prefab | `Village/Environment/Woodland/Art/HV_Tree_19` | center=(31.00, 4.58, -8.00); size=(6.51, 9.17, 6.63) | center=(31.00, 2.52, -8.00); size=(0.64, 5.04, 0.64) |
| Prefab | `Village/Environment/Woodland/Art/HV_Tree_20` | center=(35.00, 3.44, -16.00); size=(5.24, 6.88, 5.15) | center=(35.00, 1.89, -16.00); size=(0.52, 3.78, 0.52) |
| Prefab | `Village/Environment/Woodland/Art/HV_Tree_21` | center=(31.00, 3.76, -23.00); size=(7.41, 7.52, 7.13) | center=(31.00, 2.07, -23.00); size=(0.76, 4.14, 0.76) |
| Prefab | `Village/Environment/Woodland/Art/HV_Tree_22` | center=(35.00, 5.66, -31.00); size=(6.98, 11.31, 6.94) | center=(35.00, 3.11, -31.00); size=(0.66, 6.22, 0.66) |
| Prefab | `Village/Environment/Woodland/Art/HV_Tree_23` | center=(28.00, 3.07, -36.00); size=(4.59, 6.15, 4.86) | center=(28.00, 1.69, -36.00); size=(0.54, 3.38, 0.54) |
| Prefab | `Village/Environment/Woodland/Art/HV_Tree_24` | center=(21.00, 4.21, -32.00); size=(5.69, 8.43, 5.95) | center=(21.00, 2.32, -32.00); size=(0.69, 4.63, 0.69) |
| Prefab | `Village/Environment/Woodland/Art/HV_Tree_25` | center=(14.00, 3.62, -36.00); size=(5.20, 7.24, 5.26) | center=(14.00, 1.99, -36.00); size=(0.51, 3.98, 0.51) |
| Prefab | `Village/Environment/Woodland/Art/HV_Tree_26` | center=(7.00, 4.13, -32.00); size=(6.26, 8.25, 6.36) | center=(7.00, 2.27, -32.00); size=(0.63, 4.54, 0.63) |
| Prefab | `Village/Environment/Woodland/Art/HV_Tree_27` | center=(5.20, 3.02, -37.50); size=(6.32, 6.05, 6.22) | center=(5.20, 1.66, -37.50); size=(0.61, 3.33, 0.61) |
| Prefab | `Village/Environment/Woodland/Art/HV_Tree_28` | center=(-6.00, 5.75, -32.00); size=(7.16, 11.50, 7.15) | center=(-6.00, 3.16, -32.00); size=(0.67, 6.32, 0.67) |
| Prefab | `Village/Environment/Woodland/Art/HV_Tree_29` | center=(-13.00, 3.44, -36.00); size=(5.38, 6.88, 5.64) | center=(-13.00, 1.89, -36.00); size=(0.60, 3.78, 0.60) |
| Prefab | `Village/Environment/Woodland/Art/HV_Tree_30` | center=(-20.00, 4.00, -31.00); size=(5.95, 7.99, 6.15) | center=(-20.00, 2.20, -31.00); size=(0.65, 4.40, 0.65) |
| Prefab | `Village/Environment/Woodland/Art/HV_Tree_31` | center=(-26.00, 3.18, -36.00); size=(4.53, 6.36, 4.61) | center=(-26.00, 1.75, -36.00); size=(0.45, 3.50, 0.45) |
| Prefab | `Village/Environment/Woodland/Art/HV_Tree_32` | center=(-33.00, 4.51, -31.00); size=(7.29, 9.02, 7.29) | center=(-33.00, 2.48, -31.00); size=(0.68, 4.96, 0.68) |
| Prefab | `Village/Environment/Woodland/Art/HV_Tree_33` | center=(-35.00, 3.69, -23.00); size=(6.22, 7.38, 6.62) | center=(-35.00, 2.03, -23.00); size=(0.74, 4.06, 0.74) |
| Prefab | `Village/Environment/Woodland/Art/HV_Tree_34` | center=(-30.00, 5.84, -16.00); size=(6.29, 11.69, 6.44) | center=(-30.00, 3.21, -16.00); size=(0.68, 6.43, 0.68) |
| Prefab | `Village/Environment/Woodland/Art/HV_Tree_35` | center=(-35.00, 3.22, -8.00); size=(5.83, 6.44, 5.89) | center=(-35.00, 1.77, -8.00); size=(0.57, 3.54, 0.57) |
| Prefab | `Village/Environment/Woodland/Art/HV_Tree_36` | center=(-31.00, 3.85, 4.80); size=(6.54, 7.70, 6.45) | center=(-31.00, 2.12, 4.80); size=(0.63, 4.24, 0.63) |
| Prefab | `Village/Environment/Woodland/Art/HV_Tree_37` | center=(-35.00, 4.21, 7.00); size=(4.83, 8.43, 4.42) | center=(-35.00, 2.32, 7.00); size=(0.59, 4.63, 0.59) |
| Prefab | `Village/Environment/Woodland/Art/HV_Tree_38` | center=(-32.00, 3.13, 15.00); size=(5.00, 6.27, 4.95) | center=(-32.00, 1.72, 15.00); size=(0.48, 3.45, 0.48) |
| Prefab | `Village/Environment/Woodland/Art/HV_Tree_39` | center=(-35.00, 4.43, 20.00); size=(8.72, 8.85, 8.38) | center=(-35.00, 2.43, 20.00); size=(0.89, 4.87, 0.89) |
| Prefab | `Village/Environment/Woodland/Art/HV_Tree_40` | center=(-35.00, 4.24, 27.00); size=(4.89, 8.48, 4.97) | center=(-35.00, 2.33, 27.00); size=(0.50, 4.67, 0.50) |
| Prefab | `Village/Environment/Woodland/Art/HV_Tree_41` | center=(-11.00, 3.95, 27.00); size=(6.69, 7.90, 6.43) | center=(-11.00, 2.17, 27.00); size=(0.69, 4.35, 0.69) |
| Prefab | `Village/Environment/Woodland/Art/HV_Tree_42` | center=(12.00, 3.21, 27.00); size=(4.66, 6.42, 4.75) | center=(12.00, 1.77, 27.00); size=(0.49, 3.53, 0.49) |
| Prefab | `Village/Environment/Woodland/Art/HV_Tree_43` | center=(27.00, 4.29, 27.00); size=(5.70, 8.57, 5.42) | center=(27.00, 2.36, 27.00); size=(0.60, 4.72, 0.60) |
| Prefab | `Village/Environment/Woodland/Art/HV_Tree_44` | center=(27.00, 3.78, -28.00); size=(6.54, 7.56, 6.52) | center=(27.00, 2.08, -28.00); size=(0.62, 4.16, 0.62) |
| Prefab | `Village/Environment/Woodland/Art/HV_Tree_45` | center=(-27.00, 3.25, -25.00); size=(6.42, 6.49, 6.61) | center=(-27.00, 1.79, -25.00); size=(0.66, 3.57, 0.66) |
| Prefab | `Village/Environment/Woodland/Art/HV_Tree_46` | center=(-11.00, 5.56, -26.00); size=(5.33, 11.12, 5.13) | center=(-11.00, 3.06, -26.00); size=(0.65, 6.12, 0.65) |
| Prefab | `Village/Environment/Woodland/Art/HV_Tree_47` | center=(10.00, 3.44, -27.00); size=(4.93, 6.88, 4.58) | center=(10.00, 1.89, -27.00); size=(0.60, 3.78, 0.60) |
| Prefab | `Village/Environment/Woodland/Art/HV_Tree_48` | center=(18.50, 4.13, -30.50); size=(6.67, 8.25, 6.66) | center=(18.50, 2.27, -30.50); size=(0.63, 4.54, 0.63) |
| Prefab | `Village/Environment/Woodland/Art/HV_BoundaryTree_01` | center=(-37.20, 4.18, 38.70); size=(6.62, 8.35, 6.78) | center=(-37.20, 2.30, 38.70); size=(0.68, 4.59, 0.68) |
| Prefab | `Village/Environment/Woodland/Art/HV_BoundaryTree_02` | center=(-33.60, 3.39, 36.90); size=(7.12, 6.79, 7.05) | center=(-33.60, 1.87, 36.90); size=(0.69, 3.73, 0.69) |
| Prefab | `Village/Environment/Woodland/Art/HV_BoundaryTree_03` | center=(-29.40, 5.75, 38.80); size=(7.04, 11.50, 6.98) | center=(-29.40, 3.16, 38.80); size=(0.67, 6.32, 0.67) |
| Prefab | `Village/Environment/Woodland/Art/HV_BoundaryTree_04` | center=(-24.80, 3.22, 37.50); size=(4.93, 6.44, 5.19) | center=(-24.80, 1.77, 37.50); size=(0.57, 3.54, 0.57) |
| Prefab | `Village/Environment/Woodland/Art/HV_BoundaryTree_05` | center=(-20.20, 4.13, 39.10); size=(6.18, 8.25, 6.28) | center=(-20.20, 2.27, 39.10); size=(0.63, 4.54, 0.63) |
| Prefab | `Village/Environment/Woodland/Art/HV_BoundaryTree_06` | center=(-15.70, 4.36, 37.10); size=(6.26, 8.72, 6.34) | center=(-15.70, 2.40, 37.10); size=(0.61, 4.80, 0.61) |
| Prefab | `Village/Environment/Woodland/Art/HV_BoundaryTree_07` | center=(-11.00, 3.52, 38.70); size=(5.71, 7.05, 5.82) | center=(-11.00, 1.94, 38.70); size=(0.58, 3.88, 0.58) |
| Prefab | `Village/Environment/Woodland/Art/HV_BoundaryTree_08` | center=(-6.60, 4.13, 37.30); size=(7.57, 8.26, 7.14) | center=(-6.60, 2.27, 37.30); size=(0.83, 4.54, 0.83) |
| Prefab | `Village/Environment/Woodland/Art/HV_BoundaryTree_09` | center=(4.80, 3.96, 38.90); size=(3.68, 7.92, 3.54) | center=(4.80, 2.18, 38.90); size=(0.46, 4.35, 0.46) |
| Prefab | `Village/Environment/Woodland/Art/HV_BoundaryTree_10` | center=(8.90, 4.50, 37.80); size=(8.14, 9.00, 8.23) | center=(8.90, 2.47, 37.80); size=(0.79, 4.95, 0.79) |
| Prefab | `Village/Environment/Woodland/Art/HV_BoundaryTree_11` | center=(13.60, 3.63, 39.20); size=(5.82, 7.26, 5.78) | center=(13.60, 2.00, 39.20); size=(0.55, 3.99, 0.55) |
| Prefab | `Village/Environment/Woodland/Art/HV_BoundaryTree_12` | center=(18.30, 3.92, 37.40); size=(5.67, 7.84, 5.71) | center=(18.30, 2.15, 37.40); size=(0.55, 4.31, 0.55) |
| Prefab | `Village/Environment/Woodland/Art/HV_BoundaryTree_13` | center=(23.10, 4.32, 38.60); size=(6.40, 8.65, 6.15) | center=(23.10, 2.38, 38.60); size=(0.71, 4.75, 0.71) |
| Prefab | `Village/Environment/Woodland/Art/HV_BoundaryTree_14` | center=(27.60, 3.17, 37.00); size=(6.67, 6.34, 6.63) | center=(27.60, 1.74, 37.00); size=(0.64, 3.49, 0.64) |
| Prefab | `Village/Environment/Woodland/Art/HV_BoundaryTree_15` | center=(32.20, 5.23, 39.10); size=(5.69, 10.46, 5.82) | center=(32.20, 2.88, 39.10); size=(0.61, 5.75, 0.61) |
| Prefab | `Village/Environment/Woodland/Art/HV_BoundaryTree_16` | center=(36.40, 4.43, 37.70); size=(6.53, 8.85, 6.92) | center=(36.40, 2.43, 37.70); size=(0.78, 4.87, 0.78) |
| Prefab | `Village/Environment/Woodland/Art/HV_BoundaryTree_17` | center=(38.40, 3.48, 36.10); size=(5.31, 6.96, 5.39) | center=(38.40, 1.91, 36.10); size=(0.53, 3.83, 0.53) |
| Prefab | `Village/Environment/Woodland/Art/HV_BoundaryTree_18` | center=(-37.00, 3.47, -37.80); size=(4.93, 6.95, 4.79) | center=(-37.00, 1.91, -37.80); size=(0.49, 3.82, 0.49) |
| Prefab | `Village/Environment/Woodland/Art/HV_BoundaryTree_19` | center=(-32.60, 4.59, -39.00); size=(6.74, 9.17, 6.60) | center=(-32.60, 2.52, -39.00); size=(0.70, 5.04, 0.70) |
| Prefab | `Village/Environment/Woodland/Art/HV_BoundaryTree_20` | center=(-28.10, 3.11, -37.10); size=(5.69, 6.22, 5.70) | center=(-28.10, 1.71, -37.10); size=(0.55, 3.42, 0.55) |
| Prefab | `Village/Environment/Woodland/Art/HV_BoundaryTree_21` | center=(-23.50, 5.14, -38.90); size=(5.72, 10.27, 5.59) | center=(-23.50, 2.83, -38.90); size=(0.60, 5.65, 0.60) |
| Prefab | `Village/Environment/Woodland/Art/HV_BoundaryTree_22` | center=(-18.90, 4.46, -36.80); size=(9.00, 8.93, 8.72) | center=(-18.90, 2.45, -36.80); size=(0.90, 4.91, 0.90) |
| Prefab | `Village/Environment/Woodland/Art/HV_BoundaryTree_23` | center=(-14.40, 3.27, -38.50); size=(5.39, 6.54, 5.48) | center=(-14.40, 1.80, -38.50); size=(0.54, 3.60, 0.54) |
| Prefab | `Village/Environment/Woodland/Art/HV_BoundaryTree_24` | center=(-9.80, 4.29, -37.00); size=(5.05, 8.57, 4.65) | center=(-9.80, 2.36, -37.00); size=(0.60, 4.72, 0.60) |
| Prefab | `Village/Environment/Woodland/Art/HV_BoundaryTree_25` | center=(-5.10, 3.17, -39.10); size=(5.13, 6.34, 5.12) | center=(-5.10, 1.74, -39.10); size=(0.48, 3.49, 0.48) |
| Prefab | `Village/Environment/Woodland/Art/HV_BoundaryTree_26` | center=(5.30, 4.54, -37.60); size=(7.85, 9.07, 8.06) | center=(5.30, 2.50, -37.60); size=(0.80, 4.99, 0.80) |
| Prefab | `Village/Environment/Woodland/Art/HV_BoundaryTree_27` | center=(9.70, 4.52, -39.00); size=(4.37, 9.05, 4.52) | center=(9.70, 2.49, -39.00); size=(0.53, 4.98, 0.53) |
| Prefab | `Village/Environment/Woodland/Art/HV_BoundaryTree_28` | center=(14.20, 4.17, -37.20); size=(8.66, 8.34, 8.74) | center=(14.20, 2.29, -37.20); size=(0.84, 4.58, 0.84) |
| Prefab | `Village/Environment/Woodland/Art/HV_BoundaryTree_29` | center=(18.80, 3.23, -38.80); size=(5.59, 6.47, 5.57) | center=(18.80, 1.78, -38.80); size=(0.53, 3.56, 0.53) |
| Prefab | `Village/Environment/Woodland/Art/HV_BoundaryTree_30` | center=(23.40, 4.36, -36.90); size=(4.86, 8.72, 4.42) | center=(23.40, 2.40, -36.90); size=(0.61, 4.80, 0.61) |
| Prefab | `Village/Environment/Woodland/Art/HV_BoundaryTree_31` | center=(27.90, 3.97, -38.60); size=(5.97, 7.95, 5.86) | center=(27.90, 2.19, -38.60); size=(0.60, 4.37, 0.60) |
| Prefab | `Village/Environment/Woodland/Art/HV_BoundaryTree_32` | center=(32.30, 3.00, -37.40); size=(5.44, 6.00, 5.35) | center=(32.30, 1.65, -37.40); size=(0.53, 3.30, 0.53) |
| Prefab | `Village/Environment/Woodland/Art/HV_BoundaryTree_33` | center=(36.60, 5.70, -38.90); size=(6.34, 11.40, 6.20) | center=(36.60, 3.14, -38.90); size=(0.67, 6.27, 0.67) |
| Prefab | `Village/Environment/Woodland/Art/HV_BoundaryTree_34` | center=(38.70, 3.38, -35.90); size=(5.76, 6.76, 5.81) | center=(38.70, 1.86, -35.90); size=(0.55, 3.72, 0.55) |
| Prefab | `Village/Environment/Woodland/Art/HV_BoundaryTree_35` | center=(-38.50, 3.98, -34.10); size=(8.21, 7.97, 8.02) | center=(-38.50, 2.19, -34.10); size=(0.80, 4.38, 0.80) |
| Prefab | `Village/Environment/Woodland/Art/HV_BoundaryTree_36` | center=(-36.90, 3.16, -29.60); size=(5.10, 6.32, 4.97) | center=(-36.90, 1.74, -29.60); size=(0.52, 3.48, 0.52) |
| Prefab | `Village/Environment/Woodland/Art/HV_BoundaryTree_37` | center=(-38.90, 4.40, -25.10); size=(5.98, 8.80, 5.72) | center=(-38.90, 2.42, -25.10); size=(0.62, 4.84, 0.62) |
| Prefab | `Village/Environment/Woodland/Art/HV_BoundaryTree_38` | center=(-37.40, 3.75, -20.70); size=(5.26, 7.49, 5.12) | center=(-37.40, 2.06, -20.70); size=(0.57, 4.12, 0.57) |
| Prefab | `Village/Environment/Woodland/Art/HV_BoundaryTree_39` | center=(-39.10, 4.46, -15.30); size=(8.05, 8.93, 7.89) | center=(-39.10, 2.45, -15.30); size=(0.78, 4.91, 0.78) |
| Prefab | `Village/Environment/Woodland/Art/HV_BoundaryTree_40` | center=(-36.80, 3.96, -10.60); size=(4.61, 7.92, 4.53) | center=(-36.80, 2.18, -10.60); size=(0.46, 4.35, 0.46) |
| Prefab | `Village/Environment/Woodland/Art/HV_BoundaryTree_41` | center=(-38.70, 4.09, -6.10); size=(8.01, 8.19, 7.69) | center=(-38.70, 2.25, -6.10); size=(0.83, 4.50, 0.83) |
| Prefab | `Village/Environment/Woodland/Art/HV_BoundaryTree_42` | center=(-37.20, 3.74, 6.00); size=(6.46, 7.48, 6.48) | center=(-37.20, 2.06, 6.00); size=(0.61, 4.12, 0.61) |
| Prefab | `Village/Environment/Woodland/Art/HV_BoundaryTree_43` | center=(-39.00, 3.36, 10.40); size=(3.96, 6.73, 3.65) | center=(-39.00, 1.85, 10.40); size=(0.47, 3.70, 0.47) |
| Prefab | `Village/Environment/Woodland/Art/HV_BoundaryTree_44` | center=(-36.90, 4.47, 15.10); size=(7.20, 8.94, 7.22) | center=(-36.90, 2.46, 15.10); size=(0.68, 4.92, 0.68) |
| Prefab | `Village/Environment/Woodland/Art/HV_BoundaryTree_45` | center=(-38.60, 3.15, 19.50); size=(5.54, 6.29, 5.66) | center=(-38.60, 1.73, 19.50); size=(0.55, 3.46, 0.55) |
| Prefab | `Village/Environment/Woodland/Art/HV_BoundaryTree_46` | center=(-37.40, 5.66, 24.00); size=(5.54, 11.31, 5.72) | center=(-37.40, 3.11, 24.00); size=(0.66, 6.22, 0.66) |
| Prefab | `Village/Environment/Woodland/Art/HV_BoundaryTree_47` | center=(-39.10, 3.50, 28.80); size=(7.10, 7.01, 6.89) | center=(-39.10, 1.93, 28.80); size=(0.71, 3.85, 0.71) |
| Prefab | `Village/Environment/Woodland/Art/HV_BoundaryTree_48` | center=(-36.70, 4.00, 33.30); size=(5.91, 7.99, 5.69) | center=(-36.70, 2.20, 33.30); size=(0.65, 4.40, 0.65) |
| Prefab | `Village/Environment/Woodland/Art/HV_BoundaryTree_49` | center=(38.80, 3.37, -33.60); size=(6.17, 6.73, 6.16) | center=(38.80, 1.85, -33.60); size=(0.59, 3.70, 0.59) |
| Prefab | `Village/Environment/Woodland/Art/HV_BoundaryTree_50` | center=(36.90, 5.70, -29.20); size=(7.02, 11.40, 6.97) | center=(36.90, 3.14, -29.20); size=(0.67, 6.27, 0.67) |
| Prefab | `Village/Environment/Woodland/Art/HV_BoundaryTree_51` | center=(39.10, 3.13, -24.40); size=(4.69, 6.27, 5.09) | center=(39.10, 1.72, -24.40); size=(0.63, 3.45, 0.63) |
| Prefab | `Village/Environment/Woodland/Art/HV_BoundaryTree_52` | center=(37.40, 4.36, -19.90); size=(6.24, 8.71, 6.09) | center=(37.40, 2.40, -19.90); size=(0.66, 4.79, 0.66) |
| Prefab | `Village/Environment/Woodland/Art/HV_BoundaryTree_53` | center=(38.60, 3.59, -15.40); size=(4.94, 7.17, 5.09) | center=(38.60, 1.97, -15.40); size=(0.50, 3.94, 0.50) |
| Prefab | `Village/Environment/Woodland/Art/HV_BoundaryTree_54` | center=(36.80, 4.50, -10.50); size=(7.27, 9.01, 7.08) | center=(36.80, 2.48, -10.50); size=(0.74, 4.95, 0.74) |
| Prefab | `Village/Environment/Woodland/Art/HV_BoundaryTree_55` | center=(39.00, 3.04, -5.90); size=(5.52, 6.07, 5.44) | center=(39.00, 1.67, -5.90); size=(0.53, 3.34, 0.53) |
| Prefab | `Village/Environment/Woodland/Art/HV_BoundaryTree_56` | center=(37.30, 5.04, 5.80); size=(6.22, 10.08, 6.25) | center=(37.30, 2.77, 5.80); size=(0.59, 5.55, 0.59) |
| Prefab | `Village/Environment/Woodland/Art/HV_BoundaryTree_57` | center=(38.90, 4.35, 10.70); size=(8.61, 8.70, 8.86) | center=(38.90, 2.39, 10.70); size=(0.88, 4.79, 0.88) |
| Prefab | `Village/Environment/Woodland/Art/HV_BoundaryTree_58` | center=(36.90, 3.20, 15.40); size=(5.45, 6.39, 5.50) | center=(36.90, 1.76, 15.40); size=(0.52, 3.52, 0.52) |
| Prefab | `Village/Environment/Woodland/Art/HV_BoundaryTree_59` | center=(39.10, 4.55, 20.10); size=(6.36, 9.09, 6.15) | center=(39.10, 2.50, 20.10); size=(0.64, 5.00, 0.64) |
| Prefab | `Village/Environment/Woodland/Art/HV_BoundaryTree_60` | center=(37.50, 3.55, 24.90); size=(4.45, 7.11, 4.61) | center=(37.50, 1.95, 24.90); size=(0.54, 3.91, 0.54) |
| Prefab | `Village/Environment/Woodland/Art/HV_BoundaryTree_61` | center=(38.70, 3.99, 29.70); size=(6.03, 7.98, 5.65) | center=(38.70, 2.19, 29.70); size=(0.70, 4.39, 0.70) |
| Prefab | `Village/Environment/Woodland/Art/HV_BoundaryTree_62` | center=(36.60, 4.05, 34.00); size=(4.99, 8.11, 5.02) | center=(36.60, 2.23, 34.00); size=(0.47, 4.46, 0.47) |
| Prefab | `Village/Environment/Woodland/Art/HV_BoundaryGrass_01` | center=(-26.00, 0.84, 36.00); size=(1.20, 1.69, 1.20) | not measured |
| Prefab | `Village/Environment/Woodland/Art/HV_BoundaryGrass_02` | center=(-13.00, 0.84, 35.80); size=(1.13, 1.69, 1.17) | not measured |
| Prefab | `Village/Environment/Woodland/Art/HV_BoundaryGrass_03` | center=(9.50, 0.84, 36.20); size=(1.13, 1.69, 1.08) | not measured |
| Prefab | `Village/Environment/Woodland/Art/HV_BoundaryGrass_04` | center=(26.00, 0.84, 36.00); size=(1.12, 1.69, 1.07) | not measured |
| Prefab | `Village/Environment/Woodland/Art/HV_BoundaryGrass_05` | center=(36.10, 0.84, 27.00); size=(1.00, 1.69, 1.06) | not measured |
| Prefab | `Village/Environment/Woodland/Art/HV_BoundaryGrass_06` | center=(37.20, 0.84, -13.30); size=(1.17, 1.69, 1.19) | not measured |
| Prefab | `Village/Environment/Woodland/Art/HV_BoundaryGrass_07` | center=(35.90, 0.84, -27.60); size=(0.93, 1.69, 0.85) | not measured |
| Prefab | `Village/Environment/Woodland/Art/HV_BoundaryGrass_08` | center=(13.00, 0.84, -36.10); size=(1.15, 1.69, 1.18) | not measured |
| Prefab | `Village/Environment/Woodland/Art/HV_BoundaryGrass_09` | center=(-10.50, 0.84, -35.90); size=(1.00, 1.69, 1.06) | not measured |
| Prefab | `Village/Environment/Woodland/Art/HV_BoundaryGrass_10` | center=(-28.00, 0.84, -36.30); size=(1.20, 1.69, 1.19) | not measured |
| Prefab | `Village/Environment/Woodland/Art/HV_BoundaryGrass_11` | center=(-36.20, 0.84, -13.00); size=(1.08, 1.69, 1.02) | not measured |
| Prefab | `Village/Environment/Woodland/Art/HV_BoundaryGrass_12` | center=(-37.00, 0.84, 22.50); size=(1.18, 1.69, 1.15) | not measured |
| Prefab | `Village/Environment/Woodland/Art/HV_Fern_Boundary_01` | center=(-20.00, 0.67, 36.40); size=(5.56, 1.33, 5.38) | not measured |
| Prefab | `Village/Environment/Woodland/Art/HV_Fern_Boundary_02` | center=(-7.00, 0.67, 35.60); size=(5.94, 1.33, 6.02) | not measured |
| Prefab | `Village/Environment/Woodland/Art/HV_Fern_Boundary_03` | center=(17.00, 0.67, 35.90); size=(6.11, 1.33, 6.14) | not measured |
| Prefab | `Village/Environment/Woodland/Art/HV_Fern_Boundary_04` | center=(33.00, 0.67, 36.10); size=(4.65, 1.33, 4.89) | not measured |
| Prefab | `Village/Environment/Woodland/Art/HV_Fern_Boundary_05` | center=(36.80, 0.67, 18.00); size=(4.96, 1.33, 4.72) | not measured |
| Prefab | `Village/Environment/Woodland/Art/HV_Fern_Boundary_06` | center=(36.50, 0.67, -20.00); size=(6.04, 1.33, 5.96) | not measured |
| Prefab | `Village/Environment/Woodland/Art/HV_Fern_Boundary_07` | center=(20.00, 0.67, -36.40); size=(4.78, 1.33, 5.02) | not measured |
| Prefab | `Village/Environment/Woodland/Art/HV_Fern_Boundary_08` | center=(6.00, 0.67, -35.80); size=(6.12, 1.33, 6.08) | not measured |
| Prefab | `Village/Environment/Woodland/Art/HV_Fern_Boundary_09` | center=(-22.00, 0.67, -36.00); size=(5.85, 1.33, 5.95) | not measured |
| Prefab | `Village/Environment/Woodland/Art/HV_Fern_Boundary_10` | center=(-35.80, 0.67, -25.00); size=(5.70, 1.33, 5.83) | not measured |
| Prefab | `Village/Environment/Woodland/Art/HV_Fern_Boundary_11` | center=(-36.90, 0.67, 8.00); size=(5.90, 1.33, 5.78) | not measured |
| Prefab | `Village/Environment/Woodland/Art/HV_Fern_Boundary_12` | center=(-36.40, 0.67, 30.00); size=(5.87, 1.33, 5.74) | not measured |
| Prefab | `Village/Environment/Woodland/Art/HV_BoundaryFlower_01` | center=(-31.00, 0.68, 35.40); size=(1.29, 1.36, 1.33) | not measured |
| Prefab | `Village/Environment/Woodland/Art/HV_BoundaryFlower_02` | center=(-4.00, 0.82, 35.70); size=(1.19, 1.64, 1.38) | not measured |
| Prefab | `Village/Environment/Woodland/Art/HV_BoundaryFlower_03` | center=(24.00, 0.68, 35.50); size=(1.43, 1.36, 1.44) | not measured |
| Prefab | `Village/Environment/Woodland/Art/HV_BoundaryFlower_04` | center=(36.40, 0.82, 5.00); size=(1.48, 1.64, 1.46) | not measured |
| Prefab | `Village/Environment/Woodland/Art/HV_BoundaryFlower_05` | center=(36.00, 0.68, -30.00); size=(1.31, 1.36, 1.27) | not measured |
| Prefab | `Village/Environment/Woodland/Art/HV_BoundaryFlower_06` | center=(9.00, 0.82, -35.60); size=(1.34, 1.64, 1.13) | not measured |
| Prefab | `Village/Environment/Woodland/Art/HV_BoundaryFlower_07` | center=(-17.00, 0.68, -35.40); size=(1.32, 1.36, 1.36) | not measured |
| Prefab | `Village/Environment/Woodland/Art/HV_BoundaryFlower_08` | center=(-36.00, 0.82, 15.00); size=(1.14, 1.64, 1.35) | not measured |
| Prefab | `Village/Environment/Woodland/Art/HV_Bush_01` | center=(-33.00, 0.75, 29.00); size=(1.82, 1.50, 1.87) | center=(-33.00, 0.75, 29.00); size=(1.82, 1.50, 1.87) |
| Prefab | `Village/Environment/Woodland/Art/HV_Bush_02` | center=(-27.00, 0.67, 28.50); size=(2.24, 1.34, 2.22) | center=(-27.00, 0.67, 28.50); size=(2.24, 1.34, 2.22) |
| Prefab | `Village/Environment/Woodland/Art/HV_Bush_03` | center=(-14.00, 0.83, 28.00); size=(2.83, 1.66, 2.84) | center=(-14.00, 0.83, 28.00); size=(2.83, 1.66, 2.84) |
| Prefab | `Village/Environment/Woodland/Art/HV_Bush_04` | center=(7.50, 0.75, 28.00); size=(2.50, 1.50, 2.48) | center=(7.50, 0.75, 28.00); size=(2.50, 1.50, 2.48) |
| Prefab | `Village/Environment/Woodland/Art/HV_Bush_05` | center=(24.00, 0.67, 28.50); size=(2.13, 1.34, 2.16) | center=(24.00, 0.67, 28.50); size=(2.13, 1.34, 2.16) |
| Prefab | `Village/Environment/Woodland/Art/HV_Bush_06` | center=(32.00, 0.79, 18.00); size=(2.46, 1.58, 2.43) | center=(32.00, 0.79, 18.00); size=(2.46, 1.58, 2.43) |
| Prefab | `Village/Environment/Woodland/Art/HV_Bush_07` | center=(32.00, 0.71, 3.00); size=(2.47, 1.42, 2.47) | center=(32.00, 0.71, 3.00); size=(2.47, 1.42, 2.47) |
| Prefab | `Village/Environment/Woodland/Art/HV_Bush_08` | center=(32.00, 0.63, -20.00); size=(2.11, 1.27, 2.13) | center=(32.00, 0.63, -20.00); size=(2.11, 1.27, 2.13) |
| Prefab | `Village/Environment/Woodland/Art/HV_Bush_09` | center=(24.00, 0.79, -32.00); size=(2.28, 1.58, 2.32) | center=(24.00, 0.79, -32.00); size=(2.28, 1.58, 2.32) |
| Prefab | `Village/Environment/Woodland/Art/HV_Bush_10` | center=(5.00, 0.71, -29.00); size=(1.94, 1.42, 1.90) | center=(5.00, 0.71, -29.00); size=(1.94, 1.42, 1.90) |
| Prefab | `Village/Environment/Woodland/Art/HV_Bush_11` | center=(-16.00, 0.67, -29.00); size=(2.33, 1.34, 2.33) | center=(-16.00, 0.67, -29.00); size=(2.33, 1.34, 2.33) |
| Prefab | `Village/Environment/Woodland/Art/HV_Bush_12` | center=(-32.00, 0.75, -11.00); size=(2.31, 1.50, 2.34) | center=(-32.00, 0.75, -11.00); size=(2.31, 1.50, 2.34) |
| Prefab | `Village/Environment/Woodland/Art/HV_Bush_13` | center=(-33.00, 0.79, 2.00); size=(2.54, 1.58, 2.51) | center=(-33.00, 0.79, 2.00); size=(2.54, 1.58, 2.51) |
| Prefab | `Village/Environment/Woodland/Art/HV_Bush_14` | center=(24.00, 0.71, 9.00); size=(2.35, 1.42, 2.37) | center=(24.00, 0.71, 9.00); size=(2.35, 1.42, 2.37) |
| Prefab | `Village/Environment/Woodland/Art/HV_Rock_01` | center=(-24.50, 1.13, 30.50); size=(3.99, 2.26, 3.84) | center=(-24.50, 1.13, 30.50); size=(3.99, 2.26, 3.84) |
| Prefab | `Village/Environment/Woodland/Art/HV_Rock_02` | center=(16.50, 1.04, 27.50); size=(4.32, 2.09, 4.18) | center=(16.50, 1.04, 27.50); size=(4.32, 2.09, 4.18) |
| Prefab | `Village/Environment/Woodland/Art/HV_Rock_03` | center=(31.00, 1.02, -29.50); size=(3.35, 2.03, 3.50) | center=(31.00, 1.02, -29.50); size=(3.35, 2.03, 3.50) |
| Prefab | `Village/Environment/Woodland/Art/HV_Rock_04` | center=(-28.50, 0.95, -28.00); size=(3.72, 1.90, 3.90) | center=(-28.50, 0.95, -28.00); size=(3.72, 1.90, 3.90) |
| Prefab | `Village/Environment/Woodland/Art/HV_Rock_05` | center=(-32.00, 0.90, 18.50); size=(3.08, 1.81, 2.94) | center=(-32.00, 0.90, 18.50); size=(3.08, 1.81, 2.94) |
| Prefab | `Village/Environment/Woodland/Art/HV_Rock_06` | center=(28.50, 0.85, 17.00); size=(3.54, 1.71, 3.47) | center=(28.50, 0.85, 17.00); size=(3.54, 1.71, 3.47) |
| Prefab | `Village/Environment/Woodland/Art/HV_Grass_01` | center=(-18.00, 0.84, 29.20); size=(0.81, 1.69, 0.89) | not measured |
| Prefab | `Village/Environment/Woodland/Art/HV_Grass_02` | center=(-7.00, 0.84, 28.00); size=(1.17, 1.69, 1.19) | not measured |
| Prefab | `Village/Environment/Woodland/Art/HV_Grass_03` | center=(10.00, 0.84, 29.20); size=(1.08, 1.69, 1.13) | not measured |
| Prefab | `Village/Environment/Woodland/Art/HV_Grass_04` | center=(28.00, 0.84, 27.00); size=(1.07, 1.69, 1.01) | not measured |
| Prefab | `Village/Environment/Woodland/Art/HV_Grass_05` | center=(32.00, 0.84, 8.00); size=(1.20, 1.69, 1.20) | not measured |
| Prefab | `Village/Environment/Woodland/Art/HV_Grass_06` | center=(32.00, 0.84, -25.00); size=(1.20, 1.69, 1.19) | not measured |
| Prefab | `Village/Environment/Woodland/Art/HV_Grass_07` | center=(7.00, 0.84, -29.00); size=(1.00, 1.69, 1.06) | not measured |
| Prefab | `Village/Environment/Woodland/Art/HV_Grass_08` | center=(-9.00, 0.84, -29.00); size=(0.92, 1.69, 0.84) | not measured |
| Prefab | `Village/Environment/Woodland/Art/HV_Grass_09` | center=(-29.00, 0.84, -6.00); size=(1.17, 1.69, 1.14) | not measured |
| Prefab | `Village/Environment/Woodland/Art/HV_Grass_10` | center=(-31.00, 0.84, 11.00); size=(1.20, 1.69, 1.20) | not measured |
| Prefab | `Village/Environment/Woodland/Art/HV_Grass_11` | center=(-18.00, 0.84, 27.00); size=(0.94, 1.69, 1.01) | not measured |
| Prefab | `Village/Environment/Woodland/Art/HV_Grass_12` | center=(25.00, 0.84, -9.00); size=(0.97, 1.69, 1.04) | not measured |
| Prefab | `Village/Environment/Woodland/Art/HV_Flowers_01` | center=(-15.50, 0.68, 28.00); size=(1.15, 1.36, 1.20) | not measured |
| Prefab | `Village/Environment/Woodland/Art/HV_Flowers_02` | center=(13.00, 0.82, 28.50); size=(1.42, 1.64, 1.48) | not measured |
| Prefab | `Village/Environment/Woodland/Art/HV_Flowers_03` | center=(32.00, 0.68, -16.00); size=(1.26, 1.36, 1.30) | not measured |
| Prefab | `Village/Environment/Woodland/Art/HV_Flowers_04` | center=(-32.00, 0.82, -5.00); size=(1.46, 1.64, 1.48) | not measured |
| Prefab | `Village/Environment/Woodland/Art/HV_Flowers_05` | center=(3.00, 0.68, -29.50); size=(1.15, 1.36, 1.09) | not measured |
| Prefab | `Village/Environment/Woodland/Art/HV_Flowers_06` | center=(-26.00, 0.82, -27.50); size=(1.22, 1.64, 1.40) | not measured |
| Prefab | `Village/Environment/Woodland/Art/HV_Flowers_07` | center=(30.00, 0.68, 13.00); size=(1.30, 1.36, 1.34) | not measured |
| Prefab | `Village/Environment/Woodland/Art/HV_Flowers_08` | center=(30.00, 0.82, 5.00); size=(1.48, 1.64, 1.41) | not measured |
| Prefab | `Village/Environment/Woodland/Art/HV_Fern_01` | center=(-33.00, 0.67, 23.00); size=(4.48, 1.33, 4.20) | not measured |
| Prefab | `Village/Environment/Woodland/Art/HV_Fern_02` | center=(-13.00, 0.67, 30.00); size=(6.13, 1.33, 6.14) | not measured |
| Prefab | `Village/Environment/Woodland/Art/HV_Fern_03` | center=(18.00, 0.67, 29.00); size=(4.92, 1.33, 5.14) | not measured |
| Prefab | `Village/Environment/Woodland/Art/HV_Fern_04` | center=(33.00, 0.67, 1.00); size=(6.02, 1.33, 5.94) | not measured |
| Prefab | `Village/Environment/Woodland/Art/HV_Fern_05` | center=(-18.00, 0.67, -29.00); size=(5.64, 1.33, 5.48) | not measured |
| Prefab | `Village/Environment/Woodland/Art/HV_Fern_06` | center=(4.00, 0.67, -29.00); size=(5.57, 1.33, 5.73) | not measured |
| Prefab | `Village/Environment/Woodland/Art/HV_Pebble_01` | center=(-10.00, 0.07, -19.00); size=(0.79, 0.13, 0.65) | not measured |
| Prefab | `Village/Environment/Woodland/Art/HV_Pebble_02` | center=(-8.50, 0.07, -21.00); size=(0.71, 0.13, 0.82) | not measured |
| Prefab | `Village/Environment/Woodland/Art/HV_Pebble_03` | center=(9.00, 0.07, -21.00); size=(0.87, 0.13, 0.85) | not measured |
| Prefab | `Village/Environment/Woodland/Art/HV_Pebble_04` | center=(12.00, 0.07, -19.00); size=(0.85, 0.13, 0.77) | not measured |
| Prefab | `Village/Environment/Woodland/Art/HV_Pebble_05` | center=(-7.00, 0.07, 22.00); size=(0.58, 0.13, 0.75) | not measured |
| Prefab | `Village/Environment/Woodland/Art/HV_Pebble_06` | center=(8.00, 0.07, 23.00); size=(0.86, 0.13, 0.85) | not measured |
| Prefab | `Village/Environment/Woodland/Art/HV_Pebble_07` | center=(-30.00, 0.07, -4.00); size=(0.87, 0.13, 0.81) | not measured |
| Prefab | `Village/Environment/Woodland/Art/HV_Pebble_08` | center=(29.00, 0.07, 6.00); size=(0.86, 0.13, 0.85) | not measured |
| Prefab | `Village/Environment/Woodland/Art/HV_Pebble_09` | center=(-3.00, 0.07, 26.00); size=(0.80, 0.13, 0.67) | not measured |
| Prefab | `Village/Environment/Woodland/Art/HV_Pebble_10` | center=(4.00, 0.07, -26.00); size=(0.76, 0.13, 0.85) | not measured |
| Prefab | `Village/Landmarks/Market/Art/HV_Market_Low_Crate_A` | center=(-2.90, 0.12, -7.80); size=(0.82, 0.24, 0.65) | center=(-2.90, 0.12, -7.80); size=(0.82, 0.24, 0.65) |
| Prefab | `Village/Landmarks/Market/Art/HV_Market_Low_Crate_B` | center=(2.90, 0.12, 7.70); size=(0.80, 0.24, 0.59) | center=(2.90, 0.12, 7.70); size=(0.80, 0.24, 0.59) |
| Primitive | `Village/Environment/Roads/Art/HV_Road_Smithy_Apron` | center=(16.10, 0.02, 15.10); size=(3.80, 0.04, 3.40) | not measured |
| Primitive | `Village/Environment/Roads/Art/HV_Road_Tavern_Apron` | center=(-16.70, 0.02, -15.80); size=(4.20, 0.04, 3.20) | not measured |
| Primitive | `Village/Environment/Roads/Art/HV_Road_Residences_Apron` | center=(16.60, 0.02, -17.00); size=(4.80, 0.04, 3.00) | not measured |
| Primitive | `Village/Landmarks/Farm/Art/HV_Farm_Ridge_01A` | center=(-27.20, 0.09, 13.70); size=(0.24, 0.10, 1.90) | not measured |
| Primitive | `Village/Landmarks/Farm/Art/HV_Farm_Ridge_01B` | center=(-26.50, 0.09, 13.70); size=(0.24, 0.10, 1.90) | not measured |
| Primitive | `Village/Landmarks/Farm/Art/HV_Farm_Ridge_01C` | center=(-25.80, 0.09, 13.70); size=(0.24, 0.10, 1.90) | not measured |
| Primitive | `Village/Landmarks/Farm/Art/HV_Farm_Ridge_02A` | center=(-22.20, 0.09, 13.70); size=(0.24, 0.10, 1.90) | not measured |
| Primitive | `Village/Landmarks/Farm/Art/HV_Farm_Ridge_02B` | center=(-21.50, 0.09, 13.70); size=(0.24, 0.10, 1.90) | not measured |
| Primitive | `Village/Landmarks/Farm/Art/HV_Farm_Ridge_02C` | center=(-20.80, 0.09, 13.70); size=(0.24, 0.10, 1.90) | not measured |
| Primitive | `Village/Landmarks/Farm/Art/HV_Farm_Ridge_03A` | center=(-27.20, 0.09, 17.20); size=(0.24, 0.10, 1.90) | not measured |
| Primitive | `Village/Landmarks/Farm/Art/HV_Farm_Ridge_03B` | center=(-26.50, 0.09, 17.20); size=(0.24, 0.10, 1.90) | not measured |
| Primitive | `Village/Landmarks/Farm/Art/HV_Farm_Ridge_03C` | center=(-25.80, 0.09, 17.20); size=(0.24, 0.10, 1.90) | not measured |
| Primitive | `Village/Landmarks/Farm/Art/HV_Farm_Ridge_04A` | center=(-22.20, 0.09, 17.20); size=(0.24, 0.10, 1.90) | not measured |
| Primitive | `Village/Landmarks/Farm/Art/HV_Farm_Ridge_04B` | center=(-21.50, 0.09, 17.20); size=(0.24, 0.10, 1.90) | not measured |
| Primitive | `Village/Landmarks/Farm/Art/HV_Farm_Ridge_04C` | center=(-20.80, 0.09, 17.20); size=(0.24, 0.10, 1.90) | not measured |

## Spatial Anchor Measurements

| Path | Position | Ground Delta | Standing Clearance | Obstacle Clearance | Facing Dot |
| --- | --- | ---: | ---: | ---: | ---: |
| `Village/Landmarks/Farm/Art/HV_Farm_House/Anchors/Entrance` | (-27.000, 0.050, 18.783) | 0.050 | 1.407 | 2.407 | `` | 1.000 |
| `Village/Landmarks/Farm/Art/HV_Farm_Stable/Anchors/Entrance` | (-21.000, 0.050, 27.080) | 0.050 | 1.396 | 2.396 | `` | 1.000 |
| `Village/Landmarks/Market/Art/HV_Market_Bonfire/Anchors/Interaction` | (8.000, 0.050, 1.569) | 0.050 | 1.250 | 2.250 | `` | 1.000 |
| `Village/Landmarks/Market/Art/HV_Market_Stand_NE/Anchors/Interaction` | (6.000, 0.050, 8.845) | 0.050 | 1.250 | 2.250 | `` | 1.000 |
| `Village/Landmarks/Market/Art/HV_Market_Stand_NW/Anchors/Interaction` | (-8.827, 0.050, 6.000) | 0.050 | 1.250 | 2.250 | `` | 1.000 |
| `Village/Landmarks/Market/Art/HV_Market_Stand_SE/Anchors/Interaction` | (8.827, 0.050, -6.000) | 0.050 | 1.250 | 2.250 | `` | 1.000 |
| `Village/Landmarks/Market/Art/HV_Market_Stand_SW/Anchors/Interaction` | (-6.000, 0.050, -8.845) | 0.050 | 1.250 | 2.250 | `` | 1.000 |
| `Village/Landmarks/Market/Art/HV_Market_Well/Anchors/Interaction` | (-11.500, 0.050, 6.448) | 0.050 | 1.250 | 2.250 | `` | 1.000 |
| `Village/Landmarks/Residences/Art/HV_Residence_A/Anchors/Entrance` | (18.088, 0.050, -16.000) | 0.050 | 1.383 | 2.383 | `` | 1.000 |
| `Village/Landmarks/Residences/Art/HV_Residence_B/Anchors/Entrance` | (17.783, 0.050, -21.000) | 0.050 | 1.360 | 2.360 | `` | 1.000 |
| `Village/Landmarks/Residences/Art/HV_Residence_C/Anchors/Entrance` | (18.423, 0.050, -26.000) | 0.050 | 1.356 | 2.356 | `` | 1.000 |
| `Village/Landmarks/Smithy/Art/HV_Smithy_Anvil/Anchors/Work` | (18.200, 0.050, 10.649) | 0.050 | 1.173 | 2.173 | `` | 1.000 |
| `Village/Landmarks/Smithy/Art/HV_Smithy_Blacksmith/Anchors/Entrance` | (21.000, 0.050, 10.898) | 0.050 | 1.375 | 2.375 | `` | 1.000 |
| `Village/Landmarks/Smithy/Art/HV_Smithy_Workbench/Anchors/Work` | (13.238, 0.050, 15.800) | 0.050 | 1.250 | 2.250 | `` | 1.000 |
| `Village/Landmarks/Tavern/Art/HV_Tavern_Inn/Anchors/Entrance` | (-21.000, 0.050, -10.136) | 0.050 | 1.459 | 2.459 | `` | 1.000 |
| `Village/Landmarks/Tavern/Art/HV_Tavern_Table_01/Anchors/Interaction` | (-16.389, 0.050, -17.571) | 0.050 | 1.165 | 2.165 | `` | 1.000 |
| `Village/Landmarks/Tavern/Art/HV_Tavern_Table_02/Anchors/Interaction` | (-21.471, 0.050, -20.389) | 0.050 | 1.250 | 2.250 | `` | 1.000 |
