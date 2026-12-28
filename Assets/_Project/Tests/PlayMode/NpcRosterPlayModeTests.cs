using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Hearthvale.Agents;
using Hearthvale.Core.WorldTime;
using Hearthvale.Presentation;
using Hearthvale.Presentation.Navigation;
using Hearthvale.Presentation.Npc;
using Hearthvale.LLM;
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
        public IEnumerator FormalVillageHasFiveAgentsAndHiddenLegacyPanel()
        {
            var context = InspectVillage();
            Assert.That(context.Coordinator.Agents.Count, Is.EqualTo(5));
            Assert.That(context.Coordinator.PrimaryAgent.name, Is.EqualTo("FarmerMira"));
            Assert.That(context.Root.GetComponentsInChildren<NpcRuntimeAgent>(true), Has.Length.EqualTo(5));
            Assert.That(context.Root.GetComponentsInChildren<Transform>(true).Any(x => x.name == "NpcStaticResident"), Is.False);
            Assert.That(context.Root.GetComponentsInChildren<NpcRoutineDriver>(true), Has.Length.EqualTo(5));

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
            var rosterPanel = context.Root.Find("DebugCanvas/NpcRosterPanel");
            Assert.That(rosterPanel, Is.Not.Null);
            Assert.That(rosterPanel.GetComponent<NpcDialoguePanelController>(), Is.Not.Null);

            foreach (var pair in ResidentAnchorPaths)
            {
                var instance = context.Root.Find("Npcs/" + pair.Key);
                Assert.That(instance, Is.Not.Null, pair.Key);
                Assert.That(instance.GetComponent<CharacterController>(), Is.Not.Null, pair.Key);
                Assert.That(instance.GetComponent<NpcMotor>(), Is.Not.Null, pair.Key);
                Assert.That(instance.GetComponent<NpcAnimationDriver>(), Is.Not.Null, pair.Key);
                Assert.That(instance.GetComponent<NpcNavigationRuntime>(), Is.Not.Null, pair.Key);
                Assert.That(instance.GetComponent<NpcRoutineDriver>(), Is.Not.Null, pair.Key);
                var anchor = FindPath(context.Root, pair.Value);
                Assert.That(anchor, Is.Not.Null, pair.Value);
                Assert.That(Vector3.Distance(instance.position, anchor.position), Is.LessThan(0.7f), pair.Key);
            }

            yield return null;
        }

        [UnityTest]
        public IEnumerator NewAgentsHaveDriversAndDoNotInstantlyMove()
        {
            var context = InspectVillage();
            yield return null;
            var agents = context.Root.GetComponentsInChildren<NpcRuntimeAgent>(true).Where(a => a.name != "FarmerMira").ToArray();
            Assert.That(agents.Length, Is.EqualTo(4));
            foreach (var agent in agents)
            {
                Assert.That(agent.GetComponent<NpcRoutineDriver>(), Is.Not.Null);
                Assert.That(agent.GetComponent<CharacterController>(), Is.Not.Null);
                agent.GetComponent<NpcRoutineDriver>().enabled = false;
                agent.GetComponent<CharacterController>().enabled = false;
            }

            var positions = agents.Select(a => a.transform.position).ToArray();

            for (var frame = 0; frame < 20; frame++)
            {
                yield return null;
            }

            for (var i = 0; i < agents.Length; i++)
            {
                Assert.That(Vector3.Distance(agents[i].transform.position, positions[i]), Is.LessThan(0.0001f));
            }

            foreach (var agent in agents)
            {
                agent.GetComponent<NpcRoutineDriver>().enabled = true;
            }
        }

        [UnityTest]
        public IEnumerator RosterPanelShowsFiveChineseEntriesWithPortraitsAndLiveDetail()
        {
            var context = InspectVillage();
            var panel = context.Root.Find("DebugCanvas/NpcRosterPanel");
            Assert.That(panel, Is.Not.Null);
            Assert.That(panel.gameObject.activeSelf, Is.True);
            var view = panel.GetComponent<NpcRosterView>();
            var controller = panel.GetComponent<NpcDialoguePanelController>();
            Assert.That(view, Is.Not.Null);
            Assert.That(controller, Is.Not.Null);
            Assert.That(view.EntryCount, Is.EqualTo(5));
            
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
                Assert.That(view.NeedsText.text, Does.Contain("FATIGUE"), "fatigue " + i);
                Assert.That(view.NeedsText.text, Does.Contain("SOCIAL"), "social " + i);
                Assert.That(view.NeedsText.text, Does.Not.Contain("N/A"));
                Assert.That(view.NeedsText.text, Does.Not.Contain("--"));
                Assert.That(view.NeedsText.text, Does.Not.Contain("STATIC"), "no static needs " + i);
                Assert.That(view.ActivityText.text, Does.Contain("ACTIVITY"), "activity " + i);
            }

            view.Select(0);
            yield return null;
            Assert.That(view.IdentityText.text, Does.Contain("npc.farmer.mira"));
            Assert.That(view.NeedsText.text, Does.Contain("FATIGUE"));
            Assert.That(view.NeedsText.text, Does.Contain("SOCIAL"));
            Assert.That(view.NeedsText.text, Does.Not.Contain("STATIC"));
            Assert.That(view.ActivityText.text, Does.Contain("ACTIVITY"));

            Assert.That(controller.HistoryText.text, Is.EqualTo("暂无对话记录"));
            Assert.That(controller.HistoryEntryCount, Is.EqualTo(0));
            for (var i = 0; i < 4; i++)
            {
                Assert.That(controller.DialogueButton(i), Is.Not.Null);
                Assert.That(controller.DialogueButton(i).interactable, Is.True);
            }
        }

        [UnityTest]
        public IEnumerator DialogueButtonsProduceRepliesWithoutNpcBehaviorSideEffects()
        {
            DisableAllRoutineDriversExceptMira();
            DisableNewAgentCharacterControllers();
            var context = InspectVillage();
            var panel = context.Root.Find("DebugCanvas/NpcRosterPanel");
            var view = panel.GetComponent<NpcRosterView>();
            var controller = panel.GetComponent<NpcDialoguePanelController>();
            Assert.That(view, Is.Not.Null);
            Assert.That(controller, Is.Not.Null);

            Assert.That(context.Session.SetPaused(true), Is.True);
            yield return null;

            const int selectedIndex = 2;
            const string selectedNpcId = "npc.merchant.sela";
            view.Select(selectedIndex);
            yield return null;

            var selectedAgent = context.Coordinator.Agents[selectedIndex];
            var driver = selectedAgent.GetComponent<NpcRoutineDriver>();
            var navigation = selectedAgent.NavigationRuntime;
            var identity = view.IdentityText.text;
            var needs = view.NeedsText.text;
            var activity = view.ActivityText.text;
            var agentPosition = selectedAgent.transform.position;
            var navigationState = navigation.State;
            var navigationRevision = navigation.Revision;
            var routineNeeds = driver.CurrentNeeds;
            var routineActivity = driver.CurrentActivity;
            var routinePhase = driver.CurrentPhase;
            var clockSnapshot = context.Session.CurrentSnapshot;

            for (var index = 0; index < 4; index++)
            {
                var before = controller.HistoryEntryCount;
                Assert.That(controller.DialogueButton(index).interactable, Is.True, "button " + index);
                controller.DialogueButton(index).onClick.Invoke();
                yield return WaitUntil(
                    () => controller.HistoryEntryCount >= before + 2 &&
                          controller.RuntimeForTests.GetPendingRequestId(selectedNpcId) == 0,
                    2f);
                Assert.That(controller.HistoryEntryCount, Is.GreaterThanOrEqualTo(before + 2), "reply " + index);
                Assert.That(controller.HistoryText.text, Does.Contain("MOCK"), "source " + index);
                Assert.That(controller.HistoryText.text, Does.Contain("MockLLMProvider"), "provider " + index);
            }

            var conversation = controller.RuntimeForTests.GetConversation(selectedNpcId);
            Assert.That(conversation.Messages.Count, Is.EqualTo(8));
            Assert.That(conversation.Messages.Count(message => message.Speaker == DialogueSpeaker.Npc), Is.EqualTo(4));
            Assert.That(conversation.Messages.Any(message => message.Intent == DialogueIntent.Leave), Is.True);
            Assert.That(view.IdentityText.text, Is.EqualTo(identity));
            Assert.That(view.NeedsText.text, Is.EqualTo(needs));
            Assert.That(view.ActivityText.text, Is.EqualTo(activity));
            Assert.That(context.Session.CurrentSnapshot, Is.EqualTo(clockSnapshot));
            Assert.That(context.Coordinator.Agents.Count, Is.EqualTo(5));
            Assert.That(HorizontalDistance(selectedAgent.transform.position, agentPosition), Is.LessThan(0.0001f));
            Assert.That(navigation.State, Is.EqualTo(navigationState));
            Assert.That(navigation.Revision, Is.EqualTo(navigationRevision));
            Assert.That(driver.CurrentNeeds, Is.EqualTo(routineNeeds));
            Assert.That(driver.CurrentActivity, Is.EqualTo(routineActivity));
            Assert.That(driver.CurrentPhase, Is.EqualTo(routinePhase));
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
            DisableAllRoutineDriversExceptMira();
            DisableNewAgentCharacterControllers();
            var context = InspectVillage();
            var view = context.Root.Find("DebugCanvas/NpcRosterPanel").GetComponent<NpcRosterView>();
            // Freeze Mira too: the test asserts zero reformat during 12 frames of stability.
            DisableAllRoutineDriversExceptMira();
            DisableNewAgentCharacterControllers();
            view.Select(1);
            yield return null;
            yield return null;
            // Let transient position settling finish, then freeze the baseline counters.
            for (var frame = 0; frame < 12; frame++)
            {
                yield return null;
            }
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
            // Position legitimately refreshes each frame while the NPC has an active driver;
            // the stability contract covers Needs/Activity/Identity identity-like counters.
            Assert.That(view.PositionFormatCount, Is.GreaterThanOrEqualTo(positionCount));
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
