using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Hearthvale.Editor.VillageReplacement
{
    public static class VillageReplacementDemoValidation
    {
        private const string DemoScenePath =
            VillageReplacementAssetMigration.TargetRoot + "/Samples/Demo/Scene/Village.unity";
        private const string DemoFbxPath =
            VillageReplacementAssetMigration.TargetRoot + "/Samples/Demo/Scene/Village.fbx";

        private static readonly string[] ExpectedRootNames =
        {
            "Directional Light",
            "Full scene",
            "Main Camera"
        };

        public static void ValidateFromCommandLine()
        {
            try
            {
                Validate();
                Debug.Log("OCCA_DEMO_VALIDATION_OK");
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                Debug.LogError("OCCA_DEMO_VALIDATION_FAILED");
                if (Application.isBatchMode)
                {
                    EditorApplication.Exit(1);
                    return;
                }

                throw;
            }
        }

        public static void Validate()
        {
            ValidateAssetIdentity();
            ValidateSerializedFbxReference();

            var scene = EditorSceneManager.OpenScene(DemoScenePath, OpenSceneMode.Single);
            Assert(scene.IsValid() && scene.isLoaded, "The author Demo Scene did not open as a loaded scene.");
            Assert(!scene.isDirty, "Opening the author Demo Scene unexpectedly marked it dirty.");

            var roots = scene.GetRootGameObjects();
            var actualRootNames = roots.Select(root => root.name).OrderBy(name => name).ToArray();
            var expectedRootNames = ExpectedRootNames.OrderBy(name => name).ToArray();
            AssertSequenceEqual(
                expectedRootNames,
                actualRootNames,
                "The author Demo Scene root object set changed.");

            var cameras = GetSceneComponents<Camera>(roots);
            Assert(cameras.Count == 1, $"Expected exactly 1 camera, found {cameras.Count}.");
            Assert(cameras[0].enabled, "The author Demo Scene camera is not enabled.");
            Assert(cameras[0].gameObject.name == "Main Camera", "The camera is no longer named 'Main Camera'.");

            var audioListeners = GetSceneComponents<AudioListener>(roots);
            Assert(audioListeners.Count == 1, $"Expected exactly 1 AudioListener, found {audioListeners.Count}.");
            Assert(audioListeners[0].enabled, "The author Demo Scene AudioListener is not enabled.");

            var lights = GetSceneComponents<Light>(roots);
            Assert(lights.Count == 1, $"Expected exactly 1 light, found {lights.Count}.");
            Assert(lights[0].enabled, "The author Demo Scene light is not enabled.");
            Assert(lights[0].type == LightType.Directional, "The author Demo Scene light is no longer directional.");
            Assert(lights[0].gameObject.name == "Directional Light", "The light is no longer named 'Directional Light'.");

            var fullSceneRoots = roots
                .Where(root => PrefabUtility.IsPartOfPrefabInstance(root))
                .Where(root => string.Equals(
                    PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(root),
                    DemoFbxPath,
                    StringComparison.Ordinal))
                .ToArray();
            Assert(fullSceneRoots.Length == 1,
                $"Expected exactly 1 root instance of '{DemoFbxPath}', found {fullSceneRoots.Length}.");
            Assert(fullSceneRoots[0].name == "Full scene",
                "The author full-scene instance root is no longer named 'Full scene'.");
            Assert(
                PrefabUtility.GetPrefabInstanceStatus(fullSceneRoots[0]) != PrefabInstanceStatus.MissingAsset,
                "The author full-scene instance is missing its FBX asset.");

            var missingScriptObjects = new List<string>();
            foreach (var root in roots)
            {
                foreach (var gameObject in root.GetComponentsInChildren<Transform>(true))
                {
                    var missingScripts = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(gameObject.gameObject);
                    if (missingScripts > 0)
                    {
                        missingScriptObjects.Add($"{gameObject.name} ({missingScripts})");
                    }
                }
            }

            Assert(missingScriptObjects.Count == 0,
                "The author Demo Scene contains missing scripts: " + string.Join(", ", missingScriptObjects));

            var dependencyCount = ValidateDependencies();
            var camera = cameras[0];
            var light = lights[0];

            Debug.Log($"OCCA_DEMO_SCENE_GUID={AssetDatabase.AssetPathToGUID(DemoScenePath)}");
            Debug.Log($"OCCA_DEMO_FBX_GUID={AssetDatabase.AssetPathToGUID(DemoFbxPath)}");
            Debug.Log($"OCCA_DEMO_SCENE_PATH={DemoScenePath}");
            Debug.Log($"OCCA_DEMO_FBX_PATH={DemoFbxPath}");
            Debug.Log($"OCCA_DEMO_ROOT_COUNT={roots.Length}");
            Debug.Log($"OCCA_DEMO_ROOTS={string.Join("|", actualRootNames)}");
            Debug.Log("OCCA_DEMO_FULL_SCENE_COUNT=1");
            Debug.Log("OCCA_DEMO_CAMERA_COUNT=1");
            Debug.Log("OCCA_DEMO_AUDIO_LISTENER_COUNT=1");
            Debug.Log("OCCA_DEMO_DIRECTIONAL_LIGHT_COUNT=1");
            Debug.Log($"OCCA_DEMO_DEPENDENCY_COUNT={dependencyCount}");
            Debug.Log($"OCCA_DEMO_CAMERA_POSITION={FormatVector3(camera.transform.position)}");
            Debug.Log($"OCCA_DEMO_CAMERA_ROTATION={FormatVector3(camera.transform.eulerAngles)}");
            Debug.Log($"OCCA_DEMO_CAMERA_FOV={camera.fieldOfView:F4}");
            Debug.Log($"OCCA_DEMO_CAMERA_NEAR_CLIP={camera.nearClipPlane:F4}");
            Debug.Log($"OCCA_DEMO_CAMERA_FAR_CLIP={camera.farClipPlane:F4}");
            Debug.Log($"OCCA_DEMO_LIGHT_POSITION={FormatVector3(light.transform.position)}");
            Debug.Log($"OCCA_DEMO_LIGHT_ROTATION={FormatVector3(light.transform.eulerAngles)}");
            Debug.Log($"OCCA_DEMO_LIGHT_COLOR={FormatColor(light.color)}");
            Debug.Log($"OCCA_DEMO_LIGHT_INTENSITY={light.intensity:F4}");
            Debug.Log($"OCCA_DEMO_LIGHT_SHADOWS={light.shadows}");
            Debug.Log("OCCA_DEMO_MISSING_SCRIPT_COUNT=0");
            Debug.Log($"OCCA_DEMO_POST_OPEN_DIRTY={scene.isDirty}");
        }

        private static void ValidateAssetIdentity()
        {
            Assert(AssetDatabase.LoadAssetAtPath<SceneAsset>(DemoScenePath) != null,
                $"Author Demo Scene is missing at '{DemoScenePath}'.");
            Assert(AssetDatabase.LoadAssetAtPath<GameObject>(DemoFbxPath) != null,
                $"Author full-scene FBX is missing at '{DemoFbxPath}'.");

            var actualSceneGuid = AssetDatabase.AssetPathToGUID(DemoScenePath);
            Assert(
                string.Equals(
                    actualSceneGuid,
                    VillageReplacementAssetMigration.DemoSceneGuid,
                    StringComparison.OrdinalIgnoreCase),
                $"Demo Scene GUID changed: expected {VillageReplacementAssetMigration.DemoSceneGuid}, actual {actualSceneGuid}.");

            var actualFbxGuid = AssetDatabase.AssetPathToGUID(DemoFbxPath);
            Assert(
                string.Equals(
                    actualFbxGuid,
                    VillageReplacementAssetMigration.DemoFbxGuid,
                    StringComparison.OrdinalIgnoreCase),
                $"Demo FBX GUID changed: expected {VillageReplacementAssetMigration.DemoFbxGuid}, actual {actualFbxGuid}.");
        }

        private static void ValidateSerializedFbxReference()
        {
            var sceneText = File.ReadAllText(DemoScenePath);
            var serializedReference = "guid: " + VillageReplacementAssetMigration.DemoFbxGuid;
            Assert(sceneText.Contains(serializedReference, StringComparison.Ordinal),
                "The author Demo Scene no longer serializes the expected FBX GUID reference.");
        }

        private static int ValidateDependencies()
        {
            var dependencies = AssetDatabase.GetDependencies(DemoScenePath, true);
            Assert(dependencies.Contains(DemoFbxPath, StringComparer.Ordinal),
                $"Unity dependency resolution does not include '{DemoFbxPath}'.");
            Assert(dependencies.All(dependency => !string.IsNullOrEmpty(dependency)),
                "Unity dependency resolution returned an empty asset path.");
            return dependencies.Length;
        }

        private static List<T> GetSceneComponents<T>(GameObject[] roots) where T : Component
        {
            var components = new List<T>();
            foreach (var root in roots)
            {
                components.AddRange(root.GetComponentsInChildren<T>(true));
            }

            return components;
        }

        private static void AssertSequenceEqual(string[] expected, string[] actual, string message)
        {
            if (expected.SequenceEqual(actual, StringComparer.Ordinal))
            {
                return;
            }

            throw new InvalidOperationException(
                $"{message} Expected [{string.Join(", ", expected)}], actual [{string.Join(", ", actual)}].");
        }

        private static string FormatVector3(Vector3 value)
        {
            return $"{value.x:R},{value.y:R},{value.z:R}";
        }

        private static string FormatColor(Color value)
        {
            return $"{value.r:R},{value.g:R},{value.b:R},{value.a:R}";
        }

        private static void Assert(bool condition, string message)
        {
            if (!condition)
            {
                throw new InvalidOperationException(message);
            }
        }
    }
}
