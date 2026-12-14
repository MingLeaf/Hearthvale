using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Hearthvale.Presentation.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Hearthvale.Tests.PlayMode
{
    [Explicit("Run without -nographics to capture automated Player runtime evidence frames.")]
    [Category("PlayerEvidence")]
    public sealed class PlayerRuntimeEvidenceCaptureTests : InputTestFixture
    {
        private const string VillageScenePath = "Assets/_Project/Scenes/Village.unity";
        private const string TestHostSceneName = "PlayerEvidenceCaptureHost";
        private const int Width = 640;
        private const int Height = 360;
        private const string OutputDirectory = "docs/evidence/phase1-player-controller/runtime-frames";
        private Keyboard _keyboard;

        public override void Setup()
        {
            base.Setup();
            _keyboard = InputSystem.AddDevice<Keyboard>();
        }

        public override void TearDown()
        {
            if (_keyboard != null && _keyboard.added)
            {
                InputSystem.RemoveDevice(_keyboard);
                _keyboard = null;
            }

            base.TearDown();
        }

        [UnityTest]
        public IEnumerator CaptureAutomatedWalkRunAndStopFrames()
        {
            yield return LoadVillage();
            yield return WaitFrames(20);
            var player = UnityEngine.Object.FindObjectsOfType<PlayerController>(true)[0];
            var camera = Camera.main;
            Assert.That(player, Is.Not.Null);
            Assert.That(camera, Is.Not.Null);

            var outputPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", OutputDirectory));
            Directory.CreateDirectory(outputPath);
            var rows = new List<string>
            {
                "frame\tphase\tplayer_position\tactual_speed\tanimator_speed\tcamera_position\tcamera_rotation_euler\tsha256"
            };
            var frameIndex = 0;

            for (var index = 0; index < 4; index++)
            {
                Capture(outputPath, camera, player, frameIndex++, "Idle", rows);
                yield return new WaitForSeconds(0.1f);
            }

            Press(_keyboard.wKey);
            yield return null;
            for (var index = 0; index < 12; index++)
            {
                Capture(outputPath, camera, player, frameIndex++, "Walk", rows);
                yield return new WaitForSeconds(0.1f);
            }

            Press(_keyboard.leftShiftKey);
            yield return null;
            for (var index = 0; index < 12; index++)
            {
                Capture(outputPath, camera, player, frameIndex++, "Run", rows);
                yield return new WaitForSeconds(0.1f);
            }

            Release(_keyboard.leftShiftKey);
            yield return null;
            Release(_keyboard.wKey);
            yield return null;
            for (var index = 0; index < 5; index++)
            {
                Capture(outputPath, camera, player, frameIndex++, "Stop", rows);
                yield return new WaitForSeconds(0.1f);
            }

            File.WriteAllText(Path.Combine(outputPath, "FRAME_MANIFEST.tsv"), string.Join("\n", rows) + "\n");
            Assert.That(frameIndex, Is.EqualTo(33));
            Assert.That(player.transform.position, Is.Not.EqualTo(new Vector3(0.5073166f, 0.09123707f, -43.26021f)));
        }

        private static void Capture(
            string outputPath,
            Camera sourceCamera,
            PlayerController player,
            int frameIndex,
            string phase,
            ICollection<string> rows)
        {
            var fileName = $"frame-{frameIndex:000}.png";
            var cameraObject = new GameObject("__PlayerRuntimeEvidenceCamera");
            var renderTexture = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32);
            var texture = new Texture2D(Width, Height, TextureFormat.RGB24, false, false);
            try
            {
                var camera = cameraObject.AddComponent<Camera>();
                camera.CopyFrom(sourceCamera);
                camera.enabled = false;
                camera.transform.SetPositionAndRotation(sourceCamera.transform.position, sourceCamera.transform.rotation);
                camera.aspect = (float)Width / Height;
                camera.targetTexture = renderTexture;
                renderTexture.Create();
                camera.Render();
                RenderTexture.active = renderTexture;
                texture.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
                texture.Apply(false, false);
                var bytes = texture.EncodeToPNG();
                File.WriteAllBytes(Path.Combine(outputPath, fileName), bytes);
                rows.Add(string.Join("\t", new[]
                {
                    fileName,
                    phase,
                    Format(player.transform.position),
                    player.CurrentHorizontalSpeed.ToString("F4", CultureInfo.InvariantCulture),
                    player.AnimationDriver.CurrentSpeed.ToString("F4", CultureInfo.InvariantCulture),
                    Format(sourceCamera.transform.position),
                    Format(sourceCamera.transform.eulerAngles),
                    Hash(bytes)
                }));
            }
            finally
            {
                cameraObject.GetComponent<Camera>().targetTexture = null;
                RenderTexture.active = null;
                renderTexture.Release();
                UnityEngine.Object.DestroyImmediate(renderTexture);
                UnityEngine.Object.DestroyImmediate(texture);
                UnityEngine.Object.DestroyImmediate(cameraObject);
            }
        }

        private static IEnumerator LoadVillage()
        {
            yield return UnloadSceneIfLoaded(VillageScenePath);
            yield return SceneManager.LoadSceneAsync(VillageScenePath, LoadSceneMode.Single);
            var scene = SceneManager.GetSceneByPath(VillageScenePath);
            Assert.That(scene.IsValid() && scene.isLoaded, Is.True);
            SceneManager.SetActiveScene(scene);
            yield return WaitFrames(5);
        }

        private static IEnumerator UnloadSceneIfLoaded(string scenePathOrName)
        {
            var scene = SceneManager.GetSceneByName(scenePathOrName);
            if (!scene.IsValid() || !scene.isLoaded)
            {
                scene = SceneManager.GetSceneByPath(scenePathOrName);
            }

            if (scene.IsValid() && scene.isLoaded)
            {
                if (SceneManager.sceneCount == 1)
                {
                    var host = SceneManager.CreateScene(TestHostSceneName);
                    SceneManager.SetActiveScene(host);
                }

                yield return SceneManager.UnloadSceneAsync(scene);
            }
        }

        private static IEnumerator WaitFrames(int count)
        {
            for (var index = 0; index < count; index++)
            {
                yield return null;
            }
        }

        private static string Format(Vector3 value)
        {
            return FormattableString.Invariant($"{value.x:F4},{value.y:F4},{value.z:F4}");
        }

        private static string Hash(byte[] bytes)
        {
            using (var sha = System.Security.Cryptography.SHA256.Create())
            {
                return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", string.Empty);
            }
        }
    }
}