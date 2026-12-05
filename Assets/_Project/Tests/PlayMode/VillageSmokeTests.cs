using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Hearthvale.Tests.PlayMode
{
    public sealed class VillageSmokeTests
    {
        private const string VillageScenePath = "Assets/_Project/Scenes/Village.unity";

        [UnityTest]
        public IEnumerator VillageLoadsRendersAndUnloadsCleanly()
        {
            var originalActiveScene = SceneManager.GetActiveScene();
            var preexisting = SceneManager.GetSceneByPath(VillageScenePath);
            if (preexisting.IsValid() && preexisting.isLoaded)
            {
                Assert.That(SceneManager.UnloadSceneAsync(preexisting), Is.Not.Null);
                yield return null;
            }

            var loadOperation = SceneManager.LoadSceneAsync(VillageScenePath, LoadSceneMode.Additive);
            Assert.That(loadOperation, Is.Not.Null, "Village scene load operation was not created.");
            yield return loadOperation;

            var villageScene = SceneManager.GetSceneByPath(VillageScenePath);
            Assert.That(villageScene.IsValid() && villageScene.isLoaded, Is.True);
            SceneManager.SetActiveScene(villageScene);

            var requiredPaths = new[]
            {
                "Village/Environment",
                "Village/Environment/Ground",
                "Village/Environment/Roads",
                "Village/Environment/Woodland",
                "Village/Landmarks",
                "Village/Landmarks/Market",
                "Village/Landmarks/Farm",
                "Village/Landmarks/Smithy",
                "Village/Landmarks/Tavern",
                "Village/Landmarks/Residences",
                "Village/Markers",
                "Village/Markers/PlayerSpawn",
                "Village/Lighting",
                "Village/Lighting/Directional Light",
                "Village/Camera",
                "Village/Camera/VillageCamera"
            };

            var roots = villageScene.GetRootGameObjects();
            Assert.That(roots, Has.Length.EqualTo(1));
            Assert.That(roots[0].name, Is.EqualTo("Village"));
            foreach (var path in requiredPaths)
            {
                Assert.That(FindTransform(roots[0].transform, path), Is.Not.Null, $"Missing required object: {path}");
            }

            var renderers = roots[0].GetComponentsInChildren<Renderer>(true);
            Assert.That(renderers, Is.Not.Empty);
            foreach (var renderer in renderers)
            {
                Assert.That(renderer.sharedMaterial, Is.Not.Null, $"{renderer.name} has no shared material.");
                Assert.That(renderer.sharedMaterial.shader, Is.Not.Null, $"{renderer.name} has no shader.");
                Assert.That(
                    renderer.sharedMaterial.shader.name.StartsWith("Universal Render Pipeline/"),
                    Is.True,
                    $"{renderer.name} uses unsupported shader {renderer.sharedMaterial.shader.name}.");
            }

            var spawn = FindTransform(roots[0].transform, "Village/Markers/PlayerSpawn");
            Assert.That(spawn, Is.Not.Null);
            Assert.That(spawn.position.y, Is.GreaterThan(0f));

            var directionalLights = roots[0].GetComponentsInChildren<Light>(true)
                .Where(light => light.type == LightType.Directional && light.shadows == LightShadows.Soft)
                .ToArray();
            Assert.That(directionalLights, Has.Length.EqualTo(1));

            var mainCamera = Camera.main;
            Assert.That(mainCamera, Is.Not.Null);
            Assert.That(mainCamera.transform.IsChildOf(roots[0].transform), Is.True);
            Assert.That(mainCamera.fieldOfView, Is.EqualTo(45f).Within(0.01f));

            var gameplayScripts = roots[0].GetComponentsInChildren<MonoBehaviour>(true);
            Assert.That(
                gameplayScripts,
                Is.Empty,
                "Village must not contain deferred gameplay scripts in this foundation change.");

            var unloadOperation = SceneManager.UnloadSceneAsync(villageScene);
            Assert.That(unloadOperation, Is.Not.Null, "Village scene unload operation was not created.");
            yield return unloadOperation;

            Assert.That(villageScene.IsValid() && villageScene.isLoaded, Is.False);
            if (originalActiveScene.IsValid() && originalActiveScene.isLoaded)
            {
                SceneManager.SetActiveScene(originalActiveScene);
            }
        }

        private static Transform FindTransform(Transform root, string path)
        {
            var parts = path.Split('/');
            if (parts[0] != root.name)
            {
                return null;
            }

            var current = root;
            for (var i = 1; current != null && i < parts.Length; i++)
            {
                current = current.Find(parts[i]);
            }

            return current;
        }
    }
}