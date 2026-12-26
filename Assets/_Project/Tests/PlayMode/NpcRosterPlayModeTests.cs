using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Hearthvale.Agents;
using Hearthvale.Core.WorldTime;
using Hearthvale.Presentation;
using Hearthvale.Presentation.Navigation;
using Hearthvale.Presentation.Npc;
using Hearthvale.World;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

using static Hearthvale.Tests.PlayMode.NpcNavigationPlayModeTestSupport;

namespace Hearthvale.Tests.PlayMode
{
    public sealed class NpcRosterPlayModeTests
    {
        private static readonly string[] ExpectedNames = { "米拉", "布兰", "塞拉", "欧文", "托马斯" };
        private static readonly string[] ExpectedJobs = { "农夫", "铁匠", "商人", "酒馆老板", "樵夫" };
        private static readonly string[] ExpectedIds =
        {
            "npc.farmer.mira", "npc.blacksmith.bran", "npc.merchant.sela",
            "npc.tavernkeeper.owen", "npc.woodcutter.tomas"
        };

        private static readonly Dictionary<string, string> ResidentAnchorPaths = new Dictionary<string, string>
        {
            { "BlacksmithBran", "Village/Landmarks/Smithy/Anchors/SmithyAnvilWork" },
            { "MerchantSela", "Village/Landmarks/Market/Anchors/MarketStall02" },
            { "TavernKeeperOwen", "Village/Landmarks/Tavern/Anchors/TavernKeeperPost" },
            { "WoodcutterTomas", "Village/Environment/Woodland/Anchors/WoodlandEdgeWork" }
        };

        [UnitySetUp]
        public IEnumerator LoadVillageForRoster()
        {
            yield return ReloadVillageForMeasurement();
        }

        [UnityTest]
        public IEnumerator FormalVillageHasOneAgentFourStaticResidentsAndHiddenLegacyPanel()
        {
            var context = InspectVillage();
            Assert.That(context.Coordinator.Agents.Count, Is.EqualTo(1));
            Assert.That(context.Coordinator.PrimaryAgent.name, Is.EqualTo("FarmerMira"));
            Assert.That(context.Root.GetComponentsInChildren<NpcRuntimeAgent>(true), Has.Length.EqualTo(1));
            Assert.That(context.Root.GetComponentsInChildren<NpcStaticResident>(true), Has.Length.EqualTo(4));
            Assert.That(context.Root.GetComponentsInChildren<NpcRoutineDriver>(true), Has.Length.EqualTo(1));

            var legacy = context.Root.Find("DebugCanvas/NpcNavigationPanel");
            Assert.That(legacy, Is.Not.Null);
            Assert.That(legacy.gameObject.activeSelf, Is.True);
            var group = legacy.GetComponent<CanvasGroup>();
            Assert.That(group, Is.Not.Null);
            Assert.That(group.alpha, Is.EqualTo(0f).Within(0.0001f));
            Assert.That(group.interactable, Is.False);
            Assert.That(group.blocksRaycasts, Is.False);
            Assert.That(legacy.GetComponent<NpcNavigationDebugView>().enabled, Is.True);
            Assert.That(context.Root.Find("DebugCanvas").GetComponent<RuntimeDebugUI>(), Is.Not.Null);

            foreach (var pair in ResidentAnchorPaths)
            {
                var instance = context.Root.Find("Npcs/" + pair.Key);
                Assert.That(instance, Is.Not.Null, pair.Key);
                Assert.That(instance.GetComponent<NpcStaticResident>(), Is.Not.Null);
                Assert.That(instance.GetComponent<CharacterController>(), Is.Null, pair.Key);
                Assert.That(instance.GetComponentInChildren<Collider>(true), Is.Null, pair.Key);
                Assert.That(instance.GetComponentInChildren<NpcNavigationRuntime>(true), Is.Null, pair.Key);
                Assert.That(instance.GetComponentInChildren<NpcRoutineDriver>(true), Is.Null, pair.Key);
                var anchor = FindPath(context.Root, pair.Value);
                Assert.That(anchor, Is.Not.Null, pair.Value);
                Assert.That(Vector3.Distance(instance.position, anchor.position), Is.LessThan(0.05f), pair.Key);
            }

            yield return null;
        }

