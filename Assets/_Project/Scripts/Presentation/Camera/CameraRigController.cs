using System;
using UnityEngine;

namespace Hearthvale.Presentation.CameraSystem
{
    [DisallowMultipleComponent]
    public sealed class CameraRigController : MonoBehaviour
    {
        private const int RaycastHitCapacity = 64;
        private const int OverlapCapacity = 24;
        private const float GroundProbeTop = 120f;
        private const float GroundProbeDistance = 240f;

        [SerializeField] private UnityEngine.Camera targetCamera;
        [SerializeField] private Transform followTarget;
        [SerializeField] private CameraSystemConfig config;
        [SerializeField] private CameraOcclusionFade occlusionFade;

        private readonly RaycastHit[] _hitBuffer = new RaycastHit[RaycastHitCapacity];
        private readonly Collider[] _overlapBuffer = new Collider[OverlapCapacity];

        private CameraTransitionPhase _phase = CameraTransitionPhase.StableResident;
        private ObserverCameraPose _observerPose;
        private ObserverCameraInput _observerInput;
        private float _observerZoomTargetDistance;
        private float _observerZoomVelocity;
        private Vector3 _residentVelocity;
        private Vector3 _transitionStartPosition;
        private Quaternion _transitionStartRotation;
        private Vector3 _transitionTargetPosition;
        private Quaternion _transitionTargetRotation;
        private Vector3 _lastSafeCameraPosition;
        private float _transitionElapsed;
        private bool _hasLastSafeCameraPosition;
        private bool _initialized;
        private bool _transitionFinishedReported;

        public event Action<CameraTransitionResult> TransitionFinished;

        public bool IsInitialized => _initialized;
        public CameraTransitionPhase Phase => _phase;
        public ObserverCameraPose CurrentObserverPose => _observerPose;
        public CameraSystemConfig Config => config;
        public UnityEngine.Camera TargetCamera => targetCamera;
        public string InitializationError { get; private set; }

        public bool TryInitialize(CameraSystemConfig cameraConfig, Transform target, out string error)
        {
            config = cameraConfig;
            followTarget = target;
            if (targetCamera == null)
            {
                targetCamera = GetComponent<UnityEngine.Camera>();
            }

            if (occlusionFade == null)
            {
                occlusionFade = GetComponent<CameraOcclusionFade>();
            }

            if (config == null)
            {
                return Fail("config", "CameraSystemConfig reference is missing.", out error);
            }

            if (!config.TryValidate(out var fieldName, out var message))
            {
                return Fail(fieldName, message, out error);
            }

            if (targetCamera == null)
            {
                return Fail("targetCamera", "Main Camera reference is missing.", out error);
            }

            if (followTarget == null)
            {
                return Fail("followTarget", "Player follow target is missing.", out error);
            }

            if (occlusionFade != null && !occlusionFade.TryInitialize(config, followTarget, out var fadeError))
            {
                return Fail("occlusionFade", fadeError, out error);
            }

            targetCamera.fieldOfView = config.FieldOfView;
            targetCamera.nearClipPlane = config.NearClipPlane;
            targetCamera.farClipPlane = config.FarClipPlane;
            _initialized = true;
            InitializationError = null;
            ApplyResidentImmediate();
            error = null;
            return true;
        }

        public void SetObserverInput(ObserverCameraInput input)
        {
            _observerInput = input;
        }

        public void ApplyResidentImmediate()
        {
            if (!_initialized)
            {
                return;
            }

            _phase = CameraTransitionPhase.StableResident;
            _residentVelocity = Vector3.zero;
            var followPoint = GetResidentFollowPoint();
            var desired = followPoint + config.ResidentWorldOffset;
            var safe = ResolveSafeCameraTarget(followPoint, desired);
            SetCameraTransform(safe, config.ResidentRotation);
            if (IsCameraPositionClear(safe))
            {
                _lastSafeCameraPosition = safe;
                _hasLastSafeCameraPosition = true;
            }
        }

