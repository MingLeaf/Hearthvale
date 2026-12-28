using System;
using System.IO;
using System.Linq;
using System.Threading;
using Hearthvale.LLM;
using NUnit.Framework;

namespace Hearthvale.Tests.EditMode
{
    public sealed class LlmDialogueDomainTests
    {
        private static readonly LLMNpcProfile Mira = new LLMNpcProfile("米拉", "农夫");
        private static readonly DialogueResponseValidator Validator = new DialogueResponseValidator(new LLMDialogueOptions());

        [Test]
        public void LlmAssemblyIsNoEngineReferencesAndDependsOnlyOnCore()
        {
            var json = File.ReadAllText("Assets/_Project/Scripts/LLM/Hearthvale.LLM.asmdef");
            Assert.That(json, Does.Contain("\"noEngineReferences\": true"));
            Assert.That(json, Does.Contain("\"Hearthvale.Core\""));
            Assert.That(json, Does.Not.Contain("UnityEngine"));
            Assert.That(json, Does.Not.Contain("Hearthvale.Agents"));
            Assert.That(json, Does.Not.Contain("Hearthvale.Presentation"));
            Assert.That(json, Does.Not.Contain("Newtonsoft"));
        }

        [Test]
        public void ValidatorAcceptsAndCleansStructuredResponse()
        {
            var ok = Validator.TryValidate(
                "{\"text\":\"米拉：你好，旅行者。\",\"intent\":\"continue\"}",
                Mira,
                Array.Empty<string>(),
                out var response,
                out var error,
                out var reason);

            Assert.That(ok, Is.True, reason);
            Assert.That(error, Is.EqualTo(DialogueValidationError.None));
            Assert.That(response.Text, Is.EqualTo("你好，旅行者。"));
            Assert.That(response.Intent, Is.EqualTo(DialogueIntent.Continue));
        }

        [Test]
        public void ValidatorAcceptsBothIntentsAndFullwidthPrefix()
        {
            Assert.That(TryValidate("{\"text\":\"米拉：回头见。\",\"intent\":\"leave\"}", Array.Empty<string>(), out var leave), Is.True);
            Assert.That(leave.Intent, Is.EqualTo(DialogueIntent.Leave));
            Assert.That(leave.Text, Is.EqualTo("回头见。"));
        }

        [TestCase("not json", DialogueValidationError.MalformedJson)]
        [TestCase("{\"text\":\"你好\"}", DialogueValidationError.MissingField)]
        [TestCase("{\"text\":\"你好\",\"intent\":\"continue\",\"extra\":\"x\"}", DialogueValidationError.ExtraField)]
        [TestCase("{\"text\":\"你好\",\"text\":\"再见\",\"intent\":\"continue\"}", DialogueValidationError.DuplicateField)]
        [TestCase("{\"text\":1,\"intent\":\"continue\"}", DialogueValidationError.WrongFieldType)]
        [TestCase("{\"text\":\"你好\",\"intent\":\"maybe\"}", DialogueValidationError.InvalidIntent)]
        [TestCase("{\"text\":\"   \",\"intent\":\"continue\"}", DialogueValidationError.EmptyText)]
        [TestCase("{\"text\":\"你好\\n世界\",\"intent\":\"continue\"}", DialogueValidationError.ControlCharacter)]
        [TestCase("{\"text\":\"(挥手)你好\",\"intent\":\"continue\"}", DialogueValidationError.BracketedAction)]
        [TestCase("{\"text\":\"（挥手）你好\",\"intent\":\"continue\"}", DialogueValidationError.BracketedAction)]
        [TestCase("{\"text\":\"*微笑*你好\",\"intent\":\"continue\"}", DialogueValidationError.BracketedAction)]
        public void ValidatorRejectsInvalidResponses(string raw, DialogueValidationError expected)
        {
            var ok = Validator.TryValidate(raw, Mira, Array.Empty<string>(), out var response, out var error, out _);
            Assert.That(ok, Is.False);
            Assert.That(response, Is.Null);
            Assert.That(error, Is.EqualTo(expected));
        }

        [Test]
        public void ValidatorEnforcesTwoHundredTextElementsAndPayloadLimit()
        {
            var length200 = new string('好', 200);
            Assert.That(TryValidate("{\"text\":\"" + length200 + "\",\"intent\":\"continue\"}",
                Array.Empty<string>(), out _), Is.True);

            var length201 = new string('好', 201);
            Assert.That(TryValidate("{\"text\":\"" + length201 + "\",\"intent\":\"continue\"}",
                Array.Empty<string>(), out _, out var error), Is.False);
            Assert.That(error, Is.EqualTo(DialogueValidationError.TooLong));

            var tooLarge = new string('a', 4097);
            Assert.That(TryValidate(tooLarge, Array.Empty<string>(), out _, out var largeError), Is.False);
            Assert.That(largeError, Is.EqualTo(DialogueValidationError.PayloadTooLarge));
        }

