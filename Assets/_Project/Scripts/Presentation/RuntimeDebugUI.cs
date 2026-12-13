using System;
using Hearthvale.Core.Events;
using Hearthvale.Core.WorldTime;
using Hearthvale.World;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Hearthvale.Presentation
{
    public sealed class RuntimeDebugUI : MonoBehaviour, IWorldRuntimeDebugView
    {
        [Header("Status")]
        [SerializeField] private TMP_Text authoritativeStatusText;
        [SerializeField] private TMP_Text previewStatusText;

        [Header("Time Controls")]
        [SerializeField] private Button pauseResumeButton;
        [SerializeField] private TMP_Text pauseResumeLabel;
        [SerializeField] private Button speedOneButton;
        [SerializeField] private Button speedTwoButton;
        [SerializeField] private Button speedFourButton;
        [SerializeField] private Button speedTenButton;

        [Header("Preview Controls")]
        [SerializeField] private Button previewMidnightButton;
        [SerializeField] private Button previewDawnButton;
        [SerializeField] private Button previewNoonButton;
        [SerializeField] private Button previewDuskButton;
        [SerializeField] private Button exitPreviewButton;

        private WorldRuntimeSession _session;
        private DayNightCycle _dayNightCycle;
        private IEventSubscription _minuteSubscription;
        private IEventSubscription _controlSubscription;
        private bool _buttonListenersAttached;
        private bool _previewActive;
        private int _previewHour = -1;
        private string _lastAuthoritativeText;
        private string _lastPreviewText;
        private string _lastPauseLabel;

        public bool IsInitialized => _session != null && !_session.IsDisposed;
        public WorldRuntimeSession Session => _session;
        public string AuthoritativeStatusText => authoritativeStatusText == null ? null : authoritativeStatusText.text;
        public string PreviewStatusText => previewStatusText == null ? null : previewStatusText.text;
        public bool TryValidateConfiguration(out string fieldName, out string message)
        {
            if (!TryRequire(authoritativeStatusText, nameof(authoritativeStatusText), out fieldName, out message) ||
                !TryRequire(previewStatusText, nameof(previewStatusText), out fieldName, out message) ||
                !TryRequire(pauseResumeButton, nameof(pauseResumeButton), out fieldName, out message) ||
                !TryRequire(pauseResumeLabel, nameof(pauseResumeLabel), out fieldName, out message) ||
                !TryRequire(speedOneButton, nameof(speedOneButton), out fieldName, out message) ||
                !TryRequire(speedTwoButton, nameof(speedTwoButton), out fieldName, out message) ||
                !TryRequire(speedFourButton, nameof(speedFourButton), out fieldName, out message) ||
                !TryRequire(speedTenButton, nameof(speedTenButton), out fieldName, out message) ||
                !TryRequire(previewMidnightButton, nameof(previewMidnightButton), out fieldName, out message) ||
                !TryRequire(previewDawnButton, nameof(previewDawnButton), out fieldName, out message) ||
                !TryRequire(previewNoonButton, nameof(previewNoonButton), out fieldName, out message) ||
                !TryRequire(previewDuskButton, nameof(previewDuskButton), out fieldName, out message) ||
                !TryRequire(exitPreviewButton, nameof(exitPreviewButton), out fieldName, out message))
            {
                return false;
            }

            fieldName = null;
            message = null;
            return true;
        }

        public void Initialize(WorldRuntimeSession session, DayNightCycle dayNightCycle)
        {
            if (session == null)
            {
                throw new ArgumentNullException(nameof(session));
            }

            if (session.IsDisposed)
            {
                throw new ObjectDisposedException(nameof(session));
            }

            if (dayNightCycle == null)
            {
                throw new ArgumentNullException(nameof(dayNightCycle));
            }

            if (_session != null)
            {
                Shutdown();
            }

            _session = session;
            _dayNightCycle = dayNightCycle;
            try
            {
                _minuteSubscription = session.Subscribe<GameMinuteChanged>(HandleMinuteChanged);
                _controlSubscription = session.Subscribe<WorldTimeControlChanged>(HandleControlChanged);
                AttachButtonListeners();
                SyncPreviewStateFromPresentation();
                RefreshFromSession();
            }
            catch
            {
                Shutdown();
                throw;
            }
        }

        public void Shutdown()
        {
            if (_buttonListenersAttached)
            {
                DetachButtonListeners();
            }

            _minuteSubscription?.Dispose();
            _controlSubscription?.Dispose();
            _minuteSubscription = null;
            _controlSubscription = null;
            _session = null;
            _dayNightCycle = null;
            _previewActive = false;
            _previewHour = -1;
            ShowOffline();
        }

        public void ShowInitializationFailure(string fieldName, string message)
        {
            Shutdown();
            SetTextIfChanged(
                authoritativeStatusText,
                $"AUTHORITATIVE | INITIALIZATION FAILED | {fieldName}",
                ref _lastAuthoritativeText);
            SetTextIfChanged(previewStatusText, "PREVIEW | OFF", ref _lastPreviewText);
            SetTextIfChanged(pauseResumeLabel, "Pause", ref _lastPauseLabel);
        }

        private void HandleMinuteChanged(GameMinuteChanged gameMinuteChanged)
        {
            RefreshFromSession();
        }

        private void HandleControlChanged(WorldTimeControlChanged controlChanged)
        {
            RefreshFromSession();
        }

        private void RefreshFromSession()
        {
            if (_session == null || _session.IsDisposed)
            {
                ShowOffline();
                return;
            }

            var snapshot = _session.CurrentSnapshot;
            var status =
                $"AUTHORITATIVE | Day {snapshot.Day} | {snapshot.Hour:00}:{snapshot.Minute:00} | {snapshot.ScaleMultiplier}x";
            SetTextIfChanged(authoritativeStatusText, status, ref _lastAuthoritativeText);
            SetTextIfChanged(previewStatusText, FormatPreviewText(), ref _lastPreviewText);
            SetTextIfChanged(pauseResumeLabel, snapshot.IsPaused ? "Resume" : "Pause", ref _lastPauseLabel);
            SetControlsInteractable(true);
        }

        private void HandlePauseResume()
        {
            if (_session == null || _session.IsDisposed)
            {
                ShowOffline();
                return;
            }

            try
            {
                _session.SetPaused(!_session.IsPaused);
                RefreshFromSession();
            }
            catch (Exception exception)
            {
                ShowCommandRejected(exception);
            }
        }

        private void HandleSpeedOne()
        {
            SetTimeScale(WorldTimeScale.One);
        }

        private void HandleSpeedTwo()
        {
            SetTimeScale(WorldTimeScale.Two);
        }

        private void HandleSpeedFour()
        {
            SetTimeScale(WorldTimeScale.Four);
        }

        private void HandleSpeedTen()
        {
            SetTimeScale(WorldTimeScale.Ten);
        }

        private void SetTimeScale(WorldTimeScale scale)
        {
            if (_session == null || _session.IsDisposed)
            {
                ShowOffline();
                return;
            }

            try
            {
                _session.SetTimeScale(scale);
                RefreshFromSession();
            }
            catch (Exception exception)
            {
                ShowCommandRejected(exception);
            }
        }

        private void HandlePreviewMidnight()
        {
            SetPreview(0);
        }

        private void HandlePreviewDawn()
        {
            SetPreview(6);
        }

        private void HandlePreviewNoon()
        {
            SetPreview(12);
        }

        private void HandlePreviewDusk()
        {
            SetPreview(18);
        }

        private void SetPreview(int hour)
        {
            if (_session == null || _session.IsDisposed || _dayNightCycle == null)
            {
                ShowOffline();
                return;
            }

            try
            {
                _dayNightCycle.SetPreview(hour);
                _previewActive = true;
                _previewHour = hour;
                RefreshFromSession();
            }
            catch (Exception exception)
            {
                ShowCommandRejected(exception);
            }
        }

        private void HandleExitPreview()
        {
            if (_session == null || _session.IsDisposed || _dayNightCycle == null)
            {
                ShowOffline();
                return;
            }

            try
            {
                _dayNightCycle.ClearPreview(_session.CurrentSnapshot);
                _previewActive = false;
                _previewHour = -1;
                RefreshFromSession();
            }
            catch (Exception exception)
            {
                ShowCommandRejected(exception);
            }
        }

        private void SyncPreviewStateFromPresentation()
        {
            if (_dayNightCycle == null || !_dayNightCycle.IsPreviewActive)
            {
                _previewActive = false;
                _previewHour = -1;
                return;
            }

            _previewActive = true;
            _previewHour = _dayNightCycle.PreviewHour;
        }

        private string FormatPreviewText()
        {
            return _previewActive ? $"PREVIEW | {_previewHour:00}:00" : "PREVIEW | OFF";
        }

        private void ShowOffline()
        {
            SetTextIfChanged(authoritativeStatusText, "AUTHORITATIVE | OFFLINE", ref _lastAuthoritativeText);
            SetTextIfChanged(previewStatusText, "PREVIEW | OFF", ref _lastPreviewText);
            SetTextIfChanged(pauseResumeLabel, "Pause", ref _lastPauseLabel);
            _previewActive = false;
            _previewHour = -1;
            SetControlsInteractable(false);
        }

        private void ShowCommandRejected(Exception exception)
        {
            SetTextIfChanged(
                authoritativeStatusText,
                $"AUTHORITATIVE | COMMAND REJECTED | {exception.GetType().Name}",
                ref _lastAuthoritativeText);
            Debug.LogWarning(
                $"[RuntimeDebugUI] Command rejected: {exception.GetType().Name}: {exception.Message}",
                this);
        }

        private void AttachButtonListeners()
        {
            if (_buttonListenersAttached)
            {
                return;
            }

            _buttonListenersAttached = true;
            AddListener(pauseResumeButton, HandlePauseResume);
            AddListener(speedOneButton, HandleSpeedOne);
            AddListener(speedTwoButton, HandleSpeedTwo);
            AddListener(speedFourButton, HandleSpeedFour);
            AddListener(speedTenButton, HandleSpeedTen);
            AddListener(previewMidnightButton, HandlePreviewMidnight);
            AddListener(previewDawnButton, HandlePreviewDawn);
            AddListener(previewNoonButton, HandlePreviewNoon);
            AddListener(previewDuskButton, HandlePreviewDusk);
            AddListener(exitPreviewButton, HandleExitPreview);
        }

        private void DetachButtonListeners()
        {
            RemoveListener(pauseResumeButton, HandlePauseResume);
            RemoveListener(speedOneButton, HandleSpeedOne);
            RemoveListener(speedTwoButton, HandleSpeedTwo);
            RemoveListener(speedFourButton, HandleSpeedFour);
            RemoveListener(speedTenButton, HandleSpeedTen);
            RemoveListener(previewMidnightButton, HandlePreviewMidnight);
            RemoveListener(previewDawnButton, HandlePreviewDawn);
            RemoveListener(previewNoonButton, HandlePreviewNoon);
            RemoveListener(previewDuskButton, HandlePreviewDusk);
            RemoveListener(exitPreviewButton, HandleExitPreview);
            _buttonListenersAttached = false;
        }

        private void SetControlsInteractable(bool interactable)
        {
            SetInteractable(pauseResumeButton, interactable);
            SetInteractable(speedOneButton, interactable);
            SetInteractable(speedTwoButton, interactable);
            SetInteractable(speedFourButton, interactable);
            SetInteractable(speedTenButton, interactable);
            SetInteractable(previewMidnightButton, interactable);
            SetInteractable(previewDawnButton, interactable);
            SetInteractable(previewNoonButton, interactable);
            SetInteractable(previewDuskButton, interactable);
            SetInteractable(exitPreviewButton, interactable && _previewActive);
        }

        private static bool TryRequire(
            UnityEngine.Object value,
            string candidateFieldName,
            out string fieldName,
            out string message)
        {
            if (value != null)
            {
                fieldName = null;
                message = null;
                return true;
            }

            fieldName = candidateFieldName;
            message = $"RuntimeDebugUI reference '{candidateFieldName}' is missing.";
            return false;
        }

        private static void AddListener(Button button, UnityEngine.Events.UnityAction action)
        {
            if (button != null)
            {
                button.onClick.AddListener(action);
            }
        }

        private static void RemoveListener(Button button, UnityEngine.Events.UnityAction action)
        {
            if (button != null)
            {
                button.onClick.RemoveListener(action);
            }
        }

        private static void SetInteractable(Button button, bool interactable)
        {
            if (button != null)
            {
                button.interactable = interactable;
            }
        }

        private static void SetTextIfChanged(TMP_Text text, string value, ref string previous)
        {
            if (text == null || string.Equals(previous, value, StringComparison.Ordinal))
            {
                return;
            }

            previous = value;
            text.text = value;
        }

        private void OnDisable()
        {
            Shutdown();
        }

        private void OnDestroy()
        {
            Shutdown();
        }
    }
}
