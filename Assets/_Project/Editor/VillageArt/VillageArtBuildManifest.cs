using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Hearthvale.Editor.VillageArt
{
    public enum VillageArtAssetCategory
    {
        Building,
        Prop,
        Nature
    }

    public sealed class VillageArtModelDefinition
    {
        public VillageArtModelDefinition(string assetPath, string prefabName, VillageArtAssetCategory category, float prefabScale)
        {
            AssetPath = assetPath;
            PrefabName = prefabName;
            Category = category;
            PrefabScale = prefabScale;
        }

        public string AssetPath { get; }
        public string PrefabName { get; }
        public VillageArtAssetCategory Category { get; }
        public float PrefabScale { get; }
    }

    public sealed class VillageArtTextureDefinition
    {
        public VillageArtTextureDefinition(string assetPath, bool alphaClipping, bool normalMap)
        {
            AssetPath = assetPath;
            AlphaClipping = alphaClipping;
            NormalMap = normalMap;
        }

        public string AssetPath { get; }
        public bool AlphaClipping { get; }
        public bool NormalMap { get; }
    }

    public sealed class VillageArtMaterialDefinition
    {
        public VillageArtMaterialDefinition(
            string name,
            Color baseColor,
            string baseTexturePath = null,
            string normalTexturePath = null,
            bool alphaClip = false,
            float metallic = 0f,
            float smoothness = 0.18f,
            Color? emissionColor = null)
        {
            Name = name;
            BaseColor = baseColor;
            BaseTexturePath = baseTexturePath;
            NormalTexturePath = normalTexturePath;
            AlphaClip = alphaClip;
            Metallic = metallic;
            Smoothness = smoothness;
            EmissionColor = emissionColor ?? Color.black;
        }

        public string Name { get; }
        public Color BaseColor { get; }
        public string BaseTexturePath { get; }
        public string NormalTexturePath { get; }
        public bool AlphaClip { get; }
        public float Metallic { get; }
        public float Smoothness { get; }
        public Color EmissionColor { get; }
    }

    public static class VillageArtBuildManifest
    {
        public const string ScenePath = "Assets/_Project/Scenes/Village.unity";
        public const string ThirdPartyRoot = "Assets/ThirdParty/Quaternius";
        public const string ProjectArtRoot = "Assets/_Project/Art";
        public const string MaterialRoot = "Assets/_Project/Art/Materials/Village";
        public const string PrefabRoot = "Assets/_Project/Prefabs/Village";
        public const string EvidenceRoot = "docs/evidence/phase1-village-art-integration";
        public const string BuildStatePath = "Assets/_Project/Art/VillageArtBuildState.asset";
        public const string TerrainRootName = "Art_Terrain";
        public const string RoadOwnedPrefix = "HV_Road_";

        public const string MedievalRoot = ThirdPartyRoot + "/MedievalVillagePack/Models";
        public const string NatureRoot = ThirdPartyRoot + "/StylizedNatureMegaKit/Models";
        public const string FantasyRoot = ThirdPartyRoot + "/FantasyPropsMegaKit/Models";
        public const string NatureTextureRoot = ThirdPartyRoot + "/StylizedNatureMegaKit/Textures";
        public const string FantasyTextureRoot = ThirdPartyRoot + "/FantasyPropsMegaKit/Textures";

        public static readonly VillageArtModelDefinition[] Models =
        {
            Model(MedievalRoot + "/Buildings/Blacksmith.fbx", "Blacksmith", VillageArtAssetCategory.Building, 1.25f),
            Model(MedievalRoot + "/Buildings/Inn.fbx", "Inn", VillageArtAssetCategory.Building, 1.30f),
            Model(MedievalRoot + "/Buildings/Stable.fbx", "Stable", VillageArtAssetCategory.Building, 1.10f),
            Model(MedievalRoot + "/Buildings/House_1.fbx", "House_1", VillageArtAssetCategory.Building, 1.25f),
            Model(MedievalRoot + "/Buildings/House_2.fbx", "House_2", VillageArtAssetCategory.Building, 1.15f),
            Model(MedievalRoot + "/Buildings/House_3.fbx", "House_3", VillageArtAssetCategory.Building, 1.25f),
            Model(MedievalRoot + "/Buildings/House_4.fbx", "House_4", VillageArtAssetCategory.Building, 1.00f),
            Model(MedievalRoot + "/Props/Bag_Open.fbx", "Bag_Open", VillageArtAssetCategory.Prop, 1f),
            Model(MedievalRoot + "/Props/Bags.fbx", "Bags", VillageArtAssetCategory.Prop, 1f),
            Model(MedievalRoot + "/Props/Barrel.fbx", "Barrel", VillageArtAssetCategory.Prop, 1f),
            Model(MedievalRoot + "/Props/Bench_1.fbx", "Bench_1", VillageArtAssetCategory.Prop, 1f),
            Model(MedievalRoot + "/Props/Bench_2.fbx", "Bench_2", VillageArtAssetCategory.Prop, 1f),
            Model(MedievalRoot + "/Props/Bonfire_Lit.fbx", "Bonfire_Lit", VillageArtAssetCategory.Prop, 1f),
            Model(MedievalRoot + "/Props/Cart.fbx", "Cart", VillageArtAssetCategory.Prop, 1f),
            Model(MedievalRoot + "/Props/Cauldron.fbx", "Cauldron", VillageArtAssetCategory.Prop, 1f),
            Model(MedievalRoot + "/Props/Crate.fbx", "Crate", VillageArtAssetCategory.Prop, 1f),
            Model(MedievalRoot + "/Props/Fence.fbx", "Fence", VillageArtAssetCategory.Prop, 1f),
            Model(MedievalRoot + "/Props/Hay.fbx", "Hay", VillageArtAssetCategory.Prop, 1f),
            Model(MedievalRoot + "/Props/MarketStand_1.fbx", "MarketStand_1", VillageArtAssetCategory.Prop, 1f),
            Model(MedievalRoot + "/Props/MarketStand_2.fbx", "MarketStand_2", VillageArtAssetCategory.Prop, 1f),
            Model(MedievalRoot + "/Props/Package_1.fbx", "Package_1", VillageArtAssetCategory.Prop, 1f),
            Model(MedievalRoot + "/Props/Well.fbx", "Well", VillageArtAssetCategory.Prop, 1f),

            Model(NatureRoot + "/Bush_Common_Flowers.fbx", "Bush_Common_Flowers", VillageArtAssetCategory.Nature, 1f),
            Model(NatureRoot + "/Bush_Common.fbx", "Bush_Common", VillageArtAssetCategory.Nature, 1f),
            Model(NatureRoot + "/CommonTree_1.fbx", "CommonTree_1", VillageArtAssetCategory.Nature, 1f),
            Model(NatureRoot + "/CommonTree_2.fbx", "CommonTree_2", VillageArtAssetCategory.Nature, 1f),
            Model(NatureRoot + "/CommonTree_3.fbx", "CommonTree_3", VillageArtAssetCategory.Nature, 1f),
            Model(NatureRoot + "/Fern_1.fbx", "Fern_1", VillageArtAssetCategory.Nature, 0.45f),
            Model(NatureRoot + "/Flower_3_Group.fbx", "Flower_3_Group", VillageArtAssetCategory.Nature, 0.60f),
            Model(NatureRoot + "/Flower_4_Group.fbx", "Flower_4_Group", VillageArtAssetCategory.Nature, 0.60f),
            Model(NatureRoot + "/Grass_Common_Tall.fbx", "Grass_Common_Tall", VillageArtAssetCategory.Nature, 1f),
            Model(NatureRoot + "/Grass_Wispy_Tall.fbx", "Grass_Wispy_Tall", VillageArtAssetCategory.Nature, 1f),
            Model(NatureRoot + "/Pebble_Round_1.fbx", "Pebble_Round_1", VillageArtAssetCategory.Nature, 1f),
            Model(NatureRoot + "/Pine_1.fbx", "Pine_1", VillageArtAssetCategory.Nature, 1f),
            Model(NatureRoot + "/Pine_2.fbx", "Pine_2", VillageArtAssetCategory.Nature, 1f),
            Model(NatureRoot + "/Pine_3.fbx", "Pine_3", VillageArtAssetCategory.Nature, 1f),
            Model(NatureRoot + "/Rock_Medium_1.fbx", "Rock_Medium_1", VillageArtAssetCategory.Nature, 1f),
            Model(NatureRoot + "/Rock_Medium_2.fbx", "Rock_Medium_2", VillageArtAssetCategory.Nature, 1f),

            Model(FantasyRoot + "/Anvil.fbx", "Anvil", VillageArtAssetCategory.Prop, 1f),
            Model(FantasyRoot + "/Anvil_Log.fbx", "Anvil_Log", VillageArtAssetCategory.Prop, 1f),
            Model(FantasyRoot + "/Axe_Bronze.fbx", "Axe_Bronze", VillageArtAssetCategory.Prop, 1f),
            Model(FantasyRoot + "/Banner_1.fbx", "Banner_1", VillageArtAssetCategory.Prop, 1f),
            Model(FantasyRoot + "/Bottle_1.fbx", "Bottle_1", VillageArtAssetCategory.Prop, 1f),
            Model(FantasyRoot + "/Bucket_Metal.fbx", "Bucket_Metal", VillageArtAssetCategory.Prop, 1f),
            Model(FantasyRoot + "/Chair_1.fbx", "Chair_1", VillageArtAssetCategory.Prop, 1f),
            Model(FantasyRoot + "/FarmCrate_Apple.fbx", "FarmCrate_Apple", VillageArtAssetCategory.Prop, 1f),
            Model(FantasyRoot + "/FarmCrate_Carrot.fbx", "FarmCrate_Carrot", VillageArtAssetCategory.Prop, 1f),
            Model(FantasyRoot + "/FarmCrate_Empty.fbx", "FarmCrate_Empty", VillageArtAssetCategory.Prop, 1f),
            Model(FantasyRoot + "/Lantern_Wall.fbx", "Lantern_Wall", VillageArtAssetCategory.Prop, 1f),
            Model(FantasyRoot + "/Mug.fbx", "Mug", VillageArtAssetCategory.Prop, 1f),
            Model(FantasyRoot + "/Pickaxe_Bronze.fbx", "Pickaxe_Bronze", VillageArtAssetCategory.Prop, 1f),
            Model(FantasyRoot + "/Pot_1.fbx", "Pot_1", VillageArtAssetCategory.Prop, 1f),
            Model(FantasyRoot + "/Stool.fbx", "Stool", VillageArtAssetCategory.Prop, 1f),
            Model(FantasyRoot + "/Table_Large.fbx", "Table_Large", VillageArtAssetCategory.Prop, 1f),
            Model(FantasyRoot + "/WeaponStand.fbx", "WeaponStand", VillageArtAssetCategory.Prop, 1f),
            Model(FantasyRoot + "/Whetstone.fbx", "Whetstone", VillageArtAssetCategory.Prop, 1f),
            Model(FantasyRoot + "/Workbench.fbx", "Workbench", VillageArtAssetCategory.Prop, 1f)
        };

        public static readonly VillageArtTextureDefinition[] Textures =
        {
            Texture(NatureTextureRoot + "/Bark_NormalTree.png", false, false),
            Texture(NatureTextureRoot + "/Bark_NormalTree_Normal.png", false, true),
            Texture(NatureTextureRoot + "/Flowers.png", true, false),
            Texture(NatureTextureRoot + "/Grass.png", false, false),
            Texture(NatureTextureRoot + "/Leaf_Pine_C.png", true, false),
            Texture(NatureTextureRoot + "/Leaves.png", true, false),
            Texture(NatureTextureRoot + "/Leaves_NormalTree_C.png", true, false),
            Texture(NatureTextureRoot + "/PathRocks_Diffuse.png", false, false),
            Texture(NatureTextureRoot + "/Rocks_Diffuse.png", false, false),
            Texture(FantasyTextureRoot + "/T_Trim_Cloth_BaseColor.png", false, false),
            Texture(FantasyTextureRoot + "/T_Trim_Furniture_BaseColor.png", false, false),
            Texture(FantasyTextureRoot + "/T_Trim_Metal_BaseColor.png", false, false),
            Texture(FantasyTextureRoot + "/T_Trim_Props_BaseColor.png", false, false)
        };

        public static readonly VillageArtMaterialDefinition[] Materials =
        {
            new VillageArtMaterialDefinition("Ground", new Color(0.39f, 0.55f, 0.29f), smoothness: 0.08f),
            new VillageArtMaterialDefinition("Road", new Color(0.58f, 0.45f, 0.29f), smoothness: 0.10f),
            new VillageArtMaterialDefinition("FarmSoil", new Color(0.34f, 0.22f, 0.12f), smoothness: 0.06f),
            new VillageArtMaterialDefinition("Wood", new Color(0.43f, 0.25f, 0.12f), smoothness: 0.16f),
            new VillageArtMaterialDefinition("DarkWood", new Color(0.25f, 0.13f, 0.07f), smoothness: 0.14f),
            new VillageArtMaterialDefinition("LightWood", new Color(0.66f, 0.44f, 0.23f), smoothness: 0.16f),
            new VillageArtMaterialDefinition("Stone", new Color(0.53f, 0.54f, 0.49f), smoothness: 0.18f),
            new VillageArtMaterialDefinition("DarkStone", new Color(0.31f, 0.34f, 0.34f), smoothness: 0.20f),
            new VillageArtMaterialDefinition("Plaster", new Color(0.82f, 0.74f, 0.58f), smoothness: 0.12f),
            new VillageArtMaterialDefinition("BeigePlaster", new Color(0.76f, 0.64f, 0.45f), smoothness: 0.12f),
            new VillageArtMaterialDefinition("RedRoof", new Color(0.58f, 0.20f, 0.14f), smoothness: 0.17f),
            new VillageArtMaterialDefinition("BrownRoof", new Color(0.38f, 0.27f, 0.18f), smoothness: 0.17f),
            new VillageArtMaterialDefinition("Cloth", new Color(0.62f, 0.25f, 0.20f), smoothness: 0.10f),
            new VillageArtMaterialDefinition("Leather", new Color(0.40f, 0.25f, 0.14f), smoothness: 0.16f),
            new VillageArtMaterialDefinition("Metal", new Color(0.41f, 0.45f, 0.45f), metallic: 0.55f, smoothness: 0.42f),
            new VillageArtMaterialDefinition("DarkMetal", new Color(0.20f, 0.23f, 0.24f), metallic: 0.60f, smoothness: 0.38f),
            new VillageArtMaterialDefinition("Window", new Color(0.10f, 0.18f, 0.20f), metallic: 0.15f, smoothness: 0.48f),
            new VillageArtMaterialDefinition("Hay", new Color(0.78f, 0.61f, 0.23f), smoothness: 0.08f),
            new VillageArtMaterialDefinition("Fire", new Color(1.00f, 0.36f, 0.07f), smoothness: 0.10f, emissionColor: new Color(1.00f, 0.22f, 0.03f)),
            new VillageArtMaterialDefinition("Orange", new Color(0.78f, 0.34f, 0.12f), smoothness: 0.12f),
            new VillageArtMaterialDefinition("Soup", new Color(0.39f, 0.19f, 0.08f), smoothness: 0.09f),
            new VillageArtMaterialDefinition("Bark", Color.white, NatureTextureRoot + "/Bark_NormalTree.png", NatureTextureRoot + "/Bark_NormalTree_Normal.png", smoothness: 0.12f),
            new VillageArtMaterialDefinition("Leaves", Color.white, NatureTextureRoot + "/Leaves_NormalTree_C.png", alphaClip: true, smoothness: 0.08f),
            new VillageArtMaterialDefinition("PineNeedles", Color.white, NatureTextureRoot + "/Leaf_Pine_C.png", alphaClip: true, smoothness: 0.08f),
            new VillageArtMaterialDefinition("Flowers", Color.white, NatureTextureRoot + "/Flowers.png", alphaClip: true, smoothness: 0.08f),
            new VillageArtMaterialDefinition("Grass", Color.white, NatureTextureRoot + "/Grass.png", smoothness: 0.08f),
            new VillageArtMaterialDefinition("Rock", Color.white, NatureTextureRoot + "/Rocks_Diffuse.png", smoothness: 0.12f),
            new VillageArtMaterialDefinition("PathRock", Color.white, NatureTextureRoot + "/PathRocks_Diffuse.png", smoothness: 0.12f),
            new VillageArtMaterialDefinition("FantasyFurniture", Color.white, FantasyTextureRoot + "/T_Trim_Furniture_BaseColor.png", smoothness: 0.18f),
            new VillageArtMaterialDefinition("FantasyMetal", Color.white, FantasyTextureRoot + "/T_Trim_Metal_BaseColor.png", metallic: 0.25f, smoothness: 0.30f),
            new VillageArtMaterialDefinition("FantasyProps", Color.white, FantasyTextureRoot + "/T_Trim_Props_BaseColor.png", smoothness: 0.15f),
            new VillageArtMaterialDefinition("Banner", Color.white, FantasyTextureRoot + "/T_Trim_Cloth_BaseColor.png", smoothness: 0.10f)
        };

        public static readonly string[] TreePrefabNames =
        {
            "CommonTree_1", "CommonTree_2", "CommonTree_3", "Pine_1", "Pine_2", "Pine_3"
        };

        public static readonly string[] RockPrefabNames =
        {
            "Rock_Medium_1", "Rock_Medium_2", "Pebble_Round_1"
        };

        public static readonly string[] BuildingPrefabNames =
        {
            "Blacksmith", "Inn", "Stable", "House_1", "House_2", "House_3"
        };

        public static readonly string[] InteractionPrefabNames =
        {
            "MarketStand_1", "MarketStand_2", "Well", "Bonfire_Lit", "Workbench", "Anvil"
        };

        public static readonly Dictionary<string, string> SourceMaterialToProjectMaterial = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "Bag", "Leather" },
            { "Bag_Inside", "Cloth" },
            { "Bark_NormalTree", "Bark" },
            { "Beige", "BeigePlaster" },
            { "DarkMetal", "DarkMetal" },
            { "DarkWood", "DarkWood" },
            { "Fire", "Fire" },
            { "Flowers", "Flowers" },
            { "Grass", "Grass" },
            { "Hay", "Hay" },
            { "Leather", "Leather" },
            { "Leaves", "Leaves" },
            { "Leaves_NormalTree", "Leaves" },
            { "Leaves_Pine", "PineNeedles" },
            { "Leaves_TwistedTree", "Leaves" },
            { "MI_Banner", "Banner" },
            { "MI_Trim_Furniture", "FantasyFurniture" },
            { "MI_Trim_Metal", "FantasyMetal" },
            { "MI_Trim_Props", "FantasyProps" },
            { "MI_Trim_Props_Vertex", "FantasyProps" },
            { "Orange", "Orange" },
            { "PathRocks", "PathRock" },
            { "Plaster", "Plaster" },
            { "Red", "Cloth" },
            { "Rocks", "Rock" },
            { "RoofTiles", "BrownRoof" },
            { "RoofTiles_Red", "RedRoof" },
            { "Soup", "Soup" },
            { "Stone", "Stone" },
            { "Stone_Dark", "DarkStone" },
            { "Stone_Light", "Stone" },
            { "Windows", "Window" },
            { "Wood", "Wood" },
            { "Wood_Light", "LightWood" },
            { "Wood_Side", "Wood" },
            { "WoodSide", "Wood" }
        };

        public static readonly string[] RequiredMaterialNames = Materials.Select(material => material.Name).OrderBy(name => name, StringComparer.Ordinal).ToArray();
        public static readonly string[] ApprovedModelPaths = Models.Select(model => model.AssetPath).OrderBy(path => path, StringComparer.Ordinal).ToArray();
        public static readonly string[] ApprovedTexturePaths = Textures.Select(texture => texture.AssetPath).OrderBy(path => path, StringComparer.Ordinal).ToArray();

        public static readonly string[] RequiredZoneRoots =
        {
            "Village/Environment/Ground",
            "Village/Environment/Roads",
            "Village/Environment/Woodland",
            "Village/Landmarks/Market",
            "Village/Landmarks/Farm",
            "Village/Landmarks/Smithy",
            "Village/Landmarks/Tavern",
            "Village/Landmarks/Residences",
            "Village/Markers/PlayerSpawn",
            "Village/Lighting/Directional Light",
            "Village/Camera/VillageCamera"
        };

        public static readonly string[] LegacyMarketChildren =
        {
            "MarketMarkerPost", "Plaza", "Stall_NorthEast", "Stall_NorthWest", "Stall_SouthEast", "Stall_SouthWest"
        };

        public static readonly string[] LegacyFarmChildren =
        {
            "FarmGround", "FarmPlot_01", "FarmPlot_02", "FarmPlot_03", "FarmPlot_04", "FarmShed", "Fences"
        };

        public static readonly string[] LegacySmithyChildren = { "SmithyBuilding" };
        public static readonly string[] LegacyTavernChildren = { "TavernBuilding" };

        public static readonly string[] LegacyResidenceChildren =
        {
            "Residence_A", "Residence_B", "Residence_C"
        };

        public static VillageArtModelDefinition GetModel(string prefabName)
        {
            return Models.Single(model => string.Equals(model.PrefabName, prefabName, StringComparison.Ordinal));
        }

        public static string MaterialAssetPath(string materialName)
        {
            return MaterialRoot + "/" + materialName + ".mat";
        }

        public static string PrefabAssetPath(string prefabName)
        {
            return PrefabRoot + "/" + prefabName + ".prefab";
        }

        private static VillageArtModelDefinition Model(string assetPath, string prefabName, VillageArtAssetCategory category, float prefabScale)
        {
            return new VillageArtModelDefinition(assetPath, prefabName, category, prefabScale);
        }

        private static VillageArtTextureDefinition Texture(string assetPath, bool alphaClipping, bool normalMap)
        {
            return new VillageArtTextureDefinition(assetPath, alphaClipping, normalMap);
        }
    }
}