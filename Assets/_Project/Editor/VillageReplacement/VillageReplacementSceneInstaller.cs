using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Hearthvale.Editor.VillageReplacement
{
    public static class VillageReplacementSceneInstaller
    {
        public const string FormalScenePath = "Assets/_Project/Scenes/Village.unity";
        public const string FormalSceneGuid = "48d50c9e36743b5478872439d8aacf31";

        private const string FormalRootName = "Village";
        private const string AuthorLayoutName = "AuthorLayout";
        private const string VisualName = "Visual";
        private const string FullSceneName = "FullScene";
        private const string FbxPath =
            VillageReplacementAssetMigration.TargetRoot + "/Samples/Demo/Scene/Village.fbx";
        private const string DemoScenePath =
            VillageReplacementAssetMigration.TargetRoot + "/Samples/Demo/Scene/Village.unity";

        private static readonly string[] RequiredProjectChildren =
        {
            "Camera",
            "Lighting",
            "WorldRuntime",
            "DebugCanvas",
            "EventSystem"
        };

        private static readonly string[] LegacyArtChildren =
        {
            "Environment",
            "Landmarks"
        };

        private static readonly string[] AllowedReplacementEnvironmentChildren =
        {
            "Woodland",
            "Collision",
            "SafetyBoundary"
        };

        private static readonly string[] AllowedReplacementLandmarkChildren =
        {
            "Market",
            "Farm",
            "Smithy",
            "Tavern",
            "Residences",
            "Anchors"
        };

        [MenuItem("Hearthvale/Village Replacement/3.1 Install Approved Full Scene")]
        public static void InstallFromMenu()
        {
            try
            {
                Install();
                EditorUtility.DisplayDialog(
                    "Hearthvale",
                    "Approved village scene installed and validated. See the Console and SCENE_REPLACEMENT.md.",
                    "OK");
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                Debug.LogError("VILLAGE_REPLACEMENT_INSTALL_FAILED");
                EditorUtility.DisplayDialog(
                    "Hearthvale",
                    "Scene replacement was refused or failed. No unvalidated scene was intentionally saved.\n\n" +
                    exception.Message,
                    "OK");
            }
        }

        public static void InstallFromCommandLine()
        {
            try
            {
                Install();
                Debug.Log("VILLAGE_REPLACEMENT_INSTALL_OK");
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                Debug.LogError("VILLAGE_REPLACEMENT_INSTALL_FAILED");
                if (Application.isBatchMode)
                {
                    EditorApplication.Exit(1);
                    return;
                }

                throw;
            }
        }

        public static void Install()
        {
            ValidateAssetsAndBuildSettings();

            var scene = EditorSceneManager.OpenScene(FormalScenePath, OpenSceneMode.Single);
            Assert(scene.IsValid() && scene.isLoaded,
                $"Formal scene '{FormalScenePath}' did not open as a loaded Single scene.");

            var root = FindUniqueRoot(scene);
            ValidateRequiredProjectChildren(root);
            var existingInstances = FindApprovedFullSceneInstances(scene);
            Assert(existingInstances.Length <= 1,
                "Refusing to modify the scene because multiple approved FullScene prefab instances already exist.");

            if (existingInstances.Length == 1)
            {
                ValidateFormalScene(scene, root, expectLegacyArtAbsent: true, requireCleanScene: true);
                Debug.Log("VILLAGE_REPLACEMENT_ALREADY_INSTALLED");
                LogSummary(scene, dependenciesValidated: false);
                return;
            }

            PreflightFreshReplacement(root);
            var fbxAsset = LoadFbxAsset();
            var oldEnvironment = FindDirectChild(root.transform, "Environment");
            var oldLandmarks = FindDirectChild(root.transform, "Landmarks");
            var oldChildNames = root.transform.Cast<Transform>()
                .Select(child => child.name)
                .OrderBy(name => name, StringComparer.Ordinal)
                .ToArray();

            GameObject authorLayout = null;
            GameObject visual = null;
            GameObject fullScene = null;
            try
            {
                authorLayout = new GameObject(AuthorLayoutName);
                authorLayout.transform.SetParent(root.transform, false);

                visual = new GameObject(VisualName);
                visual.transform.SetParent(authorLayout.transform, false);

                fullScene = PrefabUtility.InstantiatePrefab(fbxAsset, scene) as GameObject;
                Assert(fullScene != null, $"Unity failed to instantiate '{FbxPath}' as a scene object.");
                fullScene.name = FullSceneName;
                fullScene.transform.SetParent(visual.transform, false);
                fullScene.transform.localPosition = Vector3.zero;
                fullScene.transform.localRotation = Quaternion.identity;
                fullScene.transform.localScale = Vector3.one;

                ValidateFormalScene(scene, root, expectLegacyArtAbsent: false, requireCleanScene: false);

                DestroyImmediateChecked(oldEnvironment.gameObject, "legacy Environment art");
                DestroyImmediateChecked(oldLandmarks.gameObject, "legacy Landmarks art");
                ValidateFormalScene(scene, root, expectLegacyArtAbsent: true, requireCleanScene: false);

                EditorSceneManager.MarkSceneDirty(scene);
                Assert(EditorSceneManager.SaveScene(scene, FormalScenePath),
                    $"Unity failed to save formal scene '{FormalScenePath}'.");
                AssetDatabase.SaveAssets();
            }
            catch
            {
                // Any failure before the explicit SaveScene leaves the on-disk formal scene untouched.
                if (scene.IsValid() && scene.isLoaded && scene.isDirty)
                {
                    EditorSceneManager.OpenScene(FormalScenePath, OpenSceneMode.Single);
                }

                throw;
            }

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            ValidateAssetsAndBuildSettings();

            scene = EditorSceneManager.OpenScene(FormalScenePath, OpenSceneMode.Single);
            root = FindUniqueRoot(scene);
            ValidateFormalScene(scene, root, expectLegacyArtAbsent: true, requireCleanScene: true);
            ValidatePersistedDependencies();

            Debug.Log($"VILLAGE_REPLACEMENT_SAVED={FormalScenePath}");
            Debug.Log($"VILLAGE_REPLACEMENT_PREVIOUS_CHILDREN={string.Join("|", oldChildNames)}");
            Debug.Log("VILLAGE_REPLACEMENT_LEGACY_ART_REMOVED=Environment|Landmarks");
            LogSummary(scene, dependenciesValidated: true);
        }

        private static void ValidateAssetsAndBuildSettings()
        {
            var formalSceneAsset = AssetDatabase.LoadAssetAtPath<SceneAsset>(FormalScenePath);
            Assert(formalSceneAsset != null, $"Formal scene asset is missing at '{FormalScenePath}'.");

            var sceneGuid = AssetDatabase.AssetPathToGUID(FormalScenePath);
            Assert(string.Equals(sceneGuid, FormalSceneGuid, StringComparison.OrdinalIgnoreCase),
                $"Formal scene GUID changed: expected {FormalSceneGuid}, actual {sceneGuid}.");

            LoadFbxAsset();

            var fbxGuid = AssetDatabase.AssetPathToGUID(FbxPath);
            Assert(string.Equals(
                    fbxGuid,
                    VillageReplacementAssetMigration.DemoFbxGuid,
                    StringComparison.OrdinalIgnoreCase),
                $"Author FBX GUID changed: expected {VillageReplacementAssetMigration.DemoFbxGuid}, actual {fbxGuid}.");

            var demoGuid = AssetDatabase.AssetPathToGUID(DemoScenePath);
            Assert(string.Equals(
                    demoGuid,
                    VillageReplacementAssetMigration.DemoSceneGuid,
                    StringComparison.OrdinalIgnoreCase),
                $"Author Demo Scene GUID changed: expected {VillageReplacementAssetMigration.DemoSceneGuid}, actual {demoGuid}.");

            var buildScenes = EditorBuildSettings.scenes;
            Assert(buildScenes.Length == 1,
                $"Refusing to modify the scene because Build Settings contains {buildScenes.Length} entries instead of one.");
            Assert(buildScenes[0].enabled, "The sole Build Settings scene is disabled.");
            Assert(string.Equals(buildScenes[0].path, FormalScenePath, StringComparison.Ordinal),
                $"The Build Settings first scene is '{buildScenes[0].path}', not '{FormalScenePath}'.");
            Assert(string.Equals(
                    buildScenes[0].guid.ToString(),
                    FormalSceneGuid,
                    StringComparison.OrdinalIgnoreCase),
                "The Build Settings first-scene GUID does not match the formal scene GUID.");
        }

        private static GameObject LoadFbxAsset()
        {
            var fbxAsset = AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath);
            Assert(fbxAsset != null, $"Author full-scene FBX is missing at '{FbxPath}'.");
            return fbxAsset;
        }

        private static GameObject FindUniqueRoot(Scene scene)
        {
            var roots = scene.GetRootGameObjects();
            Assert(roots.Length == 1,
                $"Formal scene must have exactly one root object, found {roots.Length}: {string.Join(", ", roots.Select(root => root.name))}.");
            Assert(string.Equals(roots[0].name, FormalRootName, StringComparison.Ordinal),
                $"Formal scene root is '{roots[0].name}', not '{FormalRootName}'.");
            Assert(!PrefabUtility.IsPartOfPrefabInstance(roots[0]),
                "The formal Village root must remain project-owned and cannot be a prefab instance.");
            return roots[0];
        }

        private static void ValidateRequiredProjectChildren(GameObject root)
        {
            foreach (var childName in RequiredProjectChildren)
            {
                var child = FindDirectChild(root.transform, childName);
                Assert(child != null,
                    $"Required project-owned child 'Village/{childName}' is missing from the formal scene.");
            }
        }

        private static void PreflightFreshReplacement(GameObject root)
        {
            Assert(FindDirectChild(root.transform, AuthorLayoutName) == null,
                "Refusing to replace scene because a project-owned 'Village/AuthorLayout' already exists without the approved FullScene.");

            foreach (var childName in LegacyArtChildren)
            {
                var child = FindDirectChild(root.transform, childName);
                Assert(child != null,
                    $"Refusing to replace scene because legacy art child 'Village/{childName}' is missing.");
                Assert(!PrefabUtility.IsPartOfPrefabInstance(child),
                    $"Refusing to replace scene because legacy art child 'Village/{childName}' is not project-owned.");
            }

            var fullScenesUnderWrongPaths = root.GetComponentsInChildren<Transform>(true)
                .Where(transform => string.Equals(transform.name, FullSceneName, StringComparison.Ordinal))
                .ToArray();
            Assert(fullScenesUnderWrongPaths.Length == 0,
                "Refusing to replace scene because a conflicting object named 'FullScene' already exists.");
        }

        private static GameObject[] FindApprovedFullSceneInstances(Scene scene)
        {
            return scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<Transform>(true))
                .Where(transform => PrefabUtility.IsPartOfPrefabInstance(transform))
                .Select(transform => PrefabUtility.GetOutermostPrefabInstanceRoot(transform))
                .Where(root => root != null)
                .Distinct()
                .Where(root => string.Equals(
                    PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(root),
                    FbxPath,
                    StringComparison.Ordinal))
                .ToArray();
        }

        private static void ValidateFormalScene(
            Scene scene,
            GameObject root,
            bool expectLegacyArtAbsent,
            bool requireCleanScene)
        {
            Assert(scene.IsValid() && scene.isLoaded,
                "Formal scene validation requires a loaded scene.");
            Assert(!requireCleanScene || !scene.isDirty,
                "Formal scene validation requires a clean scene at this checkpoint.");
            Assert(string.Equals(scene.path, FormalScenePath, StringComparison.Ordinal),
                $"Loaded scene path is '{scene.path}', not '{FormalScenePath}'.");
            Assert(SceneManager.sceneCount == 1,
                $"Expected exactly one loaded scene, found {SceneManager.sceneCount}.");
            Assert(string.Equals(root.name, FormalRootName, StringComparison.Ordinal),
                $"Formal scene root is '{root.name}', not '{FormalRootName}'.");

            ValidateRequiredProjectChildren(root);
            var authorLayout = FindDirectChild(root.transform, AuthorLayoutName);
            Assert(authorLayout != null, "Village/AuthorLayout is missing after replacement.");
            var visual = FindDirectChild(authorLayout.transform, VisualName);
            Assert(visual != null, "Village/AuthorLayout/Visual is missing after replacement.");
            var fullScene = FindDirectChild(visual.transform, FullSceneName);
            Assert(fullScene != null, "Village/AuthorLayout/Visual/FullScene is missing after replacement.");
            Assert(PrefabUtility.IsPartOfPrefabInstance(fullScene),
                "FullScene is not a prefab instance.");
            Assert(PrefabUtility.GetPrefabInstanceStatus(fullScene) != PrefabInstanceStatus.MissingAsset,
                "FullScene reports a missing prefab asset.");
            Assert(string.Equals(
                    PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(fullScene),
                    FbxPath,
                    StringComparison.Ordinal),
                "FullScene does not resolve to the approved author FBX.");
            Assert(string.Equals(
                    PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(
                        PrefabUtility.GetOutermostPrefabInstanceRoot(fullScene.transform)),
                    FbxPath,
                    StringComparison.Ordinal),
                "FullScene's outermost prefab instance does not resolve to the approved author FBX.");
            Assert(fullScene.transform.localPosition == Vector3.zero,
                "FullScene local position is not zero.");
            Assert(Quaternion.Angle(fullScene.transform.localRotation, Quaternion.identity) < 0.0001f,
                "FullScene local rotation is not identity.");
            Assert((fullScene.transform.localScale - Vector3.one).sqrMagnitude < 0.0000001f,
                "FullScene local scale is not one.");

            var instances = FindApprovedFullSceneInstances(scene);
            Assert(instances.Length == 1,
                $"Expected exactly one approved FullScene instance, found {instances.Length}.");
            Assert(string.Equals(
                    GetPath(instances[0].transform),
                    GetPath(fullScene.transform),
                    StringComparison.Ordinal),
                "The sole approved FullScene instance is not at Village/AuthorLayout/Visual/FullScene.");

            if (expectLegacyArtAbsent)
            {
                ValidateReplacementOwnedHierarchy(root);
            }

            AssertSceneHasNoMissingReferences(scene);
            AssertNoAdditiveDemoScene(scene);
        }

        private static void ValidateReplacementOwnedHierarchy(GameObject root)
        {
            foreach (var legacyChildName in new[] { "Ground", "Roads" })
            {
                Assert(FindDirectChild(root.transform, legacyChildName) == null,
                    $"Legacy graybox child 'Village/{legacyChildName}' remains after replacement.");
            }

            var environment = FindDirectChild(root.transform, "Environment");
            if (environment != null)
            {
                Assert(!PrefabUtility.IsPartOfPrefabInstance(environment),
                    "Village/Environment must remain project-owned.");
                ValidateDirectChildren(
                    environment.transform,
                    AllowedReplacementEnvironmentChildren,
                    "Village/Environment");
            }

            var landmarks = FindDirectChild(root.transform, "Landmarks");
            if (landmarks == null)
            {
                return;
            }

            Assert(!PrefabUtility.IsPartOfPrefabInstance(landmarks),
                "Village/Landmarks must remain project-owned.");
            ValidateDirectChildren(
                landmarks.transform,
                AllowedReplacementLandmarkChildren,
                "Village/Landmarks");

            foreach (var areaName in AllowedReplacementLandmarkChildren
                         .Where(name => !string.Equals(name, "Anchors", StringComparison.Ordinal)))
            {
                var area = FindDirectChild(landmarks.transform, areaName);
                if (area == null)
                {
                    continue;
                }

                Assert(!PrefabUtility.IsPartOfPrefabInstance(area),
                    $"Functional area 'Village/Landmarks/{areaName}' must remain project-owned.");
                ValidateDirectChildren(
                    area.transform,
                    new[] { "Anchors" },
                    $"Village/Landmarks/{areaName}");
            }
        }

        private static void ValidateDirectChildren(
            Transform parent,
            IEnumerable<string> allowedNames,
            string parentPath)
        {
            var allowed = new HashSet<string>(allowedNames, StringComparer.Ordinal);
            foreach (var child in parent.Cast<Transform>())
            {
                Assert(allowed.Contains(child.name),
                    $"Unexpected project-owned child '{parentPath}/{child.name}' would conflict with the replacement hierarchy.");
                Assert(!PrefabUtility.IsPartOfPrefabInstance(child),
                    $"Replacement hierarchy child '{parentPath}/{child.name}' must remain project-owned.");
            }
        }

        private static void AssertSceneHasNoMissingReferences(Scene scene)
        {
            var missingScripts = new List<string>();
            var danglingReferences = new List<string>();
            var brokenRendererAssets = new List<string>();

            foreach (var root in scene.GetRootGameObjects())
            {
                foreach (var transform in root.GetComponentsInChildren<Transform>(true))
                {
                    var count = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(transform.gameObject);
                    if (count > 0)
                    {
                        missingScripts.Add($"{GetPath(transform)} ({count})");
                    }
                }

                foreach (var component in root.GetComponentsInChildren<Component>(true))
                {
                    if (component == null)
                    {
                        danglingReferences.Add($"{root.name}/<missing component>");
                        continue;
                    }

                    ScanSerializedReferences(component, danglingReferences);
                    FindBrokenRendererAssets(component, brokenRendererAssets, GetPath(component.transform));
                }
            }

            Assert(missingScripts.Count == 0,
                "Formal scene contains missing scripts: " + string.Join(", ", missingScripts));
            Assert(danglingReferences.Count == 0,
                "Formal scene contains unresolved serialized object references: " + string.Join(", ", danglingReferences.Take(20)));
            Assert(brokenRendererAssets.Count == 0,
                "Formal scene contains missing renderer assets: " + string.Join(", ", brokenRendererAssets.Take(20)));
        }

        private static void ScanSerializedReferences(Component component, List<string> danglingReferences)
        {
            var serializedObject = new SerializedObject(component);
            var property = serializedObject.GetIterator();
            while (property.NextVisible(true))
            {
                if (property.propertyType != SerializedPropertyType.ObjectReference ||
                    property.objectReferenceInstanceIDValue == 0 ||
                    property.objectReferenceValue != null)
                {
                    continue;
                }

                danglingReferences.Add(
                    $"{GetPath(component.transform)}::{component.GetType().Name}.{property.propertyPath}");
            }
        }

        private static void FindBrokenRendererAssets(
            Component component,
            List<string> brokenRendererAssets,
            string objectPath)
        {
            if (component is MeshFilter meshFilter && meshFilter.sharedMesh == null)
            {
                brokenRendererAssets.Add($"{objectPath}::MeshFilter.sharedMesh");
            }

            if (component is Renderer renderer)
            {
                var materials = renderer.sharedMaterials;
                for (var index = 0; index < materials.Length; index++)
                {
                    if (materials[index] == null)
                    {
                        brokenRendererAssets.Add($"{objectPath}::{component.GetType().Name}.sharedMaterials[{index}]");
                    }
                }
            }

            if (component is MeshCollider meshCollider && meshCollider.sharedMesh == null)
            {
                brokenRendererAssets.Add($"{objectPath}::MeshCollider.sharedMesh");
            }
        }

        private static void AssertNoAdditiveDemoScene(Scene scene)
        {
            Assert(SceneManager.sceneCount == 1,
                $"Formal scene validation expected 1 loaded scene, found {SceneManager.sceneCount}.");
            var loadedScenes = Enumerable.Range(0, SceneManager.sceneCount)
                .Select(SceneManager.GetSceneAt)
                .ToArray();
            Assert(loadedScenes.Length == 1 && loadedScenes[0] == scene,
                "Formal scene is not the sole and active loaded scene.");
            Assert(!loadedScenes.Any(loaded => string.Equals(loaded.path, DemoScenePath, StringComparison.Ordinal)),
                "The author Demo Scene is loaded additively with the formal scene.");
        }

        private static void ValidatePersistedDependencies()
        {
            var dependencies = AssetDatabase.GetDependencies(FormalScenePath, true);
            Assert(dependencies.Contains(FbxPath, StringComparer.Ordinal),
                $"Persisted formal scene dependencies do not include '{FbxPath}'.");
            Assert(!dependencies.Contains(DemoScenePath, StringComparer.Ordinal),
                $"Persisted formal scene dependencies unexpectedly include '{DemoScenePath}'.");
            Assert(dependencies.All(dependency => !string.IsNullOrEmpty(dependency)),
                "Unity dependency resolution returned an empty asset path.");

            var sceneText = File.ReadAllText(FormalScenePath);
            Assert(sceneText.Contains(VillageReplacementAssetMigration.DemoFbxGuid, StringComparison.Ordinal),
                "Persisted formal scene does not serialize the approved FBX GUID.");
            Assert(!sceneText.Contains(VillageReplacementAssetMigration.DemoSceneGuid, StringComparison.Ordinal),
                "Persisted formal scene serializes the author Demo Scene GUID.");
        }

        private static Transform FindDirectChild(Transform parent, string childName)
        {
            Transform match = null;
            for (var index = 0; index < parent.childCount; index++)
            {
                var child = parent.GetChild(index);
                if (!string.Equals(child.name, childName, StringComparison.Ordinal))
                {
                    continue;
                }

                Assert(match == null,
                    $"Expected at most one direct child named '{childName}' under '{GetPath(parent)}'.");
                match = child;
            }

            return match;
        }

        private static void DestroyImmediateChecked(UnityEngine.Object target, string description)
        {
            Assert(target != null, $"Cannot remove {description} because it is null.");
            UnityEngine.Object.DestroyImmediate(target, true);
            Assert(target == null, $"Unity did not remove {description}.");
        }

        private static string GetPath(Transform transform)
        {
            var parts = new Stack<string>();
            for (var current = transform; current != null; current = current.parent)
            {
                parts.Push(current.name);
            }

            return string.Join("/", parts.ToArray());
        }

        private static void LogSummary(Scene scene, bool dependenciesValidated)
        {
            var root = FindUniqueRoot(scene);
            var fullScene = root.transform
                .Find(AuthorLayoutName + "/" + VisualName + "/" + FullSceneName);
            Assert(fullScene != null, "FullScene is missing while writing the validation summary.");

            var transforms = fullScene.GetComponentsInChildren<Transform>(true);
            var renderers = fullScene.GetComponentsInChildren<Renderer>(true);
            var colliders = fullScene.GetComponentsInChildren<Collider>(true);
            var dependencies = AssetDatabase.GetDependencies(FormalScenePath, true);

            var summary = new StringBuilder();
            summary.AppendLine("VILLAGE_REPLACEMENT_SUMMARY_BEGIN");
            summary.AppendLine($"FORMAL_SCENE_PATH={FormalScenePath}");
            summary.AppendLine($"FORMAL_SCENE_GUID={AssetDatabase.AssetPathToGUID(FormalScenePath)}");
            summary.AppendLine($"FBX_PATH={FbxPath}");
            summary.AppendLine($"FBX_GUID={AssetDatabase.AssetPathToGUID(FbxPath)}");
            summary.AppendLine($"DEMO_SCENE_PATH={DemoScenePath}");
            summary.AppendLine($"DEMO_SCENE_GUID={AssetDatabase.AssetPathToGUID(DemoScenePath)}");
            summary.AppendLine($"SCENE_LOADED_COUNT={SceneManager.sceneCount}");
            summary.AppendLine($"FORMAL_ROOT_COUNT={scene.GetRootGameObjects().Length}");
            summary.AppendLine($"APPROVED_FULL_SCENE_INSTANCE_COUNT={FindApprovedFullSceneInstances(scene).Length}");
            summary.AppendLine($"AUTHOR_TRANSFORM_COUNT={transforms.Length}");
            summary.AppendLine($"AUTHOR_RENDERER_COUNT={renderers.Length}");
            summary.AppendLine($"AUTHOR_COLLIDER_COUNT={colliders.Length}");
            summary.AppendLine($"DEPENDENCY_COUNT={dependencies.Length}");
            summary.AppendLine($"DEPENDENCIES_VALIDATED={dependenciesValidated}");
            summary.AppendLine($"DEMO_SCENE_DEPENDENCY={dependencies.Contains(DemoScenePath, StringComparer.Ordinal)}");
            summary.AppendLine($"BUILD_SETTINGS_SCENE_COUNT={EditorBuildSettings.scenes.Length}");
            summary.AppendLine($"BUILD_SETTINGS_FIRST={EditorBuildSettings.scenes.FirstOrDefault()?.path ?? string.Empty}");
            summary.AppendLine("VILLAGE_REPLACEMENT_SUMMARY_END");
            Debug.Log(summary.ToString());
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
