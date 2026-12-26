using System;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using Hearthvale.Presentation.Npc;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Hearthvale.Editor.Navigation
{
    /// <summary>
    /// Renders 5 uniform 512x512 portrait PNGs from the formal Village NPC prefabs using an isolated
    /// camera/light/background rig. Idempotent: re-running overwrites the same PNGs and keeps GUIDs.
    /// </summary>
    public static class NpcPortraitRenderer
    {
        public const string OutputDirectory = "Assets/_Project/UI/Portraits";
        private const int Size = 512;
        private const string ManifestPath = OutputDirectory + "/PORTRAITS_MANIFEST.tsv";

        [MenuItem("Tools/Hearthvale/Phase 2/Render NPC Portraits")]
        public static void RenderFromMenu()
        {
            Render();
        }

        public static void RenderFromCommandLine()
        {
            Render();
        }

        public static void Render()
        {
            Directory.CreateDirectory(OutputDirectory);
            var scene = EditorSceneManager.OpenScene(VillageNpcInstaller.VillageScenePath, OpenSceneMode.Single);
            var roots = scene.GetRootGameObjects();
            if (roots.Length != 1 || roots[0].name != "Village")
            {
                throw new InvalidOperationException("Village scene must have one Village root.");
            }

            var root = roots[0].transform;
            var rows = new StringBuilder();
            rows.AppendLine("file\tsize\tsha256\tview\tbackground");
            var npcsRoot = root.Find("Npcs");
            var names = new[]
            {
                ("npc.farmer.mira", "FarmerMira"),
                ("npc.blacksmith.bran", "BlacksmithBran"),
                ("npc.merchant.sela", "MerchantSela"),
                ("npc.tavernkeeper.owen", "TavernKeeperOwen"),
                ("npc.woodcutter.tomas", "WoodcutterTomas")
            };

            var rig = new GameObject("__NpcPortraitRig");
            try
            {
                var camera = rig.AddComponent<Camera>();
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color(0.10f, 0.11f, 0.13f, 1f);
                camera.fieldOfView = 30f;
                camera.nearClipPlane = 0.05f;
                camera.farClipPlane = 50f;
                camera.allowHDR = false;
                camera.allowMSAA = true;
                camera.enabled = false;

                var keyLight = new GameObject("KeyLight").AddComponent<Light>();
                keyLight.transform.SetParent(rig.transform, false);
                keyLight.type = LightType.Directional;
                keyLight.intensity = 1.4f;
                keyLight.color = new Color(1f, 0.96f, 0.90f, 1f);
                keyLight.transform.rotation = Quaternion.Euler(35f, 140f, 0f);
                keyLight.shadows = LightShadows.None;

                var fillLight = new GameObject("FillLight").AddComponent<Light>();
                fillLight.transform.SetParent(rig.transform, false);
                fillLight.type = LightType.Directional;
                fillLight.intensity = 0.7f;
                fillLight.color = new Color(0.75f, 0.82f, 1f, 1f);
                fillLight.transform.rotation = Quaternion.Euler(20f, -40f, 0f);
                fillLight.shadows = LightShadows.None;

                var allRenderers = UnityEngine.Object.FindObjectsOfType<Renderer>(true);
                foreach (var (npcId, objectName) in names)
                {
                    var instance = npcsRoot.Find(objectName);
                    if (instance == null)
                    {
                        throw new InvalidOperationException("NPC instance missing: " + objectName);
                    }

                    var renderer = instance.GetComponentInChildren<SkinnedMeshRenderer>(true);
                    if (renderer == null)
                    {
                        throw new InvalidOperationException("NPC SkinnedMeshRenderer missing: " + objectName);
                    }

                    var bounds = renderer.bounds;
                    var height = Mathf.Max(1.6f, bounds.size.y);
                    // Uniform head + upper-torso framing, viewed from the NPC's own facing direction.
                    var focus = bounds.center + Vector3.up * (height * 0.26f);
                    var extent = height * 0.62f;
                    var halfFovRad = camera.fieldOfView * 0.5f * Mathf.Deg2Rad;
                    var distance = (extent * 0.5f) / Mathf.Tan(halfFovRad) * 1.06f;
                    var facing = instance.forward;
                    if (facing.sqrMagnitude < 0.001f)
                    {
                        facing = Vector3.forward;
                    }

                    var cameraPos = focus + facing.normalized * distance;
                    camera.transform.position = cameraPos;
                    camera.transform.rotation = Quaternion.LookRotation((focus - cameraPos).normalized, Vector3.up);

                    // Isolate the target NPC so the backdrop is a uniform solid color (no scene geometry).
                    var ownRenderers = instance.GetComponentsInChildren<Renderer>(true);
                    var previousEnabled = new bool[allRenderers.Length];
                    for (var i = 0; i < allRenderers.Length; i++)
                    {
                        previousEnabled[i] = allRenderers[i].enabled;
                        allRenderers[i].enabled = Array.IndexOf(ownRenderers, allRenderers[i]) >= 0;
                    }

                    var file = "portrait_" + npcId.Replace('.', '_') + ".png";
                    var fullPath = Path.Combine(OutputDirectory, file);
                    byte[] png;
                    try
                    {
                        png = RenderCamera(camera);
                    }
                    finally
                    {
                        for (var i = 0; i < allRenderers.Length; i++)
                        {
                            allRenderers[i].enabled = previousEnabled[i];
                        }
                    }
                    File.WriteAllBytes(fullPath, png);
                    using (var sha = SHA256.Create())
                    {
                        var hash = BitConverter.ToString(sha.ComputeHash(png)).Replace("-", string.Empty);
                        rows.AppendLine(string.Join("\t", new[]
                        {
                            file, Size + "x" + Size, hash,
                            "uniform-head-upper-torso", "solid-0.10-0.11-0.13"
                        }));
                    }
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(rig);
            }

            File.WriteAllText(ManifestPath, rows.ToString(), new UTF8Encoding(false));
            AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);
            Debug.Log("[NpcPortraitRenderer] Rendered 5 portraits to " + OutputDirectory);
        }

        private static byte[] RenderCamera(Camera camera)
        {
            var previousTarget = camera.targetTexture;
            var previousActive = RenderTexture.active;
            var previousSkybox = RenderSettings.skybox;
            var rt = new RenderTexture(Size, Size, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var tex = new Texture2D(Size, Size, TextureFormat.RGB24, false, false);
            try
            {
                RenderSettings.skybox = null;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color(0.10f, 0.11f, 0.13f, 1f);
                camera.targetTexture = rt;
                camera.Render();
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, Size, Size), 0, 0);
                tex.Apply(false, false);
                return tex.EncodeToPNG();
            }
            finally
            {
                camera.targetTexture = previousTarget;
                RenderTexture.active = previousActive;
                RenderSettings.skybox = previousSkybox;
                UnityEngine.Object.DestroyImmediate(rt);
                UnityEngine.Object.DestroyImmediate(tex);
            }
        }
    }
}