        public void BeginEnteringObserver(ObserverCameraPose targetPose)
        {
            if (!_initialized)
            {
                return;
            }

            _phase = CameraTransitionPhase.EnteringObserver;
            _observerPose = ObserverCameraMath.ClampPose(targetPose, config);
            _observerZoomTargetDistance = _observerPose.Distance;
            _observerZoomVelocity = 0f;
            _transitionStartPosition = transform.position;
            _transitionStartRotation = transform.rotation;
            _transitionTargetPosition = ResolveSafeCameraTarget(_observerPose.Pivot, _observerPose.CameraPosition);
            _transitionTargetRotation = _observerPose.Rotation;
            _transitionElapsed = 0f;
            _transitionFinishedReported = false;
        }

        public void BeginReturningResident()
        {
            if (!_initialized)
            {
                return;
            }

            _phase = CameraTransitionPhase.ReturningResident;
            _transitionStartPosition = transform.position;
            _transitionStartRotation = transform.rotation;
            UpdateTransitionTargetForResident();
            _transitionElapsed = 0f;
            _transitionFinishedReported = false;
        }

        public void AbortToResident()
        {
            _phase = CameraTransitionPhase.StableResident;
            _residentVelocity = Vector3.zero;
            _transitionFinishedReported = true;
        }

        public void AbortToObserver(ObserverCameraPose pose)
        {
            _phase = CameraTransitionPhase.StableObserver;
            _observerPose = ObserverCameraMath.ClampPose(pose, config);
            _observerZoomTargetDistance = _observerPose.Distance;
            _observerZoomVelocity = 0f;
            _transitionFinishedReported = true;
        }

        public void SetStableObserver(ObserverCameraPose pose)
        {
            _phase = CameraTransitionPhase.StableObserver;
            _observerPose = ObserverCameraMath.ClampPose(pose, config);
            _observerZoomTargetDistance = _observerPose.Distance;
            _observerZoomVelocity = 0f;
            _transitionFinishedReported = true;
        }

        public void ReleaseFadeMaterials()
        {
            if (occlusionFade != null)
            {
                occlusionFade.ReleaseAll();
            }
        }

        private void LateUpdate()
        {
            if (!_initialized)
            {
                return;
            }

            var deltaTime = Time.unscaledDeltaTime;
            switch (_phase)
            {
                case CameraTransitionPhase.StableResident:
                    TickResident(deltaTime);
                    break;
                case CameraTransitionPhase.StableObserver:
                    TickObserver(deltaTime);
                    break;
                case CameraTransitionPhase.EnteringObserver:
                case CameraTransitionPhase.ReturningResident:
                    TickTransition(deltaTime);
                    break;
            }
        }

        private void TickResident(float deltaTime)
        {
            var followPoint = GetResidentFollowPoint();
            var desired = followPoint + config.ResidentWorldOffset;
            var safeTarget = ResolveSafeCameraTarget(followPoint, desired);
            var currentFollowDistance = Vector3.Distance(transform.position, followPoint);
            var targetFollowDistance = Vector3.Distance(safeTarget, followPoint);
            var smoothTime = targetFollowDistance > currentFollowDistance + 0.05f
                ? config.CameraRecoverySmoothTime
                : config.ResidentFollowSmoothTime;
            var smooth = Vector3.SmoothDamp(
                transform.position,
                safeTarget,
                ref _residentVelocity,
                smoothTime,
                Mathf.Infinity,
                deltaTime);
            var safe = ClampCameraMotion(transform.position, smooth);
            SetCameraTransform(safe, config.ResidentRotation);

            if (occlusionFade != null)
            {
                occlusionFade.Tick(
                    safe,
                    followTarget.position + Vector3.up * config.HeadProbeHeight,
                    followTarget.position + Vector3.up * config.TorsoProbeHeight,
                    deltaTime);
            }
        }

