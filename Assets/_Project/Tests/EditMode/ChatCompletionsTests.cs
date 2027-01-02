using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Hearthvale.LLM;
using NUnit.Framework;

namespace Hearthvale.Tests.EditMode
{
    public class ChatCompletionsTests
    {
        private const string Marker = "synthetic-private-test-marker";
        private const string PlayerText = "你好\"村民\\今天";
        private static readonly LLMNpcProfile Mira = new LLMNpcProfile("米拉", "农夫");

        private sealed class FakeHttp : HttpMessageHandler
        {
            internal readonly List<string> Bodies = new List<string>();
            internal readonly List<string> Urls = new List<string>();
            internal readonly List<bool> Auth = new List<bool>();
            internal readonly Queue<object> Steps;
            internal int Disposals;
            internal bool CorrectHeaders = true;

            internal FakeHttp(params object[] steps) { Steps = new Queue<object>(steps); }

            protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
            {
                Urls.Add(request.RequestUri.AbsoluteUri);
                Auth.Add(request.Headers.Authorization != null);
                CorrectHeaders &= request.Method == HttpMethod.Post &&
                    request.Content.Headers.ContentType.MediaType == "application/json" &&
                    request.Content.Headers.ContentType.CharSet == "utf-8" &&
                    (request.Headers.Authorization == null ||
                     (request.Headers.Authorization.Scheme == "Bearer" && request.Headers.Authorization.Parameter == Marker));
                Bodies.Add(await request.Content.ReadAsStringAsync().ConfigureAwait(false));
                var step = Steps.Dequeue();
                if (step is Exception error) throw error;
                return new HttpResponseMessage(step is int status ? (HttpStatusCode)status : HttpStatusCode.OK)
                {
                    Content = step as HttpContent ?? new StringContent(step as string ?? "Authorization: Bearer " + Marker)
                };
            }

            protected override void Dispose(bool disposing)
            {
                Interlocked.Increment(ref Disposals);
                base.Dispose(disposing);
            }
        }

        private static string Envelope(string raw) =>
            "{\"choices\":[{\"message\":{\"content\":\"" + DialogueJsonText.Escape(raw) + "\"}}]}";

        private static string Valid(string text = "你好呀") =>
            Envelope("{\"text\":\"" + text + "\",\"intent\":\"continue\"}");

        private static DialogueRuntime Create(FakeHttp http, string mode = "auto", string key = Marker,
            Dictionary<string, string> overrides = null)
        {
            return new DialogueProviderSettings(k =>
            {
                if (k == "HEARTHVALE_LLM_PROVIDER") return mode;
                if (k == "DEEPSEEK_API_KEY") return key;
                return overrides != null && overrides.TryGetValue(k, out var value) ? value : null;
            }, () => http).CreateRuntime();
        }

        private static DialogueMessage Submit(DialogueRuntime runtime)
        {
            Assert.That(runtime.SubmitUtterance("npc.test", Mira, PlayerText, DialogueOption.Greeting,
                DialogueSourceKind.FreeText, default), Is.EqualTo(DialogueSubmitStatus.Accepted));
            Assert.That(SpinWait.SpinUntil(() =>
            {
                runtime.DrainCompleted(4, default);
                return runtime.GetPendingRequestId("npc.test") == 0;
            }, 4000), Is.True);
            return runtime.GetConversation("npc.test").Messages.Last();
        }

