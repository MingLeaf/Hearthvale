using Hearthvale.Core.WorldTime;
using Hearthvale.LLM;
using NUnit.Framework;

namespace Hearthvale.Tests.EditMode
{
    public sealed class DialogueRuntimeNpcConversationTests
    {
        private static readonly WorldTimeSnapshot Morning = WorldTimeSnapshot.FromTotalGameSeconds(
            8d * WorldTimeConstants.SecondsPerHour, false, WorldTimeScale.One);

        private static DialogueRuntime NewRuntime()
        {
            return new DialogueRuntime(new MockLLMProvider(), new LLMDialogueOptions());
        }

        [Test]
        public void AppendLineMirrorsToBothHistoriesWithProvenance()
        {
            var runtime = NewRuntime();
            try
            {
                var response = new DialogueResponse("你好呀，布兰。", DialogueIntent.Continue);
                var ok = runtime.AppendNpcConversationLine(
                    "npc.farmer.mira", "米拉", "npc.blacksmith.bran", "布兰",
                    response, "MockNpcConversationLineSource", LLMProviderKind.Mock, Morning);
                Assert.That(ok, Is.True);

                var mira = runtime.GetConversation("npc.farmer.mira").Messages;
                Assert.That(mira.Count, Is.EqualTo(1));
                Assert.That(mira[0].Speaker, Is.EqualTo(DialogueSpeaker.Npc));
                Assert.That(mira[0].SourceKind, Is.EqualTo(DialogueSourceKind.NpcConversation));
                Assert.That(mira[0].CounterpartNpcId, Is.EqualTo("npc.blacksmith.bran"));
                Assert.That(mira[0].CounterpartDisplayName, Is.EqualTo("布兰"));

                var bran = runtime.GetConversation("npc.blacksmith.bran").Messages;
                Assert.That(bran.Count, Is.EqualTo(1));
                Assert.That(bran[0].Speaker, Is.EqualTo(DialogueSpeaker.OtherNpc));
                Assert.That(bran[0].CounterpartNpcId, Is.EqualTo("npc.farmer.mira"));
                Assert.That(bran[0].CounterpartDisplayName, Is.EqualTo("米拉"));
            }
            finally
            {
                runtime.Dispose();
            }
        }

        [Test]
        public void AppendFailureIsVisibleOnBothHistories()
        {
            var runtime = NewRuntime();
            try
            {
                runtime.AppendNpcConversationFailure(
                    "npc.farmer.mira", "米拉", "npc.blacksmith.bran", "布兰",
                    DialogueFailureKind.InvalidOutput, "BracketedAction", "MockNpcConversationLineSource",
                    LLMProviderKind.Mock, Morning);

                var mira = runtime.GetConversation("npc.farmer.mira").Messages;
                Assert.That(mira[mira.Count - 1].Speaker, Is.EqualTo(DialogueSpeaker.System));
                Assert.That(mira[mira.Count - 1].SourceKind, Is.EqualTo(DialogueSourceKind.NpcConversation));
                Assert.That(mira[mira.Count - 1].FailureKind, Is.EqualTo(DialogueFailureKind.InvalidOutput));
                Assert.That(mira[mira.Count - 1].Text, Does.Contain("NPC 对话中断：台词校验失败（BracketedAction）"));
                Assert.That(mira[mira.Count - 1].Text, Does.Not.Contain("可再次点击快捷短语或发送消息重试"),
                    "NPC-to-NPC failure text must not reuse the player retry hint");

                var bran = runtime.GetConversation("npc.blacksmith.bran").Messages;
                Assert.That(bran[bran.Count - 1].Speaker, Is.EqualTo(DialogueSpeaker.System));
                Assert.That(bran[bran.Count - 1].Text, Does.Not.Contain("可再次点击快捷短语或发送消息重试"));
            }
            finally
            {
                runtime.Dispose();
            }
        }

        [Test]
        public void NpcConversationFailureTextIsNeutralAndKeepsStructuredFields()
        {
            var runtime = NewRuntime();
            try
            {
                var ok = runtime.AppendNpcConversationFailure(
                    "npc.farmer.mira", "米拉", "npc.blacksmith.bran", "布兰",
                    DialogueFailureKind.InvalidOutput, "Dialogue repeats a recent reply.",
                    "MockNpcConversationLineSource", LLMProviderKind.Mock, Morning);
                Assert.That(ok, Is.True);

                var message = runtime.GetConversation("npc.farmer.mira").Messages[0];
                Assert.That(message.Speaker, Is.EqualTo(DialogueSpeaker.System));
                Assert.That(message.SourceKind, Is.EqualTo(DialogueSourceKind.NpcConversation));
                Assert.That(message.Intent, Is.Null);
                Assert.That(message.Text, Is.EqualTo("NPC 对话中断：台词校验失败（Dialogue repeats a recent reply.）"));
                Assert.That(message.Text, Does.Not.Contain("快捷短语"));
                Assert.That(message.Text, Does.Not.Contain("重试"));
                Assert.That(message.FailureKind, Is.EqualTo(DialogueFailureKind.InvalidOutput));
                Assert.That(message.FailureReason, Is.EqualTo("Dialogue repeats a recent reply."));
                Assert.That(message.ProviderId, Is.EqualTo("MockNpcConversationLineSource"));
                Assert.That(message.ProviderKind, Is.EqualTo(LLMProviderKind.Mock));
                Assert.That(message.CounterpartNpcId, Is.EqualTo("npc.blacksmith.bran"));
                Assert.That(message.CounterpartDisplayName, Is.EqualTo("布兰"));
                Assert.That(message.Timestamp, Is.EqualTo(Morning));
            }
            finally
            {
                runtime.Dispose();
            }
        }

        [Test]
        public void HistoriesStayIsolatedAndBoundedAt128()
        {
            var runtime = NewRuntime();
            try
            {
                var response = new DialogueResponse("重复台词。", DialogueIntent.Continue);
                for (var index = 0; index < 200; index++)
                {
                    runtime.AppendNpcConversationLine(
                        "npc.farmer.mira", "米拉", "npc.blacksmith.bran", "布兰",
                        response, "MockNpcConversationLineSource", LLMProviderKind.Mock, Morning);
                }

                Assert.That(runtime.GetConversation("npc.farmer.mira").Messages.Count, Is.EqualTo(128));
                Assert.That(runtime.GetConversation("npc.blacksmith.bran").Messages.Count, Is.EqualTo(128));
                Assert.That(runtime.GetConversation("npc.merchant.sela").Messages.Count, Is.EqualTo(0),
                    "unrelated NPC history stays empty");
            }
            finally
            {
                runtime.Dispose();
            }
        }
    }
}