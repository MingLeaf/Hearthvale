using System.Collections.Generic;
using Hearthvale.Agents;
using Hearthvale.Presentation.Navigation;
using UnityEngine;

namespace Hearthvale.Presentation.Npc
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CharacterController))]
    public sealed class NpcMotor : MonoBehaviour
    {
        [SerializeField] private CharacterController controller;

        private NpcNavigationConfig _config;
        private float _verticalVelocity;
        private float _actualHorizontalSpeed;
        private bool _grounded;
        private bool _configured;
        private readonly List<ControllerColliderHit> _substepHits = new List<ControllerColliderHit>(8);
        private Vector3 _substepHorizontalDisplacement;
        private Collider _lastCollisionCollider;

        public CharacterController Controller => controller;
        public bool IsConfigured => _configured;
        public bool IsGrounded => _grounded;
        public float ActualHorizontalSpeed => _actualHorizontalSpeed;
        public Collider LastCollisionCollider => _lastCollisionCollider;

        public bool TryConfigure(CharacterController targetController, NpcNavigationConfig config, out string error)
        {
            controller = targetController != null ? targetController : GetComponent<CharacterController>();
            if (controller == null)
            {
                error = "CharacterController reference is missing.";
                return false;
            }

            if (config == null)
            {
                error = "NpcNavigationConfig reference is missing.";
                return false;
            }

            if (!config.TryValidate(out var configError))
            {
                error = configError;
                return false;
            }

            _config = config;
            controller.enabled = true;
            controller.height = config.ControllerHeight;
            controller.radius = config.ControllerRadius;
            controller.center = Vector3.up * config.ControllerCenterY;
            controller.stepOffset = config.StepOffset;
            controller.slopeLimit = config.SlopeLimit;
            controller.skinWidth = config.SkinWidth;
            controller.minMoveDistance = 0f;
            ResetMotion();
            _configured = true;
            error = null;
            return true;
        }

        public void PlaceAtValidatedPosition(Vector3 position, float yawDegrees)
        {
            if (!_configured || controller == null)
            {
                return;
            }

            controller.enabled = false;
            transform.SetPositionAndRotation(position, Quaternion.Euler(0f, NpcHeading.NormalizeYawDegrees(yawDegrees), 0f));
            controller.enabled = true;
            ResetMotion();
            controller.Move(Vector3.down * 0.01f);
            _grounded = controller.isGrounded;
        }

        public Vector3 MoveSubstep(Vector3 horizontalDisplacement, float stepSeconds, out Collider collisionCollider)
        {
            collisionCollider = null;
            if (!_configured || controller == null || !controller.enabled || stepSeconds <= 0f ||
                float.IsNaN(stepSeconds) || float.IsInfinity(stepSeconds))
            {
                _actualHorizontalSpeed = 0f;
                return Vector3.zero;
            }

            if (controller.isGrounded && _verticalVelocity <= 0f)
            {
                _verticalVelocity = _config.GroundedVerticalSpeed;
            }
            else
            {
                _verticalVelocity += _config.Gravity * stepSeconds;
            }

            var before = transform.position;
            _substepHits.Clear();
            _substepHorizontalDisplacement = horizontalDisplacement;
            controller.Move(horizontalDisplacement + Vector3.up * (_verticalVelocity * stepSeconds));
            _lastCollisionCollider = SelectMostBlockingCollider();
            collisionCollider = _lastCollisionCollider;
            var displacement = transform.position - before;
            displacement.y = 0f;
            _grounded = controller.isGrounded;
            if (_grounded && _verticalVelocity < 0f)
            {
                _verticalVelocity = _config.GroundedVerticalSpeed;
            }

            _actualHorizontalSpeed = displacement.magnitude / Mathf.Max(stepSeconds, 0.0001f);
            return displacement;
        }

        public float RotateTowardsYaw(float targetYawDegrees, float maxDeltaDegrees)
        {
            var currentYaw = transform.eulerAngles.y;
            var nextYaw = NpcHeading.MoveTowardsYaw(currentYaw, targetYawDegrees, maxDeltaDegrees);
            transform.rotation = Quaternion.Euler(0f, nextYaw, 0f);
            return nextYaw;
        }

        public void StopHorizontalImmediately()
        {
            _actualHorizontalSpeed = 0f;
        }

        public void ResetMotion()
        {
            _verticalVelocity = 0f;
            _actualHorizontalSpeed = 0f;
            _lastCollisionCollider = null;
            _substepHits.Clear();
            _substepHorizontalDisplacement = Vector3.zero;
            _grounded = controller != null && controller.enabled && controller.isGrounded;
        }

        private void OnControllerColliderHit(ControllerColliderHit hit)
        {
            if (hit != null && hit.collider != null && hit.gameObject != gameObject)
            {
                _substepHits.Add(hit);
            }
        }

        private Collider SelectMostBlockingCollider()
        {
            var direction = _substepHorizontalDisplacement;
            direction.y = 0f;
            var magnitude = direction.magnitude;
            if (magnitude <= 0.000001f)
            {
                return _substepHits.Count > 0 ? _substepHits[_substepHits.Count - 1].collider : null;
            }

            direction /= magnitude;
            Collider best = null;
            var bestScore = 0f;
            for (var index = 0; index < _substepHits.Count; index++)
            {
                var hit = _substepHits[index];
                var horizontalNormal = hit.normal;
                horizontalNormal.y = 0f;
                var horizontalMagnitude = horizontalNormal.magnitude;
                if (horizontalMagnitude <= 0.0001f)
                {
                    continue;
                }

                var opposing = Mathf.Max(0f, -Vector3.Dot(horizontalNormal / horizontalMagnitude, direction));
                var verticalShare = Mathf.Clamp01(Mathf.Abs(hit.normal.y));
                var score = opposing * (1f - verticalShare);
                if (score > bestScore)
                {
                    bestScore = score;
                    best = hit.collider;
                }
            }

            return best;
        }
    }
}
