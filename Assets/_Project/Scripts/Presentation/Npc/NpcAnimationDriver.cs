using UnityEngine;

namespace Hearthvale.Presentation.Npc
{
    [DisallowMultipleComponent]
    public sealed class NpcAnimationDriver : MonoBehaviour
    {
        private static readonly int SpeedParameter = Animator.StringToHash("Speed");

        [SerializeField] private Animator animator;
        [SerializeField, Min(0f)] private float speedDamping = 0.08f;

        private float _currentSpeed;
        private float _playbackScale;
        private bool _initialized;

        public bool IsInitialized => _initialized;
        public Animator Animator => animator;
        public float CurrentSpeed => _currentSpeed;
        public float PlaybackScale => _playbackScale;

        public bool TryInitialize(out string error)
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

            if (animator.runtimeAnimatorController == null)
            {
                error = "Animator has no runtime controller.";
                return false;
            }

            if (!HasParameter(animator, "Speed", AnimatorControllerParameterType.Float))
            {
                error = "Animator must expose a Float parameter named 'Speed'.";
                return false;
            }

            if (speedDamping < 0f || float.IsNaN(speedDamping) || float.IsInfinity(speedDamping))
            {
                error = "Animation damping must be finite and non-negative.";
                return false;
            }

            animator.updateMode = AnimatorUpdateMode.Normal;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            animator.applyRootMotion = false;
            animator.speed = 0f;
            animator.SetFloat(SpeedParameter, 0f);
            _currentSpeed = 0f;
            _playbackScale = 0f;
            _initialized = true;
            error = null;
            return true;
        }

        public void TickMoving(float actualHorizontalSpeed, double consumedSimulationSeconds, double unscaledFrameSeconds)
        {
            if (!_initialized || animator == null)
            {
                return;
            }

            if (!TryResolvePlaybackScale(consumedSimulationSeconds, unscaledFrameSeconds, out var playbackScale))
            {
                StopImmediatelyForFailure();
                return;
            }

            _playbackScale = playbackScale;
            animator.speed = _playbackScale;
            _currentSpeed = IsFinitePositive(actualHorizontalSpeed) ? actualHorizontalSpeed : 0f;
            if (_currentSpeed <= 0.01f)
            {
                _currentSpeed = 0f;
                animator.SetFloat(SpeedParameter, 0f);
                return;
            }

            animator.SetFloat(SpeedParameter, _currentSpeed, speedDamping, (float)consumedSimulationSeconds);
        }

        public void TickStopped(double consumedSimulationSeconds, double unscaledFrameSeconds)
        {
            if (!_initialized || animator == null)
            {
                return;
            }

            if (!TryResolvePlaybackScale(consumedSimulationSeconds, unscaledFrameSeconds, out var playbackScale))
            {
                StopImmediatelyForFailure();
                return;
            }

            _playbackScale = playbackScale;
            animator.speed = _playbackScale;
            if (_currentSpeed != 0f || animator.GetFloat(SpeedParameter) != 0f)
            {
                _currentSpeed = 0f;
                animator.SetFloat(SpeedParameter, 0f);
            }
        }

        public void FreezeForPause()
        {
            if (!_initialized || animator == null)
            {
                return;
            }

            _playbackScale = 0f;
            animator.speed = 0f;
        }

        public void StopImmediatelyForFailure()
        {
            _playbackScale = 0f;
            _currentSpeed = 0f;
            if (_initialized && animator != null)
            {
                animator.speed = 0f;
                animator.SetFloat(SpeedParameter, 0f);
            }
        }

        public void ResetSpeed()
        {
            _currentSpeed = 0f;
            _playbackScale = 0f;
            if (_initialized && animator != null)
            {
                animator.speed = 0f;
                animator.SetFloat(SpeedParameter, 0f);
            }
        }

        private static bool TryResolvePlaybackScale(double consumedSimulationSeconds, double unscaledFrameSeconds, out float playbackScale)
        {
            if (!IsFinitePositive(consumedSimulationSeconds) || !IsFinitePositive(unscaledFrameSeconds))
            {
                playbackScale = 0f;
                return false;
            }

            var ratio = consumedSimulationSeconds / unscaledFrameSeconds;
            if (double.IsNaN(ratio) || double.IsInfinity(ratio) || ratio <= 0d || ratio > float.MaxValue)
            {
                playbackScale = 0f;
                return false;
            }

            playbackScale = (float)ratio;
            return true;
        }

        private void OnDisable()
        {
            ResetSpeed();
        }

        private static bool IsFinitePositive(double value)
        {
            return !double.IsNaN(value) && !double.IsInfinity(value) && value > 0d;
        }

        private static bool HasParameter(Animator target, string parameterName, AnimatorControllerParameterType type)
        {
            var parameters = target.parameters;
            for (var index = 0; index < parameters.Length; index++)
            {
                if (parameters[index].name == parameterName && parameters[index].type == type)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
