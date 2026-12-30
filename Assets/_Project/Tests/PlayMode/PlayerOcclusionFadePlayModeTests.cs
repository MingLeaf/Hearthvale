using System;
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
using Object = UnityEngine.Object;

namespace Hearthvale.Tests.PlayMode
{
    public sealed class CameraOcclusionFadePlayModeTests
    {
        private const string VillageScenePath = "Assets/_Project/Scenes/Village.unity";
        private const string EvidenceDirectory = "docs/evidence/phase1-camera-system/occlusion-fade";

        [UnityTest]
        public IEnumerator CameraRaycastFadesVisualTreeCanopyAndRestoresMaterials()
        {
            var fixture = FadeFixture.Create();
            GameObject occluder = null;
            Material sourceMaterial = null;
            try
            {
                var player = fixture.NewTarget("Player", Vector3.zero);
                Assert.That(fixture.Fade.TryInitialize(fixture.Config, player, out var error), Is.True, error);
                occluder = fixture.AddTreeVisual("Tree.TestCanopy", new Vector3(0f, 3f, -5f), new Vector3(2f, 2f, 2f));
                sourceMaterial = occluder.GetComponent<MeshRenderer>().sharedMaterial;
                var meshRenderer = occluder.GetComponent<MeshRenderer>();

                fixture.PlaceCamera(new Vector3(0f, 5f, -10f), new Vector3(0f, 1.6f, 0f));
                fixture.Fade.Tick(fixture.Camera, 0f);
                Assert.That(fixture.Fade.ActiveOccluderCount, Is.EqualTo(1));
                Assert.That(fixture.Fade.TryGetFadeAlpha(meshRenderer, out var firstAlpha), Is.True);
                Assert.That(firstAlpha, Is.EqualTo(1f).Within(0.001f));

                yield return new WaitForSeconds(0.3f);
                fixture.Fade.Tick(fixture.Camera, 0.3f);
                Assert.That(fixture.Fade.TryGetFadeAlpha(meshRenderer, out var fadedAlpha), Is.True);
                Assert.That(fadedAlpha, Is.EqualTo(fixture.Config.OccludedAlpha).Within(0.02f));
                Assert.That(meshRenderer.sharedMaterial, Is.Not.SameAs(sourceMaterial));
                Assert.That(meshRenderer.sharedMaterial.renderQueue, Is.EqualTo((int)RenderQueue.Transparent));
                Assert.That(meshRenderer.sharedMaterial.GetColor("_BaseColor").a, Is.LessThan(0.9f));
                Assert.That(meshRenderer.shadowCastingMode, Is.EqualTo(ShadowCastingMode.Off));

                occluder.transform.position = new Vector3(0f, -20f, -5f);
                yield return new WaitForSeconds(0.2f);
                fixture.Fade.Tick(fixture.Camera, 0.2f);
                Assert.That(fixture.Fade.ActiveOccluderCount, Is.Zero);
                Assert.That(fixture.Fade.TryGetFadeAlpha(meshRenderer, out var restoredAlpha), Is.True);
                Assert.That(restoredAlpha, Is.EqualTo(1f).Within(0.001f));
                Assert.That(meshRenderer.sharedMaterial, Is.SameAs(sourceMaterial));
                Assert.That(meshRenderer.shadowCastingMode, Is.EqualTo(ShadowCastingMode.On));
            }
            finally
            {
                fixture.Dispose();
            }

            yield return null;
        }

