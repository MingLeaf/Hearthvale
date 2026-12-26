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
        private const float ObserverLiftEpsilon = 0.001f;
        private const float FocusLiftStep = 0.5f;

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
        private float _observerLift;
        private float _observerLiftVelocity;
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
        public float CurrentObserverLift => _observerLift;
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
            ResetObserverLift();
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
            ResetObserverLift();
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
            ResetObserverLift();
            _transitionStartPosition = transform.position;
            _transitionStartRotation = transform.rotation;
            UpdateTransitionTargetForResident();
            _transitionElapsed = 0f;
            _transitionFinishedReported = false;
        }

        public void AbortToResident()
        {
            _phase = CameraTransitionPhase.StableResident;
            ResetObserverLift();
            _residentVelocity = Vector3.zero;
            _transitionFinishedReported = true;
        }

        public void AbortToObserver(ObserverCameraPose pose)
        {
            _phase = CameraTransitionPhase.StableObserver;
            ResetObserverLift();
            _observerPose = ObserverCameraMath.ClampPose(pose, config);
            _observerZoomTargetDistance = _observerPose.Distance;
            _observerZoomVelocity = 0f;
            _transitionFinishedReported = true;
        }

        public void SetStableObserver(ObserverCameraPose pose)
        {
            _phase = CameraTransitionPhase.StableObserver;
            ResetObserverLift();
            _observerPose = ObserverCameraMath.ClampPose(pose, config);
            _observerZoomTargetDistance = _observerPose.Distance;
            _observerZoomVelocity = 0f;
            _transitionFinishedReported = true;
        }

        /// <summary>
        /// One-shot focus of the stable observer camera onto an external pose (built from a world
        /// point plus the resident framing). Reuses the observer pivot resolution (map bounds +
        /// ground height) and final-position collision validation, lifting within the configured
        /// limit to find a clear camera position. Returns false and leaves the last safe pose
        /// untouched when no clear position exists, so callers can surface the failure reason.
        /// </summary>
        public bool TryFocusObserver(ObserverCameraPose requestedPose, out string failureReason)
        {
            failureReason = null;
            if (!_initialized)
            {
                failureReason = "camera rig is not initialized";
                return false;
            }

            if (_phase != CameraTransitionPhase.StableObserver)
            {
                failureReason = "observer mode is not stable";
                return false;
            }

            var pivot = ResolveObserverPivot(requestedPose.Pivot);
            var targetPose = new ObserverCameraPose(pivot, requestedPose.Yaw, requestedPose.Pitch, requestedPose.Distance);
            if (!ObserverCameraMath.IsFinite(targetPose.CameraPosition))
            {
                failureReason = "focus pose is not finite";
                return false;
            }

            var lift = 0f;
            var position = targetPose.CameraPosition;
            var resolved = false;
            while (lift <= config.ObserverCollisionLiftMaxHeight + ObserverLiftEpsilon)
            {
                position = targetPose.CameraPosition + Vector3.up * lift;
                if (ObserverCameraMath.IsFinite(position) && IsCameraPositionClear(position))
                {
                    resolved = true;
                    break;
                }

                lift += FocusLiftStep;
            }

            if (!resolved)
            {
                failureReason = "no clear observer position within lift limit at focus point";
                return false;
            }

            _observerPose = targetPose;
            _observerZoomTargetDistance = targetPose.Distance;
            _observerZoomVelocity = 0f;
            _observerLift = lift;
            _observerLiftVelocity = 0f;
            var rotation = CalculateObserverRotation(targetPose, position, lift);
            SetCameraTransform(position, rotation);
            return true;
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

            var step = Mathf.Max(0f, deltaTime);
            var pose = _observerPose;
            var planarDirection = ObserverCameraMath.ResolvePlanarDirection(_observerInput.Move, pose.Yaw);
            var speed = config.ObserverPanSpeed * (_observerInput.Boost ? config.ObserverBoostMultiplier : 1f);
            var planarDelta = planarDirection * speed * step;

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
                step);
            if (Mathf.Abs(distance - _observerZoomTargetDistance) <= 0.001f)
            {
                distance = _observerZoomTargetDistance;
                _observerZoomVelocity = 0f;
            }

            var requestedPivot = ResolveObserverPivot(pose.Pivot + planarDelta);
            var requestedPose = new ObserverCameraPose(requestedPivot, yaw, pitch, distance);
            var moved = false;

            if (TryResolveObserverPose(requestedPose, _observerLift, out var candidatePosition, out var candidateRotation, out var blockingContact))
            {
                ApplyObserverPose(requestedPose, candidatePosition, candidateRotation, step);
                moved = true;
            }
            else
            {
                var slideDelta = ObserverCameraMath.SlideAlongWall(planarDelta, blockingContact.Normal);
                if (slideDelta.sqrMagnitude > 0.000001f)
                {
                    var slidPivot = ResolveObserverPivot(pose.Pivot + slideDelta);
                    var slidPose = new ObserverCameraPose(slidPivot, yaw, pitch, distance);
                    if (TryResolveObserverPose(slidPose, _observerLift, out var slidPosition, out var slidRotation, out _))
                    {
                        ApplyObserverPose(slidPose, slidPosition, slidRotation, step);
                        moved = true;
                    }
                }

                if (!moved && TryRaiseObserverLift(pose, requestedPose, blockingContact, step, out var liftedPosition, out var liftedRotation))
                {
                    SetCameraTransform(liftedPosition, liftedRotation);
                }
            }

            _observerInput = default;
        }

        private Vector3 ResolveObserverPivot(Vector3 pivot)
        {
            var clamped = ObserverCameraMath.ClampPivot(
                pivot,
                config.ObserverPivotMinX,
                config.ObserverPivotMaxX,
                config.ObserverPivotMinZ,
                config.ObserverPivotMaxZ,
                config.ObserverMinHeight);
            if (TryResolveGroundHeight(clamped, out var groundHeight))
            {
                clamped.y = Mathf.Max(config.ObserverMinHeight, groundHeight + config.ObserverGroundOffset);
            }

            return clamped;
        }

        private bool TryResolveObserverPose(
            ObserverCameraPose pose,
            float lift,
            out Vector3 position,
            out Quaternion rotation,
            out CameraObstacleContact blocking)
        {
            var clampedLift = Mathf.Clamp(lift, 0f, config.ObserverCollisionLiftMaxHeight);
            position = pose.CameraPosition + Vector3.up * clampedLift;
            rotation = CalculateObserverRotation(pose, position, clampedLift);
            blocking = default(CameraObstacleContact);
            if (!ObserverCameraMath.IsFinite(position))
            {
                return false;
            }

            return TrySweepObserverCamera(transform.position, position, out blocking);
        }

        private static Quaternion CalculateObserverRotation(ObserverCameraPose pose, Vector3 position, float lift)
        {
            if (lift <= ObserverLiftEpsilon)
            {
                return pose.Rotation;
            }

            var look = pose.Pivot - position;
            if (look.sqrMagnitude <= 0.000001f)
            {
                return pose.Rotation;
            }

            return Quaternion.LookRotation(look.normalized, Vector3.up);
        }

        private void ApplyObserverPose(ObserverCameraPose pose, Vector3 position, Quaternion rotation, float deltaTime)
        {
            _observerPose = pose;
            SetCameraTransform(position, rotation);
            RecoverObserverLift(pose, position, deltaTime);
        }

        private void RecoverObserverLift(ObserverCameraPose pose, Vector3 currentPosition, float deltaTime)
        {
            if (_observerLift <= ObserverLiftEpsilon)
            {
                _observerLift = 0f;
                _observerLiftVelocity = 0f;
                return;
            }

            if (_observerLiftVelocity > 0f)
            {
                _observerLiftVelocity = 0f;
            }

            var nextLift = Mathf.SmoothDamp(
                _observerLift,
                0f,
                ref _observerLiftVelocity,
                config.ObserverCollisionLiftSmoothTime,
                Mathf.Infinity,
                Mathf.Max(0f, deltaTime));
            if (nextLift >= _observerLift - 0.0001f)
            {
                return;
            }

            var loweredPosition = pose.CameraPosition + Vector3.up * nextLift;
            if (!ObserverCameraMath.IsFinite(loweredPosition) ||
                !TrySweepObserverCamera(currentPosition, loweredPosition, out _))
            {
                _observerLiftVelocity = 0f;
                return;
            }

            if (nextLift <= ObserverLiftEpsilon)
            {
                nextLift = 0f;
            }

            _observerLift = nextLift;
            var loweredRotation = CalculateObserverRotation(pose, loweredPosition, _observerLift);
            SetCameraTransform(loweredPosition, loweredRotation);
        }

        private bool TryRaiseObserverLift(
            ObserverCameraPose pose,
            ObserverCameraPose requestedPose,
            CameraObstacleContact blocking,
            float deltaTime,
            out Vector3 position,
            out Quaternion rotation)
        {
            position = transform.position;
            rotation = transform.rotation;
            if (blocking.Collider == null)
            {
                return false;
            }

            if (GetPath(blocking.Collider.transform).StartsWith("Village/Environment/Collision/Ground/", StringComparison.Ordinal))
            {
                return false;
            }

            var requiredClearanceY = blocking.Collider.bounds.max.y + config.CameraCollisionRadius + config.CameraCollisionPadding;
            var requiredLift = requiredClearanceY - requestedPose.CameraPosition.y;
            if (requiredLift <= _observerLift + ObserverLiftEpsilon ||
                requiredLift > config.ObserverCollisionLiftMaxHeight + ObserverLiftEpsilon)
            {
                return false;
            }

            if (_observerLiftVelocity < 0f)
            {
                _observerLiftVelocity = 0f;
            }

            var targetLift = Mathf.Min(config.ObserverCollisionLiftMaxHeight, requiredLift);
            var nextLift = Mathf.SmoothDamp(
                _observerLift,
                targetLift,
                ref _observerLiftVelocity,
                config.ObserverCollisionLiftSmoothTime,
                Mathf.Infinity,
                Mathf.Max(0f, deltaTime));
            if (nextLift <= _observerLift + 0.00001f)
            {
                return false;
            }

            var liftedPosition = pose.CameraPosition + Vector3.up * nextLift;
            if (!ObserverCameraMath.IsFinite(liftedPosition) ||
                !TrySweepObserverCamera(transform.position, liftedPosition, out _))
            {
                return false;
            }

            _observerLift = nextLift;
            position = liftedPosition;
            rotation = CalculateObserverRotation(pose, liftedPosition, _observerLift);
            return true;
        }

        private bool TrySweepObserverCamera(Vector3 from, Vector3 to, out CameraObstacleContact blocking)
        {
            blocking = default(CameraObstacleContact);
            if (!ObserverCameraMath.IsFinite(from) || !ObserverCameraMath.IsFinite(to) ||
                !IsCameraPositionClear(from))
            {
                return false;
            }

            var offset = to - from;
            var distance = offset.magnitude;
            if (distance > 0.001f)
            {
                var direction = offset / distance;
                var hitCount = Physics.SphereCastNonAlloc(
                    from,
                    config.CameraCollisionRadius,
                    direction,
                    _hitBuffer,
                    distance,
                    ~0,
                    QueryTriggerInteraction.Ignore);
                if (hitCount >= RaycastHitCapacity)
                {
                    return false;
                }

                var nearest = float.PositiveInfinity;
                var nearestHit = default(RaycastHit);
                for (var index = 0; index < hitCount; index++)
                {
                    var hit = _hitBuffer[index];
                    if (hit.collider == null || !IsObstacleCollider(hit.collider) || hit.distance <= 0.001f)
                    {
                        continue;
                    }

                    if (hit.distance < nearest)
                    {
                        nearest = hit.distance;
                        nearestHit = hit;
                    }
                }

                if (!float.IsPositiveInfinity(nearest))
                {
                    blocking = new CameraObstacleContact(nearestHit.point, nearestHit.normal, nearest, nearestHit.collider);
                    return false;
                }
            }

            return !TryFindObserverOverlap(to, out blocking);
        }

        private bool TryFindObserverOverlap(Vector3 position, out CameraObstacleContact blocking)
        {
            blocking = default(CameraObstacleContact);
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

            var found = false;
            var bestDistanceSq = float.PositiveInfinity;
            var bestPoint = position;
            var bestNormal = Vector3.up;
            Collider bestCollider = null;
            for (var index = 0; index < count; index++)
            {
                var collider = _overlapBuffer[index];
                if (collider == null || !IsObstacleCollider(collider))
                {
                    continue;
                }

                var closest = collider.ClosestPoint(position);
                var toCamera = position - closest;
                var distanceSq = toCamera.sqrMagnitude;
                if (!found || distanceSq < bestDistanceSq)
                {
                    found = true;
                    bestDistanceSq = distanceSq;
                    bestPoint = closest;
                    bestCollider = collider;
                    bestNormal = distanceSq > 0.000001f ? toCamera.normalized : Vector3.up;
                }
            }

            if (!found)
            {
                return false;
            }

            blocking = new CameraObstacleContact(bestPoint, bestNormal, 0f, bestCollider);
            return true;
        }

        private void ResetObserverLift()
        {
            _observerLift = 0f;
            _observerLiftVelocity = 0f;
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

        private struct CameraObstacleContact
        {
            public CameraObstacleContact(Vector3 point, Vector3 normal, float distance, Collider collider)
            {
                Point = point;
                Normal = normal;
                Distance = distance;
                Collider = collider;
            }

            public Vector3 Point { get; }
            public Vector3 Normal { get; }
            public float Distance { get; }
            public Collider Collider { get; }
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
            ResetObserverLift();
            if (occlusionFade != null)
            {
                occlusionFade.ReleaseAll();
            }
        }
    }
}