        private void TickObserver(float deltaTime)
        {
            if (occlusionFade != null)
            {
                occlusionFade.ReleaseAll();
            }

            var pose = _observerPose;
            var planarDirection = ObserverCameraMath.ResolvePlanarDirection(_observerInput.Move, pose.Yaw);
            var speed = config.ObserverPanSpeed * (_observerInput.Boost ? config.ObserverBoostMultiplier : 1f);
            var pivot = pose.Pivot + planarDirection * speed * Mathf.Max(0f, deltaTime);

            var yaw = ObserverCameraMath.WrapYaw(pose.Yaw + _observerInput.RotateDelta.x * config.ObserverRotateDegreesPerPixel);
            var pitch = ObserverCameraMath.ClampPitch(
                pose.Pitch - _observerInput.RotateDelta.y * config.ObserverRotateDegreesPerPixel,
                config.ObserverMinPitch,
                config.ObserverMaxPitch);
            if (Mathf.Abs(_observerInput.ZoomDelta) > 0.0001f)
            {
                _observerZoomTargetDistance = ObserverCameraMath.ClampDistance(
                    _observerZoomTargetDistance * Mathf.Exp(
                        -_observerInput.ZoomDelta * config.ObserverZoomSensitivity),
                    config.ObserverMinDistance,
                    config.ObserverMaxDistance);
            }

            var distance = Mathf.SmoothDamp(
                pose.Distance,
                _observerZoomTargetDistance,
                ref _observerZoomVelocity,
                config.ObserverZoomSmoothTime,
                Mathf.Infinity,
                Mathf.Max(0f, deltaTime));
            if (Mathf.Abs(distance - _observerZoomTargetDistance) <= 0.001f)
            {
                distance = _observerZoomTargetDistance;
                _observerZoomVelocity = 0f;
            }

            pivot = ObserverCameraMath.ClampPivot(
                pivot,
                config.ObserverPivotMinX,
                config.ObserverPivotMaxX,
                config.ObserverPivotMinZ,
                config.ObserverPivotMaxZ,
                config.ObserverMinHeight);
            if (TryResolveGroundHeight(pivot, out var groundHeight))
            {
                pivot.y = Mathf.Max(config.ObserverMinHeight, groundHeight + config.ObserverGroundOffset);
            }

            _observerPose = new ObserverCameraPose(pivot, yaw, pitch, distance);
            var desired = _observerPose.CameraPosition;
            var safeTarget = ResolveSafeCameraTarget(_observerPose.Pivot, desired);
            var safe = ClampCameraMotion(transform.position, safeTarget);
            SetCameraTransform(safe, _observerPose.Rotation);
            _observerInput = default;
        }

        private void TickTransition(float deltaTime)
        {
            if (occlusionFade != null)
            {
                occlusionFade.ReleaseAll();
            }

            _transitionElapsed += Mathf.Max(0f, deltaTime);
            if (_phase == CameraTransitionPhase.ReturningResident)
            {
                UpdateTransitionTargetForResident();
            }
            else
            {
                _transitionTargetPosition = ResolveSafeCameraTarget(_observerPose.Pivot, _observerPose.CameraPosition);
                _transitionTargetRotation = _observerPose.Rotation;
            }

            var normalized = _transitionElapsed / config.TransitionDuration;
            var eased = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(normalized));
            var interpolated = Vector3.Lerp(_transitionStartPosition, _transitionTargetPosition, eased);
            var safe = ClampCameraMotion(transform.position, interpolated);
            var rotation = Quaternion.Slerp(_transitionStartRotation, _transitionTargetRotation, eased);
            SetCameraTransform(safe, rotation);

