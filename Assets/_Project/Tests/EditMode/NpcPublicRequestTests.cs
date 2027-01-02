using System;
using System.Threading;
using Hearthvale.Agents;
using Hearthvale.LLM;
using NUnit.Framework;

namespace Hearthvale.Tests.EditMode
{
    public sealed class NpcPublicRequestTests
    {
        private static readonly LLMNpcProfile Profile = new LLMNpcProfile("米拉", "农夫");
        private readonly DialogueResponseValidator _validator = new DialogueResponseValidator(new LLMDialogueOptions());

        [TestCase("null")]
        [TestCase("[]")]
        [TestCase("{\"type\":\"go_to\"}")]
        [TestCase("{\"type\":\"go_to\",\"type\":\"go_to\"}")]
        [TestCase("{\"type\":\"go_to\",\"place\":\"tavern\",\"duration\":4}")]
        [TestCase("{\"type\":\"go_to\",\"place\":\"anchor.tavern.entrance\"}")]
        [TestCase("{\"type\":\"go_to\",\"place\":\"TAVERN\"}")]
        [TestCase("{\"type\":\"go_to\",\"place\":37}")]
        [TestCase("{\"type\":\"wait\",\"place\":\"tavern\"}")]
        public void InvalidRequestDoesNotPublishADialogueResponse(string request)
        {
            var raw = "{\"text\":\"好，我这就去\",\"intent\":\"continue\",\"request\":" + request + "}";
            Assert.That(_validator.TryValidate(raw, Profile, null, out var result, out var error, out _,
                NpcPublicPlaces.Labels), Is.False);
            Assert.That(result, Is.Null);
            Assert.That(error, Is.EqualTo(DialogueValidationError.InvalidRequest));
        }

        [TestCase("去酒馆等我", "tavern")]
        [TestCase("去井边待一会儿", "market_well")]
        [TestCase("去酒馆也去井边等我", null)]
        [TestCase("别去酒馆等我", null)]
        [TestCase("去酒馆", null)]
        public void MockIsDeterministicAndRequiresEnabledUnambiguousRequest(string utterance, string expected)
        {
            var input = new LLMProviderRequest(Profile, null, utterance, 1, null, NpcPublicPlaces.Labels);
            var a = new MockLLMProvider().GenerateAsync(input, CancellationToken.None).Result.RawContent;
            var b = new MockLLMProvider().GenerateAsync(input, CancellationToken.None).Result.RawContent;
            Assert.That(a, Is.EqualTo(b));
            Assert.That(_validator.TryValidate(a, Profile, null, out var result, out _, out _,
                input.RequestPlaces), Is.True);
            Assert.That(result.RequestPlace, Is.EqualTo(expected));
            Assert.That(_validator.TryValidate(a, Profile, null, out _, out _, out _), Is.EqualTo(expected == null));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void IllegalProposalUsesOneRepairAndNeverPublishesTheFirstLine(bool repairIncludesProposal)
        {
            const string invalid = "{\"text\":\"好，我这就去\",\"intent\":\"continue\",\"request\":{\"type\":\"go_to\",\"place\":\"private\"}}";
            var repair = repairIncludesProposal
                ? "{\"text\":\"我可以去井边。\",\"intent\":\"continue\",\"request\":{\"type\":\"go_to\",\"place\":\"market_well\"}}"
                : "{\"text\":\"好，我这就去\",\"intent\":\"continue\"}";
            var mock = new MockLLMProvider(new[] { MockLLMProviderStep.Raw(invalid), MockLLMProviderStep.Raw(repair) });
            using var runtime = new DialogueRuntime(mock);
            const string npc = "npc.farmer.mira";
            var admissions = 0;
            Assert.That(runtime.SubmitUtterance(npc, Profile, "去井边等我", null,
                DialogueSourceKind.FreeText, default, NpcPublicPlaces.Labels), Is.EqualTo(DialogueSubmitStatus.Accepted));
            var completed = SpinWait.SpinUntil(() =>
            {
                runtime.DrainCompleted(4, default, (id, turn, place) =>
                {
                    Assert.That(id, Is.EqualTo(npc));
                    Assert.That(place, Is.EqualTo("market_well"));
                    admissions++;
                    return (true, "已接受");
                });
                return runtime.GetPendingRequestId(npc) == 0;
            }, TimeSpan.FromSeconds(2));
            Assert.That(completed, Is.True);
            var messages = runtime.GetConversation(npc).Messages;
            Assert.That(admissions, Is.EqualTo(repairIncludesProposal ? 1 : 0));
            Assert.That(mock.CallCount, Is.EqualTo(2));
            Assert.That(messages[1].Speaker, Is.EqualTo(repairIncludesProposal ? DialogueSpeaker.Npc : DialogueSpeaker.System));
            Assert.That(messages[1].Text, Does.Not.Contain("好，我这就去"));
        }

        [Test]
        public void BusyFramesResetReleaseAndArrivalFrameDoesNotCountTowardDwell()
        {
            var request = new NpcPublicRequest(AnchorId.Create("anchor.market.well"), "井", 0);
            Assert.That(request.Advance(1, 4, false, NpcNavigationState.Idle), Is.False);
            Assert.That(request.Advance(2, 1, true, NpcNavigationState.Idle), Is.False);
            Assert.That(request.Advance(3, 4, false, NpcNavigationState.Idle), Is.False);
            Assert.That(request.Advance(3, 4, false, NpcNavigationState.Idle), Is.False);
            Assert.That(request.Advance(4, 0, false, NpcNavigationState.Idle), Is.False);
            Assert.That(request.Advance(5, 1, false, NpcNavigationState.Idle), Is.True);

            request.StartTravel(17);
            request.Advance(6, 90, false, NpcNavigationState.Arrived);
            Assert.That(request.Phase, Is.EqualTo(NpcPublicRequestPhase.Dwelling));
            request.Advance(7, 29, false, NpcNavigationState.Arrived);
            Assert.That(request.Outcome, Is.EqualTo(NpcPublicRequestOutcome.None));
            request.Advance(8, 1, false, NpcNavigationState.Arrived);
            request.Finish(NpcPublicRequestOutcome.Resting);
            Assert.That(request.Outcome, Is.EqualTo(NpcPublicRequestOutcome.Completed));
            Assert.That(request.NavigationRevision, Is.EqualTo(17));
        }
    }
}
