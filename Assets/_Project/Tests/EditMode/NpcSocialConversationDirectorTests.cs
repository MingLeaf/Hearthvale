using System;
using System.Collections.Generic;
using Hearthvale.LLM;
using Hearthvale.Presentation.Npc;
using NUnit.Framework;

namespace Hearthvale.Tests.EditMode
{
    public sealed class NpcSocialConversationDirectorTests
    {
        private static NpcSocialConversationConfig DefaultConfig()
        {
            return new NpcSocialConversationConfig();
        }

        private static NpcSocialCandidate Cand(string id, float x, float z, bool doing = true,
            bool resting = false, float social = 60f, bool busy = false)
        {
            return new NpcSocialCandidate
            {
                NpcId = id,
                DisplayName = id,
                Occupation = "test",
                X = x,
                Z = z,
                IsDoing = doing,
                IsResting = resting,
                Social = social,
                ExternallyBusy = busy
            };
        }

        private sealed class ScriptedSource : INpcConversationLineSource
        {
            public int CallCount;
            public DialogueIntent IntentForTurn = DialogueIntent.Continue;
            public int LeaveAtTurn = int.MaxValue;

            public NpcConversationLineResult Generate(NpcConversationLineRequest request)
            {
                CallCount++;
                var intent = request.TurnIndex >= LeaveAtTurn ? DialogueIntent.Leave : IntentForTurn;
                return NpcConversationLineResult.Ok(
                    new DialogueResponse("line-" + request.TurnIndex, intent), "test.mock", LLMProviderKind.Mock);
            }
        }

        private static NpcSocialTickResult Tick(NpcSocialConversationDirector director, double now, double delta,
            IReadOnlyList<NpcSocialCandidate> candidates)
        {
            var result = new NpcSocialTickResult();
            director.Advance(now, delta, candidates, result);
            return result;
        }

        private static bool HasHold(NpcSocialTickResult result, NpcSocialHoldKind kind)
        {
            for (var index = 0; index < result.Holds.Count; index++)
            {
                if (result.Holds[index].Kind == kind)
                {
                    return true;
                }
            }

            return false;
        }

        [Test]
        public void RestingOrSleepingCandidatesNeverConverse()
        {
            var source = new ScriptedSource();
            var director = new NpcSocialConversationDirector(source, DefaultConfig());
            var candidates = new[] { Cand("a", 0f, 0f, resting: true), Cand("b", 1f, 0f) };

            Tick(director, 0d, 0.016, candidates);
            var result = Tick(director, 5d, 5d, candidates);

            Assert.That(director.ConversationCount, Is.EqualTo(0), "resting NPC must not be selected");
            Assert.That(HasHold(result, NpcSocialHoldKind.Begin), Is.False);
        }

        [Test]
        public void RequestBusyBlocksNewPairButDoesNotInvalidateExistingInvitation()
        {
            var director = new NpcSocialConversationDirector(new ScriptedSource(), DefaultConfig());
            var candidates = new[] { Cand("a", 0f, 0f), Cand("b", 1f, 0f) };
            candidates[0].RequestBusy = true;
            Tick(director, 0d, 0.02d, candidates);
            Assert.That(director.ConversationCount, Is.Zero);

            candidates[0].RequestBusy = false;
            director.RequestEvaluationNow();
            Tick(director, 0.02d, 0.02d, candidates);
            Assert.That(director.GetPhase("a"), Is.EqualTo(NpcSocialConversationPhase.Inviting));
            candidates[0].RequestBusy = true;
            Tick(director, 0.04d, 0.02d, candidates);
            Assert.That(director.GetPhase("a"), Is.EqualTo(NpcSocialConversationPhase.Active));
        }

