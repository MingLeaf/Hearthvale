using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Hearthvale.LLM
{
    public sealed class LLMDialogueScheduler : IDisposable
    {
        private readonly ILLMProvider _provider;
        private readonly ILLMProvider _fallback;
        private readonly DialogueProviderSettings _settings;
        private readonly Func<TimeSpan> _now;
        private readonly ILLMDelay _delay;
        private readonly LLMDialogueOptions _options;
        private readonly DialogueResponseValidator _validator;
        private readonly object _gate = new object();
        private readonly Queue<RequestEntry> _queue = new Queue<RequestEntry>();
        private readonly Dictionary<long, RequestEntry> _entries = new Dictionary<long, RequestEntry>();
        private readonly ConcurrentQueue<DialogueCompletion> _completions = new ConcurrentQueue<DialogueCompletion>();
        private readonly CancellationTokenSource _lifetimeCts = new CancellationTokenSource();
        private readonly int _ownerThreadId;
        private int _runningCount;
        private bool _disposed;

        public LLMDialogueScheduler(ILLMProvider provider, LLMDialogueOptions options, ILLMDelay delay = null,
            ILLMProvider fallback = null, DialogueProviderSettings settings = null, Func<TimeSpan> now = null)
        {
            _provider = provider ?? throw new ArgumentNullException(nameof(provider));
            _options = options ?? throw new ArgumentNullException(nameof(options));
            if (!options.TryValidate(out var error))
            {
                throw new ArgumentException(error, nameof(options));
            }

            _settings = settings;
            _fallback = fallback;
            var clock = System.Diagnostics.Stopwatch.StartNew();
            _now = now ?? (() => clock.Elapsed);
            _delay = delay ?? new TaskDelayLLMDelay();
            _validator = new DialogueResponseValidator(options);
            _ownerThreadId = Environment.CurrentManagedThreadId;
        }

        public string ProviderId => _settings?.Mode == "auto" ? "auto" : _provider.ProviderId;
        public LLMProviderKind ProviderKind => _provider.ProviderKind;

        public int RunningCount
        {
            get
            {
                lock (_gate)
                {
                    return _runningCount;
                }
            }
        }

        public int QueuedCount
        {
            get
            {
                lock (_gate)
                {
                    return _queue.Count;
                }
            }
        }

        public DialogueSubmitStatus TrySubmit(ScheduledDialogueRequest request, CancellationToken cancellationToken = default)
        {
            EnsureOwnerThread();
            if (request == null) throw new ArgumentNullException(nameof(request));

            RequestEntry entry;
            lock (_gate)
            {
                if (_disposed)
                {
                    return DialogueSubmitStatus.Disposed;
                }

                if (_entries.ContainsKey(request.RequestId))
                {
                    throw new ArgumentException("Duplicate dialogue request id.", nameof(request));
                }

                StartQueuedLocked();
                var hasSlot = _runningCount < _options.MaxConcurrentRequests;
                PruneTerminalQueuedLocked();
                if (!hasSlot && _queue.Count >= _options.MaxQueuedRequests)
                {
                    return DialogueSubmitStatus.QueueFull;
                }

                var linked = cancellationToken.CanBeCanceled
                    ? CancellationTokenSource.CreateLinkedTokenSource(_lifetimeCts.Token, cancellationToken)
                    : CancellationTokenSource.CreateLinkedTokenSource(_lifetimeCts.Token);
                entry = new RequestEntry(request, linked)
                {
                    Deadline = _now() + _options.RequestTimeout,
                    Origin = new DialogueOrigin(_settings == null ? ProviderId : "调度", ProviderKind)
                };
                if (request.Pending != null) request.Pending.Actual = entry.Origin;
                _entries.Add(request.RequestId, entry);
                if (cancellationToken.CanBeCanceled)
                {
                    entry.CallerRegistration = cancellationToken.Register(
                        () => TryFinalize(entry, CreateFailure(entry, DialogueFailureKind.Cancelled, "Cancelled")));
                }
                _ = MonitorTimeoutAsync(entry);
                if (hasSlot)
                {
                    StartEntryLocked(entry);
                }
                else
                {
                    _queue.Enqueue(entry);
                }
            }

            return DialogueSubmitStatus.Accepted;
        }

        public bool Cancel(long requestId)
        {
            EnsureOwnerThread();
            RequestEntry entry;
            lock (_gate)
            {
                if (_disposed || !_entries.TryGetValue(requestId, out entry))
                {
                    return false;
                }
            }

            return TryFinalize(entry, CreateFailure(entry, DialogueFailureKind.Cancelled, "Cancelled"));
        }

        public bool TryTakeCompletion(out DialogueCompletion completion)
        {
            EnsureOwnerThread();
            completion = null;
            if (_disposed)
            {
                return false;
            }

            return _completions.TryDequeue(out completion);
        }

        public void Dispose()
        {
            EnsureOwnerThread();
            RequestEntry[] queued;
            lock (_gate)
            {
                if (_disposed) return;
                _disposed = true;
                foreach (var entry in _entries.Values)
                    Interlocked.Exchange(ref entry.TerminalSet, 1);

                queued = _queue.ToArray();
                _queue.Clear();
                _entries.Clear();
                while (_completions.TryDequeue(out _)) { }
            }

            _lifetimeCts.Cancel();
            _lifetimeCts.Dispose();
            foreach (var entry in queued) entry.Release();
        }

        private async Task MonitorTimeoutAsync(RequestEntry entry)
        {
            try
            {
                entry.TimeoutTask = _delay.DelayAsync(_options.RequestTimeout, entry.Cts.Token);
                await entry.TimeoutTask.ConfigureAwait(false);
                TryFinalize(entry, CreateFailure(entry, DialogueFailureKind.Timeout, "Timeout"));
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception exception)
            {
                TryFinalize(entry, CreateFailure(entry, DialogueFailureKind.UnexpectedFailure, exception.GetType().Name));
            }
        }

        private async Task RunEntryAsync(RequestEntry entry)
        {
            try
            {
                var request = entry.Request;
                var input = request.ProviderRequest;
                var evaluating = input.EvaluationProvider != null;
                var provider = evaluating && input.EvaluationProvider == _fallback?.ProviderId ? _fallback : _provider;
                if (evaluating && (provider.ProviderKind != LLMProviderKind.External ||
                    provider.ProviderId != input.EvaluationProvider))
                {
                    TryFinalize(entry, CreateFailure(entry, DialogueFailureKind.ProviderUnavailable, "EvaluationProvider"));
                    return;
                }
                var attempt = 1;
                var feedback = input.ValidationFeedbackCode;
                string fallbackReason = null;
                while (CanContinue(entry))
                {
                    var current = new DialogueOrigin(provider.ProviderId, provider.ProviderKind, fallbackReason);
                    entry.Origin = current;
                    if (request.Pending != null) request.Pending.Actual = current;
                    Volatile.Write(ref entry.AttemptCount, attempt);
                    var candidate = evaluating ? input : new LLMProviderRequest(input.Profile, input.QuickOptionHint,
                        input.PlayerUtterance, attempt, feedback, input.RequestPlaces, input.Context);
                    var canSwitch = !evaluating && _fallback != null && ReferenceEquals(provider, _provider);
                    LLMProviderResponse generated;
                    try
                    {
                        generated = canSwitch && _settings?.Ollama?.Error == null
                            ? await GeneratePrimaryAsync(entry, candidate).ConfigureAwait(false)
                            : await provider.GenerateAsync(candidate, entry.Cts.Token).ConfigureAwait(false);
                    }
                    catch (ChatFailure failure)
                    {
                        if (!CanContinue(entry)) return;
                        if (!canSwitch || failure.Kind == DialogueFailureKind.UnexpectedFailure)
                        {
                            TryFinalize(entry, CreateFailure(entry, failure.Kind, failure.Message));
                            return;
                        }

                        fallbackReason = current.Id + " " + failure.Message;
                        provider = _fallback;
                        continue;
                    }

                    if (!CanContinue(entry)) return;
                    if (evaluating)
                    {
                        if (!DialogueResponseValidator.TryEvaluate(generated?.RawContent, out int delta, out var reason) ||
                            _settings?.Sensitive(reason) == true)
                            TryFinalize(entry, CreateFailure(entry, DialogueFailureKind.InvalidOutput, "EvaluationInvalid"));
                        else if (CanContinue(entry))
                            TryFinalize(entry, new DialogueCompletion(request, true, null, DialogueFailureKind.None,
                                DialogueValidationError.None, string.Empty, 1, current.Id, current.Kind)
                                { EvaluationDelta = delta });
                        return;
                    }
                    var valid = _validator.TryValidate(generated?.RawContent, input.Profile, request.RecentNpcReplies,
                        out var response, out var error, out _, input.RequestPlaces);
                    if (valid && feedback == nameof(DialogueValidationError.InvalidRequest) && response.RequestPlace == null)
                    {
                        valid = false;
                        error = DialogueValidationError.InvalidRequest;
                    }
                    if (!CanContinue(entry)) return;
                    if (valid && _settings?.Sensitive(response.Text) == true)
                    {
                        TryFinalize(entry, CreateFailure(entry, DialogueFailureKind.InvalidOutput, "含敏感内容"));
                        return;
                    }

                    if (valid || attempt == _options.MaxProviderAttempts)
                    {
                        TryFinalize(entry, new DialogueCompletion(request, valid, response,
                            valid ? DialogueFailureKind.None : DialogueFailureKind.InvalidOutput,
                            error, valid ? string.Empty : error.ToString(), attempt, current.Id, current.Kind, current.Fallback));
                        return;
                    }

                    // Only invalid inner dialogue consumes the one repair, even if it changes service.
                    feedback = error.ToString();
                    attempt++;
                    if (canSwitch)
                    {
                        fallbackReason = current.Id + " " + feedback;
                        provider = _fallback;
                    }
                }
            }
            catch (LLMProviderUnavailableException)
            {
                TryFinalize(entry, CreateFailure(entry, DialogueFailureKind.ProviderUnavailable,
                    nameof(LLMProviderUnavailableException)));
            }
            catch (Exception exception)
            {
                if (CanContinue(entry))
                    TryFinalize(entry, CreateFailure(entry, DialogueFailureKind.UnexpectedFailure, exception.GetType().Name));
            }
            finally
            {
                OnWorkExited(entry);
            }
        }

        private bool CanContinue(RequestEntry entry)
        {
            if (Volatile.Read(ref entry.TerminalSet) != 0) return false;
            if (entry.Cts.IsCancellationRequested)
            {
                TryFinalize(entry, CreateFailure(entry, DialogueFailureKind.Cancelled, "Cancelled"));
                return false;
            }

            // The delay may have completed before its continuation ran on the pool.
            if (entry.TimeoutTask.Status != TaskStatus.RanToCompletion && _now() < entry.Deadline) return true;
            TryFinalize(entry, CreateFailure(entry, DialogueFailureKind.Timeout, "Timeout"));
            return false;
        }

        private async Task<LLMProviderResponse> GeneratePrimaryAsync(RequestEntry entry, LLMProviderRequest request)
        {
            var start = _now();
            var limit = TimeSpan.FromTicks(Math.Max(1, (entry.Deadline - start).Ticks / 2));
            using var child = CancellationTokenSource.CreateLinkedTokenSource(entry.Cts.Token);
            var timer = _delay.DelayAsync(limit, child.Token);
            try
            {
                var work = _provider.GenerateAsync(request, child.Token);
                var first = await Task.WhenAny(work, timer).ConfigureAwait(false);
                if (first == work && _now() < start + limit) return await work.ConfigureAwait(false);

                // Do not start a second transport while an uncooperative first call still holds the slot.
                child.Cancel();
                try { await work.ConfigureAwait(false); }
                catch (Exception ex) when (ex is OperationCanceledException || ex is ChatFailure)
                {
                    // A child deadline supersedes a late transport result. Root cancellation wins below.
                }
                entry.Cts.Token.ThrowIfCancellationRequested();
                if (timer.IsFaulted) await timer.ConfigureAwait(false);
                throw new ChatFailure("Timeout", DialogueFailureKind.Timeout);
            }
            finally
            {
                child.Cancel();
            }
        }

        private void StartQueuedLocked()
        {
            while (_runningCount < _options.MaxConcurrentRequests && _queue.Count > 0)
            {
                var next = _queue.Dequeue();
                if (Volatile.Read(ref next.TerminalSet) != 0)
                {
                    _entries.Remove(next.Request.RequestId);
                    _ = Task.Run(next.Release);
                    continue;
                }

                StartEntryLocked(next);
            }
        }

        private void PruneTerminalQueuedLocked()
        {
            if (_queue.Count == 0)
            {
                return;
            }

            var retained = new Queue<RequestEntry>(_queue.Count);
            while (_queue.Count > 0)
            {
                var entry = _queue.Dequeue();
                if (Volatile.Read(ref entry.TerminalSet) == 0)
                {
                    retained.Enqueue(entry);
                }
                else
                {
                    _entries.Remove(entry.Request.RequestId);
                    _ = Task.Run(entry.Release);
                }
            }

            while (retained.Count > 0)
            {
                _queue.Enqueue(retained.Dequeue());
            }
        }

        private void StartEntryLocked(RequestEntry entry)
        {
            _runningCount++;
            _ = Task.Run(() => RunEntryAsync(entry));
        }

        private void OnWorkExited(RequestEntry entry)
        {
            lock (_gate)
            {
                if (_runningCount > 0)
                {
                    _runningCount--;
                }

                _entries.Remove(entry.Request.RequestId);
                if (!_disposed)
                {
                    StartQueuedLocked();
                }
            }

            entry.Release();
        }

        private bool TryFinalize(RequestEntry entry, DialogueCompletion completion)
        {
            if (Interlocked.CompareExchange(ref entry.TerminalSet, 1, 0) != 0)
            {
                return false;
            }

            lock (_gate)
            {
                if (!_disposed)
                {
                    _completions.Enqueue(completion);
                }
            }

            CancelSafely(entry.Cts);
            return true;
        }

        private DialogueCompletion CreateFailure(RequestEntry entry, DialogueFailureKind failureKind, string reason)
        {
            var origin = entry.Origin;
            return new DialogueCompletion(
                entry.Request,
                false,
                null,
                failureKind,
                DialogueValidationError.None,
                reason ?? failureKind.ToString(),
                Math.Max(0, Volatile.Read(ref entry.AttemptCount)),
                origin.Id,
                origin.Kind,
                origin.Fallback);
        }

        private void EnsureOwnerThread()
        {
            if (Environment.CurrentManagedThreadId != _ownerThreadId)
            {
                throw new InvalidOperationException("LLMDialogueScheduler must be used from its owner thread.");
            }
        }

        private static void CancelSafely(CancellationTokenSource source)
        {
            if (source == null)
            {
                return;
            }

            try
            {
                source.Cancel();
            }
            catch (ObjectDisposedException)
            {
            }
        }

        private sealed class RequestEntry
        {
            internal RequestEntry(ScheduledDialogueRequest request, CancellationTokenSource cts)
            {
                Request = request;
                Cts = cts;
            }

            internal ScheduledDialogueRequest Request { get; }
            internal CancellationTokenSource Cts { get; }
            internal int TerminalSet;
            internal TimeSpan Deadline;
            internal Task TimeoutTask;
            internal volatile DialogueOrigin Origin;
            internal int AttemptCount;
            internal CancellationTokenRegistration CallerRegistration;

            internal void Release()
            {
                CallerRegistration.Dispose();
                Cts.Dispose();
            }
        }
    }
}
