using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;

namespace Hearthvale.LLM
{
    internal sealed class MockLLMProviderStep
    {
        internal MockLLMProviderStep(Func<CancellationToken, Task<LLMProviderResponse>> execute)
        {
            Execute = execute ?? throw new ArgumentNullException(nameof(execute));
        }

        internal Func<CancellationToken, Task<LLMProviderResponse>> Execute { get; }

        internal static MockLLMProviderStep Raw(string content)
        {
            return new MockLLMProviderStep(_ => Task.FromResult(new LLMProviderResponse(content)));
        }

        internal static MockLLMProviderStep Throw(Exception exception)
        {
            return new MockLLMProviderStep(_ => Task.FromException<LLMProviderResponse>(exception));
        }
    }

    public sealed class MockLLMProvider : ILLMProvider
    {
        private static readonly string[][] ReplyTemplates =
        {
            new[]
            {
                "你好，我是{name}，一名{occupation}。很高兴见到你。",
                "你好呀，我是{name}。今天想聊点什么？",
                "见到你很高兴，我是{name}，平时做{occupation}的活。",
                "你好，我是{name}，向你问好。很高兴能在这里说话。"
            },
            new[]
            {
                "我这边一切照常。作为{occupation}，先把眼前的事做好就行。",
                "今天还算平静，和你聊几句挺不错。",
                "没什么特别的事。你要是愿意，可以多聊一会儿。",
                "日子照常过，我也挺好的。谢谢你关心。"
            },
            new[]
            {
                "我现在只是 Mock 对话，不能接受委托或安排行动。不过谢谢你来问。",
                "这轮还不支持委托；我只能陪你聊几句，不会改变任何日程。",
                "暂时没有能交给你的行动。这里只是 Mock 对话。",
                "我听到了你的询问，但 Mock 不会执行委托。你可以稍后再聊。"
            },
            new[]
            {
                "再见，愿你接下来顺利。",
                "回头见，路上小心。",
                "好，那就先聊到这里。再见。",
                "再见，希望下次还能说上几句。"
            }
        };

        private readonly object _stateLock = new object();
        private readonly Dictionary<string, int> _variantCounters = new Dictionary<string, int>(StringComparer.Ordinal);
        private readonly Queue<MockLLMProviderStep> _script;
        private readonly bool _isScripted;
        private int _callCount;

        public MockLLMProvider()
        {
            _script = new Queue<MockLLMProviderStep>();
            _isScripted = false;
        }

        internal MockLLMProvider(IEnumerable<MockLLMProviderStep> script)
        {
            _script = script != null ? new Queue<MockLLMProviderStep>(script) : throw new ArgumentNullException(nameof(script));
            _isScripted = true;
        }

        public string ProviderId => "MockLLMProvider";
        public LLMProviderKind ProviderKind => LLMProviderKind.Mock;
        internal int CallCount => Volatile.Read(ref _callCount);

        public Task<LLMProviderResponse> GenerateAsync(LLMProviderRequest request, CancellationToken cancellationToken)
        {
            if (request == null)
            {
                throw new ArgumentNullException(nameof(request));
            }

            Interlocked.Increment(ref _callCount);
            cancellationToken.ThrowIfCancellationRequested();

            if (_isScripted)
            {
                MockLLMProviderStep step;
                lock (_stateLock)
                {
                    if (_script.Count == 0)
                    {
                        return Task.FromException<LLMProviderResponse>(
                            new LLMProviderUnavailableException("Mock response script exhausted."));
                    }

                    step = _script.Dequeue();
                }

                return step.Execute(cancellationToken);
            }

            var variantIndex = NextVariantIndex(request.Profile, request.Option);
            var template = ReplyTemplates[(int)request.Option][variantIndex];
            var text = template
                .Replace("{name}", request.Profile.DisplayName)
                .Replace("{occupation}", request.Profile.Occupation);
            var intent = request.Option == DialogueOption.Farewell ? "leave" : "continue";
            var raw = "{\"text\":\"" + DialogueJsonText.Escape(text) + "\",\"intent\":\"" + intent + "\"}";
            return Task.FromResult(new LLMProviderResponse(raw));
        }

        private int NextVariantIndex(LLMNpcProfile profile, DialogueOption option)
        {
            var key = profile.DisplayName + "\u001f" + profile.Occupation + "\u001f" +
                      ((int)option).ToString(CultureInfo.InvariantCulture);
            lock (_stateLock)
            {
                if (!_variantCounters.TryGetValue(key, out var count))
                {
                    count = 0;
                }

                _variantCounters[key] = count + 1;
                return count % ReplyTemplates[(int)option].Length;
            }
        }
    }
}