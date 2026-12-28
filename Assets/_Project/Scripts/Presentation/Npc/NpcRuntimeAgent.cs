using System.Collections.Generic;
using Hearthvale.Agents;
using Hearthvale.World;
using Hearthvale.Presentation.Navigation;
using UnityEngine;

namespace Hearthvale.Presentation.Npc
{
    [DisallowMultipleComponent]
    public sealed class NpcRuntimeAgent : MonoBehaviour
    {
        private static readonly List<NpcRuntimeAgent> ActiveAgents = new List<NpcRuntimeAgent>();

        [SerializeField] private NpcDefinitionAsset definitionAsset;
        [SerializeField] private CharacterController controller;
        [SerializeField] private NpcMotor motor;
        [SerializeField] private NpcAnimationDriver animationDriver;
        [SerializeField] private NpcNavigationRuntime navigationRuntime;

        private NpcDefinition _definition;
        private string _definitionError;

        public CharacterController Controller => controller;
        public NpcMotor Motor => motor;
        public NpcAnimationDriver AnimationDriver => animationDriver;
        public NpcNavigationRuntime NavigationRuntime => navigationRuntime;
        public NpcId NpcId => _definition?.Id ?? default;
        public NpcDefinition Definition => _definition;
        public string DefinitionError => _definitionError;
        public bool HasResolvedDefinition => _definition != null;
        public bool HasEverPlacedAtInitialAnchor { get; private set; }
        public static IReadOnlyList<NpcRuntimeAgent> Registry => ActiveAgents;

        private void OnEnable()
        {
            if (!ActiveAgents.Contains(this))
            {
                ActiveAgents.Add(this);
            }
        }

        private void OnDisable()
        {
            ActiveAgents.Remove(this);
        }

        public bool TryResolveDefinition(out NpcDefinition definition, out string error)
        {
            if (_definition != null)
            {
                definition = _definition;
                error = null;
                return true;
            }

            if (definitionAsset == null)
            {
                definition = null;
                error = "NpcDefinitionAsset reference is missing.";
                _definitionError = error;
                return false;
            }

            if (!definitionAsset.TryCreateDefinition(out definition, out error))
            {
                _definitionError = error;
                return false;
            }

            _definition = definition;
            _definitionError = null;
            return true;
        }

        public bool TryBindNavigation(
            NpcNavigationConfig config,
            LocationRegistryScene registry,
            VillageNavMeshLoader navMeshLoader,
            WorldBootstrap worldRuntime,
            out string error)
        {
            if (!TryResolveDefinition(out _, out error))
            {
                return false;
            }

            if (navigationRuntime == null || motor == null || animationDriver == null || controller == null)
            {
                error = "NpcRuntimeAgent is missing one or more required runtime references.";
                return false;
            }

            return navigationRuntime.TryBind(this, _definition, config, registry, navMeshLoader, worldRuntime, out error);
        }

        public void MarkPlacedAtInitialAnchor()
        {
            HasEverPlacedAtInitialAnchor = true;
        }
    }
}
