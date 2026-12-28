using System;
using System.Threading;
using System.Threading.Tasks;

namespace Hearthvale.LLM
{
    public interface ILLMDelay
    {
        Task DelayAsync(TimeSpan delay, CancellationToken cancellationToken);
    }

    public sealed class TaskDelayLLMDelay : ILLMDelay
    {
        public Task DelayAsync(TimeSpan delay, CancellationToken cancellationToken)
        {
            return Task.Delay(delay, cancellationToken);
        }
    }
}