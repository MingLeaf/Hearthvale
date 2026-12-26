using System;
using System.Collections.Generic;
using System.Globalization;
using Hearthvale.Agents;
using Hearthvale.Presentation.CameraSystem;
using Hearthvale.Presentation.Navigation;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Hearthvale.Presentation.Npc
{
    /// <summary>
    /// Player-facing Chinese NPC roster panel (read-only). Shows five entries (Mira + four static
    /// residents), and a detail view with identity, position/status, unified FATIGUE/SOCIAL needs,
    /// ACTIVITY and a disabled conversation placeholder with an empty history. Reads only existing
    /// runtime data sources; never writes world state.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class NpcRosterView : MonoBehaviour
    {
        [Serializable]
        public sealed class Entry
        {
            public Button rowButton;
            public Image portrait;
            public TMP_Text nameLabel;
            public TMP_Text jobLabel;
        }

        [Header("Data (read-only)")]
        [SerializeField] private NpcSimulationCoordinator coordinator;
        [SerializeField] private NpcStaticResident[] staticResidents = Array.Empty<NpcStaticResident>();

        [Header("Roster")]
        [SerializeField] private Entry[] entries = Array.Empty<Entry>();
        [SerializeField] private RectTransform panelRoot;
        [SerializeField] private Button toggleButton;

        [Header("Detail")]
        [SerializeField] private TMP_Text detailTitle;
        [SerializeField] private TMP_Text identityText;
        [SerializeField] private TMP_Text positionText;
        [SerializeField] private TMP_Text needsText;
        [SerializeField] private TMP_Text activityText;
        [SerializeField] private TMP_Text historyText;
        [SerializeField] private Button[] dialogueButtons = Array.Empty<Button>();

        [Header("Observer focus")]
        [SerializeField] private CameraSystemController cameraSystem;
        [SerializeField] private TMP_Text focusStatusText;

        private int _selectedIndex;
        private bool _listenersAttached;
        private string _lastIdentity;
        private string _lastPosition;
        private string _lastNeeds;
        private string _lastActivity;
        private string _lastIdentityKey;
        private string _lastPositionKey;
        private string _lastNeedsKey;
        private string _lastActivityKey;
        private bool _rosterLabelsResolved;
        private readonly List<string> _history = new List<string>();

        public int EntryCount => entries != null ? entries.Length : 0;
        public int StaticResidentCount => staticResidents != null ? staticResidents.Length : 0;
        public int SelectedIndex => _selectedIndex;
        public int HistoryEntryCount => _history.Count;

        internal int IdentityFormatCount { get; private set; }
        internal int PositionFormatCount { get; private set; }
        internal int NeedsFormatCount { get; private set; }
        internal int ActivityFormatCount { get; private set; }

        internal RectTransform PanelRoot => panelRoot;
        internal Button ToggleButton => toggleButton;
        internal TMP_Text DetailTitleText => detailTitle;
        internal TMP_Text IdentityText => identityText;
        internal TMP_Text PositionText => positionText;
        internal TMP_Text NeedsText => needsText;
        internal TMP_Text ActivityText => activityText;
        internal TMP_Text HistoryText => historyText;
        internal TMP_Text FocusStatusText => focusStatusText;

        internal Button EntryButton(int index) => entries != null && index >= 0 && index < entries.Length && entries[index] != null ? entries[index].rowButton : null;
        internal Image EntryPortrait(int index) => entries != null && index >= 0 && index < entries.Length && entries[index] != null ? entries[index].portrait : null;
        internal TMP_Text EntryNameText(int index) => entries != null && index >= 0 && index < entries.Length && entries[index] != null ? entries[index].nameLabel : null;
        internal TMP_Text EntryJobText(int index) => entries != null && index >= 0 && index < entries.Length && entries[index] != null ? entries[index].jobLabel : null;
        internal Button DialogueButton(int index) => dialogueButtons != null && index >= 0 && index < dialogueButtons.Length ? dialogueButtons[index] : null;

        private void OnEnable()
        {
            AttachListeners();
            ConfigureDialogueButtons();
            SetHistoryEmpty();
            Select(0);
        }

        private void Update()
        {
            if (!_rosterLabelsResolved)
            {
                _rosterLabelsResolved = RefreshRosterLabels();
            }

            RefreshDetail();
        }

        public void Select(int index)
        {
            if (entries == null || entries.Length == 0)
            {
                return;
            }

            _selectedIndex = Mathf.Clamp(index, 0, entries.Length - 1);
            _lastIdentityKey = null;
            _lastPositionKey = null;
            _lastNeedsKey = null;
            _lastActivityKey = null;
            _rosterLabelsResolved = RefreshRosterLabels();
            RefreshDetail();
        }

        public void TogglePanel()
        {
            if (panelRoot != null)
            {
                panelRoot.gameObject.SetActive(!panelRoot.gameObject.activeSelf);
            }
        }

        /// <summary>
        /// Click handler for a roster row/portrait. Always expands the selected detail, then (only
        /// when the camera system is in stable observer mode) requests a one-shot observer focus on
        /// the selected NPC. Resident mode and in-progress transitions never touch the camera.
        /// </summary>
        private void OnEntryActivated(int index)
        {
            Select(index);
            RequestObserverFocusForSelection();
        }

        private void RequestObserverFocusForSelection()
        {
            if (cameraSystem == null)
            {
                return;
            }

            if (cameraSystem.CurrentMode != CameraMode.Observer ||
                cameraSystem.Phase != CameraTransitionPhase.StableObserver)
            {
                // Resident mode or an in-progress transition: never touch the camera here.
                SetFocusNote(string.Empty);
                return;
            }

            if (!TryGetWorldPosition(_selectedIndex, out var worldPoint))
            {
                SetFocusNote("观察聚焦：不可用（无法获取 NPC 位置）");
                return;
            }

            if (cameraSystem.TryRequestObserverFocus(worldPoint, out var reason))
            {
                var name = TryGetIdentity(_selectedIndex, out var displayName, out _, out _, out _)
                    ? displayName
                    : "该 NPC";
                SetFocusNote("观察聚焦：已对焦 " + name);
            }
            else
            {
                SetFocusNote("观察聚焦失败：" + (string.IsNullOrEmpty(reason) ? "原因未知" : reason));
            }
        }

        private bool TryGetWorldPosition(int index, out Vector3 position)
        {
            position = default(Vector3);
            if (index == 0)
            {
                var agent = coordinator != null ? coordinator.PrimaryAgent : null;
                if (agent == null)
                {
                    return false;
                }

                position = agent.transform.position;
                return true;
            }

            var staticIndex = index - 1;
            if (staticResidents == null || staticIndex < 0 || staticIndex >= staticResidents.Length ||
                staticResidents[staticIndex] == null)
            {
                return false;
            }

            position = staticResidents[staticIndex].transform.position;
            return true;
        }

        private void SetFocusNote(string value)
        {
            if (focusStatusText != null && !string.Equals(focusStatusText.text, value, StringComparison.Ordinal))
            {
                focusStatusText.text = value;
            }
        }

        private void AttachListeners()
        {
            if (_listenersAttached)
            {
                return;
            }

            if (entries != null)
            {
                for (var i = 0; i < entries.Length; i++)
                {
                    var captured = i;
                    if (entries[i] != null && entries[i].rowButton != null)
                    {
                        entries[i].rowButton.onClick.AddListener(() => OnEntryActivated(captured));
                    }
                }
            }

            if (toggleButton != null)
            {
                toggleButton.onClick.AddListener(TogglePanel);
            }

            _listenersAttached = true;
        }

        private void ConfigureDialogueButtons()
        {
            if (dialogueButtons == null)
            {
                return;
            }

            foreach (var button in dialogueButtons)
            {
                if (button != null)
                {
                    button.onClick.RemoveAllListeners();
                    button.interactable = false;
                }
            }
        }

        private void SetHistoryEmpty()
        {
            if (historyText != null)
            {
                historyText.text = "暂无对话记录";
            }
        }

        private bool RefreshRosterLabels()
        {
            if (entries == null || entries.Length == 0)
            {
                return false;
            }

            var resolved = true;
            for (var i = 0; i < entries.Length; i++)
            {
                var entry = entries[i];
                if (entry == null)
                {
                    continue;
                }

                if (TryGetIdentity(i, out var displayName, out var occupation, out _, out _))
                {
                    SetText(entry.nameLabel, displayName);
                    SetText(entry.jobLabel, JobZh(occupation));
                }
                else
                {
                    resolved = false;
                    SetText(entry.nameLabel, "不可用");
                    SetText(entry.jobLabel, "--");
                }
            }

            return resolved;
        }

        private void RefreshDetail()
        {
            if (entries == null || entries.Length == 0)
            {
                return;
            }

            if (!TryGetIdentity(_selectedIndex, out var displayName, out var occupation, out var npcId, out var error))
            {
                var errorKey = "E:" + _selectedIndex + ":" + (error ?? string.Empty);
                if (!string.Equals(_lastIdentityKey, errorKey, StringComparison.Ordinal))
                {
                    _lastIdentityKey = errorKey;
                    IdentityFormatCount++;
                    SetText(detailTitle, "村民");
                    SetText(identityText, "不可用：" + (error ?? "未知原因"));
                }

                return;
            }

            var identityKey = "I:" + _selectedIndex + ":" + npcId + ":" + (int)occupation + ":" + displayName;
            if (!string.Equals(_lastIdentityKey, identityKey, StringComparison.Ordinal))
            {
                _lastIdentityKey = identityKey;
                IdentityFormatCount++;
                SetText(detailTitle, displayName);
                SetText(identityText, "身份：" + displayName + " / " + JobZh(occupation) + " / " + npcId);
            }

            if (_selectedIndex == 0)
            {
                RefreshMiraDetail();
            }
            else
            {
                RefreshStaticDetail(_selectedIndex - 1);
            }
        }

        private void RefreshMiraDetail()
        {
            var agent = coordinator != null ? coordinator.PrimaryAgent : null;
            if (agent == null)
            {
                ApplyUnavailableDetail("M:no-agent", "位置：不可用（无模拟 NPC）");
                return;
            }

            var position = agent.transform.position;
            var state = agent.NavigationRuntime != null ? agent.NavigationRuntime.State.ToString() : "Unavailable";
            var px = ToHundredths(position.x);
            var py = ToHundredths(position.y);
            var pz = ToHundredths(position.z);
            var positionKey = "MP:" + px + ":" + py + ":" + pz + ":" + state;
            if (!string.Equals(_lastPositionKey, positionKey, StringComparison.Ordinal))
            {
                _lastPositionKey = positionKey;
                PositionFormatCount++;
                SetText(positionText, "位置：(" + FormatHundredths(px) + ", " + FormatHundredths(py) + ", " + FormatHundredths(pz) + ") | 状态：" + state);
            }

            var driver = agent.GetComponent<NpcRoutineDriver>();
            if (driver != null && driver.IsBound)
            {
                var needs = driver.CurrentNeeds;
                var fatigue = ToHundredths(needs.Fatigue);
                var social = ToHundredths(needs.Social);
                var needsKey = "MN:" + fatigue + ":" + social;
                if (!string.Equals(_lastNeedsKey, needsKey, StringComparison.Ordinal))
                {
                    _lastNeedsKey = needsKey;
                    NeedsFormatCount++;
                    SetText(needsText, "FATIGUE " + FormatHundredths(fatigue) + " | SOCIAL " + FormatHundredths(social));
                }

                var activity = driver.CurrentActivity.HasValue ? driver.CurrentActivity.Value.ToString() : "IDLE";
                var phase = driver.CurrentPhase.ToString();
                var target = driver.CurrentTarget.HasValue ? driver.CurrentTarget.Value.Value : "-";
                var error = driver.ActivityError.ToString();
                var activityKey = "MA:" + activity + ":" + phase + ":" + target + ":" + error;
                if (!string.Equals(_lastActivityKey, activityKey, StringComparison.Ordinal))
                {
                    _lastActivityKey = activityKey;
                    ActivityFormatCount++;
                    SetText(activityText, "ACTIVITY：" + activity + " | 阶段：" + phase + " | 目标：" + target + " | " + error);
                }
            }
            else
            {
                ApplyUnavailableDetail("M:no-driver", "ACTIVITY：不可用");
            }
        }

        private void RefreshStaticDetail(int staticIndex)
        {
            if (staticResidents == null || staticIndex < 0 || staticIndex >= staticResidents.Length || staticResidents[staticIndex] == null)
            {
                ApplyUnavailableDetail("S:" + staticIndex + ":missing", "位置：不可用");
                return;
            }

            var resident = staticResidents[staticIndex];
            var position = resident.transform.position;
            var px = ToHundredths(position.x);
            var py = ToHundredths(position.y);
            var pz = ToHundredths(position.z);
            var positionKey = "SP:" + staticIndex + ":" + px + ":" + py + ":" + pz;
            if (!string.Equals(_lastPositionKey, positionKey, StringComparison.Ordinal))
            {
                _lastPositionKey = positionKey;
                PositionFormatCount++;
                SetText(positionText, "位置：(" + FormatHundredths(px) + ", " + FormatHundredths(py) + ", " + FormatHundredths(pz) + ") | 状态：STATIC");
            }

            var fatigue = ToHundredths(resident.InitialFatigue);
            var social = ToHundredths(resident.InitialSocial);
            var needsKey = "SN:" + staticIndex + ":" + fatigue + ":" + social;
            if (!string.Equals(_lastNeedsKey, needsKey, StringComparison.Ordinal))
            {
                _lastNeedsKey = needsKey;
                NeedsFormatCount++;
                SetText(needsText, "FATIGUE " + FormatHundredths(fatigue) + " | SOCIAL " + FormatHundredths(social) + " | STATIC");
            }

            const string staticActivityKey = "SA:static";
            if (!string.Equals(_lastActivityKey, staticActivityKey, StringComparison.Ordinal))
            {
                _lastActivityKey = staticActivityKey;
                ActivityFormatCount++;
                SetText(activityText, "ACTIVITY：IDLE / NOT ACTIVE / STATIC");
            }
        }

        private void ApplyUnavailableDetail(string reasonKey, string positionValue)
        {
            if (!string.Equals(_lastPositionKey, reasonKey, StringComparison.Ordinal))
            {
                _lastPositionKey = reasonKey;
                PositionFormatCount++;
                SetText(positionText, positionValue);
            }

            var needsKey = reasonKey + ":needs";
            if (!string.Equals(_lastNeedsKey, needsKey, StringComparison.Ordinal))
            {
                _lastNeedsKey = needsKey;
                NeedsFormatCount++;
                SetText(needsText, "FATIGUE -- | SOCIAL --");
            }

            var activityKey = reasonKey + ":activity";
            if (!string.Equals(_lastActivityKey, activityKey, StringComparison.Ordinal))
            {
                _lastActivityKey = activityKey;
                ActivityFormatCount++;
                SetText(activityText, "ACTIVITY：不可用");
            }
        }

        private static long ToHundredths(float value)
        {
            return (long)Math.Round(value * 100f, MidpointRounding.AwayFromZero);
        }

        private static string FormatHundredths(long value)
        {
            var sign = value < 0 ? "-" : string.Empty;
            var absolute = Math.Abs(value);
            return sign + (absolute / 100).ToString(CultureInfo.InvariantCulture) + "." +
                   (absolute % 100).ToString("00", CultureInfo.InvariantCulture);
        }

        private bool TryGetIdentity(int index, out string displayName, out NpcOccupation occupation,
            out string npcId, out string error)
        {
            displayName = null;
            occupation = default;
            npcId = null;
            error = null;

            if (index == 0)
            {
                var agent = coordinator != null ? coordinator.PrimaryAgent : null;
                if (agent == null || !agent.HasResolvedDefinition)
                {
                    error = agent == null ? "无模拟 NPC" : agent.DefinitionError;
                    return false;
                }

                var definition = agent.Definition;
                displayName = definition.DisplayName;
                occupation = definition.Occupation;
                npcId = definition.Id.Value;
                return true;
            }

            var staticIndex = index - 1;
            if (staticResidents == null || staticIndex < 0 || staticIndex >= staticResidents.Length || staticResidents[staticIndex] == null)
            {
                error = "静态居民缺失";
                return false;
            }

            if (!staticResidents[staticIndex].TryGetDefinition(out var staticDefinition, out error))
            {
                return false;
            }

            displayName = staticDefinition.DisplayName;
            occupation = staticDefinition.Occupation;
            npcId = staticDefinition.Id.Value;
            return true;
        }

        private static string JobZh(NpcOccupation occupation)
        {
            switch (occupation)
            {
                case NpcOccupation.Farmer: return "农夫";
                case NpcOccupation.Blacksmith: return "铁匠";
                case NpcOccupation.Merchant: return "商人";
                case NpcOccupation.TavernKeeper: return "酒馆老板";
                case NpcOccupation.Woodcutter: return "樵夫";
                default: return occupation.ToString();
            }
        }

        private static void SetText(TMP_Text text, string value)
        {
            if (text != null && !string.Equals(text.text, value, StringComparison.Ordinal))
            {
                text.text = value;
            }
        }

    }
}
