using System;
using System.IO;
using Hearthvale.Core.WorldTime;
using Hearthvale.Presentation;
using Hearthvale.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Hearthvale.Editor.CameraSystem
{
    public static class WorldRuntimeCarryoverEvidenceCapture
    {
        private const string ActiveSessionKey = "Hearthvale.WorldRuntimeCarryoverEvidenceCapture.Active";
        private const string EvidenceDirectory = "docs/evidence/phase1-camera-system/world-runtime-carryover";
        private static int _step;
        private static string _pendingCapturePath;
        private static long _pendingCaptureSize = -1;
        private static double _pendingCaptureStableAt;
        private static double _stepStartedAt;
        private static RuntimeDebugUI _debugUi;
        private static WorldBootstrap _world;

        [MenuItem("Tools/Hearthvale/Camera/Capture World Runtime Carryover Evidence")]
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
                if (_world == null)
                {
                    EditorApplication.isPlaying = true;
                }
                return;
            }

            if (_world == null)
            {
                _world = UnityEngine.Object.FindObjectOfType<WorldBootstrap>();
                _debugUi = _world == null ? null : _world.RuntimeDebugView as RuntimeDebugUI;
                if (_world == null || !_world.IsInitialized || _debugUi == null)
                {
                    return;
                }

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

                    Capture("01-authoritative-baseline.png");
                    NextStep(0.4d);
                    break;

                case 1:
                    if (Elapsed() < 0.4d)
                    {
                        return;
                    }

                    Click("PauseResumeButton");
                    NextStep(0.4d);
                    break;

                case 2:
                    if (Elapsed() < 0.4d)
                    {
                        return;
                    }

                    RequireState("pause click", true);
                    Capture("02-paused.png");
                    NextStep(0.4d);
                    break;

                case 3:
                    if (Elapsed() < 0.4d)
                    {
                        return;
                    }

                    Click("PauseResumeButton");
                    Click("Speed2xButton");
                    Click("Speed4xButton");
                    Click("Speed10xButton");
                    NextStep(0.5d);
                    break;

                case 4:
                    if (Elapsed() < 0.5d)
                    {
                        return;
                    }

                    RequireState("resume click", false);
                    RequireScale("10x click", WorldTimeScale.Ten);
                    Capture("03-time-scale-10x.png");
                    NextStep(0.4d);
                    break;

                case 5:
                    if (Elapsed() < 0.4d)
                    {
                        return;
                    }

                    Click("Speed1xButton");
                    Click("PreviewMidnightButton");
                    NextStep(0.4d);
                    break;

                case 6:
                    if (Elapsed() < 0.4d)
                    {
                        return;
                    }

                    RequirePreview("PREVIEW | 00:00");
                    Capture("04-preview-midnight.png");
                    NextStep(0.4d);
                    break;

                case 7:
                    if (Elapsed() < 0.4d)
                    {
                        return;
                    }

                    Click("PreviewDawnButton");
                    NextStep(0.4d);
                    break;

                case 8:
                    if (Elapsed() < 0.4d)
                    {
                        return;
                    }

                    RequirePreview("PREVIEW | 06:00");
                    Capture("05-preview-dawn.png");
                    NextStep(0.4d);
                    break;

                case 9:
                    if (Elapsed() < 0.4d)
                    {
                        return;
                    }

                    Click("PreviewNoonButton");
                    NextStep(0.4d);
                    break;

                case 10:
                    if (Elapsed() < 0.4d)
                    {
                        return;
                    }

                    RequirePreview("PREVIEW | 12:00");
                    Capture("06-preview-noon.png");
                    NextStep(0.4d);
                    break;

                case 11:
                    if (Elapsed() < 0.4d)
                    {
                        return;
                    }

                    Click("PreviewDuskButton");
                    NextStep(0.4d);
                    break;

                case 12:
                    if (Elapsed() < 0.4d)
                    {
                        return;
                    }

                    RequirePreview("PREVIEW | 18:00");
                    Capture("07-preview-dusk.png");
                    NextStep(0.4d);
                    break;

                case 13:
                    if (Elapsed() < 0.4d)
                    {
                        return;
                    }

                    Click("ExitPreviewButton");
                    NextStep(0.6d);
                    break;

                case 14:
                    if (Elapsed() < 0.6d)
                    {
                        return;
                    }

                    RequirePreview("PREVIEW | OFF");
                    Capture("08-authoritative-restored.png");
                    NextStep(0.6d);
                    break;

                case 15:
                    if (Elapsed() < 0.6d)
                    {
                        return;
                    }

                    SessionState.SetBool(ActiveSessionKey, false);
                    Debug.Log(
                        "[WorldRuntimeCarryoverEvidenceCapture] Evidence captured under " + EvidenceDirectory +
                        "; paused=" + _world.Session.IsPaused +
                        "; scale=" + _world.Session.CurrentSnapshot.ScaleMultiplier +
                        "; preview=" + _debugUi.PreviewStatusText + ".");
                    EditorApplication.isPlaying = false;
                    break;
            }
        }

        private static void Click(string buttonName)
        {
            var path = "Village/DebugCanvas/RuntimePanel/" + buttonName;
            var buttonObject = GameObject.Find(path);
            var button = buttonObject == null ? null : buttonObject.GetComponent<Button>();
            if (button == null)
            {
                throw new InvalidOperationException("UI button is missing at " + path);
            }

            button.onClick.Invoke();
        }

        private static void RequireState(string action, bool expected)
        {
            if (_world.Session.IsPaused != expected)
            {
                throw new InvalidOperationException(action + " did not produce the expected paused state.");
            }
        }

        private static void RequireScale(string action, WorldTimeScale expected)
        {
            if (_world.Session.CurrentSnapshot.TimeScale != expected)
            {
                throw new InvalidOperationException(action + " did not produce the expected time scale.");
            }
        }

        private static void RequirePreview(string expected)
        {
            if (!string.Equals(_debugUi.PreviewStatusText, expected, StringComparison.Ordinal))
            {
                throw new InvalidOperationException(
                    "Preview state mismatch. Expected '" + expected + "', actual '" + _debugUi.PreviewStatusText + "'.");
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

    }
}
