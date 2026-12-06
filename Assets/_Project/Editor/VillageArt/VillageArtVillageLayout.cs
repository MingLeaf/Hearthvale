using System;
using UnityEngine;

namespace Hearthvale.Editor.VillageArt
{
    public sealed class VillageArtPlacementDefinition
    {
        public VillageArtPlacementDefinition(string zonePath, string objectName, string prefabName, Vector3 position, Vector3 eulerAngles, float scale = 1f)
        {
            ZonePath = zonePath;
            ObjectName = objectName;
            PrefabName = prefabName;
            Position = position;
            EulerAngles = eulerAngles;
            Scale = scale;
        }

        public string ZonePath { get; }
        public string ObjectName { get; }
        public string PrefabName { get; }
        public Vector3 Position { get; }
        public Vector3 EulerAngles { get; }
        public float Scale { get; }
        public string ObjectPath => ZonePath + "/" + VillageArtVillageLayout.ArtRootName + "/" + ObjectName;
    }

    public sealed class VillageArtPrimitiveDefinition
    {
        public VillageArtPrimitiveDefinition(string zonePath, string objectName, Vector3 position, Vector3 size, string materialName)
        {
            ZonePath = zonePath;
            ObjectName = objectName;
            Position = position;
            Size = size;
            MaterialName = materialName;
        }

        public string ZonePath { get; }
        public string ObjectName { get; }
        public Vector3 Position { get; }
        public Vector3 Size { get; }
        public string MaterialName { get; }
        public string ObjectPath => ZonePath + "/" + VillageArtVillageLayout.ArtRootName + "/" + ObjectName;
    }

    public static class VillageArtVillageLayout
    {
        public const string ArtRootName = "Art";
        public const string MarketZone = "Village/Landmarks/Market";
        public const string FarmZone = "Village/Landmarks/Farm";
        public const string SmithyZone = "Village/Landmarks/Smithy";
        public const string TavernZone = "Village/Landmarks/Tavern";
        public const string ResidencesZone = "Village/Landmarks/Residences";
        public const string WoodlandZone = "Village/Environment/Woodland";
        public const string RoadsZone = "Village/Environment/Roads";

        public static readonly string[] ArtZonePaths =
        {
            MarketZone, FarmZone, SmithyZone, TavernZone, ResidencesZone, WoodlandZone, RoadsZone
        };

