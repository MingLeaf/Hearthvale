using Hearthvale.Agents;
using Hearthvale.World;
using UnityEngine;

namespace Hearthvale.Presentation.Npc
{
    /// <summary>
    /// Lightweight static resident. Holds a definition + configured initial needs and keeps a looping
    /// Idle animation in sync with the world session pause state. It deliberately owns no
    /// CharacterController/Motor/AnimationDriver/NavigationRuntime/RoutineDriver and never writes its Transform,
    /// consumes simulation delta, or builds a clock.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class NpcStaticResident : MonoBehaviour
    {
        [SerializeField] private NpcDefinitionAsset definitionAsset;
        [SerializeField] private Animator animator;
        [SerializeField] private WorldBootstrap worldRuntime;

        private NpcDefinition _definition;
        private bool _definitionAttempted;

        public NpcDefinitionAsset DefinitionAsset => definitionAsset;
        public bool HasDefinitionAsset => definitionAsset != null;
        public float InitialFatigue => definitionAsset != null ? definitionAsset.InitialFatigue : 10f;
        public float InitialSocial => definitionAsset != null ? definitionAsset.InitialSocial : 60f;
        public Animator Animator => animator;

        public bool TryGetDefinition(out NpcDefinition definition, out string error)
        {
            if (_definitionAttempted)
            {
                definition = _definition;
                error = _definition == null ? "NpcStaticResident definition is unavailable." : null;
                return _definition != null;
            }

            _definitionAttempted = true;
            if (definitionAsset == null)
            {
                _definition = null;
                definition = null;
                error = "NpcDefinitionAsset reference is missing.";
                return false;
            }

            if (!definitionAsset.TryCreateDefinition(out _definition, out error))
            {
                definition = null;
                return false;
            }

            definition = _definition;
            return true;
        }

        public void Configure(NpcDefinitionAsset definition, Animator targetAnimator, WorldBootstrap runtime)
        {
            definitionAsset = definition;
            animator = targetAnimator;
            worldRuntime = runtime;
            _definition = null;
            _definitionAttempted = false;
        }

        private void Awake()
        {
            if (animator == null)
            {
                animator = GetComponentInChildren<Animator>(true);
            }
        }

        private void Update()
        {
            if (animator == null)
            {
                return;
            }

            var paused = false;
            if (worldRuntime != null && worldRuntime.Session != null && !worldRuntime.Session.IsDisposed)
            {
                paused = worldRuntime.Session.IsPaused;
            }

            var targetSpeed = paused ? 0f : 1f;
            if (!Mathf.Approximately(animator.speed, targetSpeed))
            {
                animator.speed = targetSpeed;
            }
        }
    }
}
