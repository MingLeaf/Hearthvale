using System;

namespace Hearthvale.Agents
{
    public readonly struct NpcId : IEquatable<NpcId>
    {
        private NpcId(string value)
        {
            Value = value;
        }

        public string Value { get; }

        public bool IsEmpty => string.IsNullOrEmpty(Value);

        public static bool TryCreate(string value, out NpcId id, out string error)
        {
            if (!StableId.TryValidate(value, out error))
            {
                id = default;
                return false;
            }

            id = new NpcId(value);
            return true;
        }

        public static NpcId Create(string value)
        {
            if (!TryCreate(value, out var id, out var error))
            {
                throw new ArgumentException(error, nameof(value));
            }

            return id;
        }

        public bool Equals(NpcId other) => string.Equals(Value, other.Value, StringComparison.Ordinal);
        public override bool Equals(object obj) => obj is NpcId other && Equals(other);
        public override int GetHashCode() => Value == null ? 0 : StringComparer.Ordinal.GetHashCode(Value);
        public override string ToString() => Value ?? string.Empty;
        public static bool operator ==(NpcId left, NpcId right) => left.Equals(right);
        public static bool operator !=(NpcId left, NpcId right) => !left.Equals(right);
    }

    public enum NpcOccupation
    {
        Farmer = 0,
        Blacksmith = 1,
        Merchant = 2,
        TavernKeeper = 3,
        Woodcutter = 4
    }

    public sealed class NpcDefinition
    {
        public NpcDefinition(string npcId, string displayName, NpcOccupation occupation, string initialAnchorId,
            NpcPersona persona = null)
        {
            if (!NpcId.TryCreate(npcId, out var parsedNpcId, out var npcError))
            {
                throw new ArgumentException(npcError, nameof(npcId));
            }

            if (string.IsNullOrWhiteSpace(displayName))
            {
                throw new ArgumentException("Display name must not be empty.", nameof(displayName));
            }

            if (!Enum.IsDefined(typeof(NpcOccupation), occupation))
            {
                throw new ArgumentOutOfRangeException(nameof(occupation), occupation, "Unsupported NPC occupation.");
            }

            if (!AnchorId.TryCreate(initialAnchorId, out var parsedAnchorId, out var anchorError))
            {
                throw new ArgumentException(anchorError, nameof(initialAnchorId));
            }

            Persona = persona ?? NpcPersona.DefaultFor(npcId);
            Id = parsedNpcId;
            DisplayName = displayName;
            Occupation = occupation;
            InitialAnchorId = parsedAnchorId;
        }

        public NpcPersona Persona { get; }
        public NpcId Id { get; }
        public string DisplayName { get; }
        public NpcOccupation Occupation { get; }
        public AnchorId InitialAnchorId { get; }
    }
}
