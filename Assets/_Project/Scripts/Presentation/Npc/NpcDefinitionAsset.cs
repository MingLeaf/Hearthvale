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
        [SerializeField] private string personality;
        [SerializeField] private string[] likes;
        [SerializeField] private string[] dislikes;
        [SerializeField] private string speechStyle;
        [SerializeField] private string[] traits;
        [SerializeField] private int playerInitialAffinity;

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
                var legacy = playerInitialAffinity == 0 && string.IsNullOrEmpty(personality) &&
                    string.IsNullOrEmpty(speechStyle) && (likes == null || likes.Length == 0) &&
                    (dislikes == null || dislikes.Length == 0) && (traits == null || traits.Length == 0);
                var persona = legacy ? NpcPersona.DefaultFor(npcId) :
                    new NpcPersona(personality, likes, dislikes, speechStyle, traits, playerInitialAffinity);
                definition = new NpcDefinition(npcId, displayName, occupation, initialAnchorId, persona);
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
