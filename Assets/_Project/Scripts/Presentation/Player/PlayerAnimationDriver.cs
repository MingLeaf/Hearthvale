using UnityEngine;

namespace Hearthvale.Presentation.Player
{
    [DisallowMultipleComponent]
    public sealed class PlayerAnimationDriver : MonoBehaviour
    {
        private static readonly int SpeedParameter = Animator.StringToHash("Speed");

        [SerializeField] private Animator animator;

        private float _animationDamping;
        private float _currentSpeed;
        private float _playbackScale = 1f;
        private bool _initialized;

        public bool IsInitialized => _initialized;
        public float CurrentSpeed => _currentSpeed;
        public float PlaybackScale => _playbackScale;
        public Animator Animator => animator;

        public bool TryInitialize(PlayerMovementConfig config, out string error)
        {
            if (animator == null)
            {
                animator = GetComponentInChildren<Animator>(true);
            }

            if (animator == null)
            {
                error = "Animator reference is missing.";
                return false;
            }

            if (animator.avatar == null || !animator.avatar.isValid)
            {
                error = "Animator must reference a valid Generic Avatar.";
                return false;
            }

            if (!HasParameter(animator, "Speed", AnimatorControllerParameterType.Float))
            {
                error = "Animator must expose a Float parameter named 'Speed'.";
                return false;
            }

            if (config == null)
            {
                error = "PlayerMovementConfig reference is missing.";
                return false;
            }

            if (!config.TryValidate(out var fieldName, out var configError))
            {
                error = $"PlayerMovementConfig is invalid at '{fieldName}': {configError}";
                return false;
            }

            animator.applyRootMotion = false;
            _animationDamping = config.AnimationDamping;
            _currentSpeed = 0f;
            animator.SetFloat(SpeedParameter, 0f);
            _initialized = true;
            error = null;
            return true;
        }

        public void Tick(float actualHorizontalSpeed, float deltaTime, float simulationTimeScale)
        {
            if (!_initialized || animator == null)
            {
                return;
            }

            _playbackScale = Mathf.Max(0f, simulationTimeScale);
            animator.speed = _playbackScale;
            if (deltaTime <= 0f || _playbackScale <= 0f)
            {
                return;
            }

            _currentSpeed = Mathf.Max(0f, actualHorizontalSpeed);
            animator.SetFloat(SpeedParameter, _currentSpeed, _animationDamping, deltaTime);
        }

        public void SetSimulationTimeScale(float simulationTimeScale)
        {
            _playbackScale = Mathf.Max(0f, simulationTimeScale);
            if (_initialized && animator != null)
            {
                animator.speed = _playbackScale;
            }
        }

        public void ResetSpeed()
        {
            _currentSpeed = 0f;
            _playbackScale = 1f;
            if (_initialized && animator != null)
            {
                animator.speed = 1f;
                animator.SetFloat(SpeedParameter, 0f);
            }
        }

        private void OnDisable()
        {
            ResetSpeed();
        }

        private static bool HasParameter(Animator target, string parameterName, AnimatorControllerParameterType type)
        {
            var parameters = target.parameters;
            for (var index = 0; index < parameters.Length; index++)
            {
                var parameter = parameters[index];
                if (parameter.name == parameterName && parameter.type == type)
                {
                    return true;
                }
            }

            return false;
        }
    }
}