        [UnityTest]
        public IEnumerator StaticResidentsKeepStillAndMirrorPauseOnAnimator()
        {
            var context = InspectVillage();
            yield return null;
            var residents = context.Root.GetComponentsInChildren<NpcStaticResident>(true);
            var positions = residents.Select(r => r.transform.position).ToArray();
            var rotations = residents.Select(r => r.transform.rotation).ToArray();

            foreach (var resident in residents)
            {
                Assert.That(resident.Animator, Is.Not.Null);
                Assert.That(resident.Animator.speed, Is.EqualTo(1f).Within(0.0001f));
            }

            for (var frame = 0; frame < 20; frame++)
            {
                yield return null;
            }

            for (var i = 0; i < residents.Length; i++)
            {
                Assert.That(Vector3.Distance(residents[i].transform.position, positions[i]), Is.LessThan(0.0001f));
                Assert.That(Quaternion.Angle(residents[i].transform.rotation, rotations[i]), Is.LessThan(0.01f));
            }

            context.Session.SetPaused(true);
            yield return null;
            yield return null;
            foreach (var resident in residents)
            {
                Assert.That(resident.Animator.speed, Is.EqualTo(0f).Within(0.0001f));
            }

            for (var i = 0; i < residents.Length; i++)
            {
                Assert.That(Vector3.Distance(residents[i].transform.position, positions[i]), Is.LessThan(0.0001f));
            }

            context.Session.SetPaused(false);
            yield return null;
            yield return null;
            foreach (var resident in residents)
            {
                Assert.That(resident.Animator.speed, Is.EqualTo(1f).Within(0.0001f));
            }
        }

        [UnityTest]
        public IEnumerator RosterPanelShowsFiveChineseEntriesWithPortraitsAndStaticDetail()
        {
            var context = InspectVillage();
            var panel = context.Root.Find("DebugCanvas/NpcRosterPanel");
            Assert.That(panel, Is.Not.Null);
            Assert.That(panel.gameObject.activeSelf, Is.True);
            var view = panel.GetComponent<NpcRosterView>();
            Assert.That(view, Is.Not.Null);
            Assert.That(view.EntryCount, Is.EqualTo(5));
            Assert.That(view.StaticResidentCount, Is.EqualTo(4));

            var fontAsset = view.NeedsText.font;
            Assert.That(fontAsset, Is.Not.Null);
            Assert.That(fontAsset.name, Does.Contain("NotoSansSC"));
            Assert.That(fontAsset.atlasPopulationMode, Is.EqualTo(AtlasPopulationMode.Dynamic));

            for (var i = 0; i < 5; i++)
            {
                Assert.That(view.EntryNameText(i).text, Is.EqualTo(ExpectedNames[i]), "name " + i);
                Assert.That(view.EntryJobText(i).text, Is.EqualTo(ExpectedJobs[i]), "job " + i);
                Assert.That(view.EntryPortrait(i).sprite, Is.Not.Null, "portrait " + i);
                Assert.That(view.EntryButton(i), Is.Not.Null, "button " + i);
            }

            for (var i = 1; i < 5; i++)
            {
                view.Select(i);
                yield return null;
                Assert.That(view.IdentityText.text, Does.Contain(ExpectedIds[i]), "identity " + i);
                Assert.That(view.PositionText.text, Does.Contain("STATIC"), "position " + i);
                Assert.That(view.NeedsText.text, Does.Contain("FATIGUE 10.00"), "fatigue " + i);
                Assert.That(view.NeedsText.text, Does.Contain("SOCIAL 60.00"), "social " + i);
                Assert.That(view.NeedsText.text, Does.Contain("STATIC"), "static needs " + i);
                Assert.That(view.NeedsText.text, Does.Not.Contain("N/A"));
                Assert.That(view.NeedsText.text, Does.Not.Contain("--"));
                Assert.That(view.ActivityText.text, Does.Contain("IDLE"));
                Assert.That(view.ActivityText.text, Does.Contain("NOT ACTIVE"));
                Assert.That(view.ActivityText.text, Does.Contain("STATIC"));
            }

            view.Select(0);
            yield return null;
            Assert.That(view.IdentityText.text, Does.Contain("npc.farmer.mira"));
            Assert.That(view.NeedsText.text, Does.Contain("FATIGUE"));
            Assert.That(view.NeedsText.text, Does.Contain("SOCIAL"));
            Assert.That(view.NeedsText.text, Does.Not.Contain("STATIC"));
            Assert.That(view.ActivityText.text, Does.Contain("ACTIVITY"));

            Assert.That(view.HistoryText.text, Is.EqualTo("暂无对话记录"));
            Assert.That(view.HistoryEntryCount, Is.EqualTo(0));
            for (var i = 0; i < 4; i++)
            {
                Assert.That(view.DialogueButton(i), Is.Not.Null);
                Assert.That(view.DialogueButton(i).interactable, Is.False);
            }
        }

