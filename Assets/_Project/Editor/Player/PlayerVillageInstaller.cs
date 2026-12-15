using System;
using System.Collections.Generic;
using System.Linq;
using Hearthvale.Presentation;
using Hearthvale.Presentation.CameraSystem;
using Hearthvale.Presentation.Player;
using Hearthvale.World;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Hearthvale.Editor.Player
{
    public static class PlayerVillageInstaller
    {
        public const string VillageScenePath = "Assets/_Project/Scenes/Village.unity";
        public const string CharacterAssetPath = "Assets/ThirdParty/Quaternius/UltimateAnimatedCharacterPack/Models/Worker_Male.fbx";
        public const string InputActionsPath = "Assets/_Project/Input/HearthvaleGameplay.inputactions";
        public const string ConfigPath = "Assets/_Project/Configs/PlayerMovementConfig.asset";
        public const string MaterialsRoot = "Assets/_Project/Materials/Player";
        public const string AnimatorControllerPath = "Assets/_Project/Animations/Player/PlayerLocomotion.controller";
        public const string IdleClipPath = "Assets/_Project/Animations/Player/Player_Idle.anim";
        public const string WalkClipPath = "Assets/_Project/Animations/Player/Player_Walk.anim";
        public const string RunClipPath = "Assets/_Project/Animations/Player/Player_Run.anim";
        public const string PlayerPrefabPath = "Assets/_Project/Prefabs/Player/Player.prefab";
        public const string PlayerSpawnPath = "Village/Spawn/PlayerSpawn";
        public const string PlayerPath = "Village/Player";
        public const string CameraPath = "Village/Camera/VillageCamera";
        public const float VisualScale = 0.53f;
        public const float VisualFootOffset = 0.04f;

        private static readonly string[] MaterialNames =
        {
            "Player_Vest",
            "Player_Skin",
            "Player_Pants",
            "Player_Shirt",
            "Player_Hat",
            "Player_Face"
        };

        private static readonly Color[] MaterialColors =
        {
            new Color(0.19f, 0.09f, 0.035f, 1f),
            new Color(0.26f, 0.16f, 0.11f, 1f),
            new Color(0.055f, 0.12f, 0.22f, 1f),
            new Color(0.42f, 0.46f, 0.39f, 1f),
            new Color(0.40f, 0.29f, 0.08f, 1f),
            new Color(0.85f, 0.80f, 0.67f, 1f)
        };

        [MenuItem("Tools/Hearthvale/Install Player Controller in Village")]
        public static void InstallFromMenu()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            Install();
        }

        public static void InstallFromCommandLine()
        {
            Install();
        }

        private static void Install()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);
            ConfigureCharacterImporter();
            var config = CreateOrUpdateConfig();
            var inputActions = AssetDatabase.LoadAssetAtPath<UnityEngine.InputSystem.InputActionAsset>(InputActionsPath);
            if (inputActions == null)
            {
                throw new InvalidOperationException("Missing Gameplay Input Actions at " + InputActionsPath);
            }

            var materials = CreateOrUpdateMaterials();
            var controller = CreateAnimatorController(config);
            var prefab = CreatePlayerPrefab(config, inputActions, materials, controller);
            InstallIntoVillage(prefab);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);
            Debug.Log("[PlayerVillageInstaller] Player assets and Village integration installed.");
        }

        private static void ConfigureCharacterImporter()
        {
            var importer = AssetImporter.GetAtPath(CharacterAssetPath) as ModelImporter;
            if (importer == null)
            {
                throw new InvalidOperationException("ModelImporter unavailable for " + CharacterAssetPath);
            }

            importer.animationType = ModelImporterAnimationType.Generic;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.importAnimation = true;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            var clips = importer.clipAnimations;
            if (clips == null || clips.Length == 0)
            {
                clips = importer.defaultClipAnimations;
            }
            foreach (var clip in clips)
            {
                var name = string.IsNullOrEmpty(clip.name) ? clip.takeName : clip.name;
                clip.loopTime = name.EndsWith("|Idle", StringComparison.Ordinal) ||
                                name.EndsWith("|Walk", StringComparison.Ordinal) ||
                                name.EndsWith("|Run", StringComparison.Ordinal);
            }

            importer.clipAnimations = clips;
            importer.SaveAndReimport();
        }

        private static PlayerMovementConfig CreateOrUpdateConfig()
        {
            EnsureFolder("Assets/_Project/Configs");
            var config = AssetDatabase.LoadAssetAtPath<PlayerMovementConfig>(ConfigPath);
            if (config == null)
            {
                config = ScriptableObject.CreateInstance<PlayerMovementConfig>();
                AssetDatabase.CreateAsset(config, ConfigPath);
            }

            EditorUtility.SetDirty(config);
            return config;
        }

        private static Material[] CreateOrUpdateMaterials()
        {
            EnsureFolder(MaterialsRoot);
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                throw new InvalidOperationException("URP Lit shader was not found.");
            }

            var materials = new Material[MaterialNames.Length];
            for (var index = 0; index < MaterialNames.Length; index++)
            {
                var path = MaterialNames.Length == 0 ? null : $"{MaterialsRoot}/{MaterialNames[index]}.mat";
                var material = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (material == null)
                {
                    material = new Material(shader);
                    AssetDatabase.CreateAsset(material, path);
                }

                material.shader = shader;
                material.SetColor("_BaseColor", MaterialColors[index]);
                material.SetFloat("_Smoothness", 0.08f);
                material.SetFloat("_Metallic", 0f);
                EditorUtility.SetDirty(material);
                materials[index] = material;
            }

            return materials;
        }

        private static AnimatorController CreateAnimatorController(PlayerMovementConfig config)
        {
            EnsureFolder("Assets/_Project/Animations/Player");
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(AnimatorControllerPath) != null)
            {
                AssetDatabase.DeleteAsset(AnimatorControllerPath);
            }

            var sourceIdle = FindClip("|Idle");
            var sourceWalk = FindClip("|Walk");
            var sourceRun = FindClip("|Run");
            if (sourceIdle == null || sourceWalk == null || sourceRun == null)
            {
                throw new InvalidOperationException("Worker_Male Idle/Walk/Run clips were not imported.");
            }

            var idle = CreateOrReplaceLoopedClip(sourceIdle, IdleClipPath, "Player_Idle");
            var walk = CreateOrReplaceLoopedClip(sourceWalk, WalkClipPath, "Player_Walk");
            var run = CreateOrReplaceLoopedClip(sourceRun, RunClipPath, "Player_Run");

            var controller = AnimatorController.CreateAnimatorControllerAtPath(AnimatorControllerPath);
            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
            var layer = controller.layers[0];
            var stateMachine = layer.stateMachine;
            var state = stateMachine.AddState("Locomotion");
            var blendTree = new BlendTree
            {
                name = "Locomotion Blend Tree",
                blendType = BlendTreeType.Simple1D,
                blendParameter = "Speed",
                useAutomaticThresholds = false
            };
            blendTree.AddChild(idle, 0f);
            blendTree.AddChild(walk, config.WalkSpeed);
            blendTree.AddChild(run, config.SprintSpeed);
            AssetDatabase.AddObjectToAsset(blendTree, controller);
            state.motion = blendTree;
            stateMachine.defaultState = state;
            EditorUtility.SetDirty(controller);
            return controller;
        }

        private static AnimationClip CreateOrReplaceLoopedClip(AnimationClip source, string path, string clipName)
        {
            if (AssetDatabase.LoadAssetAtPath<AnimationClip>(path) != null)
            {
                AssetDatabase.DeleteAsset(path);
            }

            var copy = UnityEngine.Object.Instantiate(source);
            copy.name = clipName;
            var settings = AnimationUtility.GetAnimationClipSettings(copy);
            settings.loopTime = true;
            AnimationUtility.SetAnimationClipSettings(copy, settings);
            AssetDatabase.CreateAsset(copy, path);
            EditorUtility.SetDirty(copy);
            return copy;
        }
        private static AnimationClip FindClip(string suffix)
        {
            return AssetDatabase.LoadAllAssetsAtPath(CharacterAssetPath)
                .OfType<AnimationClip>()
                .FirstOrDefault(clip => !clip.name.StartsWith("__preview__", StringComparison.Ordinal) &&
                                        clip.name.EndsWith(suffix, StringComparison.Ordinal));
        }

        private static GameObject CreatePlayerPrefab(
            PlayerMovementConfig config,
            UnityEngine.InputSystem.InputActionAsset inputActions,
            IReadOnlyList<Material> materials,
            RuntimeAnimatorController controller)
        {
            EnsureFolder("Assets/_Project/Prefabs/Player");
            if (AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath) != null)
            {
                AssetDatabase.DeleteAsset(PlayerPrefabPath);
            }

            var modelSource = AssetDatabase.LoadAssetAtPath<GameObject>(CharacterAssetPath);
            if (modelSource == null)
            {
                throw new InvalidOperationException("Worker_Male model failed to load.");
            }

            var root = new GameObject("Player");
            root.transform.localScale = Vector3.one;
            var visual = new GameObject("Visual");
            visual.transform.SetParent(root.transform, false);
            visual.transform.localScale = Vector3.one * VisualScale;
            visual.transform.localPosition = Vector3.up * VisualFootOffset;
            visual.transform.localRotation = Quaternion.identity;

            var model = (GameObject)PrefabUtility.InstantiatePrefab(modelSource);
            model.name = "Worker_Male";
            model.transform.SetParent(visual.transform, false);
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;
            model.transform.localScale = Vector3.one;

            var renderer = model.GetComponentInChildren<SkinnedMeshRenderer>(true);
            if (renderer == null)
            {
                throw new InvalidOperationException("Worker_Male SkinnedMeshRenderer was not found.");
            }

            renderer.sharedMaterials = materials.ToArray();
            var animator = model.GetComponentInChildren<Animator>(true);
            if (animator == null)
            {
                throw new InvalidOperationException("Worker_Male Animator was not found.");
            }

            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;

            var characterController = root.AddComponent<CharacterController>();
            characterController.height = config.ControllerHeight;
            characterController.radius = config.ControllerRadius;
            characterController.center = Vector3.up * config.ControllerCenterY;
            characterController.stepOffset = config.StepOffset;
            characterController.slopeLimit = config.SlopeLimit;
            characterController.skinWidth = config.SkinWidth;
            characterController.minMoveDistance = 0f;

            var inputReader = root.AddComponent<PlayerInputReader>();
            var motor = root.AddComponent<PlayerMotor>();
            var animationDriver = root.AddComponent<PlayerAnimationDriver>();
            var playerController = root.AddComponent<PlayerController>();

            SetReference(inputReader, "gameplayActions", inputActions);
            SetReference(motor, "controller", characterController);
            SetReference(animationDriver, "animator", animator);
            SetReference(playerController, "inputReader", inputReader);
            SetReference(playerController, "motor", motor);
            SetReference(playerController, "animationDriver", animationDriver);
            SetReference(playerController, "movementConfig", config);

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefabPath, out var success);
            UnityEngine.Object.DestroyImmediate(root);
            if (!success || prefab == null)
            {
                throw new InvalidOperationException("Failed to save Player prefab.");
            }

            return prefab;
        }

        private static void InstallIntoVillage(GameObject playerPrefab)
        {
            var openScene = EditorSceneManager.OpenScene(VillageScenePath, OpenSceneMode.Single);
            var roots = openScene.GetRootGameObjects();
            if (roots.Length != 1 || roots[0].name != "Village")
            {
                throw new InvalidOperationException("Village scene must have exactly one Village root.");
            }

            var root = roots[0].transform;
            var spawn = FindTransform(root, PlayerSpawnPath);
            var cameraTransform = FindTransform(root, CameraPath);
            var worldRuntime = FindTransform(root, "Village/WorldRuntime")?.GetComponent<WorldBootstrap>();
            if (spawn == null || cameraTransform == null || worldRuntime == null)
            {
                throw new InvalidOperationException("Village PlayerSpawn or VillageCamera path is missing.");
            }

            var camera = cameraTransform.GetComponent<Camera>();
            if (camera == null || Camera.main != camera)
            {
                throw new InvalidOperationException("VillageCamera must be the unique enabled main Camera.");
            }

            var existing = root.Find("Player");
            if (existing != null)
            {
                UnityEngine.Object.DestroyImmediate(existing.gameObject);
            }

            var player = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab, openScene);
            player.name = "Player";
            player.transform.SetParent(root, false);
            player.transform.SetPositionAndRotation(spawn.position, spawn.rotation);

            var controller = player.GetComponent<PlayerController>();
            if (controller == null)
            {
                throw new InvalidOperationException("Installed Player prefab lacks PlayerController.");
            }

            SetReference(controller, "spawnPoint", spawn);
            SetReference(controller, "movementCamera", camera);
            SetReference(controller, "worldRuntime", worldRuntime);

            var cameraSystemController = root.Find("Camera")?.GetComponent<CameraSystemController>();
            if (cameraSystemController != null)
            {
                SetReference(cameraSystemController, "playerController", controller);
                EditorUtility.SetDirty(cameraSystemController);
            }

            var cameraRig = cameraTransform.GetComponent<CameraRigController>();
            if (cameraRig != null)
            {
                SetReference(cameraRig, "followTarget", player.transform);
                EditorUtility.SetDirty(cameraRig);
            }
            EditorSceneManager.MarkSceneDirty(openScene);
            EditorSceneManager.SaveScene(openScene);
        }

        private static void SetReference(UnityEngine.Object target, string propertyName, UnityEngine.Object value)
        {
            var serialized = new SerializedObject(target);
            var property = serialized.FindProperty(propertyName);
            if (property == null)
            {
                throw new InvalidOperationException($"{target.GetType().Name}.{propertyName} is not serialized.");
            }

            property.objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Transform FindTransform(Transform root, string path)
        {
            if (root == null)
            {
                return null;
            }

            var parts = path.Split('/');
            if (parts.Length == 0 || root.name != parts[0])
            {
                return null;
            }

            var current = root;
            for (var index = 1; index < parts.Length && current != null; index++)
            {
                current = current.Find(parts[index]);
            }

            return current;
        }

        private static void EnsureFolder(string path)
        {
            var parts = path.Split('/');
            var current = parts[0];
            for (var index = 1; index < parts.Length; index++)
            {
                var next = current + "/" + parts[index];
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, parts[index]);
                }

                current = next;
            }
        }
    }
}