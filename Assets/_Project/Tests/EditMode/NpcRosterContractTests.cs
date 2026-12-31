using System;
using System.IO;
using System.Linq;
using Hearthvale.Agents;
using Hearthvale.Presentation;
using Hearthvale.Presentation.Navigation;
using Hearthvale.Presentation.Npc;
using Hearthvale.Presentation.Player;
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
        public void ResidentPrefabsUseLocomotionBlendTree()
        {
            foreach (var (prefix, objectName) in StaticResidents)
            {
                var prefabPath = "Assets/_Project/Prefabs/Npcs/Npc_" + prefix + "_" + objectName + ".prefab";
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
                Assert.That(prefab, Is.Not.Null, prefabPath);

                Assert.That(prefab.GetComponent("NpcStaticResident"), Is.Null, "NpcStaticResident must be retired: " + prefabPath);
                Assert.That(prefab.GetComponentsInChildren<NpcRuntimeAgent>(true), Is.Not.Empty, prefabPath);
                Assert.That(prefab.GetComponentsInChildren<NpcMotor>(true), Is.Not.Empty, prefabPath);
                Assert.That(prefab.GetComponentsInChildren<NpcAnimationDriver>(true), Is.Not.Empty, prefabPath);
                Assert.That(prefab.GetComponentsInChildren<NpcNavigationRuntime>(true), Is.Not.Empty, prefabPath);
                // NpcRoutineDriver is added per instance, not on the prefab.
                Assert.That(prefab.GetComponentsInChildren<CharacterController>(true), Is.Not.Empty, prefabPath);
                Assert.That(prefab.GetComponentsInChildren<Collider>(true), Is.Not.Empty, prefabPath);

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
                Assert.That(controller.parameters.Any(p => p.name == "Speed" && p.type == AnimatorControllerParameterType.Float), Is.True);
                var blendTree = controller.layers[0].stateMachine.states[0].state.motion as BlendTree;
                Assert.That(blendTree, Is.Not.Null, "Resident prefabs must use a locomotion blend tree: " + prefabPath);
                Assert.That(blendTree.blendParameter, Is.EqualTo("Speed"));
                Assert.That(blendTree.children.Length, Is.GreaterThanOrEqualTo(2));
                var idle = blendTree.children[0].motion as AnimationClip;
                var walk = blendTree.children[1].motion as AnimationClip;
                Assert.That(idle, Is.Not.Null, "Locomotion blend tree needs an idle clip: " + prefabPath);
                Assert.That(walk, Is.Not.Null, "Locomotion blend tree needs a walk clip: " + prefabPath);
                Assert.That(AnimationUtility.GetAnimationClipSettings(idle).loopTime, Is.True);
                Assert.That(AnimationUtility.GetAnimationClipSettings(walk).loopTime, Is.True);
                for (var index = 2; index < blendTree.children.Length; index++)
                {
                    var run = blendTree.children[index].motion as AnimationClip;
                    Assert.That(run, Is.Not.Null);
                    Assert.That(AnimationUtility.GetAnimationClipSettings(run).loopTime, Is.True);
                }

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
            Assert.That(coordinator.Agents.Count, Is.EqualTo(5));
            Assert.That(coordinator.Agents[0].name, Is.EqualTo("FarmerMira"));

            Assert.That(root.GetComponentsInChildren<NpcRuntimeAgent>(true), Has.Length.EqualTo(5));
            Assert.That(root.GetComponentsInChildren<Component>(true).Count(c => c != null && c.GetType().Name == "NpcStaticResident"), Is.EqualTo(0));
            Assert.That(root.GetComponentsInChildren<NpcRoutineDriver>(true), Has.Length.EqualTo(5));

            foreach (var (prefix, objectName) in StaticResidents)
            {
                var instance = npcs.Find(objectName);
                Assert.That(instance, Is.Not.Null, objectName);
                Assert.That(instance.GetComponent("NpcStaticResident"), Is.Null);
                Assert.That(instance.GetComponent<CharacterController>(), Is.Not.Null);
                Assert.That(instance.GetComponent<NpcMotor>(), Is.Not.Null);
                Assert.That(instance.GetComponent<NpcAnimationDriver>(), Is.Not.Null);
                Assert.That(instance.GetComponent<NpcNavigationRuntime>(), Is.Not.Null);
                Assert.That(instance.GetComponent<NpcRoutineDriver>(), Is.Not.Null);
                var expected = ApprovedRoster.Single(row => row.ObjectName == objectName);
                var anchorPath = FindAnchorPath(root, expected.AnchorId);
                Assert.That(anchorPath, Is.Not.Null, expected.AnchorId);
                var dist = Vector3.Distance(instance.position, anchorPath.position);
                Assert.That(dist, Is.LessThan(0.01f), objectName + " inst=" + instance.position + " anchor=" + anchorPath.position);
            }

            var panel = root.Find("DebugCanvas/NpcRosterPanel");
            Assert.That(panel, Is.Not.Null);
            Assert.That(panel.gameObject.activeSelf, Is.True);
            var view = panel.GetComponent<NpcRosterView>();
            Assert.That(view, Is.Not.Null);
            Assert.That(view.EntryCount, Is.EqualTo(5));
            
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
        public void NpcDialoguePanelIsBoundWithEnabledFixedOptionsAndEmptyHistory()
        {
            var root = _scene.GetRootGameObjects()[0].transform;
            var panel = root.Find("DebugCanvas/NpcRosterPanel");
            Assert.That(panel, Is.Not.Null);
            var view = panel.GetComponent<NpcRosterView>();
            var controller = panel.GetComponent<NpcDialoguePanelController>();
            Assert.That(view, Is.Not.Null);
            Assert.That(controller, Is.Not.Null);
            Assert.That(controller.RosterViewForTests, Is.SameAs(view));
            Assert.That(controller.WorldRuntimeForTests, Is.Not.Null);
            Assert.That(controller.HistoryText, Is.Not.Null);
            Assert.That(controller.HistoryText.text, Is.EqualTo("暂无对话记录"));
            Assert.That(controller.DialogueButtonCount, Is.EqualTo(4));
            Assert.That(controller.HistoryEntryCount, Is.EqualTo(0));

            var expectedLabels = new[] { "打招呼", "闲聊", "询问", "告别" };
            for (var index = 0; index < expectedLabels.Length; index++)
            {
                var button = controller.DialogueButton(index);
                Assert.That(button, Is.Not.Null, "button " + index);
                Assert.That(button.interactable, Is.True, "interactable " + index);
                var label = button.GetComponentInChildren<TMP_Text>(true);
                Assert.That(label, Is.Not.Null, "label " + index);
                Assert.That(label.text, Is.EqualTo(expectedLabels[index]), "label " + index);
            }

            Assert.That(controller.DialogueInputField, Is.Not.Null, "free-text input must be bound");
            Assert.That(controller.SendButton, Is.Not.Null, "send button must be bound");
            Assert.That(controller.HistoryButton, Is.Not.Null, "history button must be bound");
            Assert.That(controller.StatusText, Is.Not.Null, "status line must be bound");
            Assert.That(controller.HistoryPanelRoot, Is.Not.Null, "history panel root must be bound");
            Assert.That(controller.HistoryPanelRoot.activeSelf, Is.False, "history panel must start hidden");
            Assert.That(controller.HistoryTitleText, Is.Not.Null, "history title must be bound");
            Assert.That(controller.HistoryBodyText, Is.Not.Null, "history body must be bound");
            Assert.That(controller.HistoryCloseButton, Is.Not.Null, "history close button must be bound");
            Assert.That(controller.HistoryScrollRect, Is.Not.Null, "history ScrollRect must be bound");
            Assert.That(controller.DialogueInputField.lineType, Is.EqualTo(TMP_InputField.LineType.SingleLine));
            Assert.That(controller.DialogueInputField.richText, Is.False);
            Assert.That(controller.DialogueInputField.characterLimit, Is.EqualTo(0));
            Assert.That(controller.DialogueInputField.text, Is.EqualTo(string.Empty));
            var inputFont = controller.DialogueInputField.textComponent.font;
            Assert.That(inputFont, Is.Not.Null);
            Assert.That(inputFont.name, Does.Contain("NotoSansSC"));
        }

        [Test]
        public void DialogueStatusRowClearsHistoryAndEllipsizesSingleLine()
        {
            var root = _scene.GetRootGameObjects()[0].transform;
            var panel = root.Find("DebugCanvas/NpcRosterPanel");
            var body = panel.Find("Body");
            Assert.That(body, Is.Not.Null, "Body");
            var status = body.Find("DialogueStatus");
            var history = body.Find("History");
            var focusNote = body.Find("FocusNote");
            var input = body.Find("DialogueInput");
            Assert.That(status, Is.Not.Null, "DialogueStatus");
            Assert.That(history, Is.Not.Null, "History");
            Assert.That(focusNote, Is.Not.Null, "FocusNote");
            Assert.That(input, Is.Not.Null, "DialogueInput");

            var panelRect = panel.GetComponent<RectTransform>();
            var statusRect = status.GetComponent<RectTransform>();
            var historyRect = history.GetComponent<RectTransform>();
            var focusRect = focusNote.GetComponent<RectTransform>();
            var inputRect = input.GetComponent<RectTransform>();

            foreach (var rect in new[] { statusRect, historyRect, focusRect, inputRect })
            {
                Assert.That(rect.anchorMin, Is.EqualTo(new Vector2(0f, 1f)));
                Assert.That(rect.anchorMax, Is.EqualTo(new Vector2(0f, 1f)));
                Assert.That(rect.pivot, Is.EqualTo(new Vector2(0f, 1f)));
            }

            // Top-left anchored rect: top = anchoredPosition.y, bottom = top - sizeDelta.y.
            var inputBottom = inputRect.anchoredPosition.y - inputRect.sizeDelta.y;
            var statusTop = statusRect.anchoredPosition.y;
            var statusBottom = statusTop - statusRect.sizeDelta.y;
            var historyTop = historyRect.anchoredPosition.y;
            var historyBottom = historyTop - historyRect.sizeDelta.y;
            var focusTop = focusRect.anchoredPosition.y;
            var focusBottom = focusTop - focusRect.sizeDelta.y;

            Assert.That(statusTop, Is.LessThanOrEqualTo(inputBottom), "status row must start below the input row");
            Assert.That(statusRect.sizeDelta.y, Is.GreaterThanOrEqualTo(20f), "status row keeps room for 12pt text");
            Assert.That(statusBottom, Is.GreaterThanOrEqualTo(historyTop), "status rect must end at or above history rect (y-up: status bottom is higher)");
            Assert.That(statusBottom - historyTop, Is.GreaterThanOrEqualTo(4f), "status-to-history gap must be >= 4px");
            Assert.That(historyBottom, Is.GreaterThanOrEqualTo(focusTop), "history rect must end at or above the focus note");
            Assert.That(focusBottom, Is.GreaterThanOrEqualTo(-panelRect.rect.height), "focus note must stay inside the panel");

            var statusText = status.GetComponent<TMP_Text>();
            Assert.That(statusText, Is.Not.Null, "DialogueStatus TMP");
            Assert.That(statusText.fontSize, Is.EqualTo(12f));
            Assert.That(statusText.enableWordWrapping, Is.False, "status must stay on one line");
            Assert.That(statusText.verticalAlignment, Is.EqualTo(VerticalAlignmentOptions.Top), "status must be top-aligned");
            Assert.That(statusText.overflowMode, Is.EqualTo(TextOverflowModes.Ellipsis),
                "long status text must ellipsize instead of overflowing into history");
            Assert.That(statusRect.rect.width, Is.EqualTo(360f).Within(0.01f), "status row keeps the 360px content width");

            var historyText = history.GetComponent<TMP_Text>();
            Assert.That(historyText, Is.Not.Null, "History TMP");
            Assert.That(historyText.verticalAlignment, Is.EqualTo(VerticalAlignmentOptions.Top),
                "history must be top-aligned so tall content cannot grow upward over the status row");
            Assert.That(historyText.overflowMode, Is.Not.EqualTo(TextOverflowModes.Overflow),
                "history overflow must clip or ellipsize instead of spilling upward");
            Assert.That(historyRect.sizeDelta.y, Is.GreaterThanOrEqualTo(100f), "history row keeps room for ~3 two-line records");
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
                wrongPath.AddComponent<NpcRuntimeAgent>();
                Assert.That(RuntimeScenePolicy.TryValidate(root, out var wrongErrors), Is.False);
                Assert.That(string.Join("\n", wrongErrors), Does.Contain("NpcRuntimeAgent"));
                UnityEngine.Object.DestroyImmediate(wrongPath);

                var sixth = new GameObject("SixthNpc");
                sixth.transform.SetParent(root.transform.Find("Npcs"), false);
                sixth.AddComponent<NpcRuntimeAgent>();
                Assert.That(RuntimeScenePolicy.TryValidate(root, out var sixthErrors), Is.False);
                Assert.That(string.Join("\n", sixthErrors), Does.Contain("NpcRuntimeAgent"));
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
                rosterView.AddComponent<NpcDialoguePanelController>();
                Assert.That(RuntimeScenePolicy.TryValidate(root, out var rosterErrors), Is.True, string.Join("\n", rosterErrors));

                var wrongDialogue = new GameObject("WrongDialoguePanel");
                wrongDialogue.transform.SetParent(root.transform, false);
                wrongDialogue.AddComponent<NpcDialoguePanelController>();
                Assert.That(RuntimeScenePolicy.TryValidate(root, out var wrongDialogueErrors), Is.False);
                Assert.That(string.Join("\n", wrongDialogueErrors), Does.Contain("NpcDialoguePanelController"));
                UnityEngine.Object.DestroyImmediate(wrongDialogue);

                var historyPanel = new GameObject("NpcDialogueHistoryPanel", typeof(RectTransform));
                historyPanel.transform.SetParent(root.transform.Find("DebugCanvas"), false);
                historyPanel.AddComponent<TMP_InputField>();
                historyPanel.AddComponent<ScrollRect>();
                historyPanel.AddComponent<RectMask2D>();
                historyPanel.AddComponent<ContentSizeFitter>();
                Assert.That(RuntimeScenePolicy.TryValidate(root, out var historyErrors), Is.True, string.Join("\n", historyErrors));
                UnityEngine.Object.DestroyImmediate(historyPanel);

                var strayInput = new GameObject("StrayInput", typeof(RectTransform));
                strayInput.transform.SetParent(root.transform, false);
                strayInput.AddComponent<TMP_InputField>();
                Assert.That(RuntimeScenePolicy.TryValidate(root, out var strayInputErrors), Is.False);
                Assert.That(string.Join("\n", strayInputErrors), Does.Contain("TMP_InputField"));
                UnityEngine.Object.DestroyImmediate(strayInput);

                var player = new GameObject("Player", typeof(CharacterController));
                player.transform.SetParent(root.transform, false);
                player.AddComponent<PlayerApproachController>();
                Assert.That(RuntimeScenePolicy.TryValidate(root, out var approachErrors), Is.True, string.Join("\n", approachErrors));
                UnityEngine.Object.DestroyImmediate(player);

                var misplacedApproach = new GameObject("MisplacedApproach");
                misplacedApproach.transform.SetParent(root.transform, false);
                misplacedApproach.AddComponent<PlayerApproachController>();
                Assert.That(RuntimeScenePolicy.TryValidate(root, out var misplacedApproachErrors), Is.False);
                Assert.That(string.Join("\n", misplacedApproachErrors), Does.Contain("PlayerApproachController"));
                UnityEngine.Object.DestroyImmediate(misplacedApproach);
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
                var agentObj = new GameObject(objectName);
                agentObj.transform.SetParent(npcs.transform, false);
                agentObj.AddComponent<NpcRuntimeAgent>();
                agentObj.AddComponent<NpcMotor>();
                agentObj.AddComponent<NpcAnimationDriver>();
                agentObj.AddComponent<NpcNavigationRuntime>();
                agentObj.AddComponent<NpcRoutineDriver>();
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
