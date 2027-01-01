using System;
using System.Globalization;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace Hearthvale.LLM
{
    // One immutable selection per owner. No process-wide client or credential cache.
    public sealed class DialogueProviderSettings
    {
        private const string ModeName = "HEARTHVALE_LLM_PROVIDER";
        private const string TimeoutName = "HEARTHVALE_LLM_TIMEOUT_SECONDS";
        private const string KeyName = "DEEPSEEK_API_KEY";
        private readonly string _key;
        private readonly Func<HttpMessageHandler> _createHandler;

        internal static Func<DialogueProviderSettings> TestFactory;
        internal string Mode { get; }
        internal int Seconds { get; } = 5;
        internal string Error { get; }
        internal Endpoint DeepSeek { get; }
        internal Endpoint Ollama { get; }

        public static Task<DialogueProviderSettings> CaptureAsync(string directory)
        {
            // Test scope must win before any access to the machine's environment or files.
            var factory = TestFactory;
            if (factory != null)
                return Task.FromResult(factory() ?? throw new InvalidOperationException("Missing test configuration."));

            return Task.Run(() => Load(Environment.GetEnvironmentVariable, () =>
                LocalDialogueConfig.ReadFile(directory), CreateHandler));
        }

        private DialogueProviderSettings(string error) { Error = error; }

        internal static DialogueProviderSettings Load(Func<string, string> environment,
            Func<string> readFile, Func<HttpMessageHandler> createHandler)
        {
            var local = new Lazy<LocalDialogueConfig>(() => new LocalDialogueConfig(readFile()));
            string ReadSetting(string name)
            {
                var value = environment(name);
                return string.IsNullOrWhiteSpace(value) ? local.Value.Get(name) : value;
            }

            try
            {
                return new DialogueProviderSettings(ReadSetting, createHandler);
            }
            catch (LocalDialogueConfig.InvalidField error)
            {
                return new DialogueProviderSettings(error.Name);
            }
            catch (Exception)
            {
                // Never forward parser diagnostics, a file path or a value to the game.
                return new DialogueProviderSettings("llm.local.json");
            }
        }

        private static HttpMessageHandler CreateHandler() =>
            new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false };

        internal DialogueProviderSettings(Func<string, string> read, Func<HttpMessageHandler> createHandler)
        {
            _createHandler = createHandler;
            Mode = Read(read, ModeName, "mock").ToLowerInvariant();
            if (Mode == "mock") return;
            if (Mode != "deepseek" && Mode != "ollama" && Mode != "auto")
            {
                Error = ModeName;
                return;
            }

            if (!int.TryParse(Read(read, TimeoutName, "30"), NumberStyles.None,
                    CultureInfo.InvariantCulture, out var seconds) || seconds < 1 || seconds > 300)
            {
                Error = TimeoutName;
                return;
            }

            Seconds = seconds;
            if (Mode != "ollama")
            {
                _key = read(KeyName);
                if (!string.IsNullOrWhiteSpace(_key))
                {
                    DeepSeek = _key.Length <= 1024 && Regex.IsMatch(_key, @"\A[A-Za-z0-9._~+/-]+=*\z")
                        ? new Endpoint(read, true, _key)
                        : new Endpoint(KeyName);
                }
                else if (Mode == "deepseek")
                {
                    Error = KeyName;
                    return;
                }
            }

            if (Mode != "deepseek") Ollama = new Endpoint(read, false, _key);
        }

        private static string Read(Func<string, string> read, string name, string fallback)
        {
            var value = read(name);
            return string.IsNullOrWhiteSpace(value) ? fallback : value.Trim();
        }

        internal bool Sensitive(string value) =>
            !string.IsNullOrEmpty(value) &&
            ((!string.IsNullOrWhiteSpace(_key) && value.Contains(_key)) ||
             Regex.IsMatch(value, @"(?i)authorization\s*:|\bbearer\s+\S"));

        public DialogueRuntime CreateRuntime()
        {
            if (Mode == "mock") return new DialogueRuntime(new MockLLMProvider());
            var options = new LLMDialogueOptions { RequestTimeout = TimeSpan.FromSeconds(Seconds) };
            var client = DeepSeek?.Url != null || Ollama?.Url != null
                ? new ChatCompletionsClient(_createHandler()) : null;
            try
            {
                ILLMProvider primary = null;
                ILLMProvider fallback = null;
                if (DeepSeek != null)
                    primary = new DeepSeekProvider(client, DeepSeek, _key);
                if (Ollama != null)
                {
                    var local = new OllamaProvider(client, Ollama);
                    if (primary == null) primary = local;
                    else fallback = local;
                }

                return new DialogueRuntime(primary ?? new ConfigurationFailure(Error), options,
                    fallback: fallback, settings: this, ownedClient: client);
            }
            catch
            {
                client?.Dispose();
                throw;
            }
        }

        internal sealed class Endpoint
        {
            internal Uri Url { get; }
            internal string Model { get; }
            internal string Error { get; }

            internal Endpoint(string error) { Error = error; }

            // Match the original spelling: Uri normalizes shorthand IPv4 hosts such as 127.1.
            private static bool AllowsTransport(Uri uri, string root, bool cloud)
            {
                if (uri.Scheme == Uri.UriSchemeHttps) return true;
                if (uri.Scheme != Uri.UriSchemeHttp) return false;
                return !cloud || Regex.IsMatch(root, @"\Ahttp://(?:127\.0\.0\.1|localhost)(?::[0-9]+)?(?:/v1)?\z",
                    RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
            }

            internal Endpoint(Func<string, string> read, bool cloud, string key)
            {
                var hostName = cloud ? "DEEPSEEK_BASE_URL" : "OLLAMA_HOST";
                var modelName = cloud ? "DEEPSEEK_MODEL" : "OLLAMA_MODEL";
                var root = Read(read, hostName, cloud ? "https://api.deepseek.com" : "http://127.0.0.1:11434")
                    .TrimEnd('/');
                if ((!string.IsNullOrWhiteSpace(key) && root.Contains(key)) ||
                    !Uri.TryCreate(root, UriKind.Absolute, out var uri) || !uri.IsWellFormedOriginalString() ||
                    !AllowsTransport(uri, root, cloud) ||
                    root.Contains("@") || root.Contains("?") || root.Contains("#") ||
                    (uri.AbsolutePath != "/" && (!cloud || uri.AbsolutePath != "/v1")))
                {
                    Error = hostName;
                    return;
                }

                Model = Read(read, modelName, cloud ? "deepseek-flash" : "qwen2.5:3b");
                if ((!string.IsNullOrWhiteSpace(key) && Model.Contains(key)) ||
                    Model.Length > 128 || !Regex.IsMatch(Model, @"\A[A-Za-z0-9][A-Za-z0-9._:/-]*\z"))
                {
                    Error = modelName;
                    return;
                }

                Url = new Uri(root + (cloud ? "/chat/completions" : "/v1/chat/completions"));
            }
        }
    }
}
