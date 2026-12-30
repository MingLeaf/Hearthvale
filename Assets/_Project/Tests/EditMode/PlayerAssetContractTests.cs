using System;
using System.IO;
using System.Linq;
using Hearthvale.Presentation.Player;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Hearthvale.Tests.EditMode
{
    public sealed class PlayerAssetContractTests
    {
        private const string CharacterPath = "Assets/ThirdParty/Quaternius/UltimateAnimatedCharacterPack/Models/Worker_Male.fbx";
        private const string LicensePath = "Assets/ThirdParty/Quaternius/UltimateAnimatedCharacterPack/License.txt";
        private const string InputPath = "Assets/_Project/Input/HearthvaleGameplay.inputactions";
        private const string ConfigPath = "Assets/_Project/Configs/PlayerMovementConfig.asset";
        private const string ControllerPath = "Assets/_Project/Animations/Player/PlayerLocomotion.controller";
        private const string IdleClipPath = "Assets/_Project/Animations/Player/Player_Idle.anim";
        private const string WalkClipPath = "Assets/_Project/Animations/Player/Player_Walk.anim";
        private const string RunClipPath = "Assets/_Project/Animations/Player/Player_Run.anim";
        private const string PrefabPath = "Assets/_Project/Prefabs/Player/Player.prefab";
        private const string UrpLitShader = "Universal Render Pipeline/Lit";

        [Test]
        public void MovementConfigSprintSpeedMatchesApproachDefault()
        {
            var config = AssetDatabase.LoadAssetAtPath<PlayerMovementConfig>(ConfigPath);
            Assert.That(config, Is.Not.Null);
            Assert.That(config.SprintSpeed, Is.EqualTo(4.8f).Within(0.0001f));
            Assert.That(PlayerMovementConfig.DefaultSprintSpeed, Is.EqualTo(config.SprintSpeed));
        }

        [Test]
        public void CharacterSourceLicenseAndImporterAreApproved()
        {
            Assert.That(File.Exists(CharacterPath), Is.True);
            Assert.That(File.Exists(LicensePath), Is.True);
            Assert.That(File.ReadAllText(LicensePath), Does.Contain("CC0 1.0 Universal"));
            Assert.That(new FileInfo(CharacterPath).Length, Is.EqualTo(2_259_980));

            var importer = AssetImporter.GetAtPath(CharacterPath) as ModelImporter;
            Assert.That(importer, Is.Not.Null);
            Assert.That(importer.animationType, Is.EqualTo(ModelImporterAnimationType.Generic));
            Assert.That(importer.avatarSetup, Is.EqualTo(ModelImporterAvatarSetup.CreateFromThisModel));
            Assert.That(importer.importAnimation, Is.True);
        }

        [Test]
        public void GenericAvatarAndRequiredLocomotionClipsAreValid()
        {
            var assets = AssetDatabase.LoadAllAssetsAtPath(CharacterPath);
            var avatar = assets.OfType<Avatar>().FirstOrDefault();
            Assert.That(avatar, Is.Not.Null);
            Assert.That(avatar.isValid, Is.True);
            Assert.That(avatar.isHuman, Is.False);

            var importer = (ModelImporter)AssetImporter.GetAtPath(CharacterPath);
            foreach (var suffix in new[] { "|Idle", "|Walk", "|Run" })
            {
                var take = importer.clipAnimations.FirstOrDefault(candidate => candidate.takeName.EndsWith(suffix, StringComparison.Ordinal));
                Assert.That(take, Is.Not.Null, suffix);
                Assert.That(take.loopTime, Is.True, suffix);
            }

            foreach (var path in new[] { IdleClipPath, WalkClipPath, RunClipPath })
            {
                var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
                Assert.That(clip, Is.Not.Null, path);
                Assert.That(clip.isLooping, Is.True, path);
                Assert.That(AnimationUtility.GetCurveBindings(clip), Is.Not.Empty, path);
            }
        }

        [Test]
        public void LocomotionControllerUsesActualSpeedBlendTree()
        {
            var config = AssetDatabase.LoadAssetAtPath<PlayerMovementConfig>(ConfigPath);
            Assert.That(config, Is.Not.Null);
            Assert.That(config.TryValidate(out var field, out var failure), Is.True, $"{field}: {failure}");

            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            Assert.That(controller, Is.Not.Null);
            Assert.That(controller.parameters.Any(parameter => parameter.name == "Speed" &&
                parameter.type == AnimatorControllerParameterType.Float), Is.True);

            var state = controller.layers[0].stateMachine.defaultState;
            Assert.That(state, Is.Not.Null);
            var tree = state.motion as BlendTree;
            Assert.That(tree, Is.Not.Null);
            Assert.That(tree.blendParameter, Is.EqualTo("Speed"));
            Assert.That(tree.children, Has.Length.EqualTo(3));
            Assert.That(tree.children[0].threshold, Is.EqualTo(0f).Within(0.0001f));
            Assert.That(tree.children[1].threshold, Is.EqualTo(config.WalkSpeed).Within(0.0001f));
            Assert.That(tree.children[2].threshold, Is.EqualTo(config.SprintSpeed).Within(0.0001f));
        }

        [Test]
        public void PlayerPrefabSeparatesRootFromVisualAndUsesUrpMaterials()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            Assert.That(prefab, Is.Not.Null);
            var instance = PrefabUtility.InstantiatePrefab(prefab) as GameObject;
            Assert.That(instance, Is.Not.Null);
            try
            {
                instance.transform.position = Vector3.zero;
                Assert.That(instance.transform.localScale, Is.EqualTo(Vector3.one));
                Assert.That(instance.GetComponent<CharacterController>(), Is.Not.Null);
                Assert.That(instance.GetComponent<PlayerInputReader>(), Is.Not.Null);
                Assert.That(instance.GetComponent<PlayerMotor>(), Is.Not.Null);
                Assert.That(instance.GetComponent<PlayerAnimationDriver>(), Is.Not.Null);
                Assert.That(instance.GetComponent<PlayerController>(), Is.Not.Null);
                Assert.That(instance.GetComponentsInChildren<Rigidbody>(true), Is.Empty);
                Assert.That(instance.GetComponentsInChildren<Camera>(true), Is.Empty);
                Assert.That(instance.GetComponentsInChildren<Light>(true), Is.Empty);

                var visual = instance.transform.Find("Visual");
                Assert.That(visual, Is.Not.Null);
                Assert.That(visual.localScale.x, Is.EqualTo(0.53f).Within(0.0001f));
                Assert.That(visual.localScale.y, Is.EqualTo(visual.localScale.x).Within(0.0001f));
                Assert.That(visual.localScale.z, Is.EqualTo(visual.localScale.x).Within(0.0001f));
                Assert.That(visual.localPosition.y, Is.EqualTo(0.04f).Within(0.0001f));

                var animator = instance.GetComponentInChildren<Animator>(true);
                Assert.That(animator, Is.Not.Null);
                Assert.That(animator.avatar, Is.Not.Null);
                Assert.That(animator.avatar.isValid, Is.True);
                Assert.That(animator.applyRootMotion, Is.False);

                var renderer = instance.GetComponentInChildren<SkinnedMeshRenderer>(true);
                Assert.That(renderer, Is.Not.Null);
                Assert.That(renderer.sharedMaterials, Has.Length.EqualTo(6));
                foreach (var material in renderer.sharedMaterials)
                {
                    Assert.That(material, Is.Not.Null);
                    Assert.That(material.shader, Is.Not.Null);
                    Assert.That(material.shader.name, Is.EqualTo(UrpLitShader));
                }

                var bounds = renderer.bounds;
                Assert.That(bounds.size.y, Is.InRange(1.65f, 1.95f), bounds.size.ToString());
                Assert.That(bounds.min.y, Is.InRange(-0.08f, 0.15f), bounds.min.ToString());
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(instance);
            }
        }

        [Test]
        public void GameplayInputContainsOnlyMoveAndSprint()
        {
            var asset = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputPath);
            Assert.That(asset, Is.Not.Null);
            var map = asset.FindActionMap("Gameplay", false);
            Assert.That(map, Is.Not.Null);
            Assert.That(map.actions.Select(action => action.name).ToArray(), Is.EquivalentTo(new[] { "Move", "Sprint" }));

            var move = map.FindAction("Move", false);
            var sprint = map.FindAction("Sprint", false);
            Assert.That(move, Is.Not.Null);
            Assert.That(move.type, Is.EqualTo(InputActionType.Value));
            Assert.That(move.expectedControlType, Is.EqualTo("Vector2"));
            Assert.That(sprint, Is.Not.Null);
            Assert.That(sprint.type, Is.EqualTo(InputActionType.Button));

            var bindingPaths = map.bindings.Select(binding => binding.path).ToArray();
            Assert.That(bindingPaths, Does.Contain("<Keyboard>/w"));
            Assert.That(bindingPaths, Does.Contain("<Keyboard>/a"));
            Assert.That(bindingPaths, Does.Contain("<Keyboard>/s"));
            Assert.That(bindingPaths, Does.Contain("<Keyboard>/d"));
            Assert.That(bindingPaths, Does.Contain("<Keyboard>/leftShift"));
        }

        [Test]
        public void PlayerConsumesAuthoritativeSimulationDelta()
        {
            var source = File.ReadAllText("Assets/_Project/Scripts/Presentation/Player/PlayerController.cs");
            Assert.That(source, Does.Contain("LastSimulationDeltaSeconds"));
            Assert.That(source, Does.Not.Contain("Time.unscaledDeltaTime *"));
        }
        [Test]
        public void PlayerRuntimeCodeDoesNotUseLegacyInputApi()
        {
            var directory = "Assets/_Project/Scripts/Presentation/Player";
            var source = string.Join("\n", Directory.GetFiles(directory, "*.cs").Select(File.ReadAllText));
            Assert.That(source, Does.Not.Contain("Input.GetAxis"));
            Assert.That(source, Does.Not.Contain("Input.GetKey"));
            Assert.That(source, Does.Not.Contain("InputManager"));
        }
    }
}