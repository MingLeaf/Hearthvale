using System;
using System.IO;
using System.Linq;
using Hearthvale.Agents;
using Hearthvale.Presentation;
using Hearthvale.Presentation.Navigation;
using Hearthvale.Presentation.Npc;
using Hearthvale.World;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Hearthvale.Tests.EditMode
{
    public sealed class NpcRosterContractTests
    {
        private const string VillageScenePath = "Assets/_Project/Scenes/Village.unity";
        private const string FontPath = "Assets/_Project/Fonts/NotoSansSC-Regular.otf";
        private const string FontAssetPath = "Assets/_Project/Fonts/NotoSansSC-Regular SDF.asset";
        private const string OfLPath = "Assets/_Project/Fonts/OFL.txt";
        private const string PortraitsRoot = "Assets/_Project/UI/Portraits";

        private static readonly (string ObjectName, string NpcId, string DisplayName, NpcOccupation Occupation, string AnchorId)[] ApprovedRoster =
        {
            ("FarmerMira", "npc.farmer.mira", "米拉", NpcOccupation.Farmer, "anchor.farm.field_work"),
            ("BlacksmithBran", "npc.blacksmith.bran", "布兰", NpcOccupation.Blacksmith, "anchor.smithy.anvil_work"),
            ("MerchantSela", "npc.merchant.sela", "塞拉", NpcOccupation.Merchant, "anchor.market.stall_02"),
            ("TavernKeeperOwen", "npc.tavernkeeper.owen", "欧文", NpcOccupation.TavernKeeper, "anchor.tavern.keeper_post"),
            ("WoodcutterTomas", "npc.woodcutter.tomas", "托马斯", NpcOccupation.Woodcutter, "anchor.woodland.edge_work")
        };

        private static readonly (string Prefix, string ObjectName)[] StaticResidents =
        {
            ("Blacksmith", "BlacksmithBran"),
            ("Merchant", "MerchantSela"),
            ("TavernKeeper", "TavernKeeperOwen"),
            ("Woodcutter", "WoodcutterTomas")
        };

        private Scene _scene;
        private bool _openedByTest;

        [SetUp]
        public void OpenVillageIfNeeded()
        {
            var existing = SceneManager.GetSceneByPath(VillageScenePath);
            if (existing.IsValid() && existing.isLoaded)
            {
                _scene = existing;
                _openedByTest = false;
            }
            else
            {
                _scene = EditorSceneManager.OpenScene(VillageScenePath, OpenSceneMode.Additive);
                _openedByTest = true;
            }
        }

        [TearDown]
        public void CloseVillageIfNeeded()
        {
            if (_openedByTest && _scene.IsValid() && _scene.isLoaded)
            {
                EditorSceneManager.CloseScene(_scene, true);
            }
        }

        [Test]
        public void NpcOccupationDefinesFiveApprovedValues()
        {
            var values = Enum.GetValues(typeof(NpcOccupation)).Cast<NpcOccupation>().ToArray();
            Assert.That(values, Is.EquivalentTo(new[]
            {
                NpcOccupation.Farmer, NpcOccupation.Blacksmith, NpcOccupation.Merchant,
                NpcOccupation.TavernKeeper, NpcOccupation.Woodcutter
            }));
            Assert.That(Enum.IsDefined(typeof(NpcOccupation), 5), Is.False);
        }

        [Test]
        public void FourStaticDefinitionsMatchApprovedRoster()
        {
            foreach (var (prefix, objectName) in StaticResidents)
            {
                var path = "Assets/_Project/Configs/Npcs/Npc_" + prefix + "_" + objectName + ".asset";
                var asset = AssetDatabase.LoadAssetAtPath<NpcDefinitionAsset>(path);
                Assert.That(asset, Is.Not.Null, path);
                Assert.That(asset.TryCreateDefinition(out var definition, out var error), Is.True, error);
                var expected = ApprovedRoster.Single(row => row.ObjectName == objectName);
                Assert.That(definition.Id.Value, Is.EqualTo(expected.NpcId));
                Assert.That(definition.DisplayName, Is.EqualTo(expected.DisplayName));
                Assert.That(definition.Occupation, Is.EqualTo(expected.Occupation));
                Assert.That(definition.InitialAnchorId.Value, Is.EqualTo(expected.AnchorId));
                Assert.That(asset.InitialFatigue, Is.EqualTo(10f).Within(0.0001f));
                Assert.That(asset.InitialSocial, Is.EqualTo(60f).Within(0.0001f));
            }
        }

        [Test]
        public void StaticResidentPrefabsAreVisualOnlyAndLoopIdle()
        {
            foreach (var (prefix, objectName) in StaticResidents)
            {
                var prefabPath = "Assets/_Project/Prefabs/Npcs/Npc_" + prefix + "_" + objectName + ".prefab";
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
                Assert.That(prefab, Is.Not.Null, prefabPath);

                var resident = prefab.GetComponent<NpcStaticResident>();
                Assert.That(resident, Is.Not.Null, "Root must hold NpcStaticResident: " + prefabPath);
                Assert.That(resident.DefinitionAsset, Is.Not.Null);
                Assert.That(prefab.GetComponentsInChildren<NpcRuntimeAgent>(true), Is.Empty);
                Assert.That(prefab.GetComponentsInChildren<NpcMotor>(true), Is.Empty);
                Assert.That(prefab.GetComponentsInChildren<NpcAnimationDriver>(true), Is.Empty);
                Assert.That(prefab.GetComponentsInChildren<NpcNavigationRuntime>(true), Is.Empty);
                Assert.That(prefab.GetComponentsInChildren<NpcRoutineDriver>(true), Is.Empty);
                Assert.That(prefab.GetComponentsInChildren<CharacterController>(true), Is.Empty);
                Assert.That(prefab.GetComponentsInChildren<Collider>(true), Is.Empty);

                var visual = prefab.transform.Find("Visual");
                Assert.That(visual, Is.Not.Null, "Visual child missing: " + prefabPath);
                var animator = visual.GetComponentInChildren<Animator>(true);
                Assert.That(animator, Is.Not.Null);
                Assert.That(animator.avatar, Is.Not.Null);
                Assert.That(animator.avatar.isValid, Is.True);
                Assert.That(animator.avatar.isHuman, Is.False);
                var controller = animator.runtimeAnimatorController as AnimatorController;
                Assert.That(controller, Is.Not.Null);
                Assert.That(controller.layers[0].stateMachine.states.Length, Is.EqualTo(1));
                Assert.That(controller.layers[0].stateMachine.states[0].state.motion, Is.TypeOf<AnimationClip>());
                var idle = (AnimationClip)controller.layers[0].stateMachine.states[0].state.motion;
                Assert.That(AnimationUtility.GetAnimationClipSettings(idle).loopTime, Is.True);
                Assert.That(controller.parameters.Any(p => p.name == "Speed" && p.type == AnimatorControllerParameterType.Float), Is.True);

                var renderer = prefab.GetComponentInChildren<SkinnedMeshRenderer>(true);
                Assert.That(renderer, Is.Not.Null);
                foreach (var material in renderer.sharedMaterials)
                {
                    Assert.That(material, Is.Not.Null);
                    Assert.That(material.shader.name, Is.EqualTo("Universal Render Pipeline/Lit"));
                    Assert.That(AssetDatabase.GetAssetPath(material), Does.StartWith("Assets/_Project/Materials/Npc/"));
                }
            }
        }

        [Test]
        public void SceneContainsOneAgentFourStaticResidentsAtAnchorsAndRosterPanel()
        {
            var root = _scene.GetRootGameObjects()[0].transform;
            var npcs = root.Find("Npcs");
            Assert.That(npcs, Is.Not.Null);
            var coordinator = npcs.GetComponent<NpcSimulationCoordinator>();
            Assert.That(coordinator, Is.Not.Null);
            Assert.That(coordinator.Agents.Count, Is.EqualTo(1));
            Assert.That(coordinator.Agents[0].name, Is.EqualTo("FarmerMira"));

            Assert.That(root.GetComponentsInChildren<NpcRuntimeAgent>(true), Has.Length.EqualTo(1));
            Assert.That(root.GetComponentsInChildren<NpcStaticResident>(true), Has.Length.EqualTo(4));
            Assert.That(root.GetComponentsInChildren<NpcRoutineDriver>(true), Has.Length.EqualTo(1));

            foreach (var (prefix, objectName) in StaticResidents)
            {
                var instance = npcs.Find(objectName);
                Assert.That(instance, Is.Not.Null, objectName);
                var resident = instance.GetComponent<NpcStaticResident>();
                Assert.That(resident, Is.Not.Null);
                Assert.That(instance.GetComponent<CharacterController>(), Is.Null);
                Assert.That(instance.GetComponentInChildren<Collider>(true), Is.Null);
                Assert.That(instance.GetComponentInChildren<NpcNavigationRuntime>(true), Is.Null);
                Assert.That(instance.GetComponentInChildren<NpcRoutineDriver>(true), Is.Null);
                var expected = ApprovedRoster.Single(row => row.ObjectName == objectName);
                var anchorPath = FindAnchorPath(root, expected.AnchorId);
                Assert.That(anchorPath, Is.Not.Null, expected.AnchorId);
                Assert.That(Vector3.Distance(instance.position, anchorPath.position), Is.LessThan(0.01f), objectName);
                Assert.That(resident.InitialFatigue, Is.EqualTo(10f).Within(0.0001f));
                Assert.That(resident.InitialSocial, Is.EqualTo(60f).Within(0.0001f));
            }

            var panel = root.Find("DebugCanvas/NpcRosterPanel");
            Assert.That(panel, Is.Not.Null);
            Assert.That(panel.gameObject.activeSelf, Is.True);
            var view = panel.GetComponent<NpcRosterView>();
            Assert.That(view, Is.Not.Null);
            Assert.That(view.EntryCount, Is.EqualTo(5));
            Assert.That(view.StaticResidentCount, Is.EqualTo(4));

            var legacy = root.Find("DebugCanvas/NpcNavigationPanel");
            Assert.That(legacy, Is.Not.Null);
            Assert.That(legacy.gameObject.activeSelf, Is.True);
            var group = legacy.GetComponent<CanvasGroup>();
            Assert.That(group, Is.Not.Null);
            Assert.That(group.alpha, Is.EqualTo(0f));
            Assert.That(group.interactable, Is.False);
            Assert.That(group.blocksRaycasts, Is.False);
            Assert.That(legacy.GetComponent<NpcNavigationDebugView>().enabled, Is.True);
        }

        [Test]
        public void PortraitsAre512SquareWithMeta()
        {
            foreach (var row in ApprovedRoster)
            {
                var path = PortraitsRoot + "/portrait_" + row.NpcId.Replace('.', '_') + ".png";
                var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                Assert.That(texture, Is.Not.Null, path);
                Assert.That(texture.width, Is.EqualTo(512), path);
                Assert.That(texture.height, Is.EqualTo(512), path);
                Assert.That(File.Exists(path + ".meta"), Is.True, path);
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                Assert.That(importer, Is.Not.Null);
                Assert.That(importer.textureType, Is.EqualTo(TextureImporterType.Sprite), path);
            }
        }

        [Test]
        public void FontAndOflExistAndTmpAssetIsDynamicFallback()
        {
            Assert.That(AssetDatabase.LoadAssetAtPath<Font>(FontPath), Is.Not.Null);
            Assert.That(File.Exists(OfLPath), Is.True);
            var fontAsset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath);
            Assert.That(fontAsset, Is.Not.Null);
            Assert.That(fontAsset.atlasPopulationMode, Is.EqualTo(AtlasPopulationMode.Dynamic));
            Assert.That(fontAsset.atlasTextures.Length, Is.GreaterThan(0));

            var settings = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>("Assets/TextMesh Pro/Resources/TMP Settings.asset");
            var serialized = new SerializedObject(settings);
            var fallbacks = serialized.FindProperty("m_fallbackFontAssets");
            var found = false;
            for (var i = 0; i < fallbacks.arraySize; i++)
            {
                if (ReferenceEquals(fallbacks.GetArrayElementAtIndex(i).objectReferenceValue, fontAsset))
                {
                    found = true;
                }
            }

            Assert.That(found, Is.True, "Noto Sans SC SDF must be registered as a TMP fallback.");
        }

        [Test]
        public void RuntimeScenePolicyAcceptsApprovedRosterButRejectsWrongPathExtraNpcAndUnapprovedType()
        {
            var root = CreateMinimalApprovedRoot();
            try
            {
                Assert.That(RuntimeScenePolicy.TryValidate(root, out var okErrors), Is.True, string.Join("\n", okErrors));

                var wrongPath = new GameObject("WrongResident");
                wrongPath.transform.SetParent(root.transform, false);
                wrongPath.AddComponent<NpcStaticResident>();
                Assert.That(RuntimeScenePolicy.TryValidate(root, out var wrongErrors), Is.False);
                Assert.That(string.Join("\n", wrongErrors), Does.Contain("NpcStaticResident"));
                UnityEngine.Object.DestroyImmediate(wrongPath);

                var sixth = new GameObject("SixthNpc");
                sixth.transform.SetParent(root.transform.Find("Npcs"), false);
                sixth.AddComponent<NpcStaticResident>();
                Assert.That(RuntimeScenePolicy.TryValidate(root, out var sixthErrors), Is.False);
                Assert.That(string.Join("\n", sixthErrors), Does.Contain("NpcStaticResident"));
                UnityEngine.Object.DestroyImmediate(sixth);

                var unapproved = new GameObject("UnapprovedBehaviour");
                unapproved.transform.SetParent(root.transform, false);
                unapproved.AddComponent<NpcRoutineDriver>();
                Assert.That(RuntimeScenePolicy.TryValidate(root, out var unapprovedErrors), Is.False);
                Assert.That(string.Join("\n", unapprovedErrors), Does.Contain("NpcRoutineDriver"));
                UnityEngine.Object.DestroyImmediate(unapproved);

                var rosterView = new GameObject("NpcRosterPanel", typeof(RectTransform));
                rosterView.transform.SetParent(root.transform.Find("DebugCanvas"), false);
                rosterView.AddComponent<NpcRosterView>();
                Assert.That(RuntimeScenePolicy.TryValidate(root, out var rosterErrors), Is.True, string.Join("\n", rosterErrors));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static GameObject CreateMinimalApprovedRoot()
        {
            var root = new GameObject("Village");
            root.SetActive(false);

            var worldRuntime = new GameObject("WorldRuntime");
            worldRuntime.transform.SetParent(root.transform, false);
            worldRuntime.AddComponent<WorldBootstrap>();

            var canvas = new GameObject("DebugCanvas", typeof(RectTransform));
            canvas.transform.SetParent(root.transform, false);

            var npcs = new GameObject("Npcs");
            npcs.transform.SetParent(root.transform, false);
            npcs.AddComponent<NpcSimulationCoordinator>();
            foreach (var (_, objectName) in StaticResidents)
            {
                var resident = new GameObject(objectName);
                resident.transform.SetParent(npcs.transform, false);
                resident.AddComponent<NpcStaticResident>();
            }

            return root;
        }

        private static readonly System.Collections.Generic.Dictionary<string, string> AnchorPathById =
            new System.Collections.Generic.Dictionary<string, string>
            {
                { "anchor.farm.field_work", "Village/Landmarks/Farm/Anchors/FarmFieldWork" },
                { "anchor.smithy.anvil_work", "Village/Landmarks/Smithy/Anchors/SmithyAnvilWork" },
                { "anchor.market.stall_02", "Village/Landmarks/Market/Anchors/MarketStall02" },
                { "anchor.tavern.keeper_post", "Village/Landmarks/Tavern/Anchors/TavernKeeperPost" },
                { "anchor.woodland.edge_work", "Village/Environment/Woodland/Anchors/WoodlandEdgeWork" }
            };

        private static Transform FindAnchorPath(Transform root, string anchorId)
        {
            Assert.That(AnchorPathById.ContainsKey(anchorId), Is.True, anchorId);
            var path = AnchorPathById[anchorId];
            var parts = path.Split('/');
            var current = root;
            for (var i = 1; i < parts.Length; i++)
            {
                current = current.Find(parts[i]);
                Assert.That(current, Is.Not.Null, path);
            }

            return current;
        }
    }
}