        public static readonly VillageArtPlacementDefinition[] Placements =
        {
            // Central market: four stalls frame the open crossing. The center and the 4 m roads stay clear.
            new VillageArtPlacementDefinition(MarketZone, "HV_Market_Stand_SW", "MarketStand_1", new Vector3(-6f, 0f, -6f), new Vector3(0f, 0f, 0f)),
            new VillageArtPlacementDefinition(MarketZone, "HV_Market_Stand_SE", "MarketStand_2", new Vector3(6f, 0f, -6f), new Vector3(0f, -90f, 0f)),
            new VillageArtPlacementDefinition(MarketZone, "HV_Market_Stand_NW", "MarketStand_2", new Vector3(-6f, 0f, 6f), new Vector3(0f, 90f, 0f)),
            new VillageArtPlacementDefinition(MarketZone, "HV_Market_Stand_NE", "MarketStand_1", new Vector3(6f, 0f, 6f), new Vector3(0f, 180f, 0f)),
            new VillageArtPlacementDefinition(MarketZone, "HV_Market_Well", "Well", new Vector3(-11.5f, 0f, 9.2f), Vector3.zero),
            new VillageArtPlacementDefinition(MarketZone, "HV_Market_Bonfire", "Bonfire_Lit", new Vector3(8f, 0f, 4f), Vector3.zero),
            new VillageArtPlacementDefinition(MarketZone, "HV_Market_Crate_01", "Crate", new Vector3(-3.8f, 0f, 8.3f), new Vector3(0f, 18f, 0f)),
            new VillageArtPlacementDefinition(MarketZone, "HV_Market_Crate_02", "FarmCrate_Apple", new Vector3(-5.2f, 0f, 8.7f), new Vector3(0f, -12f, 0f)),
            new VillageArtPlacementDefinition(MarketZone, "HV_Market_Crate_03", "FarmCrate_Carrot", new Vector3(8.8f, 0f, 9.0f), new Vector3(0f, 24f, 0f)),
            new VillageArtPlacementDefinition(MarketZone, "HV_Market_Barrel_01", "Barrel", new Vector3(-8.5f, 0f, -4.8f), Vector3.zero, 4.2f),
            new VillageArtPlacementDefinition(MarketZone, "HV_Market_Barrel_02", "Barrel", new Vector3(-8.2f, 0f, -5.6f), new Vector3(0f, 28f, 0f), 4.2f),
            new VillageArtPlacementDefinition(MarketZone, "HV_Market_Bags", "Bags", new Vector3(8.4f, 0f, -7.6f), new Vector3(0f, -22f, 0f)),

            // Farm: two production buildings form the north edge; plots remain the planted field in the south.
            new VillageArtPlacementDefinition(FarmZone, "HV_Farm_House", "House_2", new Vector3(-27f, 0f, 23f), new Vector3(0f, 0f, 0f)),
            new VillageArtPlacementDefinition(FarmZone, "HV_Farm_Stable", "Stable", new Vector3(-21f, 0f, 23f), new Vector3(0f, 180f, 0f)),
            new VillageArtPlacementDefinition(FarmZone, "HV_Farm_Hay_01", "Hay", new Vector3(-17.2f, 0f, 21.4f), new Vector3(0f, 10f, 0f)),
            new VillageArtPlacementDefinition(FarmZone, "HV_Farm_Hay_02", "Hay", new Vector3(-16.7f, 0f, 22.5f), new Vector3(0f, -18f, 0f)),
            new VillageArtPlacementDefinition(FarmZone, "HV_Farm_Cart", "Cart", new Vector3(-18.7f, 0f, 17.9f), new Vector3(0f, 78f, 0f)),
            new VillageArtPlacementDefinition(FarmZone, "HV_Farm_Apple_Crate", "FarmCrate_Apple", new Vector3(-29.2f, 0f, 16.4f), new Vector3(0f, 12f, 0f)),
            new VillageArtPlacementDefinition(FarmZone, "HV_Farm_Carrot_Crate", "FarmCrate_Carrot", new Vector3(-28.0f, 0f, 16.0f), new Vector3(0f, -14f, 0f)),
            new VillageArtPlacementDefinition(FarmZone, "HV_Farm_Empty_Crate", "FarmCrate_Empty", new Vector3(-29.1f, 0f, 15.2f), Vector3.zero),
            new VillageArtPlacementDefinition(FarmZone, "HV_Farm_Barrel", "Barrel", new Vector3(-18.0f, 0f, 24.1f), Vector3.zero, 4.2f),
            new VillageArtPlacementDefinition(FarmZone, "HV_Farm_Parcel", "Package_1", new Vector3(-16.4f, 0f, 24.2f), new Vector3(0f, 35f, 0f), 1.5f),

            // Farm perimeter fencing. Openings are kept toward the east spur and the south field entrance.
            new VillageArtPlacementDefinition(FarmZone, "HV_Farm_Fence_W1", "Fence", new Vector3(-29.8f, 0f, 12.2f), new Vector3(0f, 90f, 0f), 1.2f),
            new VillageArtPlacementDefinition(FarmZone, "HV_Farm_Fence_W2", "Fence", new Vector3(-29.8f, 0f, 14.0f), new Vector3(0f, 90f, 0f), 1.2f),
            new VillageArtPlacementDefinition(FarmZone, "HV_Farm_Fence_W3", "Fence", new Vector3(-29.8f, 0f, 15.8f), new Vector3(0f, 90f, 0f), 1.2f),
            new VillageArtPlacementDefinition(FarmZone, "HV_Farm_Fence_W4", "Fence", new Vector3(-29.8f, 0f, 17.6f), new Vector3(0f, 90f, 0f), 1.2f),
            new VillageArtPlacementDefinition(FarmZone, "HV_Farm_Fence_S1", "Fence", new Vector3(-28.6f, 0f, 11.1f), new Vector3(0f, 0f, 0f), 1.2f),
            new VillageArtPlacementDefinition(FarmZone, "HV_Farm_Fence_S2", "Fence", new Vector3(-26.8f, 0f, 11.1f), new Vector3(0f, 0f, 0f), 1.2f),
            new VillageArtPlacementDefinition(FarmZone, "HV_Farm_Fence_S3", "Fence", new Vector3(-25.0f, 0f, 11.1f), new Vector3(0f, 0f, 0f), 1.2f),
            new VillageArtPlacementDefinition(FarmZone, "HV_Farm_Fence_S4", "Fence", new Vector3(-23.2f, 0f, 11.1f), new Vector3(0f, 0f, 0f), 1.2f),
            new VillageArtPlacementDefinition(FarmZone, "HV_Farm_Fence_E1", "Fence", new Vector3(-14.2f, 0f, 12.2f), new Vector3(0f, 90f, 0f), 1.2f),
            new VillageArtPlacementDefinition(FarmZone, "HV_Farm_Fence_E2", "Fence", new Vector3(-14.2f, 0f, 14.0f), new Vector3(0f, 90f, 0f), 1.2f),
            new VillageArtPlacementDefinition(FarmZone, "HV_Farm_Fence_N1", "Fence", new Vector3(-18.2f, 0f, 24.8f), new Vector3(0f, 0f, 0f), 1.2f),
            new VillageArtPlacementDefinition(FarmZone, "HV_Farm_Fence_N2", "Fence", new Vector3(-16.4f, 0f, 24.8f), new Vector3(0f, 0f, 0f), 1.2f),

            // Smithy: building faces the east spur, with a clear outdoor work apron.
            new VillageArtPlacementDefinition(SmithyZone, "HV_Smithy_Blacksmith", "Blacksmith", new Vector3(21f, 0f, 15.2f), Vector3.zero),
            new VillageArtPlacementDefinition(SmithyZone, "HV_Smithy_Anvil", "Anvil", new Vector3(18.2f, 0f, 13.1f), Vector3.zero),
            new VillageArtPlacementDefinition(SmithyZone, "HV_Smithy_Anvil_Log", "Anvil_Log", new Vector3(16.9f, 0f, 14.2f), new Vector3(0f, -22f, 0f)),
            new VillageArtPlacementDefinition(SmithyZone, "HV_Smithy_Workbench", "Workbench", new Vector3(16.0f, 0f, 15.8f), new Vector3(0f, 90f, 0f)),
            new VillageArtPlacementDefinition(SmithyZone, "HV_Smithy_Whetstone", "Whetstone", new Vector3(24.6f, 0f, 12.7f), Vector3.zero),
            new VillageArtPlacementDefinition(SmithyZone, "HV_Smithy_WeaponStand", "WeaponStand", new Vector3(23.7f, 0f, 14.0f), new Vector3(0f, -90f, 0f)),
            new VillageArtPlacementDefinition(SmithyZone, "HV_Smithy_Metal_Bucket", "Bucket_Metal", new Vector3(15.7f, 0f, 11.2f), Vector3.zero, 1.4f),
            new VillageArtPlacementDefinition(SmithyZone, "HV_Smithy_Pickaxe", "Pickaxe_Bronze", new Vector3(23.8f, 0f, 12.5f), new Vector3(0f, 15f, 0f), 1.3f),
            new VillageArtPlacementDefinition(SmithyZone, "HV_Smithy_Axe", "Axe_Bronze", new Vector3(23.1f, 0f, 12.6f), new Vector3(0f, -18f, 0f), 1.3f),

            // Tavern: building faces north toward the spur; furniture fills a protected side yard.
            new VillageArtPlacementDefinition(TavernZone, "HV_Tavern_Inn", "Inn", new Vector3(-21f, 0f, -15f), new Vector3(0f, 180f, 0f)),
            new VillageArtPlacementDefinition(TavernZone, "HV_Tavern_Table_01", "Table_Large", new Vector3(-16.0f, 0f, -14.8f), new Vector3(0f, 8f, 0f)),
            new VillageArtPlacementDefinition(TavernZone, "HV_Tavern_Table_02", "Table_Large", new Vector3(-18.7f, 0f, -20.0f), new Vector3(0f, 82f, 0f)),
            new VillageArtPlacementDefinition(TavernZone, "HV_Tavern_Chair_01", "Chair_1", new Vector3(-18.5f, 0f, -15.2f), new Vector3(0f, 90f, 0f)),
            new VillageArtPlacementDefinition(TavernZone, "HV_Tavern_Chair_02", "Chair_1", new Vector3(-13.95f, 0f, -17.6f), new Vector3(0f, 270f, 0f)),
            new VillageArtPlacementDefinition(TavernZone, "HV_Tavern_Stool_01", "Stool", new Vector3(-15.8f, 0f, -13.5f), Vector3.zero),
            new VillageArtPlacementDefinition(TavernZone, "HV_Tavern_Stool_02", "Stool", new Vector3(-17.1f, 0f, -13.7f), new Vector3(0f, 30f, 0f)),
            new VillageArtPlacementDefinition(TavernZone, "HV_Tavern_Cauldron", "Cauldron", new Vector3(-23.4f, 0f, -12.8f), Vector3.zero),
            new VillageArtPlacementDefinition(TavernZone, "HV_Tavern_Banner", "Banner_1", new Vector3(-23.6f, 0f, -13.0f), new Vector3(0f, 90f, 0f)),
            new VillageArtPlacementDefinition(TavernZone, "HV_Tavern_Lantern", "Lantern_Wall", new Vector3(-23.5f, 0f, -14.2f), new Vector3(0f, 90f, 0f)),
            new VillageArtPlacementDefinition(TavernZone, "HV_Tavern_Mug_01", "Mug", new Vector3(-15.9f, 0f, -15.1f), Vector3.zero, 1.7f),
            new VillageArtPlacementDefinition(TavernZone, "HV_Tavern_Mug_02", "Mug", new Vector3(-16.5f, 0f, -14.5f), new Vector3(0f, 35f, 0f), 1.7f),
            new VillageArtPlacementDefinition(TavernZone, "HV_Tavern_Bottle", "Bottle_1", new Vector3(-16.8f, 0f, -15.5f), Vector3.zero, 1.8f),
            new VillageArtPlacementDefinition(TavernZone, "HV_Tavern_Pot", "Pot_1", new Vector3(-19.2f, 0f, -13.1f), Vector3.zero),

            // Residences: three houses face the western access lane, with quiet household props at their walls.
            new VillageArtPlacementDefinition(ResidencesZone, "HV_Residence_A", "House_1", new Vector3(22f, 0f, -16f), new Vector3(0f, 90f, 0f)),
            new VillageArtPlacementDefinition(ResidencesZone, "HV_Residence_B", "House_2", new Vector3(22f, 0f, -21f), new Vector3(0f, 90f, 0f)),
            new VillageArtPlacementDefinition(ResidencesZone, "HV_Residence_C", "House_3", new Vector3(22f, 0f, -26f), new Vector3(0f, 90f, 0f)),
            new VillageArtPlacementDefinition(ResidencesZone, "HV_Residence_Barrel_A", "Barrel", new Vector3(20.0f, 0f, -18.2f), Vector3.zero, 4.2f),
            new VillageArtPlacementDefinition(ResidencesZone, "HV_Residence_Barrel_B", "Barrel", new Vector3(19.7f, 0f, -19.0f), new Vector3(0f, 25f, 0f), 4.2f),
            new VillageArtPlacementDefinition(ResidencesZone, "HV_Residence_Bags", "Bags", new Vector3(19.4f, 0f, -22.8f), new Vector3(0f, 18f, 0f)),
            new VillageArtPlacementDefinition(ResidencesZone, "HV_Residence_Bench", "Bench_1", new Vector3(20.0f, 0f, -28.5f), new Vector3(0f, 90f, 0f)),
            new VillageArtPlacementDefinition(ResidencesZone, "HV_Residence_Crate", "Crate", new Vector3(19.8f, 0f, -13.0f), new Vector3(0f, 14f, 0f)),

            // Woodland: a loose, mixed perimeter plus a few internal clusters. No straight double rows.
            Tree("HV_Tree_01", -35f, 34f, "CommonTree_1", 1.12f, 14f),
            Tree("HV_Tree_02", -30f, 31f, "Pine_2", 0.96f, 52f),
            Tree("HV_Tree_03", -25f, 35f, "CommonTree_2", 1.20f, -24f),
            Tree("HV_Tree_04", -19f, 31f, "CommonTree_3", 0.88f, 88f),
            Tree("HV_Tree_05", -12f, 35f, "Pine_1", 1.08f, 145f),
            Tree("HV_Tree_06", -7f, 30f, "CommonTree_1", 0.84f, -76f),
            Tree("HV_Tree_07", -5.2f, 36.5f, "Pine_3", 1.18f, 34f),
            Tree("HV_Tree_08", 5f, 31f, "CommonTree_2", 0.96f, -42f),
            Tree("HV_Tree_09", 9f, 35f, "Pine_2", 1.24f, 108f),
            Tree("HV_Tree_10", 15f, 30f, "CommonTree_3", 1.16f, -121f),
            Tree("HV_Tree_11", 21f, 35f, "Pine_1", 0.82f, 64f),
            Tree("HV_Tree_12", 27f, 31f, "CommonTree_1", 1.02f, 172f),
            Tree("HV_Tree_13", 34f, 34f, "Pine_3", 1.22f, -12f),
            Tree("HV_Tree_14", 35f, 26f, "CommonTree_2", 0.92f, 42f),
            Tree("HV_Tree_15", 30f, 20f, "Pine_2", 1.06f, -88f),
            Tree("HV_Tree_16", 35f, 13f, "CommonTree_3", 1.18f, 116f),
            Tree("HV_Tree_17", 31f, 7f, "Pine_1", 0.86f, -32f),
            Tree("HV_Tree_18", 35f, 4.8f, "CommonTree_1", 1.14f, 68f),
            Tree("HV_Tree_19", 31f, -8f, "Pine_3", 1.24f, -145f),
            Tree("HV_Tree_20", 35f, -16f, "CommonTree_2", 0.90f, 24f),
            Tree("HV_Tree_21", 31f, -23f, "Pine_2", 1.02f, 158f),
            Tree("HV_Tree_22", 35f, -31f, "CommonTree_3", 1.20f, -54f),
            Tree("HV_Tree_23", 28f, -36f, "Pine_1", 0.84f, 102f),
            Tree("HV_Tree_24", 21f, -32f, "CommonTree_1", 1.16f, -8f),
            Tree("HV_Tree_25", 14f, -36f, "Pine_3", 0.98f, 142f),
            Tree("HV_Tree_26", 7f, -32f, "CommonTree_2", 1.08f, -64f),
            Tree("HV_Tree_27", 5.2f, -37.5f, "Pine_2", 0.82f, 36f),
            Tree("HV_Tree_28", -6f, -32f, "CommonTree_3", 1.22f, -132f),
            Tree("HV_Tree_29", -13f, -36f, "Pine_1", 0.94f, 74f),
            Tree("HV_Tree_30", -20f, -31f, "CommonTree_1", 1.10f, 164f),
            Tree("HV_Tree_31", -26f, -36f, "Pine_3", 0.86f, -36f),
            Tree("HV_Tree_32", -33f, -31f, "CommonTree_2", 1.18f, 46f),
            Tree("HV_Tree_33", -35f, -23f, "Pine_2", 1.00f, -101f),
            Tree("HV_Tree_34", -30f, -16f, "CommonTree_3", 1.24f, 16f),
            Tree("HV_Tree_35", -35f, -8f, "Pine_1", 0.88f, 128f),
            Tree("HV_Tree_36", -31f, 4.8f, "CommonTree_1", 1.06f, -58f),
            Tree("HV_Tree_37", -35f, 7f, "Pine_3", 1.14f, 94f),
            Tree("HV_Tree_38", -32f, 15f, "CommonTree_2", 0.82f, -146f),
            Tree("HV_Tree_39", -35f, 20f, "Pine_2", 1.20f, 22f),
            Tree("HV_Tree_40", -35f, 27f, "CommonTree_3", 0.90f, 156f),
            Tree("HV_Tree_41", -11f, 27f, "Pine_1", 1.08f, -20f),
            Tree("HV_Tree_42", 12f, 27f, "CommonTree_2", 0.84f, 110f),
            Tree("HV_Tree_43", 27f, 27f, "Pine_3", 1.16f, -72f),
            Tree("HV_Tree_44", 27f, -28f, "CommonTree_1", 1.04f, 48f),
            Tree("HV_Tree_45", -27f, -25f, "Pine_2", 0.88f, -118f),
            Tree("HV_Tree_46", -11f, -26f, "CommonTree_3", 1.18f, 86f),
            Tree("HV_Tree_47", 10f, -27f, "Pine_1", 0.94f, -4f),
            Tree("HV_Tree_48", 18.5f, -30.5f, "CommonTree_2", 1.08f, 138f),

            // Boundary forest: staggered outer growth encloses all four edges without invisible blockers.
            Tree("HV_BoundaryTree_01", -37.2f, 38.7f, "CommonTree_1", 1.15f, 23f),
            Tree("HV_BoundaryTree_02", -33.6f, 36.9f, "Pine_2", 0.92f, 141f),
            Tree("HV_BoundaryTree_03", -29.4f, 38.8f, "CommonTree_3", 1.22f, -57f),
            Tree("HV_BoundaryTree_04", -24.8f, 37.5f, "Pine_1", 0.88f, 76f),
            Tree("HV_BoundaryTree_05", -20.2f, 39.1f, "CommonTree_2", 1.08f, -114f),
            Tree("HV_BoundaryTree_06", -15.7f, 37.1f, "Pine_3", 1.18f, 38f),
            Tree("HV_BoundaryTree_07", -11.0f, 38.7f, "CommonTree_1", 0.97f, -26f),
            Tree("HV_BoundaryTree_08", -6.6f, 37.3f, "Pine_2", 1.12f, 167f),
            Tree("HV_BoundaryTree_09", 4.8f, 38.9f, "CommonTree_3", 0.84f, -88f),
            Tree("HV_BoundaryTree_10", 8.9f, 37.8f, "Pine_1", 1.23f, 52f),
            Tree("HV_BoundaryTree_11", 13.6f, 39.2f, "CommonTree_2", 0.95f, 144f),
            Tree("HV_BoundaryTree_12", 18.3f, 37.4f, "Pine_3", 1.06f, -41f),
            Tree("HV_BoundaryTree_13", 23.1f, 38.6f, "CommonTree_1", 1.19f, 102f),
            Tree("HV_BoundaryTree_14", 27.6f, 37.0f, "Pine_2", 0.86f, -138f),
            Tree("HV_BoundaryTree_15", 32.2f, 39.1f, "CommonTree_3", 1.11f, 17f),
            Tree("HV_BoundaryTree_16", 36.4f, 37.7f, "Pine_1", 1.21f, 79f),
            Tree("HV_BoundaryTree_17", 38.4f, 36.1f, "CommonTree_2", 0.91f, -63f),
            Tree("HV_BoundaryTree_18", -37.0f, -37.8f, "Pine_3", 0.94f, 61f),
            Tree("HV_BoundaryTree_19", -32.6f, -39.0f, "CommonTree_2", 1.20f, -19f),
            Tree("HV_BoundaryTree_20", -28.1f, -37.1f, "Pine_1", 0.85f, 133f),
            Tree("HV_BoundaryTree_21", -23.5f, -38.9f, "CommonTree_3", 1.09f, -73f),
            Tree("HV_BoundaryTree_22", -18.9f, -36.8f, "Pine_2", 1.21f, 26f),
            Tree("HV_BoundaryTree_23", -14.4f, -38.5f, "CommonTree_1", 0.90f, -151f),
            Tree("HV_BoundaryTree_24", -9.8f, -37.0f, "Pine_3", 1.16f, 84f),
            Tree("HV_BoundaryTree_25", -5.1f, -39.1f, "CommonTree_2", 0.83f, -43f),
            Tree("HV_BoundaryTree_26", 5.3f, -37.6f, "Pine_1", 1.24f, 118f),
            Tree("HV_BoundaryTree_27", 9.7f, -39.0f, "CommonTree_3", 0.96f, -7f),
            Tree("HV_BoundaryTree_28", 14.2f, -37.2f, "Pine_2", 1.13f, -129f),
            Tree("HV_BoundaryTree_29", 18.8f, -38.8f, "CommonTree_1", 0.89f, 49f),
            Tree("HV_BoundaryTree_30", 23.4f, -36.9f, "Pine_3", 1.18f, -92f),
            Tree("HV_BoundaryTree_31", 27.9f, -38.6f, "CommonTree_2", 1.04f, 158f),
            Tree("HV_BoundaryTree_32", 32.3f, -37.4f, "Pine_1", 0.82f, -34f),
            Tree("HV_BoundaryTree_33", 36.6f, -38.9f, "CommonTree_3", 1.21f, 73f),
            Tree("HV_BoundaryTree_34", 38.7f, -35.9f, "CommonTree_1", 0.93f, -143f),
            Tree("HV_BoundaryTree_35", -38.5f, -34.1f, "Pine_2", 1.08f, 31f),
            Tree("HV_BoundaryTree_36", -36.9f, -29.6f, "CommonTree_1", 0.87f, -112f),
            Tree("HV_BoundaryTree_37", -38.9f, -25.1f, "Pine_3", 1.19f, 69f),
            Tree("HV_BoundaryTree_38", -37.4f, -20.7f, "CommonTree_2", 0.98f, -14f),
            Tree("HV_BoundaryTree_39", -39.1f, -15.3f, "Pine_1", 1.22f, 148f),
            Tree("HV_BoundaryTree_40", -36.8f, -10.6f, "CommonTree_3", 0.84f, -67f),
            Tree("HV_BoundaryTree_41", -38.7f, -6.1f, "Pine_2", 1.11f, 21f),
            Tree("HV_BoundaryTree_42", -37.2f, 6.0f, "CommonTree_1", 1.03f, -137f),
            Tree("HV_BoundaryTree_43", -39.0f, 10.4f, "Pine_3", 0.91f, 84f),
            Tree("HV_BoundaryTree_44", -36.9f, 15.1f, "CommonTree_2", 1.17f, -49f),
            Tree("HV_BoundaryTree_45", -38.6f, 19.5f, "Pine_1", 0.86f, 121f),
            Tree("HV_BoundaryTree_46", -37.4f, 24.0f, "CommonTree_3", 1.20f, -8f),
            Tree("HV_BoundaryTree_47", -39.1f, 28.8f, "Pine_2", 0.95f, 153f),
            Tree("HV_BoundaryTree_48", -36.7f, 33.3f, "CommonTree_1", 1.10f, -78f),
            Tree("HV_BoundaryTree_49", 38.8f, -33.6f, "Pine_1", 0.92f, 44f),
            Tree("HV_BoundaryTree_50", 36.9f, -29.2f, "CommonTree_3", 1.21f, -125f),
            Tree("HV_BoundaryTree_51", 39.1f, -24.4f, "Pine_2", 0.85f, 87f),
            Tree("HV_BoundaryTree_52", 37.4f, -19.9f, "CommonTree_2", 1.14f, -16f),
            Tree("HV_BoundaryTree_53", 38.6f, -15.4f, "Pine_3", 0.97f, 151f),
            Tree("HV_BoundaryTree_54", 36.8f, -10.5f, "CommonTree_1", 1.24f, -68f),
            Tree("HV_BoundaryTree_55", 39.0f, -5.9f, "Pine_1", 0.83f, 35f),
            Tree("HV_BoundaryTree_56", 37.3f, 5.8f, "CommonTree_3", 1.07f, -142f),
            Tree("HV_BoundaryTree_57", 38.9f, 10.7f, "Pine_2", 1.18f, 62f),
            Tree("HV_BoundaryTree_58", 36.9f, 15.4f, "CommonTree_1", 0.88f, -37f),
            Tree("HV_BoundaryTree_59", 39.1f, 20.1f, "Pine_3", 1.23f, 116f),
            Tree("HV_BoundaryTree_60", 37.5f, 24.9f, "CommonTree_2", 0.93f, -83f),
            Tree("HV_BoundaryTree_61", 38.7f, 29.7f, "Pine_1", 1.09f, 8f),
            Tree("HV_BoundaryTree_62", 36.6f, 34.0f, "CommonTree_3", 0.86f, 143f),

            // Non-blocking ground cover softens the transition from the wood line into the village.
            Grass("HV_BoundaryGrass_01", -26.0f, 36.0f, 43f),
            Grass("HV_BoundaryGrass_02", -13.0f, 35.8f, -28f),
            Grass("HV_BoundaryGrass_03", 9.5f, 36.2f, 112f),
            Grass("HV_BoundaryGrass_04", 26.0f, 36.0f, -69f),
            Grass("HV_BoundaryGrass_05", 36.1f, 27.0f, 14f),
            Grass("HV_BoundaryGrass_06", 37.2f, -13.3f, 145f),
            Grass("HV_BoundaryGrass_07", 35.9f, -27.6f, -87f),
            Grass("HV_BoundaryGrass_08", 13.0f, -36.1f, 31f),
            Grass("HV_BoundaryGrass_09", -10.5f, -35.9f, 166f),
            Grass("HV_BoundaryGrass_10", -28.0f, -36.3f, -52f),
            Grass("HV_BoundaryGrass_11", -36.2f, -13.0f, 74f),
            Grass("HV_BoundaryGrass_12", -37.0f, 22.5f, -121f),
            Flower("HV_Fern_Boundary_01", -20.0f, 36.4f, -18f),
            Flower("HV_Fern_Boundary_02", -7.0f, 35.6f, 58f),
            Flower("HV_Fern_Boundary_03", 17.0f, 35.9f, 131f),
            Flower("HV_Fern_Boundary_04", 33.0f, 36.1f, -96f),
            Flower("HV_Fern_Boundary_05", 36.8f, 18.0f, 7f),
            Flower("HV_Fern_Boundary_06", 36.5f, -20.0f, -147f),
            Flower("HV_Fern_Boundary_07", 20.0f, -36.4f, 82f),
            Flower("HV_Fern_Boundary_08", 6.0f, -35.8f, -39f),
            Flower("HV_Fern_Boundary_09", -22.0f, -36.0f, 119f),
            Flower("HV_Fern_Boundary_10", -35.8f, -25.0f, -65f),
            Flower("HV_Fern_Boundary_11", -36.9f, 8.0f, 27f),
            Flower("HV_Fern_Boundary_12", -36.4f, 30.0f, 154f),
            Flower("HV_BoundaryFlower_01", -31.0f, 35.4f, 21f),
            Flower("HV_BoundaryFlower_02", -4.0f, 35.7f, 74f),
            Flower("HV_BoundaryFlower_03", 24.0f, 35.5f, -43f),
            Flower("HV_BoundaryFlower_04", 36.4f, 5.0f, 138f),
            Flower("HV_BoundaryFlower_05", 36.0f, -30.0f, -71f),
            Flower("HV_BoundaryFlower_06", 9.0f, -35.6f, 12f),
            Flower("HV_BoundaryFlower_07", -17.0f, -35.4f, 156f),
            Flower("HV_BoundaryFlower_08", -36.0f, 15.0f, -103f),

            Shrub("HV_Bush_01", -33.0f, 29.0f, "Bush_Common", 0.95f, 0f),
            Shrub("HV_Bush_02", -27.0f, 28.5f, "Bush_Common_Flowers", 0.85f, 62f),
            Shrub("HV_Bush_03", -14.0f, 28.0f, "Bush_Common", 1.05f, -35f),
            Shrub("HV_Bush_04", 7.5f, 28.0f, "Bush_Common_Flowers", 0.95f, 118f),
            Shrub("HV_Bush_05", 24.0f, 28.5f, "Bush_Common", 0.85f, 22f),
            Shrub("HV_Bush_06", 32.0f, 18.0f, "Bush_Common_Flowers", 1.0f, -72f),
            Shrub("HV_Bush_07", 32.0f, 3.0f, "Bush_Common", 0.9f, 44f),
            Shrub("HV_Bush_08", 32.0f, -20.0f, "Bush_Common_Flowers", 0.8f, 150f),
            Shrub("HV_Bush_09", 24.0f, -32.0f, "Bush_Common", 1.0f, -12f),
            Shrub("HV_Bush_10", 5.0f, -29.0f, "Bush_Common_Flowers", 0.9f, 96f),
            Shrub("HV_Bush_11", -16.0f, -29.0f, "Bush_Common", 0.85f, -48f),
            Shrub("HV_Bush_12", -32.0f, -11.0f, "Bush_Common_Flowers", 0.95f, 18f),
            Shrub("HV_Bush_13", -33.0f, 2.0f, "Bush_Common", 1.0f, 112f),
            Shrub("HV_Bush_14", 24.0f, 9.0f, "Bush_Common", 0.9f, -28f),

            Rock("HV_Rock_01", -24.5f, 30.5f, "Rock_Medium_1", 1.0f, 18f),
            Rock("HV_Rock_02", 16.5f, 27.5f, "Rock_Medium_2", 1.1f, -36f),
            Rock("HV_Rock_03", 31.0f, -29.5f, "Rock_Medium_1", 0.9f, 105f),
            Rock("HV_Rock_04", -28.5f, -28.0f, "Rock_Medium_2", 1.0f, 58f),
            Rock("HV_Rock_05", -32.0f, 18.5f, "Rock_Medium_1", 0.8f, -14f),
            Rock("HV_Rock_06", 28.5f, 17.0f, "Rock_Medium_2", 0.9f, 140f),

            Grass("HV_Grass_01", -18.0f, 29.2f, 0f),
            Grass("HV_Grass_02", -7.0f, 28.0f, 35f),
            Grass("HV_Grass_03", 10.0f, 29.2f, -22f),
            Grass("HV_Grass_04", 28.0f, 27.0f, 75f),
            Grass("HV_Grass_05", 32.0f, 8.0f, -48f),
            Grass("HV_Grass_06", 32.0f, -25.0f, 128f),
            Grass("HV_Grass_07", 7.0f, -29.0f, 14f),
            Grass("HV_Grass_08", -9.0f, -29.0f, 92f),
            Grass("HV_Grass_09", -29.0f, -6.0f, -61f),
            Grass("HV_Grass_10", -31.0f, 11.0f, 43f),
            Grass("HV_Grass_11", -18.0f, 27.0f, 171f),
            Grass("HV_Grass_12", 25.0f, -9.0f, -12f),

            Flower("HV_Flowers_01", -15.5f, 28.0f, 10f),
            Flower("HV_Flowers_02", 13.0f, 28.5f, 54f),
            Flower("HV_Flowers_03", 32.0f, -16.0f, -18f),
            Flower("HV_Flowers_04", -32.0f, -5.0f, 132f),
            Flower("HV_Flowers_05", 3.0f, -29.5f, -84f),
            Flower("HV_Flowers_06", -26.0f, -27.5f, 72f),
            Flower("HV_Flowers_07", 30.0f, 13.0f, 22f),
            Flower("HV_Flowers_08", 30.0f, 5.0f, 145f),
            Flower("HV_Fern_01", -33.0f, 23.0f, 0f),
            Flower("HV_Fern_02", -13.0f, 30.0f, 47f),
            Flower("HV_Fern_03", 18.0f, 29.0f, 100f),
            Flower("HV_Fern_04", 33.0f, 1.0f, -32f),
            Flower("HV_Fern_05", -18.0f, -29.0f, 160f),
            Flower("HV_Fern_06", 4.0f, -29.0f, -112f),

            Pebble("HV_Pebble_01", -10.0f, -19.0f, 12f),
            Pebble("HV_Pebble_02", -8.5f, -21.0f, 72f),
            Pebble("HV_Pebble_03", 9.0f, -21.0f, 41f),
            Pebble("HV_Pebble_04", 12.0f, -19.0f, -26f),
            Pebble("HV_Pebble_05", -7.0f, 22.0f, 96f),
            Pebble("HV_Pebble_06", 8.0f, 23.0f, 137f),
            Pebble("HV_Pebble_07", -30.0f, -4.0f, 33f),
            Pebble("HV_Pebble_08", 29.0f, 6.0f, -43f),
            Pebble("HV_Pebble_09", -3.0f, 26.0f, 14f),
            Pebble("HV_Pebble_10", 4.0f, -26.0f, 115f),

            new VillageArtPlacementDefinition(MarketZone, "HV_Market_Low_Crate_A", "FarmCrate_Empty", new Vector3(-2.9f, 0f, -7.8f), new Vector3(0f, 22f, 0f)),
            new VillageArtPlacementDefinition(MarketZone, "HV_Market_Low_Crate_B", "FarmCrate_Empty", new Vector3(2.9f, 0f, 7.7f), new Vector3(0f, -16f, 0f))
        };