        [TestCase("deepseek", "https://api.deepseek.com/chat/completions", "deepseek-flash", true)]
        [TestCase("ollama", "http://127.0.0.1:11434/v1/chat/completions", "qwen2.5:3b", false)]
        [TestCase("auto", "https://api.deepseek.com/chat/completions", "deepseek-flash", true)]
        public void ExactMinimalWireContractAndValidResponse(string mode, string uri, string model, bool auth)
        {
            var http = new FakeHttp(Valid("米拉：早安"));
            using (var runtime = Create(http, mode))
            {
                var result = Submit(runtime);
                Assert.That(result.Text, Is.EqualTo("早安"));
                Assert.That(result.ProviderId, Is.EqualTo(auth ? "DeepSeek" : "Ollama"));
                Assert.That(result.ProviderKind, Is.EqualTo(LLMProviderKind.External));
                Assert.That(result.SourceKind, Is.EqualTo(DialogueSourceKind.ExternalProvider));
                Assert.That(http.Urls.Single(), Is.EqualTo(uri));
                Assert.That(http.Auth.Single(), Is.EqualTo(auth));
                Assert.That(http.CorrectHeaders, Is.True);
                var body = http.Bodies.Single();
                Assert.That(body, Does.Contain("\"model\":\"" + model + "\""));
                Assert.That(body, Does.Contain("\"stream\":false").And.Contain("\"temperature\":0.3"));
                Assert.That(body, Does.Not.Contain("\"stop\"").And.Not.Contain("tools").And.Not.Contain("npc.test"));
                Assert.That(body, Does.Contain("米拉").And.Contain("农夫").And.Contain("Greeting"));
                Assert.That(body, Does.Contain(DialogueJsonText.Escape(PlayerText)).And.Contain("尝试序号：1"));
                Assert.That(body.IndexOf("\"role\":\"system\"", StringComparison.Ordinal), Is.GreaterThan(0));
                Assert.That(body.IndexOf("\"role\":\"user\"", StringComparison.Ordinal),
                    Is.GreaterThan(body.IndexOf("\"role\":\"system\"", StringComparison.Ordinal)));
                Assert.That(body, Does.Contain("intent 必须为 leave，否则 continue"));
                Assert.That(body, Does.Contain(DialogueJsonText.Escape("{\"text\":\"再见。\",\"intent\":\"leave\"}")));
                Assert.That(body, Does.Contain(DialogueJsonText.Escape("{\"text\":\"你好。\",\"intent\":\"continue\"}")));
                Assert.That(body.Contains(Marker), Is.False);
            }
            Assert.That(http.Disposals, Is.EqualTo(1));
        }

        [TestCase("deepseek")]
        [TestCase("ollama")]
        public void FreeTextRequestAddsOnlyPublicPlaceKeysAndUsesGameAdmission(string mode)
        {
            const string npc = "npc.test";
            const string oldLine = "不发送到模型的旧台词";
            var http = new FakeHttp(Valid(oldLine),
                Envelope("{\"text\":\"好，我这就去\",\"intent\":\"continue\",\"request\":{\"type\":\"go_to\",\"place\":\"market_well\"}}"));
            using var runtime = Create(http, mode);
            Assert.That(Submit(runtime).Text, Is.EqualTo(oldLine));
            Assert.That(runtime.SubmitUtterance(npc, Mira, "去井边等我", null,
                DialogueSourceKind.FreeText, default, Hearthvale.Agents.NpcPublicPlaces.Labels),
                Is.EqualTo(DialogueSubmitStatus.Accepted));
            Assert.That(SpinWait.SpinUntil(() =>
            {
                runtime.DrainCompleted(4, default, (id, turn, place) =>
                {
                    Assert.That(id, Is.EqualTo(npc));
                    Assert.That(place, Is.EqualTo("market_well"));
                    return (false, "请求已拒绝");
                });
                return runtime.GetPendingRequestId(npc) == 0;
            }, 4000), Is.True);

            Assert.That(http.Bodies[0], Does.Not.Contain("market_well"));
            Assert.That(http.Bodies[1], Does.Contain("去井边等我").And.Contain("go_to").And.Contain("market_well")
                .And.Contain("farm_stable").And.Not.Contain(oldLine).And.Not.Contain("anchor.").And.Not.Contain(Marker));
            var result = runtime.GetConversation(npc).Messages.Last();
            Assert.That(result.Speaker, Is.EqualTo(DialogueSpeaker.System));
            Assert.That(result.Text, Is.EqualTo("请求已拒绝"));
        }

