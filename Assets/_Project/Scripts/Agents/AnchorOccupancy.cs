using System;
using System.Collections.Generic;

namespace Hearthvale.Agents
{
    public sealed class AnchorOccupancy
    {
        private readonly Dictionary<AnchorId, NpcId> _owners = new Dictionary<AnchorId, NpcId>();

        public int Count => _owners.Count;

        public bool TryAcquire(AnchorId anchorId, NpcId npcId)
        {
            if (npcId.IsEmpty)
            {
                throw new ArgumentException("NpcId is required.", nameof(npcId));
            }

            if (_owners.TryGetValue(anchorId, out var owner))
            {
                return owner == npcId;
            }

            _owners[anchorId] = npcId;
            return true;
        }

        public bool TryRelease(AnchorId anchorId, NpcId npcId)
        {
            if (!_owners.TryGetValue(anchorId, out var owner) || owner != npcId)
            {
                return false;
            }

            _owners.Remove(anchorId);
            return true;
        }

        public bool TryGetOwner(AnchorId anchorId, out NpcId owner)
        {
            return _owners.TryGetValue(anchorId, out owner);
        }

        public bool IsAvailable(AnchorId anchorId, NpcId npcId)
        {
            return !_owners.TryGetValue(anchorId, out var owner) || owner == npcId;
        }

        public void Clear()
        {
            _owners.Clear();
        }
    }
}