        public static readonly VillageArtPrimitiveDefinition[] PrimitiveAdditions =
        {
            // Road aprons connect the preserved spurs to the new building doors without changing existing road objects.
            new VillageArtPrimitiveDefinition(RoadsZone, "HV_Road_Smithy_Apron", new Vector3(16.1f, 0.021f, 15.1f), new Vector3(3.8f, 0.04f, 3.4f), "Road"),
            new VillageArtPrimitiveDefinition(RoadsZone, "HV_Road_Tavern_Apron", new Vector3(-16.7f, 0.021f, -15.8f), new Vector3(4.2f, 0.04f, 3.2f), "Road"),
            new VillageArtPrimitiveDefinition(RoadsZone, "HV_Road_Residences_Apron", new Vector3(16.6f, 0.021f, -17.0f), new Vector3(4.8f, 0.04f, 3.0f), "Road"),

            // Four retained farm plots receive low, non-blocking soil ridges.
            Ridge("HV_Farm_Ridge_01A", -27.2f, 13.7f), Ridge("HV_Farm_Ridge_01B", -26.5f, 13.7f), Ridge("HV_Farm_Ridge_01C", -25.8f, 13.7f),
            Ridge("HV_Farm_Ridge_02A", -22.2f, 13.7f), Ridge("HV_Farm_Ridge_02B", -21.5f, 13.7f), Ridge("HV_Farm_Ridge_02C", -20.8f, 13.7f),
            Ridge("HV_Farm_Ridge_03A", -27.2f, 17.2f), Ridge("HV_Farm_Ridge_03B", -26.5f, 17.2f), Ridge("HV_Farm_Ridge_03C", -25.8f, 17.2f),
            Ridge("HV_Farm_Ridge_04A", -22.2f, 17.2f), Ridge("HV_Farm_Ridge_04B", -21.5f, 17.2f), Ridge("HV_Farm_Ridge_04C", -20.8f, 17.2f)
        };