        [Test]
        public void SociallySatisfiedPairDoesNotConverseButUnmetNeedInitiates()
        {
            // Both high social -> no conversation.
            var highSource = new ScriptedSource();
            var highDirector = new NpcSocialConversationDirector(highSource, DefaultConfig());
            var bothHigh = new[] { Cand("a", 0f, 0f, social: 90f), Cand("b", 1f, 0f, social: 90f) };
            Tick(highDirector, 0d, 0.016, bothHigh);
            Tick(highDirector, 5d, 5d, bothHigh);
            Assert.That(highDirector.ConversationCount, Is.EqualTo(0), "satisfied pair must not converse");

            // Only 'b' seeks social -> 'b' initiates to 'a'.
            var lowSource = new ScriptedSource();
            var lowDirector = new NpcSocialConversationDirector(lowSource, DefaultConfig());
            var oneLow = new[] { Cand("a", 0f, 0f, social: 95f), Cand("b", 1f, 0f, social: 40f) };
            Tick(lowDirector, 0d, 0.016, oneLow);
            var result = Tick(lowDirector, 0.02d, 0.004d, oneLow);
            Assert.That(lowDirector.TryGetConversationPartner("b", out var partner), Is.True);
            Assert.That(partner, Is.EqualTo("a"), "lonely NPC initiates toward the other");
            Assert.That(HasHold(result, NpcSocialHoldKind.Begin), Is.True);
        }

        [Test]
        public void NearestPairIsChosenDeterministically()
        {
            var source = new ScriptedSource();
            var director = new NpcSocialConversationDirector(source, DefaultConfig());
            // a-b distance 1, a-c distance 5 -> a-b selected.
            var candidates = new[]
            {
                Cand("a", 0f, 0f), Cand("b", 1f, 0f), Cand("c", 5f, 0f)
            };
            Tick(director, 0d, 0.016, candidates);
            var result = Tick(director, 0.02d, 0.004d, candidates);
            Assert.That(HasHold(result, NpcSocialHoldKind.Begin), Is.True);
            Assert.That(result.Holds[0].NpcA == "a" && result.Holds[0].NpcB == "b" ||
                        result.Holds[0].NpcA == "b" && result.Holds[0].NpcB == "a", Is.True,
                "nearest pair (a,b) must converse");
        }

        [Test]
        public void SameSnapshotProducesSamePairing()
        {
            var c1 = new ScriptedSource();
            var d1 = new NpcSocialConversationDirector(c1, DefaultConfig());
            var c2 = new ScriptedSource();
            var d2 = new NpcSocialConversationDirector(c2, DefaultConfig());
            var candidates = new[] { Cand("a", 0f, 0f), Cand("b", 2f, 0f), Cand("c", 2f, 0.5f) };

            Tick(d1, 0d, 0.016, candidates);
            Tick(d2, 0d, 0.016, candidates);
            Tick(d1, 0.02d, 0.004d, candidates);
            Tick(d2, 0.02d, 0.004d, candidates);

            d1.TryGetConversationPartner("a", out var p1);
            d2.TryGetConversationPartner("a", out var p2);
            Assert.That(p1, Is.EqualTo(p2), "same snapshot must yield the same partner");
        }

        [Test]
        public void InviteRejectsWhenInviteeBecomesBusyWithoutSideEffects()
        {
            var source = new ScriptedSource();
            var director = new NpcSocialConversationDirector(source, DefaultConfig());
            var eligible = new[] { Cand("a", 0f, 0f), Cand("b", 1f, 0f) };
            Tick(director, 0d, 0.016, eligible); // Inviting

            var busy = new[] { Cand("a", 0f, 0f), Cand("b", 1f, 0f, busy: true) };
            var result = Tick(director, 0.02d, 0.004d, busy); // reject

            Assert.That(director.ConversationCount, Is.EqualTo(0));
            Assert.That(HasHold(result, NpcSocialHoldKind.Begin), Is.False);
            Assert.That(source.CallCount, Is.EqualTo(0), "no lines generated on rejection");
        }

        [Test]
        public void InviteTimesOutWhenInviteeUnavailable()
        {
            var source = new ScriptedSource();
            var director = new NpcSocialConversationDirector(source, DefaultConfig());
            var eligible = new[] { Cand("a", 0f, 0f), Cand("b", 1f, 0f) };
            Tick(director, 0d, 0.016, eligible); // Inviting, target b

            // Invitee missing from snapshot for the whole timeout window.
            var onlyA = new[] { Cand("a", 0f, 0f) };
            Tick(director, 1d, 1d, onlyA);
            Assert.That(director.ConversationCount, Is.EqualTo(1), "still waiting before timeout");
            Tick(director, 10.5d, 9.5d, onlyA);
            Assert.That(director.ConversationCount, Is.EqualTo(0), "timed out and cancelled");
        }

