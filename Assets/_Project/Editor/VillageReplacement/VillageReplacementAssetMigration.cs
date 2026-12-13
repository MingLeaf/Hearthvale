using System;
using UnityEditor;
using UnityEngine;

namespace Hearthvale.Editor.VillageReplacement
{
    public static class VillageReplacementAssetMigration
    {
        public const string SourceRoot = "Assets/Low Poly Fantasy Village";
        public const string TargetRoot = "Assets/ThirdParty/OccaSoftware/LowPolyFantasyVillage";
        public const string DemoSceneGuid = "a6c782db10356fe4a93dd4985d7c143a";
        public const string DemoFbxGuid = "8e590819e6512cd4687400d3587d8f0e";

        private const string TargetParent = "Assets/ThirdParty/OccaSoftware";
        private const string DemoScenePath = TargetRoot + "/Samples/Demo/Scene/Village.unity";
        private const string DemoFbxPath = TargetRoot + "/Samples/Demo/Scene/Village.fbx";

        public static void MigrateFromCommandLine()
        {
            try
            {
                Migrate();
                Debug.Log("OCCA_MIGRATION_OK");
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                Debug.LogError("OCCA_MIGRATION_FAILED");
                throw;
            }
        }

        public static void Migrate()
        {
            var sourceExists = AssetDatabase.IsValidFolder(SourceRoot);
            var targetExists = AssetDatabase.IsValidFolder(TargetRoot);

            if (!sourceExists && !targetExists)
            {
                throw new InvalidOperationException(
                    $"Neither the source folder '{SourceRoot}' nor target folder '{TargetRoot}' exists.");
            }

            if (!sourceExists && targetExists)
            {
                ValidateMigratedAssets();
                Debug.Log($"OCCA_MIGRATION_ALREADY_APPLIED: {SourceRoot} -> {TargetRoot}");
                return;
            }

            if (targetExists)
            {
                throw new InvalidOperationException(
                    $"Refusing to merge '{SourceRoot}' because target '{TargetRoot}' already exists.");
            }

            EnsureAssetFolder(TargetParent);
            var error = AssetDatabase.MoveAsset(SourceRoot, TargetRoot);
            if (!string.IsNullOrEmpty(error))
            {
                throw new InvalidOperationException($"AssetDatabase.MoveAsset failed: {error}");
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            ValidateMigratedAssets();
            Debug.Log($"OCCA_MIGRATION_MOVED: {SourceRoot} -> {TargetRoot}");
        }

        private static void ValidateMigratedAssets()
        {
            if (!AssetDatabase.IsValidFolder(TargetRoot))
            {
                throw new InvalidOperationException($"Migrated target folder '{TargetRoot}' is missing.");
            }

            if (AssetDatabase.IsValidFolder(SourceRoot))
            {
                throw new InvalidOperationException($"Legacy source folder '{SourceRoot}' still exists after migration.");
            }

            var demoScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(DemoScenePath);
            if (demoScene == null)
            {
                throw new InvalidOperationException($"Author demo scene is missing at '{DemoScenePath}'.");
            }

            var demoFbx = AssetDatabase.LoadAssetAtPath<GameObject>(DemoFbxPath);
            if (demoFbx == null)
            {
                throw new InvalidOperationException($"Author full-scene FBX is missing at '{DemoFbxPath}'.");
            }

            var demoSceneGuid = AssetDatabase.AssetPathToGUID(DemoScenePath);
            if (!string.Equals(demoSceneGuid, DemoSceneGuid, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(
                    $"Demo scene GUID changed: expected {DemoSceneGuid}, actual {demoSceneGuid}.");
            }

            var demoFbxGuid = AssetDatabase.AssetPathToGUID(DemoFbxPath);
            if (!string.Equals(demoFbxGuid, DemoFbxGuid, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(
                    $"Demo FBX GUID changed: expected {DemoFbxGuid}, actual {demoFbxGuid}.");
            }
        }

        private static void EnsureAssetFolder(string assetFolder)
        {
            var segments = assetFolder.Split('/');
            var current = segments[0];
            for (var index = 1; index < segments.Length; index++)
            {
                var next = current + "/" + segments[index];
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, segments[index]);
                }

                current = next;
            }
        }
    }
}
