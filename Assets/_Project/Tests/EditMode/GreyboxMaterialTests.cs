using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Hearthvale.Tests.EditMode
{
    public sealed class GreyboxMaterialTests
    {
        private const string MaterialsRoot = "Assets/_Project/Materials/Greybox";
        private const string UrpLitShaderName = "Universal Render Pipeline/Lit";

        private static readonly string[] RequiredMaterials =
        {
            "Ground",
            "Road",
            "Market",
            "Farm",
            "Buildings",
            "Timber",
            "Roof",
            "Woodland"
        };

        [Test]
        public void EveryGreyboxMaterialUsesUrpLitAndHasABaseColor()
        {
            foreach (var materialName in RequiredMaterials)
            {
                var material = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialsRoot}/{materialName}.mat");
                Assert.That(material, Is.Not.Null, $"Missing greybox material: {materialName}");
                Assert.That(material.shader, Is.Not.Null, $"Material '{materialName}' has no shader.");
                Assert.That(
                    material.shader.name,
                    Is.EqualTo(UrpLitShaderName),
                    $"Material '{materialName}' must use the URP Lit shader.");
                Assert.That(
                    material.HasProperty("_BaseColor"),
                    Is.True,
                    $"Material '{materialName}' must expose the URP _BaseColor property.");
                Assert.That(
                    material.GetColor("_BaseColor").a,
                    Is.GreaterThan(0f),
                    $"Material '{materialName}' must have a non-transparent base color.");
            }
        }

        [Test]
        public void GreyboxPaletteProvidesDistinctRegionalColors()
        {
            var colors = RequiredMaterials
                .Select(name => AssetDatabase.LoadAssetAtPath<Material>($"{MaterialsRoot}/{name}.mat"))
                .Where(material => material != null && material.HasProperty("_BaseColor"))
                .Select(material => material.GetColor("_BaseColor"))
                .ToArray();

            Assert.That(colors, Has.Length.EqualTo(RequiredMaterials.Length));
            Assert.That(colors.Distinct().Count(), Is.EqualTo(RequiredMaterials.Length));
        }
    }
}