using System;
using System.Collections;
using Hearthvale.Presentation.Navigation;
using Hearthvale.Presentation.Npc;
using Hearthvale.Presentation.Player;
using Hearthvale.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Hearthvale.Tests.PlayMode
{
    internal static class NpcNavigationPlayModeTestSupport
    {
        private const string VillageScenePath = "Assets/_Project/Scenes/Village.unity";
        private const string TestHostSceneName = "NpcNavigationTestHost";

        internal static void DisableAllRoutineDriversExceptMira()
        {
            var coordinator = UnityEngine.Object.FindFirstObjectByType<NpcSimulationCoordinator>();
            if (coordinator == null) return;
            for (var i = 1; i < coordinator.Agents.Count; i++)
            {
                var driver = coordinator.Agents[i]?.GetComponent<NpcRoutineDriver>();
                if (driver != null) driver.enabled = false;
            }
        }

        internal static void EnableOnlyRoutineDriver(string agentName)
        {
            var coordinator = UnityEngine.Object.FindFirstObjectByType<NpcSimulationCoordinator>();
            if (coordinator == null) return;
            for (var i = 0; i < coordinator.Agents.Count; i++)
            {
                var agent = coordinator.Agents[i];
                var driver = agent?.GetComponent<NpcRoutineDriver>();
                if (driver != null) driver.enabled = agent.name == agentName;
            }
        }

        internal static void DisableAgentCharacterControllersExcept(string agentName)
        {
            var coordinator = UnityEngine.Object.FindFirstObjectByType<NpcSimulationCoordinator>();
            if (coordinator == null) return;
            for (var i = 0; i < coordinator.Agents.Count; i++)
            {
                var agent = coordinator.Agents[i];
                if (agent == null || agent.name == agentName) continue;
                var cc = agent.GetComponent<CharacterController>();
                if (cc != null) cc.enabled = false;
            }
        }

        internal static void RestoreAllRoutineDrivers()
        {
            var coordinator = UnityEngine.Object.FindFirstObjectByType<NpcSimulationCoordinator>();
            if (coordinator == null) return;
            for (var i = 0; i < coordinator.Agents.Count; i++)
            {
                var driver = coordinator.Agents[i]?.GetComponent<NpcRoutineDriver>();
                if (driver != null) driver.enabled = true;
            }
        }

        internal static void DisableNewAgentCharacterControllers()
        {
            var coordinator = UnityEngine.Object.FindFirstObjectByType<NpcSimulationCoordinator>();
            if (coordinator == null) return;
            for (var i = 1; i < coordinator.Agents.Count; i++)
            {
                var cc = coordinator.Agents[i]?.GetComponent<CharacterController>();
                if (cc != null) cc.enabled = false;
            }
        }

        public static VillageNpcContext InspectVillage()
        {
            var scene = SceneManager.GetSceneByPath(VillageScenePath);
            Assert.That(scene.IsValid() && scene.isLoaded, Is.True);
            var root = scene.GetRootGameObjects()[0].transform;
            var npcs = root.Find("Npcs");
            var navigation = root.Find("Navigation");
            var panel = root.Find("DebugCanvas/NpcNavigationPanel");
            Assert.That(npcs, Is.Not.Null);
            Assert.That(navigation, Is.Not.Null);
            Assert.That(panel, Is.Not.Null);
            var coordinator = npcs.GetComponent<NpcSimulationCoordinator>();
            var agent = npcs.Find("FarmerMira").GetComponent<NpcRuntimeAgent>();
            var runtime = agent.NavigationRuntime;
            var loader = navigation.GetComponent<VillageNavMeshLoader>();
            var worldRuntime = root.Find("WorldRuntime").GetComponent<WorldBootstrap>();
            var animator = agent.GetComponentInChildren<Animator>(true);
            var animationDriver = agent.AnimationDriver;
            var initialAnchor = root.Find("Landmarks/Farm/Anchors/FarmFieldWork");
            var debugView = panel.GetComponent<NpcNavigationDebugView>();
            Assert.That(coordinator, Is.Not.Null);
            Assert.That(agent, Is.Not.Null);
            Assert.That(runtime, Is.Not.Null);
            Assert.That(loader, Is.Not.Null);
            Assert.That(worldRuntime, Is.Not.Null);
            Assert.That(animator, Is.Not.Null);
            Assert.That(animationDriver, Is.Not.Null);
            Assert.That(initialAnchor, Is.Not.Null);
            Assert.That(debugView, Is.Not.Null);
            return new VillageNpcContext(root, coordinator, agent, runtime, loader, worldRuntime,
                animator, animationDriver, initialAnchor, panel, debugView);
        }

        public static IEnumerator WaitUntil(Func<bool> condition, float timeoutSeconds)
        {
            var deadline = Time.realtimeSinceStartup + timeoutSeconds;
            while (!condition() && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }
        }

        public static IEnumerator ReloadVillageForMeasurement()
        {
            yield return UnloadVillageIfLoaded();
            var operation = SceneManager.LoadSceneAsync(VillageScenePath, LoadSceneMode.Single);
            Assert.That(operation, Is.Not.Null);
            yield return operation;
            yield return null;
            yield return null;
        }

        public static IEnumerator UnloadVillageIfLoaded()
        {
            var scene = SceneManager.GetSceneByPath(VillageScenePath);
            if (!scene.IsValid() || !scene.isLoaded)
            {
                yield break;
            }

            if (SceneManager.sceneCount == 1)
            {
                var host = SceneManager.CreateScene(TestHostSceneName);
                SceneManager.SetActiveScene(host);
            }

            var operation = SceneManager.UnloadSceneAsync(scene);
            if (operation != null)
            {
                yield return operation;
            }
        }

        internal static PlayerController FindPlayer(VillageNpcContext context)
        {
            var player = context.Root.Find("Player");
            Assert.That(player, Is.Not.Null, "Village/Player");
            var controller = player.GetComponent<PlayerController>();
            Assert.That(controller, Is.Not.Null, "PlayerController");
            return controller;
        }

        /// <summary>
        /// 7.1 migration helper: places the player inside talk distance of the NPC's current
        /// position so a dialogue submit is immediate and never starts the automatic approach.
        /// Call it right before every submit (the NPC may have walked since the last submit).
        /// </summary>
        internal static void PlacePlayerWithinTalkDistance(VillageNpcContext context, NpcRuntimeAgent agent, float offsetMeters = 1.5f)
        {
            var controller = FindPlayer(context);
            Assert.That(agent, Is.Not.Null);
            var npcPosition = agent.transform.position;
            var playerTransform = controller.transform;
            var target = new Vector3(npcPosition.x + offsetMeters, playerTransform.position.y, npcPosition.z);
            playerTransform.position = target;
            Physics.SyncTransforms();
            controller.InputReader.ClearCachedInput();
            Assert.That(
                ApproachDockingMath.IsWithinTalkDistance(playerTransform.position, agent.transform.position, 2.5f),
                Is.True,
                "helper must place the player within talk distance of " + agent.name);
        }

        public static float HorizontalDistance(Vector3 left, Vector3 right)
        {
            var delta = right - left;
            delta.y = 0f;
            return delta.magnitude;
        }

        public sealed class VillageNpcContext
        {
            public VillageNpcContext(Transform root, NpcSimulationCoordinator coordinator, NpcRuntimeAgent agent,
                NpcNavigationRuntime runtime, VillageNavMeshLoader loader, WorldBootstrap worldRuntime,
                Animator animator, NpcAnimationDriver animationDriver, Transform initialAnchor,
                Transform panel, NpcNavigationDebugView debugView)
            {
                Root = root;
                Coordinator = coordinator;
                Agent = agent;
                Runtime = runtime;
                Loader = loader;
                WorldRuntime = worldRuntime;
                Animator = animator;
                AnimationDriver = animationDriver;
                InitialAnchor = initialAnchor;
                Panel = panel;
                DebugView = debugView;
            }

            public Transform Root { get; }
            public NpcSimulationCoordinator Coordinator { get; }
            public NpcRuntimeAgent Agent { get; }
            public NpcNavigationRuntime Runtime { get; }
            public VillageNavMeshLoader Loader { get; }
            public WorldBootstrap WorldRuntime { get; }
            public WorldRuntimeSession Session => WorldRuntime.Session;
            public Animator Animator { get; }
            public NpcAnimationDriver AnimationDriver { get; }
            public Transform InitialAnchor { get; }
            public Transform Panel { get; }
            public NpcNavigationDebugView DebugView { get; }
        }
    }
}