        [Test]
        public void ValidatorRejectsRecentNormalizedDuplicateButNotSemanticSimilarityOrOldHistory()
        {
            var duplicate = Validator.TryValidate(
                "{\"text\":\"你好！\",\"intent\":\"continue\"}",
                Mira,
                new[] { "别的话", "你好", "还有一句" },
                out _,
                out var duplicateError,
                out _);
            Assert.That(duplicate, Is.False);
            Assert.That(duplicateError, Is.EqualTo(DialogueValidationError.DuplicateOwnReply));

            var different = Validator.TryValidate(
                "{\"text\":\"您好，最近如何？\",\"intent\":\"continue\"}",
                Mira,
                new[] { "你好！" },
                out _,
                out _,
                out _);
            Assert.That(different, Is.True);

            var oldOnly = Validator.TryValidate(
                "{\"text\":\"你好！\",\"intent\":\"continue\"}",
                Mira,
                new[] { "a", "b", "c", "你好" },
                out _,
                out _,
                out _);
            Assert.That(oldOnly, Is.True);
        }

        [Test]
        public void MockProviderIsDeterministicOfflineAndTruthfullyIdentified()
        {
            var first = new MockLLMProvider();
            var second = new MockLLMProvider();
            var request = new LLMProviderRequest(Mira, DialogueOption.Inquire, "最近有什么需要帮忙的吗？", 1, null);

            var firstRaw = first.GenerateAsync(request, CancellationToken.None).GetAwaiter().GetResult().RawContent;
            var secondRaw = second.GenerateAsync(request, CancellationToken.None).GetAwaiter().GetResult().RawContent;

            Assert.That(first.ProviderId, Is.EqualTo("MockLLMProvider"));
            Assert.That(first.ProviderKind, Is.EqualTo(LLMProviderKind.Mock));
            Assert.That(firstRaw, Is.EqualTo(secondRaw));
            Assert.That(firstRaw, Does.Contain("\"intent\":\"continue\""));
            Assert.That(firstRaw, Does.Contain("Mock"));
        }

        [Test]
        public void ProviderRequestContainsOnlyMinimalContext()
        {
            var propertyNames = typeof(LLMProviderRequest).GetProperties().Select(property => property.Name).OrderBy(name => name).ToArray();
            Assert.That(propertyNames, Is.EqualTo(new[]
            {
                "Attempt", "Option", "PlayerUtterance", "Profile", "ValidationFeedbackCode"
            }));
            var profileProperties = typeof(LLMNpcProfile).GetProperties().Select(property => property.Name).OrderBy(name => name).ToArray();
            Assert.That(profileProperties, Is.EqualTo(new[] { "DisplayName", "IsValid", "Occupation" }));
        }

        [Test]
        public void ScriptedMockConsumesOrderedStepsAndExhaustionIsVisible()
        {
            var valid = "{\"text\":\"脚本回复\",\"intent\":\"continue\"}";
            var provider = new MockLLMProvider(new[]
            {
                MockLLMProviderStep.Raw(valid),
                MockLLMProviderStep.Throw(new LLMProviderUnavailableException("scripted unavailable"))
            });
            var request = new LLMProviderRequest(Mira, DialogueOption.Greeting, "你好，米拉。", 1, null);

            Assert.That(provider.GenerateAsync(request, CancellationToken.None).GetAwaiter().GetResult().RawContent,
                Is.EqualTo(valid));
            Assert.That(ThrowsUnavailable(provider, request), Is.True);
            Assert.That(ThrowsUnavailable(provider, request), Is.True);
        }

        private static bool ThrowsUnavailable(ILLMProvider provider, LLMProviderRequest request)
        {
            try
            {
                provider.GenerateAsync(request, CancellationToken.None).GetAwaiter().GetResult();
                return false;
            }
            catch (LLMProviderUnavailableException)
            {
                return true;
            }
        }

        private static bool TryValidate(string raw, string[] recent, out DialogueResponse response)
        {
            return TryValidate(raw, recent, out response, out _);
        }

        private static bool TryValidate(
            string raw,
            string[] recent,
            out DialogueResponse response,
            out DialogueValidationError error)
        {
            return Validator.TryValidate(raw, Mira, recent, out response, out error, out _);
        }
    }
}