            var arrived = Vector3.Distance(safe, _transitionTargetPosition) <= config.ArrivalTolerance &&
                          Quaternion.Angle(rotation, _transitionTargetRotation) <= 1f;
            if (normalized >= 1f && arrived)
            {
                SetCameraTransform(_transitionTargetPosition, _transitionTargetRotation);
                FinishTransition(CameraTransitionResult.Completed);
                return;
            }

            if (_transitionElapsed >= config.BlockedHardLimit)
            {
                FinishTransition(CameraTransitionResult.Blocked);
            }
        }

        private void FinishTransition(CameraTransitionResult result)
        {
            if (_transitionFinishedReported)
            {
                return;
            }

            _transitionFinishedReported = true;
            if (result == CameraTransitionResult.Completed)
            {
                _phase = _phase == CameraTransitionPhase.EnteringObserver
                    ? CameraTransitionPhase.StableObserver
                    : CameraTransitionPhase.StableResident;
            }

            TransitionFinished?.Invoke(result);
        }

        private void UpdateTransitionTargetForResident()
        {
            var followPoint = GetResidentFollowPoint();
            var desired = followPoint + config.ResidentWorldOffset;
            _transitionTargetPosition = ResolveSafeCameraTarget(followPoint, desired);
            _transitionTargetRotation = config.ResidentRotation;
        }

        private Vector3 GetResidentFollowPoint()
        {
            return followTarget == null ? transform.position : followTarget.position + Vector3.up * config.ResidentFollowHeight;
        }

        private Vector3 ResolveSafeCameraTarget(Vector3 anchor, Vector3 desired)
        {
            var offset = desired - anchor;
            var distance = offset.magnitude;
            if (distance <= 0.001f)
            {
                return anchor;
            }

            var direction = offset / distance;
            if (IsCameraPositionClear(desired))
            {
                return ClampCameraMotion(transform.position, desired);
            }

            var hitCount = Physics.SphereCastNonAlloc(
                anchor,
                config.CameraCollisionRadius,
                direction,
                _hitBuffer,
                distance,
                ~0,
                QueryTriggerInteraction.Ignore);
            if (hitCount >= RaycastHitCapacity)
            {
                return _hasLastSafeCameraPosition ? _lastSafeCameraPosition : anchor;
            }

            var nearest = float.PositiveInfinity;
            for (var index = 0; index < hitCount; index++)
            {
                var hit = _hitBuffer[index];
                if (hit.collider == null || !IsObstacleCollider(hit.collider))
                {
                    continue;
                }

                nearest = Mathf.Min(nearest, hit.distance);
            }

            if (float.IsPositiveInfinity(nearest))
            {
                return desired;
            }

            var safeDistance = Mathf.Max(0f, nearest - config.CameraCollisionPadding);
            var safe = anchor + direction * safeDistance;
            return ClampCameraMotion(transform.position, safe);
        }

        private Vector3 ClampCameraMotion(Vector3 current, Vector3 desired)
        {
            if (IsCameraPositionObstructed(current))
            {
                if (_hasLastSafeCameraPosition && IsCameraPositionClear(_lastSafeCameraPosition))
                {
                    return _lastSafeCameraPosition;
                }

                // If the camera starts a frame inside geometry before a safe sample exists,
                // prefer the resolved target over remaining indefinitely embedded in it.
                if (IsCameraPositionClear(desired))
                {
                    return desired;
                }

                return current;
            }

            var offset = desired - current;
            var distance = offset.magnitude;
            if (distance <= 0.001f)
            {
                return current;
            }

            var direction = offset / distance;
            var hitCount = Physics.SphereCastNonAlloc(
                current,
                config.CameraCollisionRadius,
                direction,
                _hitBuffer,
                distance,
                ~0,
                QueryTriggerInteraction.Ignore);
            if (hitCount >= RaycastHitCapacity)
            {
                return current;
            }

            var nearest = float.PositiveInfinity;
            for (var index = 0; index < hitCount; index++)
            {
                var hit = _hitBuffer[index];
                if (hit.collider == null || !IsObstacleCollider(hit.collider))
                {
                    continue;
                }

                nearest = Mathf.Min(nearest, hit.distance);
            }

            if (float.IsPositiveInfinity(nearest))
            {
                return desired;
            }

            var safeDistance = Mathf.Max(0f, nearest - config.CameraCollisionPadding);
            return current + direction * safeDistance;
        }

