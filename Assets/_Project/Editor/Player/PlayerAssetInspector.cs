using System;
using System.IO;
using System.Linq;
using Hearthvale.Presentation.Player;
using UnityEditor;
using UnityEngine;

namespace Hearthvale.Editor.Player
{
    public static class PlayerAssetInspector
    {
        [Serializable]
        private sealed class MaterialMeasurement
        {
            public string slotName;
            public string shader;
            public string baseColor;
        }

        [Serializable]
        private sealed class Measurement
        {
            public string generatedAtUtc;
            public string unityVersion;
            public string charAssetPath;
            public long charSourceBytes;
            public string charSourceSha256;
            public string avatarName;
            public bool avatarValid;
            public bool avatarHuman;
            public int sourceClipCount;
            public string[] sourceClips;
            public string rootScale;
            public string visualScale;
            public string visualLocalPosition;
            public string boundsCenter;
            public string boundsSize;
            public string boundsMin;
            public string boundsMax;
            public string controllerCenter;
            public float controllerHeight;
            public float controllerRadius;
            public float controllerStepOffset;
            public float controllerSlopeLimit;
            public float controllerSkinWidth;
            public float motorSubstepSeconds;
            public float walkSpeed;
            public float sprintSpeed;
            public float acceleration;
            public float deceleration;
            public float turnSpeedDegrees;
            public float gravity;
            public string[] loopedProjectClips;
            public MaterialMeasurement[] materials;
            public string notes;
        }

        public static void RunFromCommandLine()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerVillageInstaller.PlayerPrefabPath);
            if (prefab == null)
            {
                throw new InvalidOperationException("Player prefab is missing.");
            }

            var instance = PrefabUtility.InstantiatePrefab(prefab) as GameObject;
            if (instance == null)
            {
                throw new InvalidOperationException("Could not instantiate Player prefab.");
            }

            try
            {
                instance.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                var renderer = instance.GetComponentInChildren<SkinnedMeshRenderer>(true);
                var animator = instance.GetComponentInChildren<Animator>(true);
                var characterController = instance.GetComponent<CharacterController>();
                var config = instance.GetComponent<PlayerController>().MovementConfig;
                var bounds = renderer.bounds;
                var sourceAssets = AssetDatabase.LoadAllAssetsAtPath(PlayerVillageInstaller.CharacterAssetPath);
                var measurement = new Measurement
                {
                    generatedAtUtc = DateTime.UtcNow.ToString("O"),
                    unityVersion = Application.unityVersion,
                    charAssetPath = PlayerVillageInstaller.CharacterAssetPath,
                    charSourceBytes = new FileInfo(PlayerVillageInstaller.CharacterAssetPath).Length,
                    charSourceSha256 = "66319EBF1151FFADA21B43F59896B962133F823BB9F4DFF647DBD1A644DB6A34",
                    avatarName = animator.avatar != null ? animator.avatar.name : null,
                    avatarValid = animator.avatar != null && animator.avatar.isValid,
                    avatarHuman = animator.avatar != null && animator.avatar.isHuman,
                    sourceClipCount = sourceAssets.OfType<AnimationClip>().Count(clip => !clip.name.StartsWith("__preview__", StringComparison.Ordinal)),
                    sourceClips = sourceAssets.OfType<AnimationClip>()
                        .Where(clip => !clip.name.StartsWith("__preview__", StringComparison.Ordinal))
                        .Select(clip => clip.name)
                        .OrderBy(name => name)
                        .ToArray(),
                    rootScale = Format(instance.transform.localScale),
                    visualScale = Format(instance.transform.Find("Visual").localScale),
                    visualLocalPosition = Format(instance.transform.Find("Visual").localPosition),
                    boundsCenter = Format(bounds.center),
                    boundsSize = Format(bounds.size),
                    boundsMin = Format(bounds.min),
                    boundsMax = Format(bounds.max),
                    controllerCenter = Format(characterController.center),
                    controllerHeight = characterController.height,
                    controllerRadius = characterController.radius,
                    controllerStepOffset = characterController.stepOffset,
                    controllerSlopeLimit = characterController.slopeLimit,
                    controllerSkinWidth = characterController.skinWidth,
                    motorSubstepSeconds = config.MotorSubstepSeconds,
                    walkSpeed = config.WalkSpeed,
                    sprintSpeed = config.SprintSpeed,
                    acceleration = config.Acceleration,
                    deceleration = config.Deceleration,
                    turnSpeedDegrees = config.TurnSpeedDegrees,
                    gravity = config.Gravity,
                    loopedProjectClips = new[]
                    {
                        PlayerVillageInstaller.IdleClipPath,
                        PlayerVillageInstaller.WalkClipPath,
                        PlayerVillageInstaller.RunClipPath
                    }.Where(path =>
                    {
                        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
                        return clip != null && clip.isLooping;
                    }).ToArray(),
                    materials = renderer.sharedMaterials.Select(material => new MaterialMeasurement
                    {
                        slotName = material != null ? material.name : null,
                        shader = material != null && material.shader != null ? material.shader.name : null,
                        baseColor = material != null && material.HasProperty("_BaseColor")
                            ? Format(material.GetColor("_BaseColor"))
                            : null
                    }).ToArray(),
                    notes = "Source model bounds observed before Visual scaling in a separate out-of-repo Unity inspection. Prefab bounds below include Visual scale and foot offset. Manual foot contact and facing remain required."
                };

                var outputPath = Path.GetFullPath("docs/evidence/phase1-player-controller/ASSET_MEASUREMENTS.json");
                Directory.CreateDirectory(Path.GetDirectoryName(outputPath) ?? ".");
                File.WriteAllText(outputPath, JsonUtility.ToJson(measurement, true));
                Debug.Log("[PlayerAssetInspector] Wrote " + outputPath);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(instance);
            }
        }

        private static string Format(Vector2 value) => FormattableString.Invariant($"{value.x:F6},{value.y:F6}");
        private static string Format(Vector3 value) => FormattableString.Invariant($"{value.x:F6},{value.y:F6},{value.z:F6}");
        private static string Format(Color value) => FormattableString.Invariant($"{value.r:F6},{value.g:F6},{value.b:F6},{value.a:F6}");
    }
}