        private static VillageArtPlacementDefinition Tree(string name, float x, float z, string prefab, float scale, float yaw)
        {
            return new VillageArtPlacementDefinition(WoodlandZone, name, prefab, new Vector3(x, 0f, z), new Vector3(0f, yaw, 0f), scale);
        }

        private static VillageArtPlacementDefinition Shrub(string name, float x, float z, string prefab, float scale, float yaw)
        {
            return new VillageArtPlacementDefinition(WoodlandZone, name, prefab, new Vector3(x, 0f, z), new Vector3(0f, yaw, 0f), scale);
        }

        private static VillageArtPlacementDefinition Rock(string name, float x, float z, string prefab, float scale, float yaw)
        {
            return new VillageArtPlacementDefinition(WoodlandZone, name, prefab, new Vector3(x, 0f, z), new Vector3(0f, yaw, 0f), scale);
        }

        private static VillageArtPlacementDefinition Grass(string name, float x, float z, float yaw)
        {
            return new VillageArtPlacementDefinition(WoodlandZone, name, "Grass_Common_Tall", new Vector3(x, 0f, z), new Vector3(0f, yaw, 0f), 0.9f);
        }

        private static VillageArtPlacementDefinition Flower(string name, float x, float z, float yaw)
        {
            var prefab = name.StartsWith("HV_Fern", StringComparison.Ordinal) ? "Fern_1" : (name.EndsWith("01", StringComparison.Ordinal) || name.EndsWith("03", StringComparison.Ordinal) || name.EndsWith("05", StringComparison.Ordinal) || name.EndsWith("07", StringComparison.Ordinal) ? "Flower_3_Group" : "Flower_4_Group");
            return new VillageArtPlacementDefinition(WoodlandZone, name, prefab, new Vector3(x, 0f, z), new Vector3(0f, yaw, 0f), 1.1f);
        }

        private static VillageArtPlacementDefinition Pebble(string name, float x, float z, float yaw)
        {
            return new VillageArtPlacementDefinition(WoodlandZone, name, "Pebble_Round_1", new Vector3(x, 0f, z), new Vector3(0f, yaw, 0f), 1.4f);
        }

        private static VillageArtPrimitiveDefinition Ridge(string name, float x, float z)
        {
            return new VillageArtPrimitiveDefinition(FarmZone, name, new Vector3(x, 0.09f, z), new Vector3(0.24f, 0.10f, 1.9f), "FarmSoil");
        }
    }
}
