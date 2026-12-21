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
        public sealed class RoutinePeriod
        {
            [Range(0, 23)] public int startHour;
            public NpcRoutineIntentKind intent;
            public string targetAnchorId;
        }

        [SerializeField] private List<RoutinePeriod> periods = new List<RoutinePeriod>();

        public IReadOnlyList<RoutinePeriod> Periods => periods;

        public bool TryCreateDefinition(out NpcRoutineDefinition definition, out string error)
        {
            if (periods == null)
            {
                definition = null;
                error = "NPC routine periods are not serialized.";
                return false;
            }

            var declarations = new NpcRoutinePeriodDeclaration[periods.Count];
            for (var index = 0; index < periods.Count; index++)
            {
                var period = periods[index];
                if (period == null)
                {
                    definition = null;
                    error = $"NPC routine period [{index}] is null.";
                    return false;
                }

                declarations[index] = new NpcRoutinePeriodDeclaration(
                    period.startHour,
                    period.intent,
                    period.targetAnchorId);
            }

            if (!NpcRoutineSchedule.TryCreate(declarations, out definition, out var errors))
            {
                error = string.Join(" | ", errors);
                return false;
            }

            error = null;
            return true;
        }

        public bool TryValidateAnchors(LocationRegistryScene registry, out string error)
        {
            if (!TryCreateDefinition(out var definition, out error))
            {
                return false;
            }

            if (registry == null || !registry.IsInitialized)
            {
                error = "LocationRegistryScene is missing or not initialized.";
                return false;
            }

            var missing = new List<string>();
            foreach (var period in definition.Periods)
            {
                if (!period.Intent.TargetAnchorId.HasValue)
                {
                    continue;
                }

                if (!registry.TryGetAnchor(period.Intent.TargetAnchorId.Value, out _))
                {
                    missing.Add(period.Intent.TargetAnchorId.Value.Value);
                }
            }

            if (missing.Count > 0)
            {
                error = "NPC routine targets are missing from LocationRegistry: " + string.Join(", ", missing.Distinct());
                return false;
            }

            error = null;
            return true;
        }
    }
}
