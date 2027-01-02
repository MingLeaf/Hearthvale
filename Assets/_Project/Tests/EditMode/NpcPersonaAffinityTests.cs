using System;
using System.Linq;
using System.Threading;
using Hearthvale.Agents;
using Hearthvale.Editor.Navigation;
using Hearthvale.LLM;
using Hearthvale.Presentation.Npc;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Hearthvale.Tests.EditMode
{
    public sealed class NpcPersonaAffinityTests
    {
        private const string Mira = "npc.farmer.mira";
        private static readonly string[] Ids = { Mira, "npc.blacksmith.bran", "npc.merchant.sela",
            "npc.tavernkeeper.owen", "npc.woodcutter.tomas" };
        private static readonly string[] Names = { "米拉", "布兰", "塞拉", "欧文", "托马斯" };
        private static readonly string[] Jobs = { "农夫", "铁匠", "商人", "酒馆老板", "樵夫" };
        private static readonly string[] Anchors = { "anchor.farm.field_work", "anchor.smithy.anvil_work",
            "anchor.market.stall_02", "anchor.tavern.keeper_post", "anchor.woodland.edge_work" };
        private static NpcAffinityLedger Ledger() => new NpcAffinityLedger(new[]
        {
            new NpcDefinition(Mira, Names[0], NpcOccupation.Farmer, Anchors[0])
        });

        [Test]
        public void InstalledCardsKeepGuidsAndAreIdempotentWithDirectionalOverrides()
        {
            var guids = new[] { "9569937382c068640b39aab858752627", "549dfe0bfd41cb245803cceff7ff8586",
                "9f53428201972c341b0afd5cf79d5516", "0219ed3f6dd602a47b76502a7bed5346",
                "9a0293ded063a1a4c976ff5ea167ce29" };
            var definitions = new NpcDefinition[5];
            for (int i = 0; i < 5; i++)
            {
                var asset = AssetDatabase.LoadAssetAtPath<NpcDefinitionAsset>(AssetDatabase.GUIDToAssetPath(guids[i]));
                Assert.That(asset, Is.Not.Null);
                Assert.That(asset.NpcId, Is.EqualTo(Ids[i]));
                Assert.That(asset.DisplayName, Is.EqualTo(Names[i]));
                Assert.That(asset.InitialAnchorId, Is.EqualTo(Anchors[i]));
                Assert.That(asset.TryCreateDefinition(out definitions[i], out var error), Is.True, error);
                var card = definitions[i].Persona;
                Assert.That(card.Likes.Count, Is.EqualTo(3));
                Assert.That(card.Dislikes.Count, Is.EqualTo(2));
                Assert.That(card.Traits.Count, Is.EqualTo(3));
                var clone = UnityEngine.Object.Instantiate(asset);
                try
                {
                    var original = EditorJsonUtility.ToJson(clone);
                    using var serialized = new SerializedObject(clone);
                    for (int repeat = 0; repeat < 2; repeat++)
                    {
                        VillageNpcRosterInstaller.WritePersona(serialized, asset.NpcId);
                        serialized.ApplyModifiedPropertiesWithoutUndo();
                        Assert.That(EditorJsonUtility.ToJson(clone), Is.EqualTo(original));
                    }
                }
                finally { UnityEngine.Object.DestroyImmediate(clone); }
            }
            var ledger = new NpcAffinityLedger(definitions.Reverse().ToArray());
            var expected = new[,] { {50,0,50,50,38,62}, {55,50,0,50,62,38}, {55,50,38,0,62,26},
                {60,38,50,62,0,26}, {45,74,62,26,26,0} };
            for (int i = 0; i < 5; i++)
            for (int j = 0; j <= 5; j++)
                Assert.That(ledger.Get(Ids[i], j == 0 ? NpcAffinityLedger.Player : Ids[j-1]), Is.EqualTo(expected[i,j]));
            Assert.That(NpcAffinityLedger.Match(definitions[1].Persona, definitions[0].Persona), Is.EqualTo(62));
            ledger.Open(Mira, 0).CompletedVisit(1, 2000);
            Assert.That(ledger.Get(Ids[1], Mira), Is.EqualTo(50));
            Assert.That(ledger.Get(Ids[1]), Is.EqualTo(55));
            Assert.That(new NpcAffinityLedger(definitions).Audit, Is.Empty);
        }

        [Test]
        public void LegacyAndExplicitInvalidCardsAreDistinct()
        {
            var asset = ScriptableObject.CreateInstance<NpcDefinitionAsset>();
            try
            {
                Assert.That(asset.TryCreateDefinition(out var old, out var error), Is.True, error);
                Assert.That(old.Persona.PlayerInitialAffinity, Is.EqualTo(50));
                using var data = new SerializedObject(asset);
                VillageNpcRosterInstaller.WritePersona(data, Mira);
                foreach (var n in new[] { 44, 61 })
                {
                    data.FindProperty("playerInitialAffinity").intValue = n;
                    data.ApplyModifiedPropertiesWithoutUndo();
                    Assert.That(asset.TryCreateDefinition(out _, out error), Is.False);
                    Assert.That(error, Does.Contain("playerInitialAffinity"));
                }
                data.FindProperty("playerInitialAffinity").intValue = 50;
                var likes = data.FindProperty("likes");
                likes.GetArrayElementAtIndex(1).stringValue = likes.GetArrayElementAtIndex(0).stringValue;
                data.ApplyModifiedPropertiesWithoutUndo();
                Assert.That(asset.TryCreateDefinition(out _, out error), Is.False);
                Assert.That(error, Does.Contain("likes"));
                VillageNpcRosterInstaller.WritePersona(data, Mira);
                data.FindProperty("traits").arraySize = 4;
                data.ApplyModifiedPropertiesWithoutUndo();
                Assert.That(asset.TryCreateDefinition(out _, out error), Is.False);
                Assert.That(error, Does.Contain("traits"));
            }
            finally { UnityEngine.Object.DestroyImmediate(asset); }
        }

        [Test]
        public void StableWillingnessUsesStrictThresholdsAndTruthfulMockReasons()
        {
            Assert.That(ConversationWillingness.Probability(30, 60, true), Is.EqualTo(.24));
            Assert.That(ConversationWillingness.Probability(0, 100, true), Is.EqualTo(.45));
            Assert.That(ConversationWillingness.Probability(50, 40, false), Is.Zero);
            Assert.That(ConversationWillingness.Reason(30, 60, true, .24), Is.Null);
            Assert.That(ConversationWillingness.Draw(Mira, "player", 1, 0),
                Is.EqualTo(ConversationWillingness.Draw(Mira, "player", 1, 0)));
            CollectionAssert.AreEqual(new[] { "厌烦", "冷淡", "冷淡", "一般", "一般", "亲近" },
                new[] { 19,20,39,40,69,70 }.Select(ConversationWillingness.Tone));
            CollectionAssert.AreEqual(new[] { "不累", "疲倦", "疲倦", "很累" },
                new[] { 40f, 40.01f, 79.99f, 80f }.Select(ConversationWillingness.FatigueBand));
            var reasons = new[] { ConversationWillingness.Reason(30,60,true,.239),
                ConversationWillingness.Reason(50,41,false,0), ConversationWillingness.Reason(49,40,false,0) };
            var mock = new MockLLMProvider();
            var expected = new[] { "忙", "累", "不想聊天" };
            for (int i = 0; i < 3; i++)
            {
                Assert.That(reasons[i], Does.Contain(expected[i]));
                var request = new LLMProviderRequest(new LLMNpcProfile(Names[0], Jobs[0]), null, "去井边等我",
                    1, null, NpcPublicPlaces.Labels, new DialogueContext("卡", 30, "冷淡", i == 0, "不累", reasons[i]));
                var raw = mock.GenerateAsync(request, CancellationToken.None).Result.RawContent;
                Assert.That(raw, Does.Contain(reasons[i]).And.Contain("leave").And.Contain("\"requestDeclined\":true"));
            }
            var styles = new[] { "地里", "打铁", "集市", "喝口热的", "林子" };
            for (int i = 0; i < 5; i++)
            {
                var request = new LLMProviderRequest(new LLMNpcProfile(Names[i], Jobs[i]), DialogueOption.Farewell,
                    "早", 1, null, null, new DialogueContext("卡", 50, "一般", false, "不累", null));
                Assert.That(mock.GenerateAsync(request, CancellationToken.None).Result.RawContent,
                    Does.Contain(styles[i]).And.Contain("continue"));
            }
        }

        [Test]
        public void CooldownHalfOpenWindowsAndRepeatedEventsDoNotStack()
        {
            var ledger = Ledger();
            var first = ledger.Open(Mira, 0);
            first.Replied(0, false, true, true, true);
            Assert.Throws<InvalidOperationException>(() => ledger.Open(Mira, 14.999));
            var next = ledger.Open(Mira, 15);
            Assert.That(next.Ordinal, Is.EqualTo(2));
            next.Submitted(1, 15, false);
            next.Submitted(1, 15, false);
            Assert.That(next.Net, Is.EqualTo(-2));
            next.Submitted(2, 20, false);
            next.Submitted(3, 25, false);
            next.Submitted(4, 75, false);
            Assert.That(next.Net, Is.EqualTo(-4));
            Assert.That(ledger.Audit.Count, Is.EqualTo(2));

            var overlap = Ledger().Open(Mira, 0);
            overlap.Replied(0, false, true, true, false);
            overlap.Submitted(1, 0, false);
            overlap.Replied(5, false, false, true, false);
            overlap.Submitted(2, 5, false);
            overlap.Submitted(3, 59.999, false);
            Assert.That(overlap.Net, Is.EqualTo(-4));
            overlap.Submitted(4, 60, false);
            Assert.That(overlap.Net, Is.EqualTo(-6));
            var boundary = Ledger().Open(Mira, 0);
            boundary.Replied(0, false, true, true, false);
            boundary.Submitted(1, 60, false);
            Assert.That(boundary.Net, Is.Zero);
        }

        [TestCase(1, 0)]
        [TestCase(2, -1)]
        [TestCase(0, -1)]
        public void SilenceEndsExactlyOnce(int leaveAt, int delta)
        {
            var session = Ledger().Open(Mira, 0);
            session.Submitted(1, 0, false);
            session.Replied(0, false, true, false, false);
            for (int i = 1; i <= 2; i++)
            {
                Assert.That(session.Poll(15 * i - .001), Is.EqualTo(SilenceAction.None));
                Assert.That(session.Poll(15 * i), Is.EqualTo(SilenceAction.FollowUp));
                Assert.That(session.Poll(15 * i), Is.EqualTo(SilenceAction.None));
                session.Submitted(i + 1, 15 * i, true);
                session.Replied(15 * i, true, true, false, leaveAt == i);
                if (leaveAt == i) break;
            }
            if (leaveAt == 0)
            {
                Assert.That(session.Poll(44.999), Is.EqualTo(SilenceAction.None));
                Assert.That(session.Poll(45), Is.EqualTo(SilenceAction.End));
            }
            Assert.That(session.Ended, Is.True);
            Assert.That(session.Poll(60), Is.EqualTo(SilenceAction.None));
            Assert.That(session.Net, Is.EqualTo(delta));
        }

        [Test]
        public void SameTickResponseWinsAndOnlyScoresOnce()
        {
            var session = Ledger().Open(Mira, 0);
            for (int i = 0; i < 2; i++)
            {
                session.Replied(i * 30, false, true, false, false);
                Assert.That(session.Poll(i * 30 + 15), Is.EqualTo(SilenceAction.FollowUp));
                session.Submitted(2 * i + 1, i * 30 + 15, true);
                session.Replied(i * 30 + 15, true, true, false, false);
                session.Submitted(2 * i + 2, i * 30 + 30, false);
                Assert.That(session.Poll(i * 30 + 30), Is.EqualTo(SilenceAction.None));
                Assert.That(session.Net, Is.EqualTo(1));
            }
        }

        [Test]
        public void LateCompletionAndEvaluationRespectActualDaySessionAndValueCaps()
        {
            var ledger = Ledger();
            var old = ledger.Open(Mira, 0);
            old.Close(0, true);
            old.Evaluated(-2, 1);
            old.Evaluated(-2, 2);
            old.CompletedVisit(8, 1440);
            old.CompletedVisit(8, 1441);
            Assert.That(old.Net, Is.Zero);
            Assert.That(ledger.Audit.Count, Is.EqualTo(2));
            Assert.That(ledger.Audit[0].Source, Is.EqualTo("LLM"));
            Assert.That(ledger.Audit[1].Time, Is.EqualTo(1440));
            for (int day = 1; day <= 4; day++)
            {
                for (int i = 0; i < 4; i++)
                {
                    var session = ledger.Open(Mira, 1440 * day + 1);
                    for (int j = 0; j < 5; j++) session.CompletedVisit(j, day * 1440 + 1);
                    if (i == 0 && day < 4) Assert.That(session.Net, Is.EqualTo(6));
                }
                Assert.That(ledger.Get(Mira), Is.EqualTo(Math.Min(100, 48 + 15 * day)));
            }
            for (int day = 5; day < 12; day++)
            {
                for (int i = 0; i < 4; i++)
                {
                    var session = ledger.Open(Mira, day * 1440 + i * 250);
                    for (int j = 0; j < 4; j++)
                    {
                        session.Replied(day * 1440 + i * 250 + j * 61, false, true, true, false);
                        session.Submitted(j + 1, day * 1440 + i * 250 + j * 61, false);
                    }
                    if (i == 0 && day < 11) Assert.That(session.Net, Is.EqualTo(-6));
                }
                Assert.That(ledger.Get(Mira), Is.EqualTo(Math.Max(0, 100 - 15 * (day - 4))));
            }
            Assert.That(ledger.Audit.All(e => e.Delta != 0 && e.To == "player" && e.From == Mira), Is.True);
        }

        [Test]
        public void SentencesRawPayloadRecentThreeAndDeclineCapabilityAreStrict()
        {
            var validator = new DialogueResponseValidator(new LLMDialogueOptions());
            var profile = new LLMNpcProfile("米拉", "农夫");
            bool Check(string raw, bool enabled = false) => validator.TryValidate(raw, profile,
                new[] { "最近", "其次", "第三", "第四" }, out _, out _, out _, enabled ? NpcPublicPlaces.Labels : null);
            const string plain = "{\"text\":\"一。二？三！\",\"intent\":\"continue\"";
            Assert.That(Check((plain + "}").PadRight(4096)), Is.True);
            Assert.That(Check((plain + "}").PadRight(4097)), Is.False);
            foreach (var invalid in new[] { "一。二？三！四", "\\n开头", "结尾\\t", "（挥手）", "*转身*", "第三！" })
                Assert.That(Check(plain.Replace("一。二？三！", invalid) + "}"), Is.False);
            Assert.That(Check(plain.Replace("一。二？三！", "第四！") + "}"), Is.True);
            const string decline = ",\"requestDeclined\":true";
            const string place = ",\"request\":{\"type\":\"go_to\",\"place\":\"market_well\"}";
            Assert.That(Check(plain + decline + "}"), Is.False);
            foreach (var field in new[] { decline + decline, place + decline, decline + place,
                ",\"requestDeclined\":false", ",\"requestDeclined\":\"true\"", ",\"requestDeclined\":null" })
                Assert.That(Check(plain + field + "}", true), Is.False);
            Assert.That(validator.TryValidate(plain + decline + "}", profile, null, out var result,
                out _, out _, NpcPublicPlaces.Labels), Is.True);
            Assert.That(result.RequestDeclined, Is.True);
            Assert.That(result.RequestPlace, Is.Null);
        }

        [Test]
        public void EvaluationRejectsCoercionDuplicatesExtraFieldsAndControlCharacters()
        {
            const string valid = "{\"reason\":\"摘要\",\"delta\":-2}";
            foreach (var value in new[] { "-2", "-1", "0", "1", "2" })
            {
                Assert.That(DialogueResponseValidator.TryEvaluate(valid.Replace("-2", value), out var delta, out _), Is.True);
                Assert.That(delta.ToString(), Is.EqualTo(value));
            }
            foreach (var value in new[] { "2.0", "3", "-3", "false", "\"1\"", "null", "01", "1e0", "2,\"x\":0" })
                Assert.That(DialogueResponseValidator.TryEvaluate(valid.Replace("-2", value), out _, out _), Is.False);
            foreach (var raw in new[] { "{", valid + "!", valid.Replace("reason", "delta"),
                valid.Replace("摘要", " "), valid.Replace("摘要", "x\\n"), "{\"delta\":0,\"delta\":1}",
                "{\"reason\":\"a\",\"reason\":\"b\"}", valid.Replace("摘要", new string('甲', 41)) })
                Assert.That(DialogueResponseValidator.TryEvaluate(raw, out _, out _), Is.False);
            Assert.That(DialogueResponseValidator.TryEvaluate(valid.Replace("摘要", new string('甲', 40)), out _, out _), Is.True);
        }
    }
}
