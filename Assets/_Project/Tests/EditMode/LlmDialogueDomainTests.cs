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
        public void ValidatorEnforcesThreeHundredTextElementsAndPayloadLimit()
        {
            var length200 = new string('好', 200);
            Assert.That(TryValidate("{\"text\":\"" + length200 + "\",\"intent\":\"continue\"}",
                Array.Empty<string>(), out _), Is.True);

            var length201 = new string('好', 201);
            Assert.That(TryValidate("{\"text\":\"" + length201 + "\",\"intent\":\"continue\"}",
                Array.Empty<string>(), out _), Is.True);

            var length300 = new string('好', 299) + "a\u0301";
            Assert.That(TryValidate("{\"text\":\"" + length300 + "\",\"intent\":\"continue\"}",
                Array.Empty<string>(), out _), Is.True);
            Assert.That(TryValidate("{\"text\":\"" + length300 + "好\",\"intent\":\"continue\"}",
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

        [TestCase("再见")]
        [TestCase("那再见了，米拉。")]
        [TestCase("  拜拜  ")]
        [TestCase("告辞")]
        [TestCase("回头见")]
        [TestCase("我先走了")]
        [TestCase("下次见")]
        [TestCase("晚安")]
        [TestCase("晚安！")]
        public void MockIntentIsLeaveWhenTrimmedTextContainsApprovedFarewellWord(string text)
        {
            var provider = new MockLLMProvider();
            var request = new LLMProviderRequest(Mira, null, text, 1, null);
            var raw = provider.GenerateAsync(request, CancellationToken.None).GetAwaiter().GetResult().RawContent;
            Assert.That(raw, Does.Contain("\"intent\":\"leave\""));
        }

        [TestCase("你好")]
        [TestCase("今天天气不错")]
        [TestCase("hello")]
        [TestCase("再")]
        [TestCase("晚")]
        [TestCase("我再说一遍")]
        public void MockIntentIsContinueWhenTextHasNoApprovedFarewellWord(string text)
        {
            Assert.That(MockLLMProvider.ResolveIntent(text), Is.EqualTo(DialogueIntent.Continue));
            var provider = new MockLLMProvider();
            var request = new LLMProviderRequest(Mira, null, text, 1, null);
            var raw = provider.GenerateAsync(request, CancellationToken.None).GetAwaiter().GetResult().RawContent;
            Assert.That(raw, Does.Contain("\"intent\":\"continue\""));
        }

        [Test]
        public void MockIntentUsesSubstringMatchSoTextContainingFarewellWordIsLeave()
        {
            Assert.That(MockLLMProvider.ResolveIntent("明天再见不到你了吗"), Is.EqualTo(DialogueIntent.Leave));
        }

        [Test]
        public void QuickOptionHintNeverForcesIntentAndTemplatesFollowResolvedIntentOnly()
        {
            var provider = new MockLLMProvider();
            // Farewell hint + ordinary text -> continue, and the template must NOT be a farewell-style template.
            var ordinaryWithFarewellHint = new LLMProviderRequest(Mira, DialogueOption.Farewell, "今天过得怎么样？", 1, null);
            var rawContinue = provider.GenerateAsync(ordinaryWithFarewellHint, CancellationToken.None).GetAwaiter().GetResult().RawContent;
            Assert.That(rawContinue, Does.Contain("\"intent\":\"continue\""));
            Assert.That(rawContinue, Does.Not.Contain("再见"));
            Assert.That(rawContinue, Does.Not.Contain("回头见"));
            Assert.That(rawContinue, Does.Not.Contain("路上小心"));

            // Farewell text + greeting hint -> leave, and template must be a farewell-style template.
            var farewellWithGreetingHint = new LLMProviderRequest(Mira, DialogueOption.Greeting, "好的，再见。", 1, null);
            var rawLeave = provider.GenerateAsync(farewellWithGreetingHint, CancellationToken.None).GetAwaiter().GetResult().RawContent;
            Assert.That(rawLeave, Does.Contain("\"intent\":\"leave\""));
            Assert.That(rawLeave.Contains("再见") || rawLeave.Contains("回头见"), Is.True);
            Assert.That(rawLeave, Does.Not.Contain("很高兴见到你"));
        }

        [Test]
        public void MockTemplatesAreDeterministicPerIntentAndCycleThroughFourVariants()
        {
            var first = new MockLLMProvider();
            var second = new MockLLMProvider();
            var continueRequest = new LLMProviderRequest(Mira, DialogueOption.Greeting, "你好呀。", 1, null);
            var leaveRequest = new LLMProviderRequest(Mira, DialogueOption.Farewell, "我先走了。", 1, null);

            var firstContinue = new string[4];
            var secondContinue = new string[4];
            for (var index = 0; index < 4; index++)
            {
                firstContinue[index] = first.GenerateAsync(continueRequest, CancellationToken.None).GetAwaiter().GetResult().RawContent;
                secondContinue[index] = second.GenerateAsync(continueRequest, CancellationToken.None).GetAwaiter().GetResult().RawContent;
                Assert.That(firstContinue[index], Is.EqualTo(secondContinue[index]));
                Assert.That(firstContinue[index], Does.Contain("\"intent\":\"continue\""));
            }

            Assert.That(firstContinue.Distinct().Count(), Is.EqualTo(4));
            Assert.That(firstContinue[0], Does.Contain("米拉"));
            Assert.That(firstContinue[0], Does.Contain("农夫"));

            var firstLeave = new string[4];
            for (var index = 0; index < 4; index++)
            {
                firstLeave[index] = first.GenerateAsync(leaveRequest, CancellationToken.None).GetAwaiter().GetResult().RawContent;
                Assert.That(firstLeave[index], Does.Contain("\"intent\":\"leave\""));
            }

            Assert.That(firstLeave.Distinct().Count(), Is.EqualTo(4));
        }

        [Test]
        public void MockTemplatesNeverPromiseCommissionsOrActions()
        {
            var provider = new MockLLMProvider();
            var requests = new[]
            {
                new LLMProviderRequest(Mira, DialogueOption.Greeting, "你好", 1, null),
                new LLMProviderRequest(Mira, DialogueOption.SmallTalk, "今天怎么样", 1, null),
                new LLMProviderRequest(Mira, DialogueOption.Inquire, "需要我帮忙吗", 1, null),
                new LLMProviderRequest(Mira, DialogueOption.Farewell, "再见", 1, null),
                new LLMProviderRequest(Mira, null, "随便聊聊", 1, null),
                new LLMProviderRequest(Mira, null, "好的，再见", 1, null)
            };
            foreach (var request in requests)
            {
                var raw = provider.GenerateAsync(request, CancellationToken.None).GetAwaiter().GetResult().RawContent;
                Assert.That(raw, Does.Not.Contain("我会去"));
                Assert.That(raw, Does.Not.Contain("我这就去"));
                Assert.That(raw, Does.Not.Contain("已经完成"));
                Assert.That(raw, Does.Not.Contain("接受委托"));
            }
        }

        [Test]
        public void ProviderRequestContainsOnlyMinimalContext()
        {
            var propertyNames = typeof(LLMProviderRequest).GetProperties().Select(property => property.Name).OrderBy(name => name).ToArray();
            Assert.That(propertyNames, Is.EqualTo(new[]
            {
                "Attempt", "Context", "PlayerUtterance", "Profile", "QuickOptionHint", "RequestPlaces", "ValidationFeedbackCode"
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

        [Test]
        public void ValidatorAcceptsTrimmedTextAndReturnsVerbatimNormalizedValue()
        {
            var result = DialoguePlayerInputValidator.Validate("  \t你好，米拉。  ");
            Assert.That(result.IsValid, Is.True);
            Assert.That(result.Error, Is.EqualTo(DialoguePlayerInputError.None));
            Assert.That(result.NormalizedText, Is.EqualTo("你好，米拉。"));
            Assert.That(result.TextElementCount, Is.EqualTo(6));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("   ")]
        [TestCase("\t")]
        [TestCase("\u3000")]
        public void ValidatorRejectsEmptyOrWhitespaceOnlyInput(string raw)
        {
            var result = DialoguePlayerInputValidator.Validate(raw);
            Assert.That(result.IsValid, Is.False);
            Assert.That(result.Error, Is.EqualTo(DialoguePlayerInputError.Empty));
            Assert.That(result.TextElementCount, Is.EqualTo(0));
        }

        [Test]
        public void ValidatorAcceptsExactlyOneHundredTextElementsForCjkSurrogatePairsAndCombiningMarks()
        {
            var cjk = new string('好', 100);
            var cjkResult = DialoguePlayerInputValidator.Validate(cjk);
            Assert.That(cjkResult.IsValid, Is.True);
            Assert.That(cjkResult.TextElementCount, Is.EqualTo(100));
            Assert.That(cjkResult.NormalizedText, Is.EqualTo(cjk));

            const string Emoji = "\U0001F600";
            var surrogate = string.Concat(Enumerable.Repeat(Emoji, 100));
            var surrogateResult = DialoguePlayerInputValidator.Validate(surrogate);
            Assert.That(surrogateResult.IsValid, Is.True);
            Assert.That(surrogateResult.TextElementCount, Is.EqualTo(100));
            Assert.That(surrogateResult.NormalizedText, Is.EqualTo(surrogate));

            var combining = string.Concat(Enumerable.Repeat("e\u0301", 100));
            var combiningResult = DialoguePlayerInputValidator.Validate(combining);
            Assert.That(combiningResult.IsValid, Is.True);
            Assert.That(combiningResult.TextElementCount, Is.EqualTo(100));
            Assert.That(combiningResult.NormalizedText, Is.EqualTo(combining));
        }

        [Test]
        public void ValidatorRejectsOneHundredAndOneTextElementsWithoutTruncating()
        {
            var overCjk = new string('好', 101);
            var cjkResult = DialoguePlayerInputValidator.Validate(overCjk);
            Assert.That(cjkResult.IsValid, Is.False);
            Assert.That(cjkResult.Error, Is.EqualTo(DialoguePlayerInputError.TooLong));
            Assert.That(cjkResult.NormalizedText, Is.Empty);
            Assert.That(cjkResult.TextElementCount, Is.EqualTo(101));

            var overSurrogate = string.Concat(Enumerable.Repeat("\U0001F600", 101));
            var surrogateResult = DialoguePlayerInputValidator.Validate(overSurrogate);
            Assert.That(surrogateResult.IsValid, Is.False);
            Assert.That(surrogateResult.Error, Is.EqualTo(DialoguePlayerInputError.TooLong));

            var overCombining = string.Concat(Enumerable.Repeat("e\u0301", 101));
            var combiningResult = DialoguePlayerInputValidator.Validate(overCombining);
            Assert.That(combiningResult.IsValid, Is.False);
            Assert.That(combiningResult.Error, Is.EqualTo(DialoguePlayerInputError.TooLong));
        }

        [TestCase("你好\n世界")]
        [TestCase("你好\r世界")]
        [TestCase("你好\t世界")]
        [TestCase("你好\u0000世界")]
        [TestCase("你好\u0007世界")]
        [TestCase("你好\u001F世界")]
        [TestCase("你好\u007F世界")]
        [TestCase("你好\u0080世界")]
        [TestCase("你好\u009F世界")]
        public void ValidatorRejectsControlCharacters(string raw)
        {
            var result = DialoguePlayerInputValidator.Validate(raw);
            Assert.That(result.IsValid, Is.False);
            Assert.That(result.Error, Is.EqualTo(DialoguePlayerInputError.ControlCharacter));
        }

        [Test]
        public void ValidatorAcceptsAllFourQuickOptionUtterances()
        {
            for (var option = 0; option < 4; option++)
            {
                var utterance = DialogueOptionPrompts.GetPlayerUtterance((DialogueOption)option, "米拉");
                var result = DialoguePlayerInputValidator.Validate(utterance);
                Assert.That(result.IsValid, Is.True, utterance);
                Assert.That(result.NormalizedText, Is.EqualTo(utterance));
            }
        }

        [Test]
        public void ValidatorProvidesChineseReasonsForEveryError()
        {
            Assert.That(DialoguePlayerInputValidator.GetChineseReason(DialoguePlayerInputError.None), Is.Empty);
            foreach (var error in new[]
                     {
                         DialoguePlayerInputError.Empty,
                         DialoguePlayerInputError.TooLong,
                         DialoguePlayerInputError.ControlCharacter
                     })
            {
                var reason = DialoguePlayerInputValidator.GetChineseReason(error);
                Assert.That(reason, Is.Not.Empty);
                Assert.That(reason.Any(ch => ch >= 0x4E00 && ch <= 0x9FFF), Is.True, reason);
            }
        }
    }
}
