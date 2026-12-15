using System;

namespace Hearthvale.Presentation.CameraSystem
{
    public enum CameraMode
    {
        Resident = 0,
        Observer = 1
    }

    public enum CameraTransitionPhase
    {
        StableResident = 0,
        EnteringObserver = 1,
        StableObserver = 2,
        ReturningResident = 3
    }

    public enum CameraTransitionResult
    {
        Completed = 0,
        Blocked = 1
    }

    public sealed class CameraModeStateMachine
    {
        public CameraTransitionPhase Phase { get; private set; } = CameraTransitionPhase.StableResident;

        public bool IsTransitioning =>
            Phase == CameraTransitionPhase.EnteringObserver ||
            Phase == CameraTransitionPhase.ReturningResident;

        public CameraMode CurrentMode =>
            Phase == CameraTransitionPhase.StableObserver || Phase == CameraTransitionPhase.ReturningResident
                ? CameraMode.Observer
                : CameraMode.Resident;

        public bool TryBeginToggle(out CameraMode sourceMode, out CameraMode targetMode)
        {
            sourceMode = CurrentMode;
            targetMode = sourceMode;
            if (IsTransitioning)
            {
                return false;
            }

            if (Phase == CameraTransitionPhase.StableResident)
            {
                Phase = CameraTransitionPhase.EnteringObserver;
                targetMode = CameraMode.Observer;
                return true;
            }

            if (Phase == CameraTransitionPhase.StableObserver)
            {
                Phase = CameraTransitionPhase.ReturningResident;
                targetMode = CameraMode.Resident;
                return true;
            }

            return false;
        }

        public void CompleteTransition()
        {
            if (Phase == CameraTransitionPhase.EnteringObserver)
            {
                Phase = CameraTransitionPhase.StableObserver;
                return;
            }

            if (Phase == CameraTransitionPhase.ReturningResident)
            {
                Phase = CameraTransitionPhase.StableResident;
            }
        }

        public void AbortTransition()
        {
            if (Phase == CameraTransitionPhase.EnteringObserver)
            {
                Phase = CameraTransitionPhase.StableResident;
                return;
            }

            if (Phase == CameraTransitionPhase.ReturningResident)
            {
                Phase = CameraTransitionPhase.StableObserver;
            }
        }

        public void Reset(CameraMode mode = CameraMode.Resident)
        {
            Phase = mode == CameraMode.Observer
                ? CameraTransitionPhase.StableObserver
                : CameraTransitionPhase.StableResident;
        }
    }
}
