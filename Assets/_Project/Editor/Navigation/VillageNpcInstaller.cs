using System;
using System.Collections.Generic;
using System.Linq;
using Hearthvale.Agents;
using Hearthvale.Presentation;
using Hearthvale.Presentation.Navigation;
using Hearthvale.Presentation.Npc;
using Hearthvale.World;
using TMPro;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Hearthvale.Editor.Navigation
{
    public static class VillageNpcInstaller
    {
        public const string VillageScenePath = "Assets/_Project/Scenes/Village.unity";
        public const string CharacterPath = "Assets/ThirdParty/Quaternius/UltimateAnimatedCharacterPack/Models/Worker_Female.fbx";
        public const string MaterialsRoot = "Assets/_Project/Materials/Npc";
        public const string AnimatorControllerPath = "Assets/_Project/Animations/Npc/FarmerLocomotion.controller";
        public const float VisualYawOffsetDegrees = 0f;
        public const string IdleClipPath = "Assets/_Project/Animations/Npc/Farmer_Idle.anim";
        public const string WalkClipPath = "Assets/_Project/Animations/Npc/Farmer_Walk.anim";
        public const string RunClipPath = "Assets/_Project/Animations/Npc/Farmer_Run.anim";
        public const string NavigationConfigPath = "Assets/_Project/Configs/NpcNavigationConfig.asset";
        public const string NpcDefinitionPath = "Assets/_Project/Configs/Npcs/Npc_Farmer_Mira.asset";
        public const string NpcPrefabPath = "Assets/_Project/Prefabs/Npcs/Npc_Farmer_Mira.prefab";
        public const string NpcsRootPath = "Village/Npcs";
        public const string NavigationRootPath = "Village/Navigation";
        public const string DebugPanelPath = "Village/DebugCanvas/NpcNavigationPanel";
        public const string FarmFieldWorkPath = "Village/Landmarks/Farm/Anchors/FarmFieldWork";
        public const string WoodlandEdgeWorkPath = "Village/Environment/Woodland/Anchors/WoodlandEdgeWork";
        public const string TavernKeeperPostPath = "Village/Landmarks/Tavern/Anchors/TavernKeeperPost";
        public const string TavernKeeperDoorPath = "Village/Landmarks/Tavern/Anchors/TavernKeeperDoor";
        public const string RosterPanelPath = "Village/DebugCanvas/NpcRosterPanel";

        private static readonly string[] MaterialNames =
        {
            "Farmer_Vest", "Farmer_Skin", "Farmer_Pants", "Farmer_Shirt", "Farmer_Hat", "Farmer_Face", "Farmer_Hair"
        };

        private static readonly Color[] MaterialColors =
        {
            new Color(0.52f, 0.19f, 0.07f, 1f),
            new Color(0.36f, 0.23f, 0.15f, 1f),
            new Color(0.16f, 0.13f, 0.09f, 1f),
            new Color(0.76f, 0.65f, 0.36f, 1f),
            new Color(0.16f, 0.32f, 0.19f, 1f),
            new Color(0.84f, 0.78f, 0.64f, 1f),
            new Color(0.10f, 0.07f, 0.045f, 1f)
        };

        internal sealed class LocationSpec
        {
            public string Id;
            public LocationCategory Category;
        }

        internal sealed class AnchorSpec
        {
            public string Path;
            public string Id;
            public string LocationId;
            public AnchorKind Kind;
        }

        internal static readonly LocationSpec[] LocationSpecs =
        {
            new LocationSpec { Id = "location.market", Category = LocationCategory.Market },
            new LocationSpec { Id = "location.farm", Category = LocationCategory.Farm },
            new LocationSpec { Id = "location.smithy", Category = LocationCategory.Smithy },
            new LocationSpec { Id = "location.tavern", Category = LocationCategory.Tavern },
            new LocationSpec { Id = "location.residence.east_a", Category = LocationCategory.Residences },
            new LocationSpec { Id = "location.residence.east_b", Category = LocationCategory.Residences },
            new LocationSpec { Id = "location.residence.east_c", Category = LocationCategory.Residences },
            new LocationSpec { Id = "location.woodland", Category = LocationCategory.Woodland }
        };

        internal static readonly AnchorSpec[] AnchorSpecs =
        {
            new AnchorSpec { Path = "Village/Landmarks/Farm/Anchors/FarmHouseEntrance", Id = "anchor.farm.house_entrance", LocationId = "location.farm", Kind = AnchorKind.Entrance },
            new AnchorSpec { Path = "Village/Landmarks/Farm/Anchors/FarmStableEntrance", Id = "anchor.farm.stable_entrance", LocationId = "location.farm", Kind = AnchorKind.Entrance },
            new AnchorSpec { Path = FarmFieldWorkPath, Id = "anchor.farm.field_work", LocationId = "location.farm", Kind = AnchorKind.WorkPoint },
            new AnchorSpec { Path = "Village/Landmarks/Market/Anchors/MarketBonfire", Id = "anchor.market.bonfire", LocationId = "location.market", Kind = AnchorKind.InteractionPoint },
            new AnchorSpec { Path = "Village/Landmarks/Market/Anchors/MarketStall01", Id = "anchor.market.stall_01", LocationId = "location.market", Kind = AnchorKind.WorkPoint },
            new AnchorSpec { Path = "Village/Landmarks/Market/Anchors/MarketStall02", Id = "anchor.market.stall_02", LocationId = "location.market", Kind = AnchorKind.WorkPoint },
            new AnchorSpec { Path = "Village/Landmarks/Market/Anchors/MarketStall03", Id = "anchor.market.stall_03", LocationId = "location.market", Kind = AnchorKind.WorkPoint },
            new AnchorSpec { Path = "Village/Landmarks/Market/Anchors/MarketStall04", Id = "anchor.market.stall_04", LocationId = "location.market", Kind = AnchorKind.WorkPoint },
            new AnchorSpec { Path = "Village/Landmarks/Market/Anchors/MarketWell", Id = "anchor.market.well", LocationId = "location.market", Kind = AnchorKind.InteractionPoint },
            new AnchorSpec { Path = "Village/Landmarks/Residences/Anchors/ResidenceEntranceA", Id = "anchor.residence.east_a.entrance", LocationId = "location.residence.east_a", Kind = AnchorKind.Entrance },
            new AnchorSpec { Path = "Village/Landmarks/Residences/Anchors/ResidenceEntranceB", Id = "anchor.residence.east_b.entrance", LocationId = "location.residence.east_b", Kind = AnchorKind.Entrance },
            new AnchorSpec { Path = "Village/Landmarks/Residences/Anchors/ResidenceEntranceC", Id = "anchor.residence.east_c.entrance", LocationId = "location.residence.east_c", Kind = AnchorKind.Entrance },
            new AnchorSpec { Path = "Village/Landmarks/Smithy/Anchors/SmithyAnvilWork", Id = "anchor.smithy.anvil_work", LocationId = "location.smithy", Kind = AnchorKind.WorkPoint },
            new AnchorSpec { Path = "Village/Landmarks/Smithy/Anchors/SmithyEntrance", Id = "anchor.smithy.entrance", LocationId = "location.smithy", Kind = AnchorKind.Entrance },
            new AnchorSpec { Path = "Village/Landmarks/Smithy/Anchors/SmithyWorkbenchWork", Id = "anchor.smithy.workbench_work", LocationId = "location.smithy", Kind = AnchorKind.WorkPoint },
            new AnchorSpec { Path = "Village/Landmarks/Tavern/Anchors/TavernEntrance", Id = "anchor.tavern.entrance", LocationId = "location.tavern", Kind = AnchorKind.Entrance },
            new AnchorSpec { Path = "Village/Landmarks/Tavern/Anchors/TavernTable01", Id = "anchor.tavern.seating_01", LocationId = "location.tavern", Kind = AnchorKind.InteractionPoint },
            new AnchorSpec { Path = "Village/Landmarks/Tavern/Anchors/TavernTable02", Id = "anchor.tavern.seating_02", LocationId = "location.tavern", Kind = AnchorKind.InteractionPoint },
            new AnchorSpec { Path = WoodlandEdgeWorkPath, Id = "anchor.woodland.edge_work", LocationId = "location.woodland", Kind = AnchorKind.WorkPoint },
            new AnchorSpec { Path = TavernKeeperPostPath, Id = "anchor.tavern.keeper_post", LocationId = "location.tavern", Kind = AnchorKind.WorkPoint },
            new AnchorSpec { Path = TavernKeeperDoorPath, Id = "anchor.tavern.keeper_door", LocationId = "location.tavern", Kind = AnchorKind.Entrance }
        };

        [MenuItem("Tools/Hearthvale/Phase 2/Install Local NPC Runtime Navigation")]
        public static void InstallFromMenu()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            Install();
        }

        public static void InstallFromCommandLine()
        {
            Install();
        }

        private static void Install()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);
            ConfigureCharacterImporter();

            var materials = CreateOrUpdateMaterials();
            var controller = CreateOrUpdateAnimatorController();
            var config = CreateOrUpdateNavigationConfig();
            var definition = CreateOrUpdateNpcDefinition();
            var prefab = CreateOrUpdateNpcPrefab(config, definition, materials, controller);

            var scene = EditorSceneManager.OpenScene(VillageScenePath, OpenSceneMode.Single);
            var roots = scene.GetRootGameObjects();
            if (roots.Length != 1 || !string.Equals(roots[0].name, "Village", StringComparison.Ordinal))
            {
                throw new InvalidOperationException("Village scene must have one Village root.");
            }

            var root = roots[0].transform;
            EnsureNewAnchors(root);
            EnsureNavigationRoot(root, out _, out var loader, out var registry);
            var worldRuntime = FindTransform(root, "Village/WorldRuntime")?.GetComponent<WorldBootstrap>();
            if (worldRuntime == null)
            {
                throw new InvalidOperationException("Village/WorldRuntime WorldBootstrap is missing.");
            }

            var coordinator = EnsureNpcsRoot(root, prefab, config, worldRuntime, registry, loader);
            EnsureDebugPanel(root, coordinator, registry);
            HideLegacyDebugPanel(root);
            VillageNpcRosterInstaller.InstallFromInstaller(root, coordinator, worldRuntime, config, registry, loader);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);
            Debug.Log("[VillageNpcInstaller] NPC assets, 21 anchors, local NavMesh loader, NPC runtime, static residents, roster panel and debug panel installed.");
        }

        private static void ConfigureCharacterImporter()
        {
            var importer = AssetImporter.GetAtPath(CharacterPath) as ModelImporter;
            if (importer == null)
            {
                throw new InvalidOperationException("Worker_Female ModelImporter unavailable: " + CharacterPath);
            }

            importer.animationType = ModelImporterAnimationType.Generic;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.importAnimation = true;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.importCameras = false;
            importer.importLights = false;
            var clips = importer.defaultClipAnimations;
            foreach (var clip in clips)
            {
                var name = string.IsNullOrEmpty(clip.name) ? clip.takeName : clip.name;
                clip.loopTime = name.EndsWith("|Idle", StringComparison.Ordinal) ||
                                name.EndsWith("|Walk", StringComparison.Ordinal) ||
                                name.EndsWith("|Run", StringComparison.Ordinal);
            }

            importer.clipAnimations = clips;
            importer.SaveAndReimport();
        }

        private static Material[] CreateOrUpdateMaterials()
        {
            EnsureFolder(MaterialsRoot);
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                throw new InvalidOperationException("URP Lit shader was not found.");
            }

            var materials = new Material[MaterialNames.Length];
            for (var index = 0; index < MaterialNames.Length; index++)
            {
                var path = MaterialsRoot + "/" + MaterialNames[index] + ".mat";
                var material = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (material == null)
                {
                    material = new Material(shader);
                    AssetDatabase.CreateAsset(material, path);
                }

                material.shader = shader;
                material.SetColor("_BaseColor", MaterialColors[index]);
                material.SetFloat("_Smoothness", 0.08f);
                material.SetFloat("_Metallic", 0f);
                EditorUtility.SetDirty(material);
                materials[index] = material;
            }

            return materials;
        }

        private static AnimatorController CreateOrUpdateAnimatorController()
        {
            EnsureFolder("Assets/_Project/Animations/Npc");
            var sourceIdle = FindCharacterClip("|Idle");
            var sourceWalk = FindCharacterClip("|Walk");
            var sourceRun = FindCharacterClip("|Run");
            if (sourceIdle == null || sourceWalk == null)
            {
                throw new InvalidOperationException("Worker_Female requires Idle and Walk clips. Run is optional and was not required.");
            }

            var idle = CreateOrReplaceLoopedClip(sourceIdle, IdleClipPath, "Farmer_Idle");
            var walk = CreateOrReplaceLoopedClip(sourceWalk, WalkClipPath, "Farmer_Walk");
            var run = sourceRun == null ? null : CreateOrReplaceLoopedClip(sourceRun, RunClipPath, "Farmer_Run");

            var existing = AssetDatabase.LoadAssetAtPath<AnimatorController>(AnimatorControllerPath);
            if (IsApprovedAnimatorController(existing, idle, walk, run))
            {
                return existing;
            }

            if (existing != null)
            {
                AssetDatabase.DeleteAsset(AnimatorControllerPath);
            }

            var controller = AnimatorController.CreateAnimatorControllerAtPath(AnimatorControllerPath);
            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
            var stateMachine = controller.layers[0].stateMachine;
            var state = stateMachine.AddState("Locomotion");
            var blendTree = new BlendTree
            {
                name = "Farmer Locomotion Blend Tree",
                blendType = BlendTreeType.Simple1D,
                blendParameter = "Speed",
                useAutomaticThresholds = false
            };
            blendTree.AddChild(idle, 0f);
            blendTree.AddChild(walk, NpcSimulationPolicy.WalkSpeedMetersPerSecond);
            if (run != null)
            {
                blendTree.AddChild(run, 4.8f);
            }

            AssetDatabase.AddObjectToAsset(blendTree, controller);
            state.motion = blendTree;
            stateMachine.defaultState = state;
            EditorUtility.SetDirty(controller);
            return controller;
        }

        private static bool IsApprovedAnimatorController(AnimatorController controller, AnimationClip idle,
            AnimationClip walk, AnimationClip run)
        {
            if (controller == null || controller.parameters == null || controller.parameters.Length != 1 ||
                controller.layers == null || controller.layers.Length != 1)
            {
                return false;
            }

            var parameter = controller.parameters[0];
            if (!string.Equals(parameter.name, "Speed", StringComparison.Ordinal) ||
                parameter.type != AnimatorControllerParameterType.Float)
            {
                return false;
            }

            var stateMachine = controller.layers[0].stateMachine;
            if (stateMachine == null || stateMachine.states == null || stateMachine.states.Length != 1)
            {
                return false;
            }

            var state = stateMachine.states[0].state;
            if (state == null || stateMachine.defaultState != state ||
                !string.Equals(state.name, "Locomotion", StringComparison.Ordinal) || state.motion is not BlendTree blendTree)
            {
                return false;
            }

            var children = blendTree.children;
            var expectedChildCount = run == null ? 2 : 3;
            if (!string.Equals(blendTree.blendParameter, "Speed", StringComparison.Ordinal) ||
                blendTree.blendType != BlendTreeType.Simple1D || blendTree.useAutomaticThresholds ||
                children == null || children.Length != expectedChildCount ||
                children[0].motion != idle || Mathf.Abs(children[0].threshold) > 0.0001f ||
                children[1].motion != walk || Mathf.Abs(children[1].threshold - NpcSimulationPolicy.WalkSpeedMetersPerSecond) > 0.0001f)
            {
                return false;
            }

            return run == null ||
                   (children[2].motion == run && Mathf.Abs(children[2].threshold - 4.8f) <= 0.0001f);
        }

        private static NpcNavigationConfig CreateOrUpdateNavigationConfig()
        {
            EnsureFolder("Assets/_Project/Configs");
            var config = AssetDatabase.LoadAssetAtPath<NpcNavigationConfig>(NavigationConfigPath);
            if (config == null)
            {
                config = ScriptableObject.CreateInstance<NpcNavigationConfig>();
                AssetDatabase.CreateAsset(config, NavigationConfigPath);
            }

            var serialized = new SerializedObject(config);
            SetFloat(serialized, "walkSpeed", NpcSimulationPolicy.WalkSpeedMetersPerSecond);
            SetFloat(serialized, "turnSpeedDegrees", NpcSimulationPolicy.TurnSpeedDegreesPerSecond);
            SetFloat(serialized, "maxSubstepSeconds", NpcSimulationPolicy.MaxMovementSubstepSeconds);
            SetFloat(serialized, "maxSimulationSecondsPerFrame", NpcSimulationPolicy.MaxSimulationSecondsPerFrame);
            SetFloat(serialized, "cornerSwitchTolerance", NpcSimulationPolicy.CornerSwitchToleranceMeters);
            SetFloat(serialized, "navMeshSampleDistance", NpcSimulationPolicy.NavMeshSampleDistanceMeters);
            SetFloat(serialized, "maxHorizontalDeviation", NpcSimulationPolicy.MaxHorizontalDeviationMeters);
            SetFloat(serialized, "maxVerticalDeviation", NpcSimulationPolicy.MaxVerticalDeviationMeters);
            SetFloat(serialized, "supportProbeUp", NpcSimulationPolicy.SupportProbeUpMeters);
            SetFloat(serialized, "supportProbeDistance", NpcSimulationPolicy.SupportProbeDistanceMeters);
            SetFloat(serialized, "supportHeightTolerance", NpcSimulationPolicy.SupportHeightToleranceMeters);
            SetFloat(serialized, "maxSupportSlopeDegrees", NpcSimulationPolicy.MaxSupportSlopeDegrees);
            SetFloat(serialized, "arrivalDistance", NpcSimulationPolicy.ArrivalDistanceMeters);
            SetFloat(serialized, "arrivalFacingToleranceDegrees", NpcSimulationPolicy.ArrivalFacingToleranceDegrees);
            SetFloat(serialized, "stuckWindowSimulationSeconds", (float)NpcSimulationPolicy.StuckWindowSimulationSeconds);
            SetInt(serialized, "maxAutomaticReplansPerCommand", NpcSimulationPolicy.MaxAutomaticReplansPerCommand);
            SetFloat(serialized, "controllerHeight", 1.8f);
            SetFloat(serialized, "controllerRadius", 0.32f);
            SetFloat(serialized, "controllerCenterY", 0.9f);
            SetFloat(serialized, "stepOffset", 0.3f);
            SetFloat(serialized, "slopeLimit", 45f);
            SetFloat(serialized, "skinWidth", 0.03f);
            SetFloat(serialized, "gravity", -28f);
            SetFloat(serialized, "groundedVerticalSpeed", -2f);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(config);
            if (!config.TryValidate(out var error))
            {
                throw new InvalidOperationException("Created NpcNavigationConfig is invalid: " + error);
            }

            return config;
        }

        private static NpcDefinitionAsset CreateOrUpdateNpcDefinition()
        {
            EnsureFolder("Assets/_Project/Configs/Npcs");
            var definition = AssetDatabase.LoadAssetAtPath<NpcDefinitionAsset>(NpcDefinitionPath);
            if (definition == null)
            {
                definition = ScriptableObject.CreateInstance<NpcDefinitionAsset>();
                AssetDatabase.CreateAsset(definition, NpcDefinitionPath);
            }

            var serialized = new SerializedObject(definition);
            SetString(serialized, "npcId", "npc.farmer.mira");
            SetString(serialized, "displayName", "米拉");
            SetInt(serialized, "occupation", (int)NpcOccupation.Farmer);
            SetString(serialized, "initialAnchorId", "anchor.farm.field_work");
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(definition);
            if (!definition.TryCreateDefinition(out _, out var error))
            {
                throw new InvalidOperationException("NpcDefinitionAsset is invalid: " + error);
            }

            return definition;
        }

        private static GameObject CreateOrUpdateNpcPrefab(
            NpcNavigationConfig config,
            NpcDefinitionAsset definition,
            IReadOnlyList<Material> materials,
            RuntimeAnimatorController controller)
        {
            EnsureFolder("Assets/_Project/Prefabs/Npcs");
            var modelSource = AssetDatabase.LoadAssetAtPath<GameObject>(CharacterPath);
            if (modelSource == null)
            {
                throw new InvalidOperationException("Worker_Female model failed to load.");
            }

            var model = (GameObject)PrefabUtility.InstantiatePrefab(modelSource);
            model.name = "Worker_Female";
            model.transform.SetParent(null, false);
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;
            model.transform.localScale = Vector3.one;
            var renderer = model.GetComponentInChildren<SkinnedMeshRenderer>(true);
            var animator = model.GetComponentInChildren<Animator>(true);
            if (renderer == null || animator == null)
            {
                UnityEngine.Object.DestroyImmediate(model);
                throw new InvalidOperationException("Worker_Female SkinnedMeshRenderer/Animator is missing.");
            }

            if (animator.avatar == null || !animator.avatar.isValid || animator.avatar.isHuman)
            {
                UnityEngine.Object.DestroyImmediate(model);
                throw new InvalidOperationException("Worker_Female must have a valid non-human Generic Avatar.");
            }

            if (renderer.sharedMaterials.Length != MaterialNames.Length)
            {
                UnityEngine.Object.DestroyImmediate(model);
                throw new InvalidOperationException($"Worker_Female expected {MaterialNames.Length} material slots, actual={renderer.sharedMaterials.Length}.");
            }

            var rawBounds = renderer.bounds;
            if (rawBounds.size.y <= 0.01f)
            {
                UnityEngine.Object.DestroyImmediate(model);
                throw new InvalidOperationException("Worker_Female renderer bounds are invalid.");
            }

            var visualScale = 1.8f / rawBounds.size.y;
            var visualFootOffset = 0.04f - rawBounds.min.y * visualScale;

            var root = new GameObject("FarmerMira");
            root.transform.localScale = Vector3.one;
            var visual = new GameObject("Visual");
            visual.transform.SetParent(root.transform, false);
            visual.transform.localScale = Vector3.one * visualScale;
            visual.transform.localPosition = Vector3.up * visualFootOffset;
            visual.transform.localRotation = Quaternion.Euler(0f, VisualYawOffsetDegrees, 0f);
            model.transform.SetParent(visual.transform, false);
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;
            renderer.sharedMaterials = materials.ToArray();
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            animator.updateMode = AnimatorUpdateMode.Normal;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

            var characterController = root.AddComponent<CharacterController>();
            characterController.height = config.ControllerHeight;
            characterController.radius = config.ControllerRadius;
            characterController.center = Vector3.up * config.ControllerCenterY;
            characterController.stepOffset = config.StepOffset;
            characterController.slopeLimit = config.SlopeLimit;
            characterController.skinWidth = config.SkinWidth;
            characterController.minMoveDistance = 0f;

            var motor = root.AddComponent<NpcMotor>();
            var animationDriver = root.AddComponent<NpcAnimationDriver>();
            var runtime = root.AddComponent<NpcNavigationRuntime>();
            var agent = root.AddComponent<NpcRuntimeAgent>();

            SetReference(motor, "controller", characterController);
            SetReference(animationDriver, "animator", animator);
            SetReference(runtime, "config", config);
            SetReference(runtime, "motor", motor);
            SetReference(runtime, "animationDriver", animationDriver);
            SetReference(agent, "definitionAsset", definition);
            SetReference(agent, "controller", characterController);
            SetReference(agent, "motor", motor);
            SetReference(agent, "animationDriver", animationDriver);
            SetReference(agent, "navigationRuntime", runtime);

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, NpcPrefabPath, out var success);
            UnityEngine.Object.DestroyImmediate(root);
            if (!success || prefab == null)
            {
                throw new InvalidOperationException("Failed to save NPC prefab.");
            }

            Debug.Log($"[VillageNpcInstaller] Worker_Female bounds={rawBounds.size.ToString("F6")} minY={rawBounds.min.y:F6} " +
                      $"visualScale={visualScale:F6} footOffset={visualFootOffset:F6} visualYawOffset={VisualYawOffsetDegrees:F1}; saved {NpcPrefabPath}.");
            return prefab;
        }

        private static void EnsureNewAnchors(Transform root)
        {
            var farmAnchors = FindTransform(root, "Village/Landmarks/Farm/Anchors");
            if (farmAnchors == null)
            {
                throw new InvalidOperationException("Farm Anchors container is missing.");
            }

            var woodland = FindTransform(root, "Village/Environment/Woodland");
            if (woodland == null)
            {
                throw new InvalidOperationException("Woodland container is missing.");
            }

            var woodlandAnchors = woodland.Find("Anchors");
            if (woodlandAnchors == null)
            {
                woodlandAnchors = new GameObject("Anchors").transform;
                woodlandAnchors.SetParent(woodland, false);
            }

            EnsureAnchorTransform(root, FarmFieldWorkPath, farmAnchors,
                () => FindFreeAnchorPosition(new Bounds(new Vector3(-40f, 0f, -42f), new Vector3(40f, 12f, 70f)),
                    new Vector3(-42f, 0f, -28f), "FarmFieldWork"), 90f);
            EnsureAnchorTransform(root, WoodlandEdgeWorkPath, woodlandAnchors,
                () => FindFreeAnchorPosition(new Bounds(new Vector3(-37f, 0f, -2f), new Vector3(34f, 12f, 32f)),
                    new Vector3(-25f, 0f, -1f), "WoodlandEdgeWork"), 90f);

            var tavernAnchors = FindTransform(root, "Village/Landmarks/Tavern/Anchors");
            if (tavernAnchors == null)
            {
                throw new InvalidOperationException("Tavern Anchors container is missing.");
            }

            // Tavern keeper post: outside the tavern entrance, facing the entrance.
            // Coordinates chosen from a NavMesh/clearance probe (see docs/evidence/phase2-village-npc-roster).
            EnsureAnchorTransformAt(root, TavernKeeperPostPath, tavernAnchors,
                new Vector3(2f, 0f, 2f), 180f);
            // Tavern keeper door: outside the tavern side/rear, facing the passage.
            EnsureAnchorTransformAt(root, TavernKeeperDoorPath, tavernAnchors,
                new Vector3(6f, 0f, -8f), 0f);
        }

        private static void HideLegacyDebugPanel(Transform root)
        {
            var panel = FindTransform(root, DebugPanelPath);
            if (panel == null)
            {
                return;
            }

            var group = GetOrAdd<CanvasGroup>(panel.gameObject);
            group.alpha = 0f;
            group.interactable = false;
            group.blocksRaycasts = false;
            EditorUtility.SetDirty(group);
        }

        private static void EnsureAnchorTransformAt(Transform root, string path, Transform parent, Vector3 position, float yaw)
        {
            var existing = FindTransform(root, path);
            if (existing != null)
            {
                // The anchor already exists in the approved scene; do not reposition it.
                return;
            }

            var gameObject = new GameObject(path.Substring(path.LastIndexOf('/') + 1));
            gameObject.transform.SetParent(parent, false);
            existing = gameObject.transform;

            // Snap to the support surface (ground) so the anchor sits on valid NavMesh.
            if (Physics.Raycast(new Vector3(position.x, 12f, position.z), Vector3.down, out var hit, 40f, ~0, QueryTriggerInteraction.Ignore))
            {
                position.y = hit.point.y;
            }

            existing.position = position;
            existing.rotation = Quaternion.Euler(0f, yaw, 0f);
            Debug.Log($"[VillageNpcInstaller] Ensured {path} at {existing.position.ToString("F3")} yaw={yaw:F3}.");
        }

        private static void EnsureAnchorTransform(Transform root, string path, Transform parent,
            Func<Vector3> positionProvider, float yaw)
        {
            var existing = FindTransform(root, path);
            if (existing != null)
            {
                return;
            }

            var gameObject = new GameObject(path.Substring(path.LastIndexOf('/') + 1));
            gameObject.transform.SetParent(parent, false);
            gameObject.transform.position = positionProvider();
            gameObject.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            Debug.Log($"[VillageNpcInstaller] Created {path} at {gameObject.transform.position.ToString("F3")} yaw={yaw:F3}.");
        }

        private static Vector3 FindFreeAnchorPosition(Bounds region, Vector3 bias, string label)
        {
            var hits = new RaycastHit[32];
            var overlaps = new Collider[64];
            var best = Vector3.zero;
            var bestDistance = float.PositiveInfinity;
            var found = false;
            for (var x = region.min.x; x <= region.max.x + 0.001f; x += 1f)
            {
                for (var z = region.min.z; z <= region.max.z + 0.001f; z += 1f)
                {
                    var origin = new Vector3(x, region.max.y + 5f, z);
                    var hitCount = Physics.RaycastNonAlloc(origin, Vector3.down, hits, 60f, ~0,
                        QueryTriggerInteraction.Ignore);
                    var supportY = float.NegativeInfinity;
                    for (var index = 0; index < hitCount; index++)
                    {
                        if (NpcNavigationSpaceValidator.IsAllowedSupportCollider(hits[index].collider))
                        {
                            supportY = Mathf.Max(supportY, hits[index].point.y);
                        }
                    }

                    if (float.IsNegativeInfinity(supportY) || supportY < -0.5f || supportY > 5f)
                    {
                        continue;
                    }

                    var candidate = new Vector3(x, supportY, z);
                    var overlapCount = Physics.OverlapSphereNonAlloc(candidate + Vector3.up * 1.3f, 1.75f,
                        overlaps, ~0, QueryTriggerInteraction.Ignore);
                    var blocked = false;
                    for (var index = 0; index < overlapCount; index++)
                    {
                        var collider = overlaps[index];
                        if (collider == null || collider.isTrigger || NpcNavigationSpaceValidator.IsAllowedSupportCollider(collider))
                        {
                            continue;
                        }

                        blocked = true;
                        break;
                    }

                    if (blocked)
                    {
                        continue;
                    }

                    var distance = new Vector2(x - bias.x, z - bias.z).sqrMagnitude;
                    if (distance < bestDistance)
                    {
                        bestDistance = distance;
                        best = candidate;
                        found = true;
                    }
                }
            }

            if (!found)
            {
                throw new InvalidOperationException($"No static safe outdoor position found for {label}.");
            }

            return best;
        }

        private static Transform EnsureNavigationRoot(
            Transform root,
            out NavMeshSurface surface,
            out VillageNavMeshLoader loader,
            out LocationRegistryScene registry)
        {
            var navigation = FindTransform(root, NavigationRootPath);
            if (navigation == null)
            {
                navigation = new GameObject("Navigation").transform;
                navigation.SetParent(root, false);
            }

            surface = GetOrAdd<NavMeshSurface>(navigation.gameObject);
            surface.agentTypeID = NpcSimulationPolicy.AgentTypeId;
            surface.collectObjects = CollectObjects.All;
            surface.layerMask = ~0;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.defaultArea = NpcSimulationPolicy.WalkableAreaIndex;
            surface.overrideVoxelSize = true;
            surface.voxelSize = VillageNavMeshBaker.VoxelSize;
            surface.overrideTileSize = true;
            surface.tileSize = VillageNavMeshBaker.TileSize;
            surface.minRegionArea = VillageNavMeshBaker.MinRegionArea;
            surface.buildHeightMesh = VillageNavMeshBaker.BuildHeightMesh;
            surface.navMeshData = null;

            loader = GetOrAdd<VillageNavMeshLoader>(navigation.gameObject);
            SetReference(loader, "surface", surface);

            registry = GetOrAdd<LocationRegistryScene>(navigation.gameObject);
            ConfigureLocationRegistry(registry, root);
            return navigation;
        }

        private static void ConfigureLocationRegistry(LocationRegistryScene registry, Transform root)
        {
            var serialized = new SerializedObject(registry);
            var locations = serialized.FindProperty("locations");
            var anchors = serialized.FindProperty("anchors");
            if (locations == null || anchors == null)
            {
                throw new InvalidOperationException("LocationRegistryScene serialized lists are missing.");
            }

            locations.arraySize = LocationSpecs.Length;
            for (var index = 0; index < LocationSpecs.Length; index++)
            {
                var element = locations.GetArrayElementAtIndex(index);
                element.FindPropertyRelative("locationId").stringValue = LocationSpecs[index].Id;
                element.FindPropertyRelative("category").enumValueIndex = (int)LocationSpecs[index].Category;
            }

            anchors.arraySize = AnchorSpecs.Length;
            for (var index = 0; index < AnchorSpecs.Length; index++)
            {
                var spec = AnchorSpecs[index];
                var anchor = FindTransform(root, spec.Path);
                if (anchor == null)
                {
                    throw new InvalidOperationException("Approved anchor Transform is missing: " + spec.Path);
                }

                var element = anchors.GetArrayElementAtIndex(index);
                element.FindPropertyRelative("anchorId").stringValue = spec.Id;
                element.FindPropertyRelative("locationId").stringValue = spec.LocationId;
                element.FindPropertyRelative("kind").enumValueIndex = (int)spec.Kind;
                element.FindPropertyRelative("anchor").objectReferenceValue = anchor;
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(registry);
        }

        private static NpcSimulationCoordinator EnsureNpcsRoot(
            Transform root,
            GameObject prefab,
            NpcNavigationConfig config,
            WorldBootstrap worldRuntime,
            LocationRegistryScene registry,
            VillageNavMeshLoader loader)
        {
            var npcs = FindTransform(root, NpcsRootPath);
            if (npcs == null)
            {
                npcs = new GameObject("Npcs").transform;
                npcs.SetParent(root, false);
            }

            var coordinator = GetOrAdd<NpcSimulationCoordinator>(npcs.gameObject);
            var existingInstance = npcs.Find("FarmerMira");
            GameObject agentObject;
            if (existingInstance == null)
            {
                agentObject = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                agentObject.name = "FarmerMira";
                agentObject.transform.SetParent(npcs, false);
            }
            else
            {
                agentObject = existingInstance.gameObject;
            }

            var initialAnchor = FindTransform(root, FarmFieldWorkPath);
            if (initialAnchor != null)
            {
                agentObject.transform.SetPositionAndRotation(initialAnchor.position, initialAnchor.rotation);
            }

            var agent = agentObject.GetComponent<NpcRuntimeAgent>();
            var runtime = agentObject.GetComponent<NpcNavigationRuntime>();
            if (agent == null || runtime == null)
            {
                throw new InvalidOperationException("Instantiated NPC prefab lacks NpcRuntimeAgent/NpcNavigationRuntime.");
            }

            SetReference(runtime, "config", config);
            SetReference(runtime, "registryScene", registry);
            SetReference(runtime, "navMeshLoader", loader);
            SetReference(runtime, "worldRuntime", worldRuntime);
            SetReference(runtime, "motor", agent.Motor);
            SetReference(runtime, "animationDriver", agent.AnimationDriver);

            SetReference(coordinator, "worldRuntime", worldRuntime);
            SetReference(coordinator, "locationRegistry", registry);
            SetReference(coordinator, "navMeshLoader", loader);
            SetReference(coordinator, "navigationConfig", config);
            var serialized = new SerializedObject(coordinator);
            var agents = serialized.FindProperty("npcAgents");
            agents.arraySize = 1;
            agents.GetArrayElementAtIndex(0).objectReferenceValue = agent;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(coordinator);
            EditorUtility.SetDirty(runtime);
            return coordinator;
        }

        private static void EnsureDebugPanel(Transform root, NpcSimulationCoordinator coordinator, LocationRegistryScene registry)
        {
            var debugCanvas = FindTransform(root, "Village/DebugCanvas") as RectTransform;
            if (debugCanvas == null)
            {
                throw new InvalidOperationException("Village/DebugCanvas missing.");
            }

            var referenceText = FindTransform(root, "Village/DebugCanvas/RuntimePanel/AuthoritativeStatus")?.GetComponent<TMP_Text>();
            if (referenceText == null)
            {
                throw new InvalidOperationException("RuntimePanel/AuthoritativeStatus TMP reference is missing.");
            }

            var panel = EnsureUiObject(debugCanvas, "NpcNavigationPanel", typeof(CanvasRenderer), typeof(Image), typeof(NpcNavigationDebugView));
            panel.anchorMin = new Vector2(1f, 1f);
            panel.anchorMax = new Vector2(1f, 1f);
            panel.pivot = new Vector2(1f, 1f);
            panel.anchoredPosition = new Vector2(-24f, -24f);
            panel.sizeDelta = new Vector2(620f, 210f);
            var panelImage = panel.GetComponent<Image>();
            panelImage.color = new Color(0.08f, 0.09f, 0.10f, 0.92f);
            panelImage.raycastTarget = true;

            var header = EnsureText(panel, "Header", new Vector2(18f, -12f), new Vector2(584f, 24f), 18f, referenceText);
            header.text = "NPC NAVIGATION | DEVELOPMENT DEBUG";
            var status = EnsureText(panel, "Status", new Vector2(18f, -38f), new Vector2(584f, 24f), 14f, referenceText);
            var target = EnsureText(panel, "Target", new Vector2(18f, -62f), new Vector2(584f, 42f), 13f, referenceText);

            var previous = EnsureButton(panel, "PreviousAnchorButton", "Prev Anchor", new Vector2(18f, -114f), new Vector2(112f, 32f), referenceText);
            var next = EnsureButton(panel, "NextAnchorButton", "Next Anchor", new Vector2(140f, -114f), new Vector2(112f, 32f), referenceText);
            var move = EnsureButton(panel, "MoveButton", "Move", new Vector2(262f, -114f), new Vector2(112f, 32f), referenceText);
            var cancel = EnsureButton(panel, "CancelButton", "Cancel", new Vector2(384f, -114f), new Vector2(112f, 32f), referenceText);
            var route = EnsureButton(panel, "TestRouteButton", "Run Test Route", new Vector2(18f, -158f), new Vector2(220f, 32f), referenceText);
            var reset = EnsureButton(panel, "ResetTestRouteButton", "Reset Test Route", new Vector2(250f, -158f), new Vector2(220f, 32f), referenceText);

            var view = panel.GetComponent<NpcNavigationDebugView>();
            SetReference(view, "coordinator", coordinator);
            SetReference(view, "locationRegistry", registry);
            SetReference(view, "statusText", status);
            SetReference(view, "targetText", target);
            SetReference(view, "previousAnchorButton", previous);
            SetReference(view, "nextAnchorButton", next);
            SetReference(view, "moveButton", move);
            SetReference(view, "cancelButton", cancel);
            SetReference(view, "testRouteButton", route);
            SetReference(view, "resetTestRouteButton", reset);
            EditorUtility.SetDirty(view);
        }

        private static RectTransform EnsureUiObject(RectTransform parent, string name, params Type[] componentTypes)
        {
            var existing = parent.Find(name);
            GameObject go;
            if (existing == null)
            {
                var allTypes = componentTypes.Concat(new[] { typeof(RectTransform) }).Distinct().ToArray();
                go = new GameObject(name, allTypes);
                var rect = go.GetComponent<RectTransform>();
                rect.SetParent(parent, false);
                return rect;
            }

            go = existing.gameObject;
            foreach (var type in componentTypes)
            {
                if (go.GetComponent(type) == null)
                {
                    go.AddComponent(type);
                }
            }

            return go.GetComponent<RectTransform>();
        }

        private static TMP_Text EnsureText(RectTransform parent, string name, Vector2 position, Vector2 size,
            float fontSize, TMP_Text referenceText)
        {
            var rect = EnsureUiObject(parent, name, typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            var text = rect.GetComponent<TextMeshProUGUI>();
            text.font = referenceText.font;
            text.fontSize = fontSize;
            text.color = new Color(0.88f, 0.82f, 0.68f, 1f);
            text.raycastTarget = false;
            text.alignment = TextAlignmentOptions.Left;
            text.enableWordWrapping = true;
            return text;
        }

        private static Button EnsureButton(RectTransform parent, string name, string label,
            Vector2 position, Vector2 size, TMP_Text referenceText)
        {
            var rect = EnsureUiObject(parent, name, typeof(CanvasRenderer), typeof(Image), typeof(Button));
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            var image = rect.GetComponent<Image>();
            image.color = new Color(0.28f, 0.22f, 0.12f, 0.95f);
            var button = rect.GetComponent<Button>();
            button.targetGraphic = image;
            var labelText = EnsureText(rect, "Label", Vector2.zero, size, 13f, referenceText);
            labelText.text = label;
            labelText.alignment = TextAlignmentOptions.Center;
            labelText.enableWordWrapping = false;
            labelText.rectTransform.anchorMin = Vector2.zero;
            labelText.rectTransform.anchorMax = Vector2.one;
            labelText.rectTransform.offsetMin = Vector2.zero;
            labelText.rectTransform.offsetMax = Vector2.zero;
            return button;
        }

        private static AnimationClip FindCharacterClip(string suffix)
        {
            return AssetDatabase.LoadAllAssetsAtPath(CharacterPath)
                .OfType<AnimationClip>()
                .FirstOrDefault(clip => !clip.name.StartsWith("__preview__", StringComparison.Ordinal) &&
                                        clip.name.EndsWith(suffix, StringComparison.Ordinal));
        }

        private static AnimationClip CreateOrReplaceLoopedClip(AnimationClip source, string path, string clipName)
        {
            var existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            AnimationClip target;
            if (existing == null)
            {
                target = UnityEngine.Object.Instantiate(source);
                target.name = clipName;
                AssetDatabase.CreateAsset(target, path);
            }
            else
            {
                EditorUtility.CopySerialized(source, existing);
                existing.name = clipName;
                target = existing;
            }

            var settings = AnimationUtility.GetAnimationClipSettings(target);
            settings.loopTime = true;
            AnimationUtility.SetAnimationClipSettings(target, settings);
            EditorUtility.SetDirty(target);
            return target;
        }

        private static T GetOrAdd<T>(GameObject gameObject) where T : Component
        {
            var component = gameObject.GetComponent<T>();
            return component != null ? component : gameObject.AddComponent<T>();
        }

        private static void SetReference(UnityEngine.Object target, string propertyName, UnityEngine.Object value)
        {
            var serialized = new SerializedObject(target);
            var property = serialized.FindProperty(propertyName);
            if (property == null)
            {
                throw new InvalidOperationException($"{target.GetType().Name}.{propertyName} is not serialized.");
            }

            property.objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetFloat(SerializedObject serialized, string propertyName, float value)
        {
            var property = serialized.FindProperty(propertyName);
            if (property == null)
            {
                throw new InvalidOperationException(propertyName + " is not serialized.");
            }

            property.floatValue = value;
        }

        private static void SetInt(SerializedObject serialized, string propertyName, int value)
        {
            var property = serialized.FindProperty(propertyName);
            if (property == null)
            {
                throw new InvalidOperationException(propertyName + " is not serialized.");
            }

            property.intValue = value;
        }

        private static void SetString(SerializedObject serialized, string propertyName, string value)
        {
            var property = serialized.FindProperty(propertyName);
            if (property == null)
            {
                throw new InvalidOperationException(propertyName + " is not serialized.");
            }

            property.stringValue = value;
        }

        private static Transform FindTransform(Transform root, string path)
        {
            if (root == null)
            {
                return null;
            }

            var parts = path.Split('/');
            if (parts.Length == 0 || !string.Equals(root.name, parts[0], StringComparison.Ordinal))
            {
                return null;
            }

            var current = root;
            for (var index = 1; index < parts.Length && current != null; index++)
            {
                current = current.Find(parts[index]);
            }

            return current;
        }

        private static void EnsureFolder(string assetPath)
        {
            var parts = assetPath.Split('/');
            var current = parts[0];
            for (var index = 1; index < parts.Length; index++)
            {
                var next = current + "/" + parts[index];
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, parts[index]);
                }

                current = next;
            }
        }
    }
}



