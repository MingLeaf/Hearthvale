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
        private static readonly string[] FarewellKeywords =
        {
            "再见", "拜拜", "告辞", "回头见", "先走了", "下次见", "晚安"
        };

        // Templates are selected ONLY by the intent parsed from the player's text, never by QuickOptionHint.
        private static readonly string[][] ContinueTemplates =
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
                "这里是 Mock 对话。你可以告诉我想去哪里。",
                "这轮还不支持委托；我只能陪你聊几句，不会改变任何日程。",
                "暂时没有能交给你的行动。这里只是 Mock 对话。",
                "这件事我还没听明白，你可以再说具体些。"
            },
            new[]
            {
                "嗯，我听着呢。我是{name}，一名{occupation}。你刚才说的我记下了。",
                "原来是这样。作为{occupation}，我平时话不多，不过愿意听你说。",
                "我明白你的意思了。谢谢你和我说这些。",
                "这话我记着了。还有别的想聊的吗？"
            }
        };

        private static readonly string[][] LeaveTemplates =
        {
            new[]
            {
                "再见，愿你接下来顺利。",
                "回头见，路上小心。",
                "好，那就先聊到这里。再见。",
                "再见，希望下次还能说上几句。"
            },
            new[]
            {
                "再见，愿你接下来顺利。",
                "回头见，路上小心。",
                "好，那就先聊到这里。再见。",
                "再见，希望下次还能说上几句。"
            },
            new[]
            {
                "再见，愿你接下来顺利。",
                "回头见，路上小心。",
                "好，那就先聊到这里。再见。",
                "再见，希望下次还能说上几句。"
            },
            new[]
            {
                "好，那就先到这里。再见。",
                "再见，路上小心。",
                "回头见，愿你一切顺利。",
                "好，今天就聊到这里，再见。"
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

            var resolvedIntent = ResolveIntent(request.PlayerUtterance);
            var requestPlace = ResolveRequestPlace(request);
            var context = request.Context;
            if (context?.Refusal != null)
            {
                var index = NextVariantIndex(request.Profile, DialogueIntent.Leave, 4);
                var declined = requestPlace == null ? "" : ",\"requestDeclined\":true";
                var prefix = new[] { "", "抱歉，", "嗯，", "先说声对不起，" }[index];
                return Task.FromResult(new LLMProviderResponse("{\"text\":\"" +
                    DialogueJsonText.Escape(prefix + context.Refusal) + "。\",\"intent\":\"leave\"" + declined + "}"));
            }
            if (requestPlace != null)
            {
                var name = request.RequestPlaces[requestPlace];
                var variant = NextVariantIndex(request.Profile, resolvedIntent, 4);
                var reply = new[]
                {
                    "如果方便，我可以去" + name + "等你。",
                    "我可以考虑去" + name + "待一会儿。",
                    "要是现在能走，我可以去" + name + "。",
                    "我明白了，可以看看能否去" + name + "。"
                }[variant];
                var requestIntent = resolvedIntent == DialogueIntent.Leave ? "leave" : "continue";
                return Task.FromResult(new LLMProviderResponse(
                    "{\"text\":\"" + DialogueJsonText.Escape(reply) + "\",\"intent\":\"" + requestIntent +
                    "\",\"request\":{\"type\":\"go_to\",\"place\":\"" + requestPlace + "\"}}"));
            }

            var templates = resolvedIntent == DialogueIntent.Leave ? LeaveTemplates : ContinueTemplates;
            var slot = request.QuickOptionHint.HasValue ? (int)request.QuickOptionHint.Value : 3;
            var variantIndex = NextVariantIndex(request.Profile, resolvedIntent, context == null ? slot : 4);
            var template = templates[slot][variantIndex];
            var text = template
                .Replace("{name}", request.Profile.DisplayName)
                .Replace("{occupation}", request.Profile.Occupation);
            if (context != null)
            {
                var opening = request.Profile.Occupation switch
                {
                    "农夫" => "天好，地里也省心。",
                    "铁匠" => "有话趁热说，跟打铁一样。",
                    "商人" => "集市上又有新鲜事了。",
                    "酒馆老板" => "先坐下歇歇，喝口热的。",
                    "樵夫" => "嗯，林子里挺静。",
                    _ => "嗯。"
                };
                if (context.SilenceSeconds.HasValue)
                    text = new[] { "在想什么呢？", "要换个话题吗？", "还想聊点什么？", "你还在听吗？" }[variantIndex];
                else if (resolvedIntent == DialogueIntent.Continue)
                    text = new[] { "你今天怎么样？", "我听着呢。", "你说吧。", "还有什么想问的？" }[variantIndex];
                if (resolvedIntent == DialogueIntent.Continue)
                    text = context.Tone switch
                    {
                        "厌烦" => "我现在不想聊。" + text,
                        "冷淡" => text,
                        "亲近" => opening + "老朋友，" + text,
                        _ => opening + text
                    };
            }
            var intent = resolvedIntent == DialogueIntent.Leave ? "leave" : "continue";
            var raw = "{\"text\":\"" + DialogueJsonText.Escape(text) + "\",\"intent\":\"" + intent + "\"}";
            return Task.FromResult(new LLMProviderResponse(raw));
        }

        /// <summary>
        /// Deterministic, offline intent rule: the trimmed player text decides continue/leave.
        /// QuickOptionHint never forces the intent.
        /// </summary>
        internal static DialogueIntent ResolveIntent(string playerUtterance)
        {
            var text = (playerUtterance ?? string.Empty).Trim();
            for (var index = 0; index < FarewellKeywords.Length; index++)
            {
                if (text.IndexOf(FarewellKeywords[index], StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return DialogueIntent.Leave;
                }
            }

            return DialogueIntent.Continue;
        }

        private static string ResolveRequestPlace(LLMProviderRequest request)
        {
            var text = request.PlayerUtterance;
            if (request.RequestPlaces == null ||
                !(text.Contains("等我") || text.Contains("等一下") || text.Contains("待一会儿")) ||
                text.Contains("不要") || text.Contains("别去") || text.Contains("不用"))
                return null;

            var tavern = text.Contains("去酒馆");
            var well = text.Contains("去井边");
            if (tavern == well) return null;
            var key = tavern ? "tavern" : "market_well";
            return request.RequestPlaces.ContainsKey(key) ? key : null;
        }

        private int NextVariantIndex(LLMNpcProfile profile, DialogueIntent intent, int slot)
        {
            var key = profile.DisplayName + "\u001f" + profile.Occupation + "\u001f" +
                      (intent == DialogueIntent.Leave ? "leave" : "continue") + "\u001f" +
                      slot.ToString(CultureInfo.InvariantCulture);
            lock (_stateLock)
            {
                if (!_variantCounters.TryGetValue(key, out var count))
                {
                    count = 0;
                }

                _variantCounters[key] = count + 1;
                var templateCount = slot == 4 ? 4 : intent == DialogueIntent.Leave ? LeaveTemplates[slot].Length : ContinueTemplates[slot].Length;
                return count % templateCount;
            }
        }
    }
}