        [UnityTest]
        public IEnumerator DialogueButtonsAndSelectionHaveNoSideEffects()
        {
            var context = InspectVillage();
            var view = context.Root.Find("DebugCanvas/NpcRosterPanel").GetComponent<NpcRosterView>();
            view.Select(2);
            yield return null;
            var identity = view.IdentityText.text;
            var needs = view.NeedsText.text;
            var activity = view.ActivityText.text;
            var history = view.HistoryText.text;
            var agentPosition = context.Runtime.CurrentPosition;

            for (var i = 0; i < 4; i++)
            {
                view.DialogueButton(i).onClick.Invoke();
            }

            yield return null;
            Assert.That(view.IdentityText.text, Is.EqualTo(identity));
            Assert.That(view.NeedsText.text, Is.EqualTo(needs));
            Assert.That(view.ActivityText.text, Is.EqualTo(activity));
            Assert.That(view.HistoryText.text, Is.EqualTo(history));
            Assert.That(view.HistoryEntryCount, Is.EqualTo(0));
            Assert.That(context.Coordinator.Agents.Count, Is.EqualTo(1));
            Assert.That(HorizontalDistance(context.Runtime.CurrentPosition, agentPosition), Is.LessThan(0.0001f));
        }

        [UnityTest]
        public IEnumerator VillageButtonTogglesRosterBodyWhileToggleStaysVisible()
        {
            var context = InspectVillage();
            var panel = context.Root.Find("DebugCanvas/NpcRosterPanel");
            var view = panel.GetComponent<NpcRosterView>();
            Assert.That(view.PanelRoot.gameObject.activeSelf, Is.True);
            Assert.That(view.ToggleButton.interactable, Is.True);

            view.ToggleButton.onClick.Invoke();
            yield return null;
            Assert.That(view.PanelRoot.gameObject.activeSelf, Is.False);
            Assert.That(panel.gameObject.activeSelf, Is.True);
            Assert.That(view.ToggleButton.gameObject.activeInHierarchy, Is.True);

            view.ToggleButton.onClick.Invoke();
            yield return null;
            Assert.That(view.PanelRoot.gameObject.activeSelf, Is.True);
        }

        [UnityTest]
        public IEnumerator StableDetailDoesNotReformatUntilSelectionChanges()
        {
            var context = InspectVillage();
            var view = context.Root.Find("DebugCanvas/NpcRosterPanel").GetComponent<NpcRosterView>();
            view.Select(1);
            yield return null;
            yield return null;
            var needsCount = view.NeedsFormatCount;
            var activityCount = view.ActivityFormatCount;
            var positionCount = view.PositionFormatCount;
            var identityCount = view.IdentityFormatCount;

            for (var frame = 0; frame < 12; frame++)
            {
                yield return null;
            }

            Assert.That(view.NeedsFormatCount, Is.EqualTo(needsCount));
            Assert.That(view.ActivityFormatCount, Is.EqualTo(activityCount));
            Assert.That(view.PositionFormatCount, Is.EqualTo(positionCount));
            Assert.That(view.IdentityFormatCount, Is.EqualTo(identityCount));

            view.Select(2);
            yield return null;
            Assert.That(view.NeedsFormatCount, Is.GreaterThan(needsCount));
            Assert.That(view.IdentityFormatCount, Is.GreaterThan(identityCount));
        }

        private static Transform FindPath(Transform root, string path)
        {
            var parts = path.Split('/');
            var current = root;
            for (var i = 1; i < parts.Length; i++)
            {
                current = current.Find(parts[i]);
                if (current == null)
                {
                    return null;
                }
            }

            return current;
        }
    }
}
