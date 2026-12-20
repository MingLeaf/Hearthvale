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
