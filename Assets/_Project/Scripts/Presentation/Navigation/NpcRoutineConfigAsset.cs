using System;
using System.Collections.Generic;
using System.Linq;
using Hearthvale.Agents;
using Hearthvale.World;
using UnityEngine;

namespace Hearthvale.Presentation.Navigation
{
    [CreateAssetMenu(menuName = "Hearthvale/NPC Routine Config", fileName = "NpcRoutineConfig")]
    public sealed class NpcRoutineConfigAsset : ScriptableObject
    {
        [Serializable]
        public sealed class ActivityOption
        {
            public NpcActivityKind activity;
            [Range(0, 23)] public int startHour;
            [Range(0, 23)] public int endHour;
            [Range(0, 59)] public int startMinute;
            [Range(0, 59)] public int endMinute;
            public float fatigueRatePerHour;
            public float socialRatePerHour;
            public float baseUtility;
            public float fatigueUtilityWeight;
            public float socialDeficitUtilityWeight;
            public List<string> targetAnchorIds = new List<string>();
            public string fallbackAnchorId;
            public string approachAnchorId;
            public bool enabled = true;
        }

        [SerializeField] private float initialFatigue = 10f;
        [SerializeField] private float initialSocial = 60f;
        [SerializeField] private float leaveEnterFatigueThreshold = 80f;
        [SerializeField] private float leaveReturnFatigueThreshold = 40f;
        [SerializeField] private float maxLeaveAbsenceHours = 4f;
        [SerializeField] private List<ActivityOption> activities = CreateDefaultActivities();

        public IReadOnlyList<ActivityOption> ActivityOptions => activities;

        internal void SetInitialFatigueForTests(float value)
        {
            initialFatigue = value;
        }
        public bool TryCreateDefinition(out NpcNeedsUtilityDefinition definition, out string error)
        {
            if (activities == null)
            {
                definition = null;
                error = "NPC needs utility activities are not serialized.";
                return false;
            }

            var declarations = new NpcActivityOptionDeclaration[activities.Count];
            for (var index = 0; index < activities.Count; index++)
            {
                var activity = activities[index];
                if (activity == null)
                {
                    definition = null;
                    error = $"NPC needs utility activity [{index}] is null.";
                    return false;
                }

                if (activity.targetAnchorIds == null)
                {
                    definition = null;
                    error = $"NPC needs utility activity [{index}] has no target anchor list.";
                    return false;
                }

                declarations[index] = new NpcActivityOptionDeclaration(
                    activity.activity,
                    activity.startHour,
                    activity.endHour,
                    activity.fatigueRatePerHour,
                    activity.socialRatePerHour,
                    activity.baseUtility,
                    activity.fatigueUtilityWeight,
                    activity.socialDeficitUtilityWeight,
                    activity.targetAnchorIds,
                    activity.fallbackAnchorId,
                    activity.approachAnchorId,
                    activity.enabled,
                    activity.startMinute,
                    activity.endMinute);
            }

            var declaration = new NpcNeedsUtilityDeclaration(
                initialFatigue,
                initialSocial,
                leaveEnterFatigueThreshold,
                leaveReturnFatigueThreshold,
                maxLeaveAbsenceHours,
                declarations);

            if (!NpcNeedsUtilityDefinition.TryCreate(declaration, out definition, out var errors))
            {
                definition = null;
                error = string.Join(" | ", errors);
                return false;
            }

            error = null;
            return true;
        }

        public bool TryValidateAnchors(LocationRegistryScene registry, out string error)
        {
            if (!TryCreateDefinition(out _, out var definitionError))
            {
                error = definitionError;
                return false;
            }

            if (registry == null || !registry.IsInitialized)
            {
                error = "LocationRegistryScene is missing or not initialized.";
                return false;
            }

            var missing = new List<string>();
            foreach (var activity in activities)
            {
                if (activity?.targetAnchorIds == null)
                {
                    continue;
                }

                foreach (var target in activity.targetAnchorIds)
                {
                    AddMissingAnchor(registry, target, missing);
                }

                AddMissingAnchor(registry, activity?.fallbackAnchorId, missing);
                AddMissingAnchor(registry, activity?.approachAnchorId, missing);
            }

            if (missing.Count > 0)
            {
                error = "NPC needs utility anchors are missing from LocationRegistry: " +
                        string.Join(", ", missing.Distinct());
                return false;
            }

            error = null;
            return true;
        }

        private static void AddMissingAnchor(
            LocationRegistryScene registry,
            string target,
            List<string> missing)
        {
            if (string.IsNullOrEmpty(target) ||
                !AnchorId.TryCreate(target, out var anchorId, out _) ||
                !registry.TryGetAnchor(anchorId, out _))
            {
                if (!string.IsNullOrEmpty(target))
                {
                    missing.Add(target);
                }
            }
        }

        private static List<ActivityOption> CreateDefaultActivities()
        {
            return new List<ActivityOption>
            {
                new ActivityOption
                {
                    activity = NpcActivityKind.Work,
                    startHour = 8,
                    endHour = 17,
                    fatigueRatePerHour = 8f,
                    socialRatePerHour = -7f,
                    baseUtility = 60f,
                    fatigueUtilityWeight = -20f,
                    socialDeficitUtilityWeight = -10f,
                    targetAnchorIds = new List<string> { "anchor.farm.field_work" }
                },
                new ActivityOption
                {
                    activity = NpcActivityKind.TavernSocial,
                    startHour = 17,
                    endHour = 22,
                    fatigueRatePerHour = 0f,
                    socialRatePerHour = 20f,
                    baseUtility = 20f,
                    fatigueUtilityWeight = 0f,
                    socialDeficitUtilityWeight = 100f,
                    targetAnchorIds = new List<string>
                    {
                        "anchor.tavern.seating_01",
                        "anchor.tavern.seating_02"
                    },
                    fallbackAnchorId = "anchor.tavern.entrance",
                    approachAnchorId = "anchor.tavern.entrance"
                },
                new ActivityOption
                {
                    activity = NpcActivityKind.HomeRest,
                    startHour = 17,
                    endHour = 8,
                    fatigueRatePerHour = -3.5f,
                    socialRatePerHour = 0f,
                    baseUtility = 25f,
                    fatigueUtilityWeight = 15f,
                    socialDeficitUtilityWeight = 0f,
                    targetAnchorIds = new List<string> { "anchor.farm.house_entrance" }
                },
                new ActivityOption
                {
                    activity = NpcActivityKind.LeaveRest,
                    startHour = 8,
                    endHour = 17,
                    fatigueRatePerHour = -20f,
                    socialRatePerHour = 0f,
                    baseUtility = 25f,
                    fatigueUtilityWeight = 100f,
                    socialDeficitUtilityWeight = 0f,
                    targetAnchorIds = new List<string> { "anchor.farm.house_entrance" }
                }
            };
        }
    }
}
