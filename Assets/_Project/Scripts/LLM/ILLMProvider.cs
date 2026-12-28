using System.Threading;
using System.Threading.Tasks;

namespace Hearthvale.LLM
{
    public interface ILLMProvider
    {
        string ProviderId { get; }
        LLMProviderKind ProviderKind { get; }
        Task<LLMProviderResponse> GenerateAsync(LLMProviderRequest request, CancellationToken cancellationToken);
    }
}