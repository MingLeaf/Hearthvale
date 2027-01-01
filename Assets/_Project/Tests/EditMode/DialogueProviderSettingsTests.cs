using System;
using System.Collections.Generic;
using Hearthvale.LLM;
using NUnit.Framework;

namespace Hearthvale.Tests.EditMode
{
    public class DialogueProviderSettingsTests
    {
        [TestCase(null)]
        [TestCase(" ")]
        [TestCase("MOCK")]
        public void OfflineReadsOnlyMode(string mode)
        {
            var settings = new DialogueProviderSettings(name =>
            {
                Assert.That(name, Is.EqualTo("HEARTHVALE_LLM_PROVIDER"));
                return mode;
            }, () => throw new InvalidOperationException());
            Assert.That(settings.Seconds, Is.EqualTo(5));
            using var runtime = settings.CreateRuntime();
            Assert.That(runtime.SchedulerForTests.ProviderId, Is.EqualTo("MockLLMProvider"));
        }

        [TestCase("deepseek", null, false, false, "DEEPSEEK_API_KEY")]
        [TestCase("auto", " ", false, true, null)]
        [TestCase("auto", "test", true, true, null)]
        [TestCase("ollama", "test", false, true, null)]
        [TestCase(" DeepSeek ", "test", true, false, null)]
        [TestCase("invalid", null, false, false, "HEARTHVALE_LLM_PROVIDER")]
        public void ReadsOnlySelectedServices(string mode, string key, bool cloud, bool local, string error)
        {
            var reads = new List<string>();
            var settings = new DialogueProviderSettings(name =>
            {
                reads.Add(name);
                if (name == "HEARTHVALE_LLM_PROVIDER") return mode;
                return name == "DEEPSEEK_API_KEY" ? key : null;
            }, null);
            Assert.That(settings.Error, Is.EqualTo(error));
            Assert.That(settings.DeepSeek != null, Is.EqualTo(cloud));
            Assert.That(settings.Ollama != null, Is.EqualTo(local));
            Assert.That(reads.Contains("DEEPSEEK_API_KEY"), Is.EqualTo(cloud || mode == "deepseek" || mode == "auto"));
            Assert.That(reads.Contains("DEEPSEEK_BASE_URL"), Is.EqualTo(cloud));
            Assert.That(reads.Contains("OLLAMA_HOST"), Is.EqualTo(local));
            if (cloud) Assert.That(settings.DeepSeek.Model, Is.EqualTo("deepseek-flash"));
            if (local) Assert.That(settings.Ollama.Model, Is.EqualTo("qwen2.5:3b"));
        }

        [TestCase(null, 30)]
        [TestCase("1", 1)]
        [TestCase("25", 25)]
        [TestCase("300", 300)]
        [TestCase("301", 0)]
        [TestCase("0", 0)]
        [TestCase("-1", 0)]
        [TestCase("0.5", 0)]
        [TestCase("98765432109", 0)]
        public void RealTimeBudget(string value, int expected)
        {
            var settings = new DialogueProviderSettings(name => name == "HEARTHVALE_LLM_PROVIDER" ? "ollama" :
                name == "HEARTHVALE_LLM_TIMEOUT_SECONDS" ? value : null, null);
            if (expected == 0) Assert.That(settings.Error, Is.EqualTo("HEARTHVALE_LLM_TIMEOUT_SECONDS"));
            else Assert.That(settings.Seconds, Is.EqualTo(expected));
        }

        [Test]
        public void FileMergesOncePerFieldAndSkipsUnselectedCredentials()
        {
            var calls = 0;
            var data = new Dictionary<string, string>
            {
                ["HEARTHVALE_LLM_PROVIDER"] = "auto",
                ["OLLAMA_MODEL"] = "env:tag",
                ["DEEPSEEK_API_KEY"] = "env-marker",
                ["DEEPSEEK_MODEL"] = " "
            };
            var settings = DialogueProviderSettings.Load(k => data.TryGetValue(k, out var v) ? v : null, () =>
            {
                calls++;
                return @"{""provider"":""mock"",""deepseekApiKey"":""file-marker"",
                    ""deepseekModel"":""custom"",""deepseekBaseUrl"":""https://example.invalid/v1"",
                    ""ollamaHost"":""http://localhost:1234"",""ollamaModel"":""file:tag"",""timeoutSeconds"":21}";
            }, null);
            Assert.That(calls, Is.EqualTo(1));
            Assert.That(settings.Mode, Is.EqualTo("auto"));
            Assert.That(settings.Seconds, Is.EqualTo(21));
            Assert.That(settings.DeepSeek.Model, Is.EqualTo("custom"));
            Assert.That(settings.DeepSeek.Url.AbsoluteUri, Is.EqualTo("https://example.invalid/v1/chat/completions"));
            Assert.That(settings.Ollama.Url.AbsoluteUri, Is.EqualTo("http://localhost:1234/v1/chat/completions"));
            Assert.That(settings.Ollama.Model, Is.EqualTo("env:tag"));
            Assert.That(settings.Sensitive("env-marker"), Is.True);
            Assert.That(settings.Sensitive("file-marker"), Is.False);
        }