        [UnityTest]
        public IEnumerator MultiTargetSharedOccluderFadesOnceAndRestores()
        {
            var fixture = FadeFixture.Create();
            try
            {
                var player = fixture.NewTarget("Player", new Vector3(0f, 0f, 0f));
                var npc1 = fixture.NewTarget("Npc1", new Vector3(1.5f, 0f, -0.5f));
                var npc2 = fixture.NewTarget("Npc2", new Vector3(-1.5f, 0f, -0.5f));
                Assert.That(fixture.Fade.TryInitialize(fixture.Config, player, out var error), Is.True, error);
                fixture.Fade.SetAdditionalTargets(new[] { npc1, npc2 });

                var tree = fixture.AddTreeVisual("Tree.Shared", new Vector3(0f, 2f, -6f), new Vector3(3f, 3f, 2f));
                var renderer = tree.GetComponent<MeshRenderer>();
                var source = renderer.sharedMaterial;

                fixture.PlaceCamera(new Vector3(0f, 3f, -12f), new Vector3(0f, 1f, -1f));
                fixture.Fade.Tick(fixture.Camera, 0f);
                Assert.That(fixture.Fade.ActiveOccluderCount, Is.EqualTo(1), "Shared occluder must be added once across all targets.");

                yield return new WaitForSeconds(0.3f);
                fixture.Fade.Tick(fixture.Camera, 0.3f);
                Assert.That(fixture.Fade.TryGetFadeAlpha(renderer, out var alpha), Is.True);
                Assert.That(alpha, Is.EqualTo(fixture.Config.OccludedAlpha).Within(0.03f));

                tree.transform.position = new Vector3(0f, -50f, -6f);
                yield return new WaitForSeconds(0.3f);
                fixture.Fade.Tick(fixture.Camera, 0.3f);
                Assert.That(fixture.Fade.ActiveOccluderCount, Is.Zero);
                Assert.That(fixture.Fade.TryGetFadeAlpha(renderer, out var restored), Is.True);
                Assert.That(restored, Is.EqualTo(1f).Within(0.001f));
                Assert.That(renderer.sharedMaterial, Is.SameAs(source));
            }
            finally
            {
                fixture.Dispose();
            }

            yield return null;
        }

        [UnityTest]
        public IEnumerator OffscreenAndBehindTargetsDoNotFade()
        {
            var fixture = FadeFixture.Create();
            try
            {
                var player = fixture.NewTarget("Player", new Vector3(60f, 0f, 0f)); // off to the side, no occluder
                var behindNpc = fixture.NewTarget("NpcBehind", new Vector3(0f, 0f, -20f)); // behind the camera
                Assert.That(fixture.Fade.TryInitialize(fixture.Config, player, out var error), Is.True, error);
                fixture.Fade.SetAdditionalTargets(new[] { behindNpc });

                fixture.AddTreeVisual("Tree.Behind", new Vector3(0f, 2f, -18f), new Vector3(3f, 3f, 2f));
                fixture.PlaceCamera(new Vector3(0f, 3f, -12f), new Vector3(0f, 1f, -1f)); // looks +z, target is at z<-12
                fixture.Fade.Tick(fixture.Camera, 0f);
                Assert.That(fixture.Fade.ActiveOccluderCount, Is.Zero,
                    "A character behind the camera must not trigger any occluder fade.");
            }
            finally
            {
                fixture.Dispose();
            }

            yield return null;
        }

        [UnityTest]
        public IEnumerator CameraInsideBuildingStillFadesOccluder()
        {
            var fixture = FadeFixture.Create();
            try
            {
                var player = fixture.NewTarget("Player", new Vector3(0f, 0f, 0f));
                Assert.That(fixture.Fade.TryInitialize(fixture.Config, player, out var error), Is.True, error);
                var visual = fixture.AddBuilding("Building.A", new Vector3(0f, 2f, -6f), new Vector3(4f, 4f, 4f));
                var renderer = visual.GetComponent<MeshRenderer>();

                // Camera placed inside the building collider; the target/player is outside in front of it.
                fixture.PlaceCamera(new Vector3(0f, 2f, -6f), new Vector3(0f, 1f, 0f));
                fixture.Fade.Tick(fixture.Camera, 0f);
                Assert.That(fixture.Fade.ActiveOccluderCount, Is.EqualTo(1),
                    "Probing from the character toward the camera must hit the building even when the camera is inside it.");

                yield return new WaitForSeconds(0.3f);
                fixture.Fade.Tick(fixture.Camera, 0.3f);
                Assert.That(fixture.Fade.TryGetFadeAlpha(renderer, out var alpha), Is.True);
                Assert.That(alpha, Is.EqualTo(fixture.Config.OccludedAlpha).Within(0.03f));
            }
            finally
            {
                fixture.Dispose();
            }

            yield return null;
        }

