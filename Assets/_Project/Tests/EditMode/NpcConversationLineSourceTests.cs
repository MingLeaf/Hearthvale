using System.Collections.Generic;
using Hearthvale.LLM;
using NUnit.Framework;

namespace Hearthvale.Tests.EditMode
{
    public sealed class NpcConversationLineSourceTests
    {
        private static NpcConversationLineRequest Request(int turnIndex, string prior = "")
        {
            return new NpcConversationLineRequest(
                "npc.farmer.mira", "米拉", "农夫",
                "npc.blacksmith.bran", "布兰", "铁匠",
                prior, turnIndex, new string[0]);
        }

        [Test]
        public void MockLineSourceIsDeterministicAndOffline()
        {
            var source = new MockNpcConversationLineSource();
            var first = source.Generate(Request(0));
            var second = source.Generate(Request(0));

            Assert.That(first.Success, Is.True);
            Assert.That(second.Success, Is.True);
            Assert.That(first.Response.Text, Is.EqualTo(second.Response.Text));
            Assert.That(first.ProviderId, Is.EqualTo(MockNpcConversationLineSource.ProviderIdentifier));
            Assert.That(first.ProviderKind, Is.EqualTo(LLMProviderKind.Mock));
            Assert.That(first.Response.Intent, Is.EqualTo(DialogueIntent.Continue));
        }

        [Test]
        public void MockLineSourceLeavesOnClosingTurn()
        {
            var source = new MockNpcConversationLineSource();
            var continueLine = source.Generate(Request(0));
            var leaveLine = source.Generate(Request(4));

            Assert.That(continueLine.Response.Intent, Is.EqualTo(DialogueIntent.Continue));
            Assert.That(leaveLine.Response.Intent, Is.EqualTo(DialogueIntent.Leave));
        }

        [Test]
        public void MockLineSourceOutputPassesValidatorRules()
        {
            var source = new MockNpcConversationLineSource();
            var result = source.Generate(Request(1));

            Assert.That(result.Success, Is.True);
            Assert.That(result.Response.Text, Does.Not.Contain("("));
            Assert.That(result.Response.Text, Does.Not.Contain("["));
            Assert.That(result.Response.Text, Does.Not.Contain("*"));
            Assert.That(result.Response.Text.Length, Is.GreaterThan(0));
        }

        [Test]
        public void InvalidRequestFailsVisibly()
        {
            var source = new MockNpcConversationLineSource();
            var request = new NpcConversationLineRequest(
                "", "", "", "", "", "", "", -1, null);
            var result = source.Generate(request);
            Assert.That(result.Success, Is.False);
            Assert.That(result.FailureKind, Is.EqualTo(DialogueFailureKind.InvalidOutput));
        }

        private static NpcConversationLineRequest RequestWithRecent(
            int turnIndex, string[] recent, string speakerName = "米拉", string listenerName = "布兰")
        {
            return new NpcConversationLineRequest(
                "npc.farmer.mira", speakerName, "农夫",
                "npc.blacksmith.bran", listenerName, "铁匠",
                "", turnIndex, recent);
        }

        [Test]
        public void MockLineSourceSkipsRecentRepliesDeterministically()
        {
            var source = new MockNpcConversationLineSource();
            var first = source.Generate(Request(0));
            Assert.That(first.Success, Is.True, first.FailureReason);
            var firstText = first.Response.Text;

            // The same pair/turn used to pick the same template every conversation; the next
            // conversation must skip the speaker's recent own line instead of failing validation.
            var recent = new[] { firstText };
            var second = source.Generate(RequestWithRecent(0, recent));
            var third = source.Generate(RequestWithRecent(0, recent));

            Assert.That(second.Success, Is.True, second.FailureReason);
            Assert.That(second.Response.Text, Is.Not.EqualTo(firstText));
            Assert.That(second.Response.Intent, Is.EqualTo(DialogueIntent.Continue));
            Assert.That(third.Success, Is.True, third.FailureReason);
            Assert.That(third.Response.Text, Is.EqualTo(second.Response.Text), "same input yields the same output");
        }

        [Test]
        public void MockLineSourceFailsHonestlyWhenEveryTemplateIsRecent()
        {
            var options = new LLMDialogueOptions { RecentDuplicateWindow = 100 };
            var source = new MockNpcConversationLineSource(options, leaveTurnIndex: 100);

            var allContinue = new List<string>();
            for (var turn = 0; turn < 8; turn++)
            {
                var probe = source.Generate(Request(turn));
                Assert.That(probe.Success, Is.True, probe.FailureReason);
                allContinue.Add(probe.Response.Text);
            }

            Assert.That(new HashSet<string>(allContinue).Count, Is.EqualTo(8), "eight distinct continue templates exist");

            var blocked = source.Generate(RequestWithRecent(0, allContinue.ToArray()));

            Assert.That(blocked.Success, Is.False, "all templates collide -> honest failure, no fabrication");
            Assert.That(blocked.Response, Is.Null);
            Assert.That(blocked.FailureKind, Is.EqualTo(DialogueFailureKind.InvalidOutput));
            Assert.That(blocked.ValidationError, Is.EqualTo(DialogueValidationError.DuplicateOwnReply));
            Assert.That(blocked.FailureReason, Does.Contain("repeats a recent reply"));
        }

        [Test]
        public void MockLineSourceSurfacesNonDuplicateValidationErrorsAsIs()
        {
            var source = new MockNpcConversationLineSource(leaveTurnIndex: 100);
            var failures = 0;
            var successes = 0;
            for (var turn = 0; turn < 8; turn++)
            {
                var request = RequestWithRecent(turn, new string[0], "米拉（甲）", "布兰（乙）");
                var result = source.Generate(request);
                if (result.Success)
                {
                    successes++;
                    Assert.That(result.Response.Text, Does.Not.Contain("（"));
                }
                else
                {
                    failures++;
                    Assert.That(result.FailureKind, Is.EqualTo(DialogueFailureKind.InvalidOutput));
                    Assert.That(result.ValidationError, Is.EqualTo(DialogueValidationError.BracketedAction),
                        "non-duplicate validation errors must be reported honestly, not skipped");
                    Assert.That(result.Response, Is.Null);
                }
            }

            Assert.That(failures, Is.GreaterThan(0), "templates that render the bracketed name must fail");
            Assert.That(successes, Is.GreaterThan(0), "templates without placeholders remain valid");
        }
    }
}