        [Test]
        public void ActiveConversationCadenceEndsOnLeaveAndAppliesCooldown()
        {
            var source = new ScriptedSource { LeaveAtTurn = 2 };
            var director = new NpcSocialConversationDirector(source, DefaultConfig());
            var candidates = new[] { Cand("a", 0f, 0f), Cand("b", 1f, 0f) };

            Tick(director, 0d, 0.016, candidates);           // Inviting
            var accept = Tick(director, 0.02d, 0.004d, candidates); // Active + Begin holds
            Assert.That(HasHold(accept, NpcSocialHoldKind.Begin), Is.True);

            // First turn only after TurnInterval (1.5s).
            var noTurn = Tick(director, 1.0d, 1.0d, candidates);
            Assert.That(noTurn.Lines.Count, Is.EqualTo(0), "no line before turn interval");

            var t1 = Tick(director, 1.55d, 0.55d, candidates);
            Assert.That(t1.Lines.Count, Is.EqualTo(1));
            Assert.That(t1.Lines[0].Success, Is.True);
            Assert.That(source.CallCount, Is.EqualTo(1));

            var t2 = Tick(director, 3.10d, 1.55d, candidates);
            Assert.That(t2.Lines.Count, Is.EqualTo(1));

            NpcSocialTickResult t3 = null;
            var now = 3.10d;
            for (var i = 0; i < 4 && director.ConversationCount > 0; i++)
            {
                now += 1.55d;
                t3 = Tick(director, now, 1.55d, candidates);
            }

            Assert.That(director.ConversationCount, Is.EqualTo(0), "conversation ends on leave");
            Assert.That(director.GetPhase("a"), Is.EqualTo(NpcSocialConversationPhase.Cooldown));

            var afterCooldownStart = Tick(director, now + 1d, 1d, candidates);
            Assert.That(director.ConversationCount, Is.EqualTo(0), "cooldown blocks immediate re-pairing");
        }

        [Test]
        public void TurnLimitEndsConversationWhenNoLeave()
        {
            var config = DefaultConfig();
            config.MaxTurns = 4;
            var source = new ScriptedSource();
            var director = new NpcSocialConversationDirector(source, config);
            var candidates = new[] { Cand("a", 0f, 0f), Cand("b", 1f, 0f) };

            Tick(director, 0d, 0.016, candidates);
            Tick(director, 0.02d, 0.004d, candidates);
            var now = 0.02d;
            NpcSocialTickResult result = null;
            for (var i = 0; i < 6 && director.ConversationCount > 0; i++)
            {
                now += 1.55d;
                result = Tick(director, now, 1.55d, candidates);
            }

            Assert.That(director.ConversationCount, Is.EqualTo(0));
            Assert.That(source.CallCount, Is.EqualTo(4), "ends exactly at turn limit");
            Assert.That(HasHold(result, NpcSocialHoldKind.End), Is.True);
        }

        [Test]
        public void DurationCapEndsConversation()
        {
            var config = DefaultConfig();
            config.MaxTurns = 999;
            config.MaxConversationSeconds = 5d;
            config.TurnIntervalSeconds = 2d;
            var source = new ScriptedSource();
            var director = new NpcSocialConversationDirector(source, config);
            var candidates = new[] { Cand("a", 0f, 0f), Cand("b", 1f, 0f) };

            Tick(director, 0d, 0.016, candidates);
            Tick(director, 0.02d, 0.004d, candidates);
            var end = Tick(director, 6d, 6d, candidates);
            Assert.That(director.ConversationCount, Is.EqualTo(0), "duration cap ends conversation");
            Assert.That(HasHold(end, NpcSocialHoldKind.End), Is.True);
        }

