using Hearthvale.Agents;
using UnityEngine;

namespace Hearthvale.Presentation.Npc
{
    [CreateAssetMenu(menuName = "Hearthvale/NPC Definition", fileName = "NpcDefinition")]
    public sealed class NpcDefinitionAsset : ScriptableObject
    {
        [SerializeField] private string npcId = "npc.farmer.mira";
        [SerializeField] private string displayName = "米拉";
        [SerializeField] private NpcOccupation occupation = NpcOccupation.Farmer;
        [SerializeField] private string initialAnchorId = "anchor.farm.field_work";
        [SerializeField, Min(0f)] private float initialFatigue = 10f;
        [SerializeField, Min(0f)] private float initialSocial = 60f;

        public string NpcId => npcId;
        public string DisplayName => displayName;
        public NpcOccupation Occupation => occupation;
        public string InitialAnchorId => initialAnchorId;
        public float InitialFatigue => initialFatigue;
        public float InitialSocial => initialSocial;

        public bool TryCreateDefinition(out NpcDefinition definition, out string error)
        {
            try
            {
                definition = new NpcDefinition(npcId, displayName, occupation, initialAnchorId);
                error = null;
                return true;
            }
            catch (System.Exception exception)
            {
                definition = null;
                error = exception.Message;
                return false;
            }
        }
    }
}
