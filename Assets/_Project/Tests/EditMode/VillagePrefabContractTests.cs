using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Hearthvale.Tests.EditMode
{
    public sealed class VillagePrefabContractTests
    {
        private const string ThirdPartyRoot = "Assets/ThirdParty/Quaternius";
        private const string PrefabRoot = "Assets/_Project/Prefabs/Village";
        private const string MaterialRoot = "Assets/_Project/Art/Materials/Village";
        private const string ExcludedModel = "House_4";
        private const float AnchorStandRadius = 1f;
        private const float AnchorColliderClearance = 2f;

        private static readonly HashSet<string> BuildingPrefabs = new HashSet<string>(StringComparer.Ordinal)
        {
            "Blacksmith", "Inn", "Stable", "House_1", "House_2", "House_3"
        };

        private static readonly HashSet<string> WorkPrefabs = new HashSet<string>(StringComparer.Ordinal)
        {
            "Anvil", "Workbench"
        };

        private static readonly HashSet<string> InteractionPrefabs = new HashSet<string>(StringComparer.Ordinal)
        {
            "MarketStand_1", "MarketStand_2", "Well", "Bonfire_Lit", "Table_Large"
        };

        private static readonly HashSet<string> NoColliderPrefabs = new HashSet<string>(StringComparer.Ordinal)
        {
            "Bag_Open", "Bags", "Bottle_1", "Mug", "Pebble_Round_1", "Fern_1",
            "Flower_3_Group", "Flower_4_Group", "Grass_Common_Tall", "Grass_Wispy_Tall"
        };

        [Test]
        public void PrefabAssetsMatchApprovedUsableModelSelection()
        {
            var expectedNames = Directory.GetFiles(ToFullPath(ThirdPartyRoot), "*.fbx", SearchOption.AllDirectories)
                .Select(Path.GetFileNameWithoutExtension)
                .Where(name => !string.Equals(name, ExcludedModel, StringComparison.Ordinal))
                .OrderBy(name => name, StringComparer.Ordinal)
                .ToArray();
            var actualNames = AssetDatabase.FindAssets("t:Prefab", new[] { PrefabRoot })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Select(Path.GetFileNameWithoutExtension)
                .OrderBy(name => name, StringComparer.Ordinal)
                .ToArray();

            Assert.That(actualNames, Is.EqualTo(expectedNames), "Prefab set does not exactly match the approved usable model selection.");
            Assert.That(actualNames, Does.Not.Contain(ExcludedModel), "House_4 was excluded from Prefabs because its measured height is unusable.");
        }

        [Test]
        public void PrefabsHaveSeparatedVisualCollisionAndAnchorOwnership()
        {
            foreach (var path in EnumeratePrefabPaths())
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                Assert.That(prefab, Is.Not.Null, $"Prefab cannot be loaded: {path}");
                var name = Path.GetFileNameWithoutExtension(path);
                var visual = prefab.transform.Find("Visual");
                var collision = prefab.transform.Find("Collision");
                var anchors = prefab.transform.Find("Anchors");
                Assert.That(visual, Is.Not.Null, $"Missing Visual root: {path}");
                Assert.That(collision, Is.Not.Null, $"Missing Collision root: {path}");
                Assert.That(anchors, Is.Not.Null, $"Missing Anchors root: {path}");

                var renderers = prefab.GetComponentsInChildren<Renderer>(true);
                Assert.That(renderers, Is.Not.Empty, $"No visible Renderer: {path}");
                Assert.That(renderers.All(renderer => renderer.transform.IsChildOf(visual)), Is.True, $"Renderer exists outside Visual: {path}");
                Assert.That(collision.GetComponentsInChildren<Renderer>(true), Is.Empty, $"Collision root contains visual content: {path}");
                Assert.That(prefab.GetComponentsInChildren<MonoBehaviour>(true), Is.Empty, $"Prefab contains a deferred gameplay script: {path}");

                var colliders = collision.GetComponents<Collider>();
                if (NoColliderPrefabs.Contains(name))
                {
                    Assert.That(colliders, Is.Empty, $"Small or non-blocking decoration has a traversal Collider: {path}");
                }
                else
                {
                    Assert.That(colliders, Is.Not.Empty, $"Large or interactable Prefab lacks a basic Collider: {path}");
                    Assert.That(colliders.All(collider => collider is BoxCollider || collider is CapsuleCollider || collider is SphereCollider), Is.True, $"Prefab uses an unsupported complex Collider: {path}");
                }

                var expectedAnchors = ExpectedAnchors(name);
                var actualAnchors = anchors.Cast<Transform>().Select(anchor => anchor.name).OrderBy(value => value, StringComparer.Ordinal).ToArray();
                Assert.That(actualAnchors, Is.EqualTo(expectedAnchors), $"Anchor set does not match actual use: {path}");
                foreach (var anchor in anchors.Cast<Transform>())
                {
                    Assert.That(anchor.GetComponents<Component>().Length, Is.EqualTo(1), $"Anchor is not a transform-only leaf: {path}/{anchor.name}");
                    Assert.That(anchor.GetComponentsInChildren<Collider>(true), Is.Empty, $"Anchor contains a Collider: {path}/{anchor.name}");
                    Assert.That(anchor.GetComponentsInChildren<Renderer>(true), Is.Empty, $"Anchor contains a Renderer: {path}/{anchor.name}");
                }
            }
        }

        [Test]
        public void VisibleRenderersUseCompleteProjectUrpMaterials()
        {
            foreach (var path in EnumeratePrefabPaths())
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                foreach (var renderer in prefab.GetComponentsInChildren<Renderer>(true))
                {
                    Assert.That(renderer.sharedMaterials, Is.Not.Empty, $"Renderer has no material slots: {path}/{renderer.name}");
                    foreach (var material in renderer.sharedMaterials)
                    {
                        Assert.That(material, Is.Not.Null, $"Renderer has a null material: {path}/{renderer.name}");
                        Assert.That(material.shader, Is.Not.Null, $"Material has no shader: {path}/{renderer.name}");
                        Assert.That(material.shader.name, Is.EqualTo("Universal Render Pipeline/Lit"), $"Prefab uses a non-URP material: {path}/{renderer.name} -> {material.name}");
                        var materialPath = AssetDatabase.GetAssetPath(material);
                        Assert.That(materialPath, Does.StartWith(MaterialRoot + "/"), $"Prefab does not use a project-owned Village material: {path}/{renderer.name} -> {materialPath}");
                    }
                }
            }
        }

        [Test]
        public void AnchorsAreGroundedAndOutsidePhysicalObstacles()
        {
            foreach (var path in EnumeratePrefabPaths())
            {
                var name = Path.GetFileNameWithoutExtension(path);
                var prefab = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    var anchors = prefab.transform.Find("Anchors");
                    var colliders = prefab.transform.Find("Collision").GetComponents<Collider>();
                    foreach (var anchor in anchors.Cast<Transform>())
                    {
                        var position = anchor.position;
                        Assert.That(position.y, Is.InRange(0f, 0.15f), $"Anchor is not grounded: {path}/{anchor.name}");
                        var forward = anchor.forward;
                        forward.y = 0f;
                        Assert.That(forward.sqrMagnitude, Is.GreaterThan(0.95f), $"Anchor has no usable horizontal facing direction: {path}/{anchor.name}");

                        foreach (var collider in colliders)
                        {
                            Assert.That(
                                HorizontalClearance(position, collider.bounds),
                                Is.GreaterThanOrEqualTo(AnchorColliderClearance - 0.01f),
                                $"Anchor lacks 2 m Collider clearance while preserving a 1 m standing radius: {path}/{anchor.name} -> {collider.GetType().Name}");
                        }
                    }
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(prefab);
                }
            }
        }

        private static string[] EnumeratePrefabPaths()
        {
            return AssetDatabase.FindAssets("t:Prefab", new[] { PrefabRoot })
                .Select(AssetDatabase.GUIDToAssetPath)
                .OrderBy(path => path, StringComparer.Ordinal)
                .ToArray();
        }

        private static string[] ExpectedAnchors(string prefabName)
        {
            var result = new List<string>();
            if (BuildingPrefabs.Contains(prefabName)) result.Add("Entrance");
            if (WorkPrefabs.Contains(prefabName)) result.Add("Work");
            if (InteractionPrefabs.Contains(prefabName)) result.Add("Interaction");
            return result.OrderBy(value => value, StringComparer.Ordinal).ToArray();
        }

        private static float HorizontalClearance(Vector3 point, Bounds bounds)
        {
            var x = Mathf.Max(0f, Mathf.Max(bounds.min.x - point.x, point.x - bounds.max.x));
            var z = Mathf.Max(0f, Mathf.Max(bounds.min.z - point.z, point.z - bounds.max.z));
            return Mathf.Sqrt(x * x + z * z);
        }

        private static string ToFullPath(string assetPath)
        {
            return Path.GetFullPath(Path.Combine(Application.dataPath, "..", assetPath.Replace('/', Path.DirectorySeparatorChar)));
        }
    }
}
