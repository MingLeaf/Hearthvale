using System.Threading;
using System.Threading.Tasks;

namespace Hearthvale.LLM
{
    internal abstract class ExternalDialogueProvider : ILLMProvider
    {
        private readonly ChatCompletionsClient _client;
        private readonly DialogueProviderSettings.Endpoint _endpoint;
        private readonly string _key;

        protected ExternalDialogueProvider(string id, ChatCompletionsClient client,
            DialogueProviderSettings.Endpoint endpoint, string key = null)
        {
            ProviderId = endpoint.Error == null ? id : "配置";
            _client = client;
            _endpoint = endpoint;
            _key = key;
        }

        public string ProviderId { get; }
        public LLMProviderKind ProviderKind => LLMProviderKind.External;

        public Task<LLMProviderResponse> GenerateAsync(LLMProviderRequest request, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (_endpoint.Error != null) throw new ChatFailure("请检查 " + _endpoint.Error);
            return _client.SendAsync(_endpoint, _key, request, cancellationToken);
        }
    }

    internal sealed class DeepSeekProvider : ExternalDialogueProvider
    {
        internal DeepSeekProvider(ChatCompletionsClient client, DialogueProviderSettings.Endpoint endpoint, string key)
            : base("DeepSeek", client, endpoint, key) { }
    }

    internal sealed class OllamaProvider : ExternalDialogueProvider
    {
        internal OllamaProvider(ChatCompletionsClient client, DialogueProviderSettings.Endpoint endpoint)
            : base("Ollama", client, endpoint) { }
    }

    internal sealed class ConfigurationFailure : ExternalDialogueProvider
    {
        internal ConfigurationFailure(string error)
            : base("配置", null, new DialogueProviderSettings.Endpoint(error)) { }
    }
}
