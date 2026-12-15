using System;
using System.IO;
using System.Reflection;
using Hearthvale.Presentation.CameraSystem;
using Hearthvale.Presentation.Player;
using UnityEditor;
using UnityEngine;

namespace Hearthvale.Editor.CameraSystem
{
    public static class CameraSystemEvidenceCapture
    {
        private const string ActiveSessionKey = "Hearthvale.CameraSystemEvidenceCapture.Active";
        private const string EvidenceDirectory = "docs/evidence/phase1-camera-system/screenshots";
        private static int _step;
        private static string _pendingCapturePath;
        private static long _pendingCaptureSize = -1;
        private static double _pendingCaptureStableAt;
        private static double _stepStartedAt;
        private static CameraSystemController _controller;
        private static float _originalTransitionDuration;
        private static float _originalBlockedHardLimit;

        [MenuItem("Tools/Hearthvale/Camera/Capture Camera System Evidence")]
        public static void StartCapture()
        {
            SessionState.SetBool(ActiveSessionKey, true);
            _step = 0;
            if (!Application.isPlaying)
            {
                EditorApplication.isPlaying = true;
            }
        }

        [InitializeOnLoadMethod]
        private static void RegisterUpdate()
        {
            EditorApplication.update -= Tick;
            EditorApplication.update += Tick;
        }

        private static void Tick()
        {
            if (!SessionState.GetBool(ActiveSessionKey, false))
            {
                return;
            }

            if (!Application.isPlaying)
            {
                if (_controller == null)
                {
                    EditorApplication.isPlaying = true;
                }
                return;
            }

            if (_controller == null)
            {
                _controller = UnityEngine.Object.FindObjectOfType<CameraSystemController>();
                if (_controller == null || !_controller.IsInitialized)
                {
                    return;
                }

                var config = _controller.Rig.Config;
                _originalTransitionDuration = ReadFloat(config, "transitionDuration");
                _originalBlockedHardLimit = ReadFloat(config, "blockedHardLimit");
                _stepStartedAt = EditorApplication.timeSinceStartup;
            }

            if (!string.IsNullOrEmpty(_pendingCapturePath))
            {
                if (!File.Exists(_pendingCapturePath))
                {
                    return;
                }

                var captureSize = new FileInfo(_pendingCapturePath).Length;
                if (captureSize < 1024 || captureSize != _pendingCaptureSize)
                {
                    _pendingCaptureSize = captureSize;
                    _pendingCaptureStableAt = EditorApplication.timeSinceStartup;
                    return;
                }

                if (EditorApplication.timeSinceStartup - _pendingCaptureStableAt < 0.25d)
                {
                    return;
                }

                _pendingCapturePath = null;
                _pendingCaptureSize = -1;
                _stepStartedAt = EditorApplication.timeSinceStartup;
            }


            switch (_step)
            {
                case 0:
                    if (Elapsed() < 1.5d)
                    {
                        return;
                    }

                    Capture("resident-mode.png");
                    NextStep(0.5d);
                    break;

                case 1:
                    if (Elapsed() < 0.5d)
                    {
                        return;
                    }

                    WriteFloat(_controller.Rig.Config, "transitionDuration", 4f);
                    WriteFloat(_controller.Rig.Config, "blockedHardLimit", 5f);
                    if (!_controller.RequestToggle())
                    {
                        FinishWithError("Failed to begin resident-to-observer transition.");
                        return;
                    }

                    NextStep(0.9d);
                    break;

                case 2:
                    if (Elapsed() < 0.9d)
                    {
                        return;
                    }

                    Capture("transition-mid.png");
                    NextStep(0.5d);
                    break;

                case 3:
                    if (_controller.Phase == CameraTransitionPhase.StableObserver)
                    {
                        Capture("observer-overview.png");
                        NextStep(0.5d);
                        return;
                    }

                    if (Elapsed() > 6d)
                    {
                        FinishWithError("Observer transition did not complete.");
                    }
                    break;

                case 4:
                    if (Elapsed() < 0.5d)
                    {
                        return;
                    }

                    var player = UnityEngine.Object.FindObjectOfType<PlayerController>();
                    if (player == null)
                    {
                        FinishWithError("Player is missing.");
                        return;
                    }

                    _controller.Rig.SetStableObserver(new ObserverCameraPose(
                        player.transform.position + Vector3.up * 2f,
                        320f,
                        50f,
                        35f));
                    Capture("observer-local.png");
                    NextStep(0.5d);
                    break;

                case 5:
                    if (Elapsed() < 0.5d)
                    {
                        return;
                    }

                    WriteFloat(_controller.Rig.Config, "transitionDuration", 0.9f);
                    WriteFloat(_controller.Rig.Config, "blockedHardLimit", 2.5f);
                    if (!_controller.RequestToggle())
                    {
                        FinishWithError("Failed to begin observer-to-resident transition.");
                        return;
                    }

                    NextStep(0d);
                    break;

                case 6:
                    if (_controller.Phase != CameraTransitionPhase.StableResident)
                    {
                        if (Elapsed() > 3d)
                        {
                            FinishWithError("Resident transition did not complete.");
                        }
                        return;
                    }

                    Capture("resident-return.png");
                    NextStep(0.5d);
                    break;

                case 7:
                    if (Elapsed() < 0.5d)
                    {
                        return;
                    }

                    RestoreConfiguration();
                    SessionState.SetBool(ActiveSessionKey, false);
                    Debug.Log("[CameraSystemEvidenceCapture] Evidence captured under " + EvidenceDirectory + ".");
                    EditorApplication.isPlaying = false;
                    break;
            }
        }

        private static void NextStep(double delaySeconds)
        {
            _step++;
            _stepStartedAt = EditorApplication.timeSinceStartup;
        }

        private static double Elapsed()
        {
            return EditorApplication.timeSinceStartup - _stepStartedAt;
        }

        private static void Capture(string fileName)
        {
            var projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            var outputDirectory = Path.Combine(projectRoot, EvidenceDirectory);
            Directory.CreateDirectory(outputDirectory);
            _pendingCapturePath = Path.Combine(outputDirectory, fileName);
            _pendingCaptureSize = -1;
            _pendingCaptureStableAt = EditorApplication.timeSinceStartup;
            if (File.Exists(_pendingCapturePath))
            {
                File.Delete(_pendingCapturePath);
            }

            ScreenCapture.CaptureScreenshot(_pendingCapturePath, 1);
        }


        private static void RestoreConfiguration()
        {
            if (_controller == null || _controller.Rig == null || _controller.Rig.Config == null)
            {
                return;
            }

            WriteFloat(_controller.Rig.Config, "transitionDuration", _originalTransitionDuration);
            WriteFloat(_controller.Rig.Config, "blockedHardLimit", _originalBlockedHardLimit);
        }

        private static void FinishWithError(string message)
        {
            RestoreConfiguration();
            SessionState.SetBool(ActiveSessionKey, false);
            Debug.LogError("[CameraSystemEvidenceCapture] " + message);
            EditorApplication.isPlaying = false;
        }

        private static float ReadFloat(object target, string fieldName)
        {
            var field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            if (field == null)
            {
                throw new InvalidOperationException("Missing field " + fieldName + " on " + target.GetType().Name);
            }

            return (float)field.GetValue(target);
        }

        private static void WriteFloat(object target, string fieldName, float value)
        {
            var field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            if (field == null)
            {
                throw new InvalidOperationException("Missing field " + fieldName + " on " + target.GetType().Name);
            }

            field.SetValue(target, value);
        }
    }
}
