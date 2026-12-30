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

        public LLMDialogueScheduler(ILLMProvider provider, LLMDialogueOptions options, ILLMDelay delay = null)
        {
            _provider = provider ?? throw new ArgumentNullException(nameof(provider));
            _options = options ?? throw new ArgumentNullException(nameof(options));
            if (!options.TryValidate(out var error))
            {
                throw new ArgumentException(error, nameof(options));
            }

            _delay = delay ?? new TaskDelayLLMDelay();
            _validator = new DialogueResponseValidator(options);
            _ownerThreadId = Environment.CurrentManagedThreadId;
        }

        public string ProviderId => _provider.ProviderId;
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
                entry = new RequestEntry(request, linked);
                if (cancellationToken.CanBeCanceled)
                {
                    entry.CallerRegistration = cancellationToken.Register(
                        () => TryFinalize(entry, CreateFailure(entry, DialogueFailureKind.Cancelled, "Cancelled")));
                }
                _entries.Add(request.RequestId, entry);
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
            lock (_gate)
            {
                if (_disposed)
                {
                    return;
                }

                _disposed = true;
                _queue.Clear();
                foreach (var entry in _entries.Values)
                {
                    Interlocked.Exchange(ref entry.TerminalSet, 1);
                    CancelSafely(entry.Cts);
                }

                _entries.Clear();
                while (_completions.TryDequeue(out _))
                {
                }

                _lifetimeCts.Cancel();
                _lifetimeCts.Dispose();
            }
        }

        private async Task MonitorTimeoutAsync(RequestEntry entry)
        {
            try
            {
                await _delay.DelayAsync(_options.RequestTimeout, entry.Cts.Token).ConfigureAwait(false);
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
                Volatile.Write(ref entry.Started, 1);
                var feedback = entry.Request.ProviderRequest.ValidationFeedbackCode;
                for (var attempt = 1; attempt <= _options.MaxProviderAttempts; attempt++)
                {
                    if (Volatile.Read(ref entry.TerminalSet) != 0)
                    {
                        return;
                    }

                    Volatile.Write(ref entry.AttemptCount, attempt);
                    var attemptRequest = new LLMProviderRequest(
                        entry.Request.ProviderRequest.Profile,
                        entry.Request.ProviderRequest.QuickOptionHint,
                        entry.Request.ProviderRequest.PlayerUtterance,
                        attempt,
                        feedback);

                    LLMProviderResponse providerResponse;
                    try
                    {
                        providerResponse = await _provider.GenerateAsync(attemptRequest, entry.Cts.Token).ConfigureAwait(false);
                    }
                    catch (OperationCanceledException exception)
                    {
                        if (Volatile.Read(ref entry.TerminalSet) != 0)
                        {
                            return;
                        }

                        TryFinalize(entry, CreateFailure(
                            entry,
                            DialogueFailureKind.UnexpectedFailure,
                            exception.GetType().Name));
                        return;
                    }
                    catch (LLMProviderUnavailableException exception)
                    {
                        if (Volatile.Read(ref entry.TerminalSet) != 0)
                        {
                            return;
                        }

                        TryFinalize(entry, CreateFailure(
                            entry,
                            DialogueFailureKind.ProviderUnavailable,
                            exception.GetType().Name));
                        return;
                    }
                    catch (Exception exception)
                    {
                        if (Volatile.Read(ref entry.TerminalSet) != 0)
                        {
                            return;
                        }

                        TryFinalize(entry, CreateFailure(
                            entry,
                            DialogueFailureKind.UnexpectedFailure,
                            exception.GetType().Name));
                        return;
                    }

                    var raw = providerResponse != null ? providerResponse.RawContent : null;
                    if (_validator.TryValidate(
                            raw,
                            entry.Request.ProviderRequest.Profile,
                            entry.Request.RecentNpcReplies,
                            out var response,
                            out var validationError,
                            out var validationReason))
                    {
                        TryFinalize(entry, new DialogueCompletion(
                            entry.Request,
                            true,
                            response,
                            DialogueFailureKind.None,
                            DialogueValidationError.None,
                            string.Empty,
                            attempt,
                            _provider.ProviderId,
                            _provider.ProviderKind));
                        return;
                    }

                    feedback = validationError.ToString();
                    if (attempt >= _options.MaxProviderAttempts)
                    {
                        TryFinalize(entry, new DialogueCompletion(
                            entry.Request,
                            false,
                            null,
                            DialogueFailureKind.InvalidOutput,
                            validationError,
                            validationError.ToString(),
                            attempt,
                            _provider.ProviderId,
                            _provider.ProviderKind));
                        return;
                    }
                }
            }
            catch (Exception exception)
            {
                TryFinalize(entry, CreateFailure(
                    entry,
                    DialogueFailureKind.UnexpectedFailure,
                    exception.GetType().Name));
            }
            finally
            {
                OnWorkExited(entry);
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

            entry.DisposeRegistration();
            entry.DisposeCts();
        }

        private bool TryFinalize(RequestEntry entry, DialogueCompletion completion)
        {
            if (Interlocked.CompareExchange(ref entry.TerminalSet, 1, 0) != 0)
            {
                return false;
            }

            entry.TerminalCompletion = completion;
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
            return new DialogueCompletion(
                entry.Request,
                false,
                null,
                failureKind,
                DialogueValidationError.None,
                reason ?? failureKind.ToString(),
                Math.Max(0, Volatile.Read(ref entry.AttemptCount)),
                _provider.ProviderId,
                _provider.ProviderKind);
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
            internal int Started;
            internal int AttemptCount;
            internal DialogueCompletion TerminalCompletion;
            internal CancellationTokenRegistration CallerRegistration;

            internal void DisposeRegistration()
            {
                CallerRegistration.Dispose();
            }

            internal void DisposeCts()
            {
                try
                {
                    Cts.Dispose();
                }
                catch (ObjectDisposedException)
                {
                }
            }
        }
    }
}