        [Test]
        public void PausedDeltaDoesNotAdvanceTurns()
        {
            var source = new ScriptedSource();
            var director = new NpcSocialConversationDirector(source, DefaultConfig());
            var candidates = new[] { Cand("a", 0f, 0f), Cand("b", 1f, 0f) };
            Tick(director, 0d, 0.016, candidates);
            Tick(director, 0.02d, 0.004d, candidates);

            // Same now repeatedly (paused: delta 0) -> no turn.
            for (var i = 0; i < 5; i++)
            {
                var r = Tick(director, 0.02d, 0d, candidates);
                Assert.That(r.Lines.Count, Is.EqualTo(0));
            }

            Assert.That(source.CallCount, Is.EqualTo(0));
        }

        [Test]
        public void LineFailureEndsConversationAsVisibleFailure()
        {
            var source = new FailingSource();
            var director = new NpcSocialConversationDirector(source, DefaultConfig());
            var candidates = new[] { Cand("a", 0f, 0f), Cand("b", 1f, 0f) };
            Tick(director, 0d, 0.016, candidates);
            Tick(director, 0.02d, 0.004d, candidates);
            var turn = Tick(director, 1.6d, 1.6d, candidates);

            Assert.That(turn.Lines.Count, Is.EqualTo(1));
            Assert.That(turn.Lines[0].Success, Is.False);
            Assert.That(turn.Lines[0].FailureKind, Is.EqualTo(DialogueFailureKind.InvalidOutput));
            Assert.That(director.ConversationCount, Is.EqualTo(0), "line failure ends conversation");
        }

        [Test]
        public void SamePairCompletesThreeConsecutiveConversationsWithMockLineSource()
        {
            var director = new NpcSocialConversationDirector(new MockNpcConversationLineSource(), DefaultConfig());
            var candidates = new[] { Cand("a", 0f, 0f, social: 40f), Cand("b", 1f, 0f, social: 40f) };
            var now = 0d;
            var recentA = new List<string>();
            var totalLines = 0;

            for (var round = 0; round < 3; round++)
            {
                Tick(director, now, 0.016d, candidates);          // selection -> Inviting
                now += 0.02d;
                var accept = Tick(director, now, 0.02d, candidates); // accept -> Active
                Assert.That(HasHold(accept, NpcSocialHoldKind.Begin), Is.True, "round " + round + " must start");

                var roundLines = new List<NpcSocialLineAction>();
                for (var step = 0; step < 10 && director.ConversationCount > 0; step++)
                {
                    now += 1.55d;
                    roundLines.AddRange(Tick(director, now, 1.55d, candidates).Lines);
                }

                Assert.That(director.ConversationCount, Is.EqualTo(0), "round " + round + " must end");
                Assert.That(roundLines.Count, Is.InRange(4, 6), "round " + round + " line count");
                var failures = roundLines.FindAll(line => !line.Success);
                Assert.That(failures.Count, Is.EqualTo(0),
                    "round " + round + " must not produce a failed line: " +
                    string.Join(" | ", failures.ConvertAll(line => line.FailureReason)));
                Assert.That(roundLines[0].SpeakerNpcId, Is.EqualTo("a"), "initiator speaks first");
                Assert.That(recentA.Contains(roundLines[0].Response.Text), Is.False,
                    "round " + round + " opening line must not repeat the speaker's recent own lines");

                recentA.Clear();
                for (var index = 0; index < roundLines.Count; index++)
                {
                    if (roundLines[index].SpeakerNpcId == "a")
                    {
                        recentA.Add(roundLines[index].Response.Text);
                    }
                }

                while (recentA.Count > 3)
                {
                    recentA.RemoveAt(0);
                }

                totalLines += roundLines.Count;
                now += 61d; // past the 60-simulation-second cooldown before the next round
            }

            Assert.That(totalLines, Is.GreaterThanOrEqualTo(12), "three rounds of 4-6 lines");
        }

        private sealed class FailingSource : INpcConversationLineSource
        {
            public NpcConversationLineResult Generate(NpcConversationLineRequest request)
            {
                return NpcConversationLineResult.Fail(DialogueFailureKind.InvalidOutput,
                    DialogueValidationError.BracketedAction, "bad", "test.mock", LLMProviderKind.Mock);
            }
        }
    }
}