        [TestCase(null)]
        [TestCase("{}")]
        [TestCase("{\"provider\":\" \",\"deepseekApiKey\":\"file-marker\"}")]
        public void MissingOrBlankFileFieldsStayOffline(string file)
        {
            var settings = DialogueProviderSettings.Load(_ => " ", () => file, null);
            Assert.That(settings.Mode, Is.EqualTo("mock"));
            Assert.That(settings.Sensitive("file-marker"), Is.False);
            Assert.That(settings.Seconds, Is.EqualTo(5));
        }

        [Test]
        public void WindowsUtf8BomAndEnvironmentTimeoutOverride()
        {
            var settings = DialogueProviderSettings.Load(
                k => k == "HEARTHVALE_LLM_TIMEOUT_SECONDS" ? "25" : null,
                () => "\uFEFF{\r\n  \"provider\":\"ollama\", \"timeoutSeconds\":15,\r\n" +
                      "  \"ollamaModel\":\"qwen2.5:3b\", \"ollamaHost\":\"http:\\/\\/localhost:11434\"\r\n}", null);
            Assert.That(settings.Error, Is.Null);
            Assert.That(settings.Seconds, Is.EqualTo(25));
            Assert.That(settings.Ollama.Url.AbsoluteUri, Is.EqualTo("http://localhost:11434/v1/chat/completions"));
        }

        [Test]
        public void ExplicitEnvironmentMockDoesNotOpenFile()
        {
            var settings = DialogueProviderSettings.Load(k => k == "HEARTHVALE_LLM_PROVIDER" ? "mock" :
                throw new Exception(), () => throw new Exception(), null);
            Assert.That(settings.Mode, Is.EqualTo("mock"));
            Assert.That(settings.Error, Is.Null);
        }

        [Test]
        public void OllamaFileIgnoresCloudAndUsesDefaultsForBlanks()
        {
            var settings = DialogueProviderSettings.Load(k => k.StartsWith("DEEPSEEK") ? throw new Exception() : null,
                () => @"{""provider"":""ollama"",""ollamaHost"":null,""ollamaModel"":"" "",""deepseekApiKey"":""file-marker""}", null);
            Assert.That(settings.Ollama.Model, Is.EqualTo("qwen2.5:3b"));
            Assert.That(settings.Ollama.Url.Host, Is.EqualTo("127.0.0.1"));
            Assert.That(settings.Seconds, Is.EqualTo(30));
            Assert.That(settings.Sensitive("file-marker"), Is.False);
        }

        [TestCase("http://127.0.0.1:8000")]
        [TestCase("http://LOCALHOST/v1/")]
        [TestCase("https://cloud.invalid")]
        public void CloudUsesHttpsOrExplicitLocalProxy(string url)
        {
            var settings = DialogueProviderSettings.Load(k => k == "DEEPSEEK_BASE_URL" ? url : null,
                () => @"{""provider"":""deepseek"",""deepseekApiKey"":""file-marker""}", null);
            Assert.That(settings.DeepSeek.Url, Is.Not.Null);
            Assert.That(settings.Sensitive("file-marker"), Is.True);
        }

        [TestCase("DEEPSEEK_BASE_URL", "http://127.1")]
        [TestCase("DEEPSEEK_BASE_URL", "http://localhost.example.invalid")]
        [TestCase("DEEPSEEK_BASE_URL", "http://127.0.0.2")]
        [TestCase("DEEPSEEK_BASE_URL", "http://localhost@elsewhere.invalid")]
        [TestCase("DEEPSEEK_BASE_URL", "https://@example.invalid")]
        [TestCase("DEEPSEEK_BASE_URL", "https://example.invalid?")]
        [TestCase("DEEPSEEK_BASE_URL", "https://example.invalid#test")]
        [TestCase("DEEPSEEK_BASE_URL", "http://example.invalid")]
        [TestCase("DEEPSEEK_BASE_URL", "https://example.invalid/chat/completions")]
        [TestCase("DEEPSEEK_BASE_URL", "https://user@example.invalid")]
        [TestCase("OLLAMA_HOST", "http://example.invalid?test=1")]
        [TestCase("OLLAMA_MODEL", "x & echo")]
        [TestCase("DEEPSEEK_MODEL", "x\nY")]
        public void RejectsInvalidSettingWithoutEchoingIt(string name, string value)
        {
            var settings = new DialogueProviderSettings(k => k == name ? value : k == "HEARTHVALE_LLM_PROVIDER"
                ? "auto" : k == "DEEPSEEK_API_KEY" ? "synthetic" : null, null);
            Assert.That((name.StartsWith("DEEP") ? settings.DeepSeek : settings.Ollama).Error, Is.EqualTo(name));
        }
    }
}