        [TestCase("", "llm.local.json")]
        [TestCase("not json", "llm.local.json")]
        [TestCase("[]", "llm.local.json")]
        [TestCase("{\"provider\":\"ollama\",}", "llm.local.json")]
        [TestCase("{\"provider\":\"ollama\"} extra", "llm.local.json")]
        [TestCase("{\"provider\":\"auto\",\"provider\":\"deepseek\"}", "llm.local.json")]
        [TestCase("{\"provider\":true}", "provider")]
        [TestCase("{\"provider\":\"deepseek\",\"deepseekApiKey\":\"synthetic-private-test-marker\"", "llm.local.json")]
        [TestCase(null, "llm.local.json")]
        public void InvalidFileReturnsOnlySafeNameAndNeverSends(string json, string expected)
        {
            var http = new FakeHttp();
            var settings = DialogueProviderSettings.Load(_ => null, () => json ?? throw new IOException(Marker), () => http);
            Assert.That(settings.Error, Is.EqualTo(expected));
            using var runtime = settings.CreateRuntime();
            var result = Submit(runtime);
            Assert.That(result.Text, Does.Contain(expected).And.Not.Contain(Marker));
            Assert.That(http.Urls, Is.Empty);
        }

        [Test]
        public void LocalKeyIsUsedOnlyForCloudAndNeverEchoed()
        {
            var http = new FakeHttp(Valid(Marker), 401, Valid());
            var settings = DialogueProviderSettings.Load(_ => null,
                () => "{\"provider\":\"auto\",\"deepseekApiKey\":\"" + Marker + "\"}", () => http);
            using var runtime = settings.CreateRuntime();
            var rejected = Submit(runtime);
            Assert.That(rejected.FailureKind, Is.EqualTo(DialogueFailureKind.InvalidOutput));
            Assert.That(rejected.Text + rejected.FailureReason, Does.Not.Contain(Marker));
            Assert.That(http.Auth, Is.EqualTo(new[] { true }));
            var result = Submit(runtime);
            Assert.That(http.CorrectHeaders, Is.True);
            Assert.That(http.Auth, Is.EqualTo(new[] { true, true, false }));
            Assert.That(result.Text, Does.Not.Contain(Marker));
            Assert.That(http.Bodies.All(body => !body.Contains(Marker)), Is.True);
        }

        [Test]
        public void OverridesAreFixedAndCloudAuthenticationNeverTravelsToOllama()
        {
            var http = new FakeHttp(302, Valid());
            var values = new Dictionary<string, string>
            {
                ["DEEPSEEK_BASE_URL"] = "https://cloud.invalid/v1/",
                ["DEEPSEEK_MODEL"] = "test-cloud",
                ["OLLAMA_HOST"] = "http://local.invalid:11434/",
                ["OLLAMA_MODEL"] = "local:tag"
            };
            using var runtime = Create(http, overrides: values);
            values.Clear();
            Assert.That(Submit(runtime).ProviderId, Is.EqualTo("Ollama"));
            Assert.That(http.Urls, Is.EqualTo(new[] { "https://cloud.invalid/v1/chat/completions",
                "http://local.invalid:11434/v1/chat/completions" }));
            Assert.That(http.Bodies[0], Does.Contain("test-cloud"));
            Assert.That(http.Bodies[1], Does.Contain("local:tag"));
            Assert.That(http.Auth, Is.EqualTo(new[] { true, false }));
        }

        [TestCase("")]
        [TestCase("not json")]
        [TestCase("{}")]
        [TestCase("{\"choices\":[]}")]
        [TestCase("{\"choices\":[{}]}")]
        [TestCase("{\"choices\":[{\"message\":{}}]}")]
        [TestCase("{\"choices\":[{\"message\":{\"content\":42}}]}")]
        [TestCase("{\"choices\":[{\"message\":{\"content\":null}}]}")]
        [TestCase("{\"choices\":[{\"message\":{\"content\":\" \"}}]}")]
        [TestCase("{\"choices\":[{\"message\":{\"content\":\"a\"}}")]
        public void DamagedEnvelopeDoesNotTriggerSameServiceRepair(string body)
        {
            var http = new FakeHttp(body);
            using var runtime = Create(http, "deepseek");
            Assert.That(Submit(runtime).FailureKind, Is.EqualTo(DialogueFailureKind.InvalidOutput));
            Assert.That(http.Urls.Count, Is.EqualTo(1));
        }

