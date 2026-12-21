using System;
using System.Collections.Generic;
using Hearthvale.Presentation.CameraSystem;
using Hearthvale.Presentation.Navigation;
using Hearthvale.Presentation.Npc;
using Hearthvale.Presentation.Player;
using Hearthvale.World;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using TMPro;

namespace Hearthvale.Presentation
{
    public static class RuntimeScenePolicy
    {
        private static readonly Dictionary<Type, string> CustomRuntimePaths =
            new Dictionary<Type, string>
            {
                { typeof(WorldBootstrap), "Village/WorldRuntime" },
                { typeof(DayNightCycle), "Village/WorldRuntime/DayNightCycle" },
                { typeof(RuntimeDebugUI), "Village/DebugCanvas" },
                { typeof(PlayerController), "Village/Player" },
                { typeof(PlayerInputReader), "Village/Player" },
                { typeof(PlayerMotor), "Village/Player" },
                { typeof(PlayerAnimationDriver), "Village/Player" },
                { typeof(CameraSystemController), "Village/Camera" },
                { typeof(CameraInputReader), "Village/Camera" },
                { typeof(CameraRigController), "Village/Camera/VillageCamera" },
                { typeof(CameraOcclusionFade), "Village/Camera/VillageCamera" },
                { typeof(RuntimeModeUI), "Village/DebugCanvas/ModePanel" },
                { typeof(NpcSimulationCoordinator), "Village/Npcs" },
                { typeof(NpcRuntimeAgent), "Village/Npcs/FarmerMira" },
                { typeof(NpcMotor), "Village/Npcs/FarmerMira" },
                { typeof(NpcAnimationDriver), "Village/Npcs/FarmerMira" },
                { typeof(NpcNavigationRuntime), "Village/Npcs/FarmerMira" },
                { typeof(NpcRoutineDriver), "Village/Npcs/FarmerMira" },
                { typeof(LocationRegistryScene), "Village/Navigation" },
                { typeof(VillageNavMeshLoader), "Village/Navigation" },
                { typeof(NavMeshSurface), "Village/Navigation" },
                { typeof(NpcNavigationDebugView), "Village/DebugCanvas/NpcNavigationPanel" }
            };

        private static readonly HashSet<Type> StandardUiTypes =
            new HashSet<Type>
            {
                typeof(RectTransform),
                typeof(Canvas),
                typeof(CanvasRenderer),
                typeof(CanvasScaler),
                typeof(GraphicRaycaster),
                typeof(Image),
                typeof(Button),
                typeof(TextMeshProUGUI),
                typeof(EventSystem),
                typeof(InputSystemUIInputModule)
            };

        private static readonly HashSet<string> ApprovedLightPaths =
            new HashSet<string>
            {
                "Village/Lighting/Directional Light",
                "Village/Lighting/NightFill",
                "Village/Lighting/NightLights/Bonfire Light",
                "Village/Lighting/NightLights/Lantern Light"
            };

        public static bool TryValidate(GameObject sceneRoot, out IReadOnlyList<string> errors)
        {
            if (sceneRoot == null)
            {
                throw new ArgumentNullException(nameof(sceneRoot));
            }

            var failures = new List<string>();
            var components = sceneRoot.GetComponentsInChildren<Component>(true);
            for (var index = 0; index < components.Length; index++)
            {
                var component = components[index];
                if (component == null)
                {
                    continue;
                }

                var type = component.GetType();
                var path = GetPath(component.transform);
                if (CustomRuntimePaths.TryGetValue(type, out var expectedPath))
                {
                    if (!string.Equals(path, expectedPath, StringComparison.Ordinal))
                    {
                        failures.Add($"Runtime component {type.Name} is at '{path}' but must be at '{expectedPath}'.");
                    }
                    continue;
                }

                if (StandardUiTypes.Contains(type))
                {
                    if (!IsUnderApprovedUiSubtree(path))
                    {
                        failures.Add($"Standard UI component {type.Name} is outside the approved DebugCanvas/EventSystem subtrees: {path}.");
                    }
                    continue;
                }

                if (type == typeof(UniversalAdditionalLightData))
                {
                    if (!ApprovedLightPaths.Contains(path))
                    {
                        failures.Add($"URP light data is only allowed on an approved scene Light: {path}.");
                    }
                    continue;
                }

                if (component is MonoBehaviour)
                {
                    failures.Add($"Unapproved runtime MonoBehaviour: {path} -> {type.FullName}.");
                }
            }

            errors = failures;
            return failures.Count == 0;
        }

        public static bool IsApprovedCustomRuntimeType(Type type)
        {
            return type != null && CustomRuntimePaths.ContainsKey(type);
        }

        public static bool TryGetApprovedCustomPath(Type type, out string path)
        {
            if (type != null && CustomRuntimePaths.TryGetValue(type, out path))
            {
                return true;
            }

            path = null;
            return false;
        }

        public static bool IsApprovedStandardUiType(Type type)
        {
            return type != null && StandardUiTypes.Contains(type);
        }

        private static bool IsUnderApprovedUiSubtree(string path)
        {
            return path == "Village/DebugCanvas" ||
                   path.StartsWith("Village/DebugCanvas/", StringComparison.Ordinal) ||
                   path == "Village/EventSystem" ||
                   path.StartsWith("Village/EventSystem/", StringComparison.Ordinal);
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
    }
}