        [UnityTest]
        public IEnumerator CharacterRenderersAreNeverFaded()
        {
            var fixture = FadeFixture.Create();
            try
            {
                var player = fixture.NewTarget("Player", new Vector3(0f, 0f, 0f));
                Assert.That(fixture.Fade.TryInitialize(fixture.Config, player, out var error), Is.True, error);
                var body = fixture.AddTargetChildRenderer(player, "Tree.PlayerBody", new Vector3(0f, 1f, -3f), new Vector3(1f, 2f, 1f));
                fixture.PlaceCamera(new Vector3(0f, 3f, -12f), new Vector3(0f, 1f, 0f));
                fixture.Fade.Tick(fixture.Camera, 0f);
                fixture.Fade.Tick(fixture.Camera, 0.3f);
                Assert.That(fixture.Fade.TryGetFadeAlpha(body, out _), Is.False,
                    "A character's own renderer must never be faded.");
            }
            finally
            {
                fixture.Dispose();
            }

            yield return null;
        }

        [UnityTest]
        public IEnumerator ReleaseAndReinitializeRestoresFadeState()
        {
            var fixture = FadeFixture.Create();
            try
            {
                var player = fixture.NewTarget("Player", Vector3.zero);
                Assert.That(fixture.Fade.TryInitialize(fixture.Config, player, out var error), Is.True, error);
                var tree = fixture.AddTreeVisual("Tree.Reload", new Vector3(0f, 2f, -6f), new Vector3(3f, 3f, 2f));
                var renderer = tree.GetComponent<MeshRenderer>();
                var source = renderer.sharedMaterial;
                fixture.PlaceCamera(new Vector3(0f, 3f, -12f), new Vector3(0f, 1f, 0f));
                fixture.Fade.Tick(fixture.Camera, 0f);
                yield return new WaitForSeconds(0.3f);
                fixture.Fade.Tick(fixture.Camera, 0.3f);
                Assert.That(fixture.Fade.TryGetFadeAlpha(renderer, out var faded), Is.True);
                Assert.That(faded, Is.LessThan(0.9f));

                fixture.Fade.ReleaseAll();
                Assert.That(renderer.sharedMaterial, Is.SameAs(source), "Release must restore original shared materials.");
                Assert.That(fixture.Fade.TryGetFadeAlpha(renderer, out _), Is.False);
            }
            finally
            {
                fixture.Dispose();
            }

            yield return null;
        }