        [Test]
        public void OnlyFirstChoiceAndBoundedOuterPayload()
        {
            var body = Envelope("first").Replace("]}", ",{\"message\":{\"content\":\"second\"}}]}");
            Assert.That(ChatCompletionsClient.ExtractContent(Encoding.UTF8.GetBytes(body)), Is.EqualTo("first"));
            var http = new FakeHttp(new string('a', 65537));
            using var runtime = Create(http, "ollama");
            Assert.That(Submit(runtime).FailureKind, Is.EqualTo(DialogueFailureKind.InvalidOutput));
        }

        [TestCase(401)]
        [TestCase(402)]
        [TestCase(429)]
        [TestCase(500)]
        [TestCase(503)]
        [TestCase(0)]
        [TestCase(-1)]
        public void UnavailableOrBrokenCloudLeavesOneRepairForLocal(int status)
        {
            object failure = status == 0 ? (object)new HttpRequestException(Marker) : status < 0 ? (object)"{}" : status;
            var http = new FakeHttp(failure, Envelope("malformed"), Valid());
            using var runtime = Create(http);
            var result = Submit(runtime);
            Assert.That(result.ProviderId, Is.EqualTo("Ollama"));
            Assert.That(result.FailureKind, Is.EqualTo(DialogueFailureKind.None));
            Assert.That(result.Fallback, Does.Contain("DeepSeek"));
            if (status > 0) Assert.That(result.Fallback, Does.Contain(status.ToString()));
            Assert.That(result.Fallback.Contains(Marker), Is.False);
            Assert.That(result.Attempts, Is.EqualTo(2));
            Assert.That(http.Auth, Is.EqualTo(new[] { true, false, false }));
            Assert.That(http.Bodies[1], Does.Contain("尝试序号：1"));
            Assert.That(http.Bodies[2], Does.Contain("尝试序号：2").And.Contain("MalformedJson").And.Not.Contain("malformed"));
            Assert.That(runtime.GetMessageCount("npc.test"), Is.EqualTo(2));
        }

        [Test]
        public void BadInnerOutputSwitchesForRepairOnlyAndNeverTransmitsHistory()
        {
            var http = new FakeHttp(Valid("前一句"), Valid("前一句"), Envelope("invalid"), Valid("新的对话"));
            using var runtime = Create(http);
            Assert.That(Submit(runtime).Text, Is.EqualTo("前一句"));
            var second = Submit(runtime);
            Assert.That(second.FailureKind, Is.EqualTo(DialogueFailureKind.InvalidOutput));
            Assert.That(second.ProviderId, Is.EqualTo("Ollama"));
            Assert.That(http.Bodies[2], Does.Contain("DuplicateOwnReply").And.Not.Contain("前一句"));
            Assert.That(http.Urls.Count, Is.EqualTo(3));
            Assert.That(Submit(runtime).ProviderId, Is.EqualTo("DeepSeek"));
        }

        [Test]
        public void BothFailOnceAndShowOnlySafeDiagnostics()
        {
            var http = new FakeHttp(401, 404);
            using var runtime = Create(http);
            var result = Submit(runtime);
            Assert.That(result.Speaker, Is.EqualTo(DialogueSpeaker.System));
            Assert.That(result.ProviderId, Is.EqualTo("Ollama"));
            Assert.That(result.Fallback, Does.Contain("401"));
            Assert.That(result.Text, Does.Contain("404").And.Contain("ollama pull qwen2.5:3b").And.Not.Contain("Mock"));
            Assert.That(result.FailureKind, Is.EqualTo(DialogueFailureKind.ProviderUnavailable));
            Assert.That(http.Urls.Count, Is.EqualTo(2));
            Assert.That(runtime.GetMessageCount("npc.test"), Is.EqualTo(2));
            Assert.That((result.Fallback + result.FailureReason + result.Text).Contains(Marker), Is.False);
        }

