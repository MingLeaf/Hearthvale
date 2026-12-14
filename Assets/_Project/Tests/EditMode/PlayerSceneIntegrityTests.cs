using System.Linq;
using Hearthvale.Presentation;
using Hearthvale.Presentation.Player;
using Hearthvale.World;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Hearthvale.Tests.EditMode
{
    public sealed class PlayerSceneIntegrityTests
    {
        private const string VillageScenePath = "Assets/_Project/Scenes/Village.unity";
        private const string PlayerPrefabPath = "Assets/_Project/Prefabs/Player/Player.prefab";
        private const string GameplayInputPath = "Assets/_Project/Input/HearthvaleGameplay.inputactions";
        private const string VillageGuid = "48d50c9e36743b5478872439d8aacf31";

        [Test]
        public void FormalVillageContainsOneApprovedPlayerBoundToSpawnAndCamera()
        {
            var previousActive = SceneManager.GetActiveScene();
            var scene = EditorSceneManager.OpenScene(VillageScenePath, OpenSceneMode.Additive);
            try
            {
                EditorSceneManager.SetActiveScene(scene);
                var roots = scene.GetRootGameObjects();
                Assert.That(roots, Has.Length.EqualTo(1));
                var root = roots[0].transform;
                Assert.That(root.name, Is.EqualTo("Village"));

                var player = Find(root, "Village/Player");
                var spawn = Find(root, "Village/Spawn/PlayerSpawn");
                var camera = Find(root, "Village/Camera/VillageCamera");
                var worldRuntime = Find(root, "Village/WorldRuntime")?.GetComponent<WorldBootstrap>();
                Assert.That(player, Is.Not.Null);
                Assert.That(spawn, Is.Not.Null);
                Assert.That(camera, Is.Not.Null);
                Assert.That(worldRuntime, Is.Not.Null);
                Assert.That(player.localScale, Is.EqualTo(Vector3.one));

                Assert.That(root.GetComponentsInChildren<PlayerController>(true), Has.Length.EqualTo(1));
                Assert.That(root.GetComponentsInChildren<PlayerInputReader>(true), Has.Length.EqualTo(1));
                Assert.That(root.GetComponentsInChildren<PlayerMotor>(true), Has.Length.EqualTo(1));
                Assert.That(root.GetComponentsInChildren<PlayerAnimationDriver>(true), Has.Length.EqualTo(1));
                Assert.That(root.GetComponentsInChildren<CharacterController>(true), Has.Length.EqualTo(1));
                Assert.That(root.GetComponentsInChildren<Animator>(true), Has.Length.EqualTo(1));

                var controller = player.GetComponent<PlayerController>();
                var input = player.GetComponent<PlayerInputReader>();
                var motor = player.GetComponent<PlayerMotor>();
                var animation = player.GetComponent<PlayerAnimationDriver>();
                var characterController = player.GetComponent<CharacterController>();
                var animator = player.GetComponentInChildren<Animator>(true);
                Assert.That(controller, Is.Not.Null);
                Assert.That(input, Is.Not.Null);
                Assert.That(motor, Is.Not.Null);
                Assert.That(animation, Is.Not.Null);
                Assert.That(characterController, Is.Not.Null);
                Assert.That(animator, Is.Not.Null);
                Assert.That(animator.applyRootMotion, Is.False);

                var serializedController = new SerializedObject(controller);
                Assert.That(serializedController.FindProperty("spawnPoint").objectReferenceValue, Is.SameAs(spawn));
                Assert.That(serializedController.FindProperty("movementCamera").objectReferenceValue, Is.SameAs(camera.GetComponent<Camera>()));
                Assert.That(serializedController.FindProperty("worldRuntime").objectReferenceValue, Is.SameAs(worldRuntime));
                Assert.That(serializedController.FindProperty("inputReader").objectReferenceValue, Is.SameAs(input));
                Assert.That(serializedController.FindProperty("motor").objectReferenceValue, Is.SameAs(motor));
                Assert.That(serializedController.FindProperty("animationDriver").objectReferenceValue, Is.SameAs(animation));

                var config = serializedController.FindProperty("movementConfig").objectReferenceValue as PlayerMovementConfig;
                Assert.That(config, Is.Not.Null);
                Assert.That(characterController.height, Is.EqualTo(config.ControllerHeight).Within(0.001f));
                Assert.That(characterController.radius, Is.EqualTo(config.ControllerRadius).Within(0.001f));
                Assert.That(characterController.center.y, Is.EqualTo(config.ControllerCenterY).Within(0.001f));
                Assert.That(characterController.stepOffset, Is.EqualTo(config.StepOffset).Within(0.001f));
                Assert.That(characterController.slopeLimit, Is.EqualTo(config.SlopeLimit).Within(0.001f));
                Assert.That(characterController.skinWidth, Is.EqualTo(config.SkinWidth).Within(0.001f));
                Assert.That(config.MotorSubstepSeconds, Is.InRange(0.001f, 0.1f));
                var serializedInput = new SerializedObject(input);
                Assert.That(AssetDatabase.GetAssetPath(serializedInput.FindProperty("gameplayActions").objectReferenceValue),
                    Is.EqualTo(GameplayInputPath));
                var serializedMotor = new SerializedObject(motor);
                Assert.That(serializedMotor.FindProperty("controller").objectReferenceValue, Is.SameAs(characterController));
                var serializedAnimation = new SerializedObject(animation);
                Assert.That(serializedAnimation.FindProperty("animator").objectReferenceValue, Is.SameAs(animator));

                var correspondingPrefab = PrefabUtility.GetCorrespondingObjectFromSource(player.gameObject);
                Assert.That(correspondingPrefab, Is.Not.Null);
                Assert.That(AssetDatabase.GetAssetPath(correspondingPrefab), Is.EqualTo(PlayerPrefabPath));

                var follow = camera.GetComponent<TemporaryPlayerFollowCamera>();
                Assert.That(follow, Is.Not.Null);
                Assert.That(follow.Target, Is.SameAs(player));
                Assert.That(follow.WorldOffset.magnitude, Is.EqualTo(16f).Within(0.01f));
                Assert.That(camera.GetComponent<Camera>().fieldOfView, Is.EqualTo(45f).Within(0.01f));
                Assert.That(camera.CompareTag("MainCamera"), Is.True);

                Assert.That(root.GetComponentsInChildren<Camera>(true), Has.Length.EqualTo(1));
                Assert.That(root.GetComponentsInChildren<AudioListener>(true), Has.Length.EqualTo(1));
                Assert.That(player.GetComponentsInChildren<Rigidbody>(true), Is.Empty);
                Assert.That(RuntimeScenePolicy.TryValidate(root.gameObject, out var policyErrors), Is.True,
                    string.Join("\n", policyErrors));

                var scenePath = AssetDatabase.GetAssetPath(AssetDatabase.LoadAssetAtPath<SceneAsset>(VillageScenePath));
                Assert.That(scenePath, Is.EqualTo(VillageScenePath));
                var sceneMeta = AssetDatabase.AssetPathToGUID(VillageScenePath);
                Assert.That(sceneMeta, Is.EqualTo(VillageGuid));
                Assert.That(EditorBuildSettings.scenes.FirstOrDefault(entry => entry.enabled), Is.Not.Null);
                Assert.That(EditorBuildSettings.scenes.First(entry => entry.enabled).path, Is.EqualTo(VillageScenePath));
            }
            finally
            {
                if (scene.IsValid() && scene.isLoaded)
                {
                    EditorSceneManager.CloseScene(scene, true);
                }

                if (previousActive.IsValid() && previousActive.isLoaded)
                {
                    SceneManager.SetActiveScene(previousActive);
                }
            }
        }

        private static Transform Find(Transform root, string path)
        {
            var parts = path.Split('/');
            if (parts.Length == 0 || root.name != parts[0])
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
    }
}