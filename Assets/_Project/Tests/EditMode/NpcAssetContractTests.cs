using System;
using System.Linq;
using Hearthvale.Agents;
using Hearthvale.Presentation.Navigation;
using Hearthvale.Presentation.Npc;
using Hearthvale.Presentation.Player;
using Hearthvale.Editor.Navigation;
using NUnit.Framework;
using TMPro;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace Hearthvale.Tests.EditMode
{
    public sealed class NpcAssetContractTests
    {
        private const string CharacterPath = "Assets/ThirdParty/Quaternius/UltimateAnimatedCharacterPack/Models/Worker_Female.fbx";
        private const string PrefabPath = "Assets/_Project/Prefabs/Npcs/Npc_Farmer_Mira.prefab";
        private const string ConfigPath = "Assets/_Project/Configs/NpcNavigationConfig.asset";
        private const string DefinitionPath = "Assets/_Project/Configs/Npcs/Npc_Farmer_Mira.asset";
        private const string RoutineConfigPath = "Assets/_Project/Configs/Npcs/NpcRoutine_Farmer_Mira.asset";
        private const string OwenRoutineConfigPath = "Assets/_Project/Configs/Npcs/NpcRoutine_TavernKeeper_Owen.asset";
        private const string VillageScenePath = "Assets/_Project/Scenes/Village.unity";

        private Scene _scene;
        private bool _openedByTest;

        [SetUp]
        public void OpenVillageIfNeeded()
        {
            var existing = SceneManager.GetSceneByPath(VillageScenePath);
            if (existing.IsValid() && existing.isLoaded)
            {
                _scene = existing;
                _openedByTest = false;
            }
            else
            {
                _scene = EditorSceneManager.OpenScene(VillageScenePath, OpenSceneMode.Additive);
                _openedByTest = true;
            }
        }

        [TearDown]
        public void CloseVillageIfNeeded()
        {
            if (_openedByTest && _scene.IsValid() && _scene.isLoaded)
            {
                EditorSceneManager.CloseScene(_scene, true);
            }
        }

        [Test]
        public void WorkerFemaleUsesGenericAvatarAndProjectOwnedUrpMaterials()
        {
            var importer = AssetImporter.GetAtPath(CharacterPath) as ModelImporter;
            Assert.That(importer, Is.Not.Null);
            Assert.That(importer.animationType, Is.EqualTo(ModelImporterAnimationType.Generic));
            Assert.That(importer.avatarSetup, Is.EqualTo(ModelImporterAvatarSetup.CreateFromThisModel));
            Assert.That(importer.materialImportMode, Is.EqualTo(ModelImporterMaterialImportMode.None));

            var model = AssetDatabase.LoadAssetAtPath<GameObject>(CharacterPath);
            Assert.That(model, Is.Not.Null);
            var instance = UnityEngine.Object.Instantiate(model);
            try
            {
                var animator = instance.GetComponentInChildren<Animator>(true);
                var renderer = instance.GetComponentInChildren<SkinnedMeshRenderer>(true);
                Assert.That(animator, Is.Not.Null);
                Assert.That(animator.avatar, Is.Not.Null);
                Assert.That(animator.avatar.isValid, Is.True);
                Assert.That(animator.avatar.isHuman, Is.False);
                Assert.That(renderer, Is.Not.Null);
                Assert.That(renderer.sharedMaterials, Has.Length.EqualTo(7));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(instance);
            }

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            Assert.That(prefab, Is.Not.Null);
            var prefabRenderer = prefab.GetComponentInChildren<SkinnedMeshRenderer>(true);
            Assert.That(prefabRenderer, Is.Not.Null);
            Assert.That(prefabRenderer.sharedMaterials, Has.Length.EqualTo(7));
            foreach (var material in prefabRenderer.sharedMaterials)
            {
                Assert.That(material, Is.Not.Null);
                Assert.That(material.shader.name, Is.EqualTo("Universal Render Pipeline/Lit"));
                Assert.That(AssetDatabase.GetAssetPath(material), Does.StartWith("Assets/_Project/Materials/Npc/"));
            }
            var idle = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/_Project/Animations/Npc/Farmer_Idle.anim");
            var walk = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/_Project/Animations/Npc/Farmer_Walk.anim");
            Assert.That(idle, Is.Not.Null);
            Assert.That(walk, Is.Not.Null);
            Assert.That(AnimationUtility.GetAnimationClipSettings(idle).loopTime, Is.True);
            Assert.That(AnimationUtility.GetAnimationClipSettings(walk).loopTime, Is.True);

            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>("Assets/_Project/Animations/Npc/FarmerLocomotion.controller");
            Assert.That(controller, Is.Not.Null);
            Assert.That(controller.parameters.Any(p => p.name == "Speed" && p.type == AnimatorControllerParameterType.Float), Is.True);
        }

        [Test]
        public void NavigationConfigAndDefinitionMatchApprovedStartValues()
        {
            var config = AssetDatabase.LoadAssetAtPath<NpcNavigationConfig>(ConfigPath);
            Assert.That(config, Is.Not.Null);
            Assert.That(config.TryValidate(out var error), Is.True, error);
            Assert.That(config.WalkSpeed, Is.EqualTo(2.1f).Within(0.0001f));
            Assert.That(config.MaxSubstepSeconds, Is.EqualTo(0.05f).Within(0.0001f));
            Assert.That(config.MaxSimulationSecondsPerFrame, Is.EqualTo(5f).Within(0.0001f));
            Assert.That(config.CornerSwitchTolerance, Is.EqualTo(0.05f).Within(0.0001f));
            Assert.That(config.NavMeshSampleDistance, Is.EqualTo(0.30f).Within(0.0001f));
            Assert.That(config.MaxHorizontalDeviation, Is.EqualTo(0.15f).Within(0.0001f));
            Assert.That(config.MaxVerticalDeviation, Is.EqualTo(0.20f).Within(0.0001f));
            Assert.That(config.ControllerRadius, Is.EqualTo(0.32f).Within(0.0001f));
            Assert.That(config.ControllerHeight, Is.EqualTo(1.8f).Within(0.0001f));

            var definition = AssetDatabase.LoadAssetAtPath<NpcDefinitionAsset>(DefinitionPath);
            Assert.That(definition, Is.Not.Null);
            Assert.That(definition.TryCreateDefinition(out var parsed, out var definitionError), Is.True, definitionError);
            Assert.That(parsed.Id.Value, Is.EqualTo("npc.farmer.mira"));
            Assert.That(parsed.Occupation, Is.EqualTo(NpcOccupation.Farmer));
            Assert.That(parsed.InitialAnchorId.Value, Is.EqualTo("anchor.farm.field_work"));
        }

        private static Transform FindDescendant(Transform root, string name)
        {
            var transforms = root.GetComponentsInChildren<Transform>(true);
            for (var index = 0; index < transforms.Length; index++)
            {
                if (string.Equals(transforms[index].name, name, StringComparison.Ordinal))
                {
                    return transforms[index];
                }
            }

            return null;
        }

        [Test]
        public void RoutineConfigMatchesApprovedNeedsUtilityAndSceneBindings()
        {
            var routineConfig = AssetDatabase.LoadAssetAtPath<NpcRoutineConfigAsset>(RoutineConfigPath);
            Assert.That(routineConfig, Is.Not.Null);
            Assert.That(routineConfig.TryCreateDefinition(out var definition, out var error), Is.True, error);
            Assert.That(definition.InitialNeeds.Fatigue, Is.EqualTo(10f).Within(0.0001f));
            Assert.That(definition.InitialNeeds.Social, Is.EqualTo(60f).Within(0.0001f));
            Assert.That(definition.LeaveEnterFatigueThreshold, Is.EqualTo(80f).Within(0.0001f));
            Assert.That(definition.LeaveReturnFatigueThreshold, Is.EqualTo(40f).Within(0.0001f));
            Assert.That(definition.MaxLeaveAbsenceHours, Is.EqualTo(4f).Within(0.0001f));
            Assert.That(definition.Activities.Count, Is.EqualTo(4));

            AssertActivity(definition, NpcActivityKind.Work, 8, 17, 8f, -7f, 60f, -20f, -10f, "anchor.farm.field_work", null, null);
            AssertActivity(definition, NpcActivityKind.TavernSocial, 17, 22, 0f, 20f, 20f, 0f, 100f,
                "anchor.tavern.seating_01,anchor.tavern.seating_02", "anchor.tavern.entrance", "anchor.tavern.entrance");
            AssertActivity(definition, NpcActivityKind.HomeRest, 17, 8, -3.5f, 0f, 25f, 15f, 0f,
                "anchor.farm.house_entrance", null, null);
            AssertActivity(definition, NpcActivityKind.LeaveRest, 8, 17, -20f, 0f, 25f, 100f, 0f,
                "anchor.farm.house_entrance", null, null);

            var root = _scene.GetRootGameObjects().Single().transform;
            var registry = root.GetComponentInChildren<LocationRegistryScene>(true);
            Assert.That(registry, Is.Not.Null);
            Assert.That(registry.TryRebuild(out var registryError), Is.True, registryError);
            Assert.That(routineConfig.TryValidateAnchors(registry, out var anchorError), Is.True, anchorError);

            var agent = root.GetComponentInChildren<NpcRuntimeAgent>(true);
            Assert.That(agent, Is.Not.Null);
            var driver = agent.GetComponent<NpcRoutineDriver>();
            Assert.That(driver, Is.Not.Null);
            Assert.That(root.GetComponentsInChildren<NpcRoutineDriver>(true), Has.Length.EqualTo(5));
            var needsTextField = root.Find("DebugCanvas/NpcNavigationPanel/Needs");
            var activityTextField = root.Find("DebugCanvas/NpcNavigationPanel/Activity");
            Assert.That(needsTextField, Is.Not.Null);
            Assert.That(activityTextField, Is.Not.Null);
            Assert.That(needsTextField.GetComponent<TMP_Text>(), Is.Not.Null);
            Assert.That(activityTextField.GetComponent<TMP_Text>(), Is.Not.Null);
        }

        private static void AssertActivity(
            NpcNeedsUtilityDefinition definition,
            NpcActivityKind kind,
            int startHour,
            int endHour,
            float fatigueRate,
            float socialRate,
            float baseUtility,
            float fatigueWeight,
            float socialWeight,
            string targets,
            string fallback,
            string approach = null,
            int startMinute = 0,
            int endMinute = 0,
            bool enabled = true)
        {
            Assert.That(definition.TryGetActivity(kind, out var activity), Is.True);
            Assert.That(activity.StartHour, Is.EqualTo(startHour));
            Assert.That(activity.EndHour, Is.EqualTo(endHour));
            Assert.That(activity.StartMinute, Is.EqualTo(startMinute));
            Assert.That(activity.EndMinute, Is.EqualTo(endMinute));
            Assert.That(activity.IsEnabled, Is.EqualTo(enabled));
            Assert.That(activity.FatigueRatePerHour, Is.EqualTo(fatigueRate).Within(0.0001f));
            Assert.That(activity.SocialRatePerHour, Is.EqualTo(socialRate).Within(0.0001f));
            Assert.That(activity.BaseUtility, Is.EqualTo(baseUtility).Within(0.0001f));
            Assert.That(activity.FatigueUtilityWeight, Is.EqualTo(fatigueWeight).Within(0.0001f));
            Assert.That(activity.SocialDeficitUtilityWeight, Is.EqualTo(socialWeight).Within(0.0001f));
            var actualTargets = string.Join(",", activity.Targets.Select(target => target.Value));
            Assert.That(actualTargets, Is.EqualTo(targets));
            Assert.That(activity.FallbackTarget?.Value, Is.EqualTo(fallback));
            Assert.That(activity.ApproachTarget?.Value, Is.EqualTo(approach));
        }

        [Test]
        public void OwenRoutineConfigUsesSixteenToTwoThirtyAndDisablesSocial()
        {
            var routineConfig = AssetDatabase.LoadAssetAtPath<NpcRoutineConfigAsset>(OwenRoutineConfigPath);
            Assert.That(routineConfig, Is.Not.Null);
            Assert.That(routineConfig.TryCreateDefinition(out var definition, out var error), Is.True, error);
            AssertActivity(definition, NpcActivityKind.Work, 16, 2, 8f, -7f, 60f, -20f, -10f,
                "anchor.tavern.keeper_post", null, null, 0, 30);
            AssertActivity(definition, NpcActivityKind.TavernSocial, 17, 22, 0f, 20f, 20f, 0f, 100f,
                "anchor.tavern.seating_01,anchor.tavern.seating_02", "anchor.tavern.entrance",
                "anchor.tavern.entrance", 0, 0, enabled: false);
            AssertActivity(definition, NpcActivityKind.HomeRest, 2, 16, -3.5f, 0f, 25f, 15f, 0f,
                "anchor.tavern.keeper_door", null, null, 30, 0);
            AssertActivity(definition, NpcActivityKind.LeaveRest, 16, 2, -20f, 0f, 25f, 100f, 0f,
                "anchor.tavern.keeper_door", null, null, 0, 30);
        }

        [Test]
        public void FarmerPrefabHasNpcOnlyRuntimeContractsAndAnimatorSettings()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            Assert.That(prefab, Is.Not.Null);
            var root = prefab;
            Assert.That(root.transform.localScale, Is.EqualTo(Vector3.one));
            Assert.That(root.GetComponentsInChildren<CharacterController>(true), Has.Length.EqualTo(1));
            Assert.That(root.GetComponent<NpcMotor>(), Is.Not.Null);
            Assert.That(root.GetComponent<NpcAnimationDriver>(), Is.Not.Null);
            Assert.That(root.GetComponent<NpcNavigationRuntime>(), Is.Not.Null);
            Assert.That(root.GetComponent<NpcRuntimeAgent>(), Is.Not.Null);
            Assert.That(root.GetComponentsInChildren<NavMeshAgent>(true), Is.Empty);
            Assert.That(root.GetComponentsInChildren<Rigidbody>(true), Is.Empty);
            var visual = root.transform.Find("Visual");
            Assert.That(visual, Is.Not.Null);
            Assert.That(Quaternion.Angle(visual.localRotation, Quaternion.Euler(0f, VillageNpcInstaller.VisualYawOffsetDegrees, 0f)),
                Is.LessThan(0.01f), "Worker_Female visual axis must be calibrated on the Visual child.");
            Assert.That(root.transform.localRotation, Is.EqualTo(Quaternion.identity), "Visual axis calibration must not pollute the logical NPC root.");

            // Worker_Female mesh forward is +Z in its own model space: left foot at -X, toes and knee pole targets toward +Z.
            // Verify the geometry so VisualYawOffsetDegrees stays grounded in the model axis instead of a transform-only guess.
            var leftFoot = FindDescendant(visual, "Foot.L");
            var rightFoot = FindDescendant(visual, "Foot.R");
            var leftToe = FindDescendant(visual, "Foot.L_end");
            Assert.That(leftFoot, Is.Not.Null, "Worker_Female Foot.L is missing.");
            Assert.That(rightFoot, Is.Not.Null, "Worker_Female Foot.R is missing.");
            Assert.That(leftToe, Is.Not.Null, "Worker_Female Foot.L_end is missing.");
            var leftFootLocal = visual.InverseTransformPoint(leftFoot.position);
            var rightFootLocal = visual.InverseTransformPoint(rightFoot.position);
            var leftToeLocal = visual.InverseTransformPoint(leftToe.position);
            Assert.That(leftFootLocal.x, Is.LessThan(rightFootLocal.x),
                "Worker_Female left foot must be on the -X side when facing +Z.");
            var toeForward = Vector3.ProjectOnPlane(leftToeLocal - leftFootLocal, Vector3.up).normalized;
            Assert.That(Vector3.Dot(toeForward, Vector3.forward), Is.GreaterThan(0.9f),
                "Worker_Female toe direction must point toward +Z in Visual space.");
            Assert.That(VillageNpcInstaller.VisualYawOffsetDegrees, Is.EqualTo(0f).Within(0.01f),
                "Worker_Female faces +Z, so the Visual child must keep identity yaw relative to the logical root.");
            Assert.That(root.GetComponentsInChildren<PlayerController>(), Is.Empty);
            Assert.That(root.GetComponentsInChildren<PlayerInputReader>(), Is.Empty);
            Assert.That(root.GetComponentsInChildren<Camera>(true), Is.Empty);

            var animator = root.GetComponentInChildren<Animator>(true);
            Assert.That(animator, Is.Not.Null);
            Assert.That(animator.applyRootMotion, Is.False);
            Assert.That(animator.updateMode, Is.EqualTo(AnimatorUpdateMode.Normal));
            Assert.That(animator.cullingMode, Is.EqualTo(AnimatorCullingMode.AlwaysAnimate));
            Assert.That(animator.avatar, Is.Not.Null);
            Assert.That(animator.avatar.isValid, Is.True);
        }

        [Test]
        public void FormalSceneContainsUniqueLocalNavigationAndNpcAssembly()
        {
            var root = _scene.GetRootGameObjects().Single().transform;
            Assert.That(root.GetComponentsInChildren<NpcSimulationCoordinator>(true), Has.Length.EqualTo(1));
            Assert.That(root.GetComponentsInChildren<NpcRuntimeAgent>(true), Has.Length.EqualTo(5));
            Assert.That(root.GetComponentsInChildren<NpcNavigationRuntime>(true), Has.Length.EqualTo(5));
            Assert.That(root.GetComponentsInChildren<LocationRegistryScene>(true), Has.Length.EqualTo(1));
            Assert.That(root.GetComponentsInChildren<VillageNavMeshLoader>(true), Has.Length.EqualTo(1));
            Assert.That(root.GetComponentsInChildren<NavMeshSurface>(true), Has.Length.EqualTo(1));
            var surface = root.GetComponentInChildren<NavMeshSurface>(true);
            Assert.That(surface.agentTypeID, Is.EqualTo(NpcSimulationPolicy.AgentTypeId));
            Assert.That(surface.navMeshData, Is.Null, "Scene must not serialize a reference to ignored local NavMeshData.");
            Assert.That(root.GetComponentsInChildren<NavMeshLink>(true), Is.Empty);
            Assert.That(root.GetComponentsInChildren<NavMeshModifier>(true), Is.Empty);
            Assert.That(root.GetComponentsInChildren<NavMeshModifierVolume>(true), Is.Empty);
        }
    }
}