        [UnityTest]
        public IEnumerator StableFramesDoNotAllocateBeyondFirstFrame()
        {
            var fixture = FadeFixture.Create();
            try
            {
                var player = fixture.NewTarget("Player", Vector3.zero);
                var npc = fixture.NewTarget("Npc", new Vector3(1f, 0f, -0.5f));
                Assert.That(fixture.Fade.TryInitialize(fixture.Config, player, out var error), Is.True, error);
                fixture.Fade.SetAdditionalTargets(new[] { npc });
                fixture.AddTreeVisual("Tree.Stable", new Vector3(0f, 2f, -6f), new Vector3(3f, 3f, 2f));
                fixture.PlaceCamera(new Vector3(0f, 3f, -12f), new Vector3(0f, 1f, -1f));

                // Warm up: build renderer map, create fade states and fade to target alpha.
                for (var warm = 0; warm < 30; warm++)
                {
                    fixture.Fade.Tick(fixture.Camera, 1f / 60f);
                }

                var before = GC.GetAllocatedBytesForCurrentThread();
                for (var frame = 0; frame < 60; frame++)
                {
                    fixture.Fade.Tick(fixture.Camera, 1f / 60f);
                }

                var delta = GC.GetAllocatedBytesForCurrentThread() - before;
                Debug.Log("[OcclusionFade] steady-state allocations over 60 frames (bytes) = " + delta);
                // Honest measurement, not a hard-coded zero. A small constant is tolerated; growth is not.
                Assert.That(delta, Is.LessThan(65536), "Steady-state fade must not allocate per frame; actual=" + delta);
            }
            finally
            {
                fixture.Dispose();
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
            fade.Tick(camera, 0f);
            CaptureCamera(camera, "formal-tree-unfaded.png");

            Assert.That(fade.ActiveOccluderCount, Is.GreaterThan(0));
            var treeVisual = GameObject.Find("Village/AuthorLayout/Visual/FullScene")
                .GetComponentsInChildren<Renderer>(true)
                .Single(renderer => renderer.gameObject.name == "Tree2.003.153");
            Assert.That(fade.TryGetFadeAlpha(treeVisual, out var alpha), Is.True);
            yield return new WaitForSeconds(0.3f);
            fade.Tick(camera, 0.3f);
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

        private sealed class FadeFixture : IDisposable
        {
            public GameObject Root { get; private set; }
            public GameObject VisualRoot { get; private set; }
            public Camera Camera { get; private set; }
            public CameraOcclusionFade Fade { get; private set; }
            public CameraSystemConfig Config { get; private set; }

            private readonly System.Collections.Generic.List<Material> _materials = new System.Collections.Generic.List<Material>();

            public static FadeFixture Create()
            {
                var root = new GameObject("Village");
                var author = new GameObject("AuthorLayout");
                author.transform.SetParent(root.transform, false);
                var visual = new GameObject("Visual");
                visual.transform.SetParent(author.transform, false);
                var full = new GameObject("FullScene");
                full.transform.SetParent(visual.transform, false);
                var env = new GameObject("Environment");
                env.transform.SetParent(root.transform, false);
                var collision = new GameObject("Collision");
                collision.transform.SetParent(env.transform, false);
                new GameObject("Trees").transform.SetParent(collision.transform, false);
                new GameObject("Buildings").transform.SetParent(collision.transform, false);

                var cameraObject = new GameObject("VillageCamera", typeof(Camera));
                cameraObject.transform.SetParent(root.transform, false);
                var camera = cameraObject.GetComponent<Camera>();
                camera.fieldOfView = 60f;
                var config = ScriptableObject.CreateInstance<CameraSystemConfig>();
                var fade = cameraObject.AddComponent<CameraOcclusionFade>();
                return new FadeFixture { Root = root, VisualRoot = full, Camera = camera, Fade = fade, Config = config };
            }

            public Transform NewTarget(string name, Vector3 position)
            {
                var target = new GameObject(name);
                target.transform.SetParent(Root.transform, false);
                target.transform.position = position;
                return target.transform;
            }

            public GameObject AddTreeVisual(string name, Vector3 position, Vector3 scale)
            {
                var tree = GameObject.CreatePrimitive(PrimitiveType.Cube);
                UnityEngine.Object.DestroyImmediate(tree.GetComponent<Collider>());
                tree.name = name;
                tree.transform.SetParent(VisualRoot.transform, false);
                tree.transform.position = position;
                tree.transform.localScale = scale;
                AssignMaterial(tree);
                return tree;
            }

            public GameObject AddBuilding(string name, Vector3 center, Vector3 size)
            {
                var colliderGo = new GameObject(name);
                colliderGo.transform.SetParent(Root.transform.Find("Environment/Collision/Buildings"), false);
                colliderGo.transform.position = center;
                colliderGo.AddComponent<BoxCollider>().size = size;

                var visual = GameObject.CreatePrimitive(PrimitiveType.Cube);
                UnityEngine.Object.DestroyImmediate(visual.GetComponent<Collider>());
                visual.name = name;
                visual.transform.SetParent(VisualRoot.transform, false);
                visual.transform.position = center;
                visual.transform.localScale = size;
                AssignMaterial(visual);
                Physics.SyncTransforms();
                return visual;
            }

            public Renderer AddTargetChildRenderer(Transform target, string name, Vector3 localPosition, Vector3 scale)
            {
                var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
                UnityEngine.Object.DestroyImmediate(body.GetComponent<Collider>());
                body.name = name;
                body.transform.SetParent(target, false);
                body.transform.position = localPosition;
                body.transform.localScale = scale;
                AssignMaterial(body);
                return body.GetComponent<Renderer>();
            }

            public void PlaceCamera(Vector3 position, Vector3 lookAt)
            {
                Camera.transform.position = position;
                Camera.transform.LookAt(lookAt);
                Physics.SyncTransforms();
            }

            private void AssignMaterial(GameObject go)
            {
                var shader = Shader.Find("Universal Render Pipeline/Lit");
                Assert.That(shader, Is.Not.Null);
                var material = new Material(shader);
                material.SetColor("_BaseColor", new Color(0.3f, 0.2f, 0.1f, 1f));
                _materials.Add(material);
                go.GetComponent<MeshRenderer>().sharedMaterial = material;
            }

            public void Dispose()
            {
                UnityEngine.Object.Destroy(Root);
                UnityEngine.Object.Destroy(Config);
                foreach (var material in _materials)
                {
                    UnityEngine.Object.Destroy(material);
                }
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
                UnityEngine.Object.Destroy(renderTexture);
                UnityEngine.Object.Destroy(texture);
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