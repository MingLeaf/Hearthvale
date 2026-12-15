using System.Collections;
using System.IO;
using System.Linq;
using Hearthvale.Presentation.CameraSystem;
using Hearthvale.Presentation.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Hearthvale.Tests.PlayMode
{
    public sealed class CameraOcclusionFadePlayModeTests
    {
        private const string VillageScenePath = "Assets/_Project/Scenes/Village.unity";
        private const string EvidenceDirectory = "docs/evidence/phase1-camera-system/occlusion-fade";

        [UnityTest]
        public IEnumerator CameraRaycastFadesVisualTreeCanopyAndRestoresMaterials()
        {
            var root = new GameObject("Village");
            var visualRoot = new GameObject("AuthorLayout");
            visualRoot.transform.SetParent(root.transform, false);
            var visualGroup = new GameObject("Visual");
            visualGroup.transform.SetParent(visualRoot.transform, false);
            var fullScene = new GameObject("FullScene");
            fullScene.transform.SetParent(visualGroup.transform, false);

            var occluder = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.DestroyImmediate(occluder.GetComponent<Collider>());
            occluder.name = "Tree.TestCanopy";
            occluder.transform.SetParent(fullScene.transform, false);
            occluder.transform.position = new Vector3(0f, 3f, -5f);
            occluder.transform.localScale = Vector3.one * 2f;
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            Assert.That(shader, Is.Not.Null);
            var sourceMaterial = new Material(shader)
            {
                name = "Occlusion Test Material"
            };
            sourceMaterial.SetColor("_BaseColor", new Color(0.3f, 0.2f, 0.1f, 1f));
            var meshRenderer = occluder.GetComponent<MeshRenderer>();
            meshRenderer.sharedMaterial = sourceMaterial;

            var player = new GameObject("Player");
            player.transform.SetParent(root.transform, false);
            var cameraObject = new GameObject("VillageCamera", typeof(Camera));
            cameraObject.transform.SetParent(root.transform, false);
            var fade = cameraObject.AddComponent<CameraOcclusionFade>();
            var config = ScriptableObject.CreateInstance<CameraSystemConfig>();
            var cameraPosition = new Vector3(0f, 5f, -10f);
            var headPosition = player.transform.position + Vector3.up * config.HeadProbeHeight;
            var torsoPosition = player.transform.position + Vector3.up * config.TorsoProbeHeight;

            try
            {
                Assert.That(fade.TryInitialize(config, player.transform, out var error), Is.True, error);
                fade.Tick(cameraPosition, headPosition, torsoPosition, 0f);
                Assert.That(fade.ActiveOccluderCount, Is.EqualTo(1));
                Assert.That(fade.TryGetFadeAlpha(meshRenderer, out var firstAlpha), Is.True);
                Assert.That(firstAlpha, Is.EqualTo(1f).Within(0.001f));

                yield return new WaitForSeconds(0.3f);
                fade.Tick(cameraPosition, headPosition, torsoPosition, 0.3f);
                Assert.That(fade.TryGetFadeAlpha(meshRenderer, out var fadedAlpha), Is.True);
                Assert.That(fadedAlpha, Is.EqualTo(config.OccludedAlpha).Within(0.02f));
                Assert.That(meshRenderer.sharedMaterial, Is.Not.SameAs(sourceMaterial));
                Assert.That(meshRenderer.sharedMaterial.renderQueue, Is.EqualTo((int)RenderQueue.Transparent));
                Assert.That(meshRenderer.sharedMaterial.GetColor("_BaseColor").a, Is.LessThan(0.9f));
                Assert.That(meshRenderer.shadowCastingMode, Is.EqualTo(ShadowCastingMode.Off));

                occluder.transform.position = new Vector3(0f, -20f, -5f);
                yield return new WaitForSeconds(0.2f);
                fade.Tick(cameraPosition, headPosition, torsoPosition, 0.2f);
                Assert.That(fade.ActiveOccluderCount, Is.Zero);
                Assert.That(fade.TryGetFadeAlpha(meshRenderer, out var restoredAlpha), Is.True);
                Assert.That(restoredAlpha, Is.EqualTo(1f).Within(0.001f));
                Assert.That(meshRenderer.sharedMaterial, Is.SameAs(sourceMaterial));
                Assert.That(meshRenderer.shadowCastingMode, Is.EqualTo(ShadowCastingMode.On));
            }
            finally
            {
                Object.Destroy(root);
                Object.Destroy(config);
                Object.Destroy(sourceMaterial);
            }

            yield return null;
        }

        [UnityTest]
        public IEnumerator FormalVillageCanopyFadesWhenRayMissesTrunkCollider()
        {
            yield return LoadVillage();
            yield return WaitFrames(20);
            var player = Object.FindObjectsOfType<PlayerController>(true).Single();
            var camera = Camera.main;
            var rig = camera == null ? null : camera.GetComponent<CameraRigController>();
            var fade = camera == null ? null : camera.GetComponent<CameraOcclusionFade>();
            Assert.That(player, Is.Not.Null);
            Assert.That(camera, Is.Not.Null);
            Assert.That(rig, Is.Not.Null);
            Assert.That(fade, Is.Not.Null);
            var config = rig.Config;
            Assert.That(config, Is.Not.Null);

            var controller = player.GetComponent<CharacterController>();
            controller.enabled = false;
            player.transform.position = new Vector3(5.236071f, 0.1f, -43.29377f);
            controller.enabled = true;
            Physics.SyncTransforms();
            yield return WaitFrames(5);

            rig.enabled = false;
            fade.ReleaseAll();
            camera.transform.SetPositionAndRotation(
                player.transform.position + config.ResidentWorldOffset,
                config.ResidentRotation);
            var headPosition = player.transform.position + Vector3.up * config.HeadProbeHeight;
            var torsoPosition = player.transform.position + Vector3.up * config.TorsoProbeHeight;
            fade.Tick(camera.transform.position, headPosition, torsoPosition, 0f);
            CaptureCamera(camera, "formal-tree-unfaded.png");

            Assert.That(fade.ActiveOccluderCount, Is.GreaterThan(0));
            var treeVisual = GameObject.Find("Village/AuthorLayout/Visual/FullScene")
                .GetComponentsInChildren<Renderer>(true)
                .Single(renderer => renderer.gameObject.name == "Tree2.003.153");
            Assert.That(fade.TryGetFadeAlpha(treeVisual, out var alpha), Is.True);
            yield return new WaitForSeconds(0.3f);
            fade.Tick(camera.transform.position, headPosition, torsoPosition, 0.3f);
            Assert.That(fade.TryGetFadeAlpha(treeVisual, out alpha), Is.True);
            Assert.That(alpha, Is.EqualTo(config.OccludedAlpha).Within(0.03f));
            Assert.That(treeVisual.sharedMaterial.renderQueue, Is.EqualTo((int)RenderQueue.Transparent));
            CaptureCamera(camera, "formal-tree-faded.png");
        }

        [UnityTearDown]
        public IEnumerator UnloadVillage()
        {
            var scene = SceneManager.GetSceneByPath(VillageScenePath);
            if (scene.IsValid() && scene.isLoaded)
            {
                if (SceneManager.sceneCount == 1)
                {
                    SceneManager.CreateScene("CameraOcclusionFadeTestHost");
                }

                yield return SceneManager.UnloadSceneAsync(scene);
            }
        }

        private static IEnumerator LoadVillage()
        {
            var existing = SceneManager.GetSceneByPath(VillageScenePath);
            if (existing.IsValid() && existing.isLoaded)
            {
                yield return SceneManager.UnloadSceneAsync(existing);
            }

            yield return SceneManager.LoadSceneAsync(VillageScenePath, LoadSceneMode.Single);
            var scene = SceneManager.GetSceneByPath(VillageScenePath);
            Assert.That(scene.IsValid() && scene.isLoaded, Is.True);
            SceneManager.SetActiveScene(scene);
            yield return WaitFrames(5);
        }

        private static void CaptureCamera(Camera camera, string fileName)
        {
            const int width = 960;
            const int height = 540;
            var outputDirectory = Path.GetFullPath(Path.Combine(Application.dataPath, "..", EvidenceDirectory));
            Directory.CreateDirectory(outputDirectory);
            var renderTexture = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            var texture = new Texture2D(width, height, TextureFormat.RGB24, false, false);
            try
            {
                renderTexture.Create();
                var previousTarget = camera.targetTexture;
                camera.targetTexture = renderTexture;
                camera.Render();
                RenderTexture.active = renderTexture;
                texture.ReadPixels(new Rect(0f, 0f, width, height), 0, 0);
                texture.Apply(false, false);
                File.WriteAllBytes(Path.Combine(outputDirectory, fileName), texture.EncodeToPNG());
                camera.targetTexture = previousTarget;
            }
            finally
            {
                RenderTexture.active = null;
                renderTexture.Release();
                Object.Destroy(renderTexture);
                Object.Destroy(texture);
            }
        }

        private static IEnumerator WaitFrames(int count)
        {
            for (var index = 0; index < count; index++)
            {
                yield return null;
            }
        }
    }
}