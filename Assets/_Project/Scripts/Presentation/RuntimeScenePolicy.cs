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
        private static readonly Dictionary<Type, string[]> CustomRuntimePaths =
            new Dictionary<Type, string[]>
            {
                { typeof(WorldBootstrap), new[] { "Village/WorldRuntime" } },
                { typeof(DayNightCycle), new[] { "Village/WorldRuntime/DayNightCycle" } },
                { typeof(RuntimeDebugUI), new[] { "Village/DebugCanvas" } },
                { typeof(PlayerController), new[] { "Village/Player" } },
                { typeof(PlayerInputReader), new[] { "Village/Player" } },
                { typeof(PlayerMotor), new[] { "Village/Player" } },
                { typeof(PlayerAnimationDriver), new[] { "Village/Player" } },
                { typeof(CameraSystemController), new[] { "Village/Camera" } },
                { typeof(CameraInputReader), new[] { "Village/Camera" } },
                { typeof(CameraRigController), new[] { "Village/Camera/VillageCamera" } },
                { typeof(CameraOcclusionFade), new[] { "Village/Camera/VillageCamera" } },
                { typeof(RuntimeModeUI), new[] { "Village/DebugCanvas/ModePanel" } },
                { typeof(NpcSimulationCoordinator), new[] { "Village/Npcs" } },
                { typeof(NpcRuntimeAgent), new[]
                    {
                        "Village/Npcs/FarmerMira", "Village/Npcs/BlacksmithBran",
                        "Village/Npcs/MerchantSela", "Village/Npcs/TavernKeeperOwen",
                        "Village/Npcs/WoodcutterTomas"
                    } },
                { typeof(NpcMotor), new[]
                    {
                        "Village/Npcs/FarmerMira", "Village/Npcs/BlacksmithBran",
                        "Village/Npcs/MerchantSela", "Village/Npcs/TavernKeeperOwen",
                        "Village/Npcs/WoodcutterTomas"
                    } },
                { typeof(NpcAnimationDriver), new[]
                    {
                        "Village/Npcs/FarmerMira", "Village/Npcs/BlacksmithBran",
                        "Village/Npcs/MerchantSela", "Village/Npcs/TavernKeeperOwen",
                        "Village/Npcs/WoodcutterTomas"
                    } },
                { typeof(NpcNavigationRuntime), new[]
                    {
                        "Village/Npcs/FarmerMira", "Village/Npcs/BlacksmithBran",
                        "Village/Npcs/MerchantSela", "Village/Npcs/TavernKeeperOwen",
                        "Village/Npcs/WoodcutterTomas"
                    } },
                { typeof(NpcRoutineDriver), new[]
                    {
                        "Village/Npcs/FarmerMira", "Village/Npcs/BlacksmithBran",
                        "Village/Npcs/MerchantSela", "Village/Npcs/TavernKeeperOwen",
                        "Village/Npcs/WoodcutterTomas"
                    } },
                { typeof(NpcRosterView), new[] { "Village/DebugCanvas/NpcRosterPanel" } },
                { typeof(NpcDialoguePanelController), new[] { "Village/DebugCanvas/NpcRosterPanel" } },
                { typeof(PlayerApproachController), new[] { "Village/Player" } },
                { typeof(LocationRegistryScene), new[] { "Village/Navigation" } },
                { typeof(VillageNavMeshLoader), new[] { "Village/Navigation" } },
                { typeof(NavMeshSurface), new[] { "Village/Navigation" } },
                { typeof(NpcNavigationDebugView), new[] { "Village/DebugCanvas/NpcNavigationPanel" } }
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
                typeof(TMP_InputField),
                typeof(ScrollRect),
                typeof(RectMask2D),
                typeof(ContentSizeFitter),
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

                if (IsRuntimeGeneratedTmpUiObject(component))
                {
                    continue;
                }

                var type = component.GetType();
                var path = GetPath(component.transform);
                if (CustomRuntimePaths.TryGetValue(type, out var allowedPaths))
                {
                    if (Array.IndexOf(allowedPaths, path) < 0)
                    {
                        failures.Add(allowedPaths.Length == 1
                            ? $"Runtime component {type.Name} is at '{path}' but must be at '{allowedPaths[0]}'."
                            : $"Runtime component {type.Name} is at '{path}' but must be at one of: {string.Join(", ", allowedPaths)}.");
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
            if (type != null && CustomRuntimePaths.TryGetValue(type, out var paths) && paths.Length > 0)
            {
                path = paths[0];
                return true;
            }

            path = null;
            return false;
        }

        public static bool IsApprovedStandardUiType(Type type)
        {
            return type != null && StandardUiTypes.Contains(type);
        }

        // TMP instantiates transient helper objects at runtime: TMP_SubMeshUI (with a LayoutElement)
        // when a label needs a second font atlas, and TMP_SelectionCaret (with a LayoutElement) for an
        // active TMP_InputField. Both are marked HideFlags.DontSave and are never serialized into the
        // scene, so they are not authored scene content. Anything else - including the same component
        // types without DontSave - stays subject to the allowlist.
        private static bool IsRuntimeGeneratedTmpUiObject(Component component)
        {
            var owner = component.gameObject;
            if ((owner.hideFlags & HideFlags.DontSave) == 0)
            {
                return false;
            }

            if (!(component is TMP_SubMeshUI) &&
                !(component is TMP_SelectionCaret) &&
                !(component is LayoutElement))
            {
                return false;
            }

            return owner.GetComponent<TMP_SubMeshUI>() != null || owner.GetComponent<TMP_SelectionCaret>() != null;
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


