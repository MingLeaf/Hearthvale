using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Hearthvale.Tests.EditMode
{
    public sealed class VillageBuildSettingsTests
    {
        private const string VillageScenePath = "Assets/_Project/Scenes/Village.unity";
        private const string SampleScenePath = "Assets/Scenes/SampleScene.unity";

        [Test]
        public void VillageIsTheSoleBuildSceneAtPersistedIndexZero()
        {
            var sceneGuid = AssetDatabase.AssetPathToGUID(VillageScenePath);
            Assert.That(sceneGuid, Is.Not.Empty, "Village.unity has no imported asset GUID.");
            Assert.That(AssetDatabase.LoadAssetAtPath<SceneAsset>(VillageScenePath), Is.Not.Null);

            Assert.That(EditorBuildSettings.scenes, Has.Length.EqualTo(1));
            var buildScene = EditorBuildSettings.scenes[0];
            Assert.That(buildScene.enabled, Is.True);
            Assert.That(buildScene.path, Is.EqualTo(VillageScenePath));
            Assert.That(buildScene.guid.ToString(), Is.EqualTo(sceneGuid));

            var persistedBuildSettings = File.ReadAllText("ProjectSettings/EditorBuildSettings.asset");
            StringAssert.Contains($"guid: {sceneGuid}", persistedBuildSettings);
            StringAssert.DoesNotContain("guid: 00000000000000000000000000000000", persistedBuildSettings);
        }

        [Test]
        public void SampleSceneIsRetainedButNotConfiguredForBuild()
        {
            Assert.That(AssetDatabase.LoadAssetAtPath<SceneAsset>(SampleScenePath), Is.Not.Null);
            Assert.That(
                EditorBuildSettings.scenes,
                Has.None.Matches<EditorBuildSettingsScene>(scene => scene.path == SampleScenePath));
        }
    }
}