        [Test]
        public void MissingKeyFailsClosedOrGoesDirectlyToLocal()
        {
            var http = new FakeHttp(Valid());
            using (var runtime = Create(http, "deepseek", null))
            {
                Assert.That(Submit(runtime).Text, Does.Contain("DEEPSEEK_API_KEY"));
                Assert.That(http.Urls, Is.Empty);
            }
            using (var runtime = Create(http, "auto", null))
            {
                Assert.That(Submit(runtime).ProviderId, Is.EqualTo("Ollama"));
                Assert.That(http.Auth, Is.EqualTo(new[] { false }));
            }
        }

        [Test]
        public void CredentialsMisplacedInLocalModelAreNotSentOrShown()
        {
            var http = new FakeHttp(401, 404);
            using var runtime = Create(http, overrides: new Dictionary<string, string> { ["OLLAMA_MODEL"] = Marker });
            var result = Submit(runtime);
            Assert.That(result.Text, Does.Contain("OLLAMA_MODEL"));
            Assert.That(result.Text.Contains(Marker), Is.False);
            Assert.That(http.Urls.Count, Is.EqualTo(1));
        }

        private sealed class WaitingStream : MemoryStream
        {
            internal readonly TaskCompletionSource<int> ReadGate =
                new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
            internal volatile bool Reading;
            internal volatile bool Closed;

            public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken token)
            {
                token.Register(() => ReadGate.TrySetCanceled());
                Reading = true;
                return ReadGate.Task;
            }

            protected override void Dispose(bool disposing)
            {
                Closed = true;
                base.Dispose(disposing);
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void CancelOrDisposeDuringBodyReadClosesStreamAndPreventsFallback(bool dispose)
        {
            var body = new WaitingStream();
            var http = new FakeHttp(new StreamContent(body));
            using var runtime = Create(http);
            runtime.SubmitOption("npc", Mira, DialogueOption.Greeting, default);
            Assert.That(SpinWait.SpinUntil(() => body.Reading, 3000), Is.True);
            if (dispose) runtime.Dispose();
            else
            {
                Assert.That(runtime.SchedulerForTests.Cancel(runtime.GetPendingRequestId("npc")), Is.True);
                runtime.DrainCompleted(4, default);
                Assert.That(runtime.GetConversation("npc").Messages[1].FailureKind, Is.EqualTo(DialogueFailureKind.Cancelled));
            }
            Assert.That(SpinWait.SpinUntil(() => runtime.SchedulerForTests.RunningCount == 0, 3000), Is.True);
            Assert.That(body.ReadGate.Task.IsCanceled && body.Closed, Is.True);
            Assert.That(http.Urls.Count, Is.EqualTo(1));
        }

        [Test]
        public void SensitiveInputAndDecodedEchoStayOutOfHistoryAndDiagnostics()
        {
            var http = new FakeHttp(Valid(Marker), Valid("Authorization: Bearer private"),
                new HttpRequestException(Marker), Envelope("{\"" + Marker + "\":true}"), Valid("恢复正常"));
            using var runtime = Create(http, "deepseek");
            Assert.That(runtime.SubmitUtterance("npc.test", Mira, Marker, null, DialogueSourceKind.FreeText, default),
                Is.EqualTo(DialogueSubmitStatus.Invalid));
            Assert.That(runtime.GetMessageCount("npc.test"), Is.Zero);
            Assert.That(Submit(runtime).FailureKind, Is.EqualTo(DialogueFailureKind.InvalidOutput));
            Assert.That(Submit(runtime).FailureKind, Is.EqualTo(DialogueFailureKind.InvalidOutput));
            Assert.That(Submit(runtime).FailureKind, Is.EqualTo(DialogueFailureKind.ProviderUnavailable));
            Assert.That(Submit(runtime).Text, Is.EqualTo("恢复正常"));
            foreach (var line in runtime.GetConversation("npc.test").Messages)
            {
                var text = line.Text + line.FailureReason + line.Fallback;
                Assert.That(text.Contains(Marker) || text.Contains("Authorization"), Is.False);
            }
            Assert.That(http.Bodies.Any(b => b.Contains(Marker)), Is.False);
        }
    }
}