        private bool IsCameraPositionObstructed(Vector3 position)
        {
            var count = Physics.OverlapSphereNonAlloc(
                position,
                config.CameraCollisionRadius,
                _overlapBuffer,
                ~0,
                QueryTriggerInteraction.Ignore);
            if (count >= OverlapCapacity)
            {
                return true;
            }

            for (var index = 0; index < count; index++)
            {
                var collider = _overlapBuffer[index];
                if (collider != null && IsObstacleCollider(collider))
                {
                    return true;
                }
            }

            return false;
        }

        private bool IsCameraPositionClear(Vector3 position)
        {
            return !IsCameraPositionObstructed(position);
        }

        private bool IsObstacleCollider(Collider collider)
        {
            if (collider == null || collider.isTrigger)
            {
                return false;
            }

            if (followTarget != null && collider.transform.IsChildOf(followTarget))
            {
                return false;
            }

            var path = GetPath(collider.transform);
            return path.StartsWith("Village/Environment/Collision/Ground/", StringComparison.Ordinal) ||
                   path.StartsWith("Village/Environment/Collision/Trees/", StringComparison.Ordinal) ||
                   path.StartsWith("Village/Environment/Collision/LargeObstacles/", StringComparison.Ordinal) ||
                   path.StartsWith("Village/Environment/Collision/Bridges/", StringComparison.Ordinal) ||
                   path.StartsWith("Village/Environment/Collision/Cliffs/", StringComparison.Ordinal) ||
                   path.Contains("/Collision/Buildings/", StringComparison.Ordinal) ||
                   path.Contains("/Collision/Props/", StringComparison.Ordinal);
        }

        private bool TryResolveGroundHeight(Vector3 pivot, out float height)
        {
            var origin = new Vector3(pivot.x, GroundProbeTop, pivot.z);
            var count = Physics.RaycastNonAlloc(
                origin,
                Vector3.down,
                _hitBuffer,
                GroundProbeDistance,
                ~0,
                QueryTriggerInteraction.Ignore);
            var best = float.NegativeInfinity;
            for (var index = 0; index < count; index++)
            {
                var hit = _hitBuffer[index];
                if (hit.collider == null)
                {
                    continue;
                }

                var path = GetPath(hit.collider.transform);
                if (path.StartsWith("Village/Environment/Collision/Ground/", StringComparison.Ordinal) ||
                    path.StartsWith("Village/Environment/Collision/Paths/", StringComparison.Ordinal) ||
                    path.StartsWith("Village/Environment/Collision/Bridges/", StringComparison.Ordinal))
                {
                    best = Mathf.Max(best, hit.point.y);
                }
            }

            height = best;
            return !float.IsNegativeInfinity(best);
        }

        private void SetCameraTransform(Vector3 position, Quaternion rotation)
        {
            transform.SetPositionAndRotation(position, rotation);
            if (IsCameraPositionClear(position))
            {
                _lastSafeCameraPosition = position;
                _hasLastSafeCameraPosition = true;
            }
        }

        private static string GetPath(Transform transform)
        {
            var path = transform.name;
            while (transform.parent != null)
            {
                transform = transform.parent;
                path = transform.name + "/" + path;
            }

            return path;
        }

        private bool Fail(string fieldName, string message, out string error)
        {
            InitializationError = fieldName + ": " + message;
            error = InitializationError;
            _initialized = false;
            return false;
        }

        private void OnDisable()
        {
            if (occlusionFade != null)
            {
                occlusionFade.ReleaseAll();
            }
        }
    }
}
