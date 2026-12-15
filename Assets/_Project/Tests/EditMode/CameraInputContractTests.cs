using System.Linq;
using Hearthvale.Presentation.CameraSystem;
using Hearthvale.Presentation.Player;
using NUnit.Framework;
using UnityEditor;
using UnityEngine.InputSystem;

namespace Hearthvale.Tests.EditMode
{
    public sealed class CameraInputContractTests
    {
        private const string InputActionsPath = "Assets/_Project/Input/HearthvaleGameplay.inputactions";

        [Test]
        public void GameplayObserverAndModeMapsHaveUniqueOwnership()
        {
            var asset = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputActionsPath);
            Assert.That(asset, Is.Not.Null);
            Assert.That(asset.FindActionMap(PlayerInputReader.GameplayMapName, false), Is.Not.Null);
            Assert.That(asset.FindActionMap(CameraInputReader.ObserverMapName, false), Is.Not.Null);
            Assert.That(asset.FindActionMap(CameraInputReader.ModeMapName, false), Is.Not.Null);

            var gameplay = asset.FindActionMap(PlayerInputReader.GameplayMapName, false);
            var observer = asset.FindActionMap(CameraInputReader.ObserverMapName, false);
            var mode = asset.FindActionMap(CameraInputReader.ModeMapName, false);
            Assert.That(gameplay.actions.Count, Is.EqualTo(2));
            Assert.That(observer.actions.Count, Is.EqualTo(5));
            Assert.That(mode.actions.Count, Is.EqualTo(1));
            Assert.That(gameplay.FindAction("Rotate", false), Is.Null);
            Assert.That(observer.FindAction("Sprint", false), Is.Null);
            Assert.That(mode.FindAction(CameraInputReader.ToggleActionName, false).type,
                Is.EqualTo(InputActionType.Button));
        }

        [Test]
        public void ObserverAndModeBindingsMatchTheApprovedControls()
        {
            var asset = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputActionsPath);
            var observer = asset.FindActionMap(CameraInputReader.ObserverMapName, false);
            var gameplay = asset.FindActionMap(PlayerInputReader.GameplayMapName, false);
            var mode = asset.FindActionMap(CameraInputReader.ModeMapName, false);

            Assert.That(BindingPaths(observer.FindAction(CameraInputReader.MoveActionName, false)),
                Is.EquivalentTo(new[] { "<Keyboard>/w", "<Keyboard>/s", "<Keyboard>/a", "<Keyboard>/d" }));
            Assert.That(BindingPaths(observer.FindAction(CameraInputReader.BoostActionName, false)),
                Is.EquivalentTo(new[] { "<Keyboard>/leftShift" }));
            Assert.That(BindingPaths(observer.FindAction(CameraInputReader.RotateActionName, false)),
                Is.EquivalentTo(new[] { "<Mouse>/delta" }));
            Assert.That(BindingPaths(observer.FindAction(CameraInputReader.RotateModifierActionName, false)),
                Is.EquivalentTo(new[] { "<Mouse>/rightButton" }));
            Assert.That(BindingPaths(observer.FindAction(CameraInputReader.ZoomActionName, false)),
                Is.EquivalentTo(new[] { "<Mouse>/scroll/y" }));
            Assert.That(BindingPaths(gameplay.FindAction(PlayerInputReader.SprintActionName, false)),
                Is.EquivalentTo(new[] { "<Keyboard>/leftShift" }));
            Assert.That(BindingPaths(mode.FindAction(CameraInputReader.ToggleActionName, false)),
                Is.EquivalentTo(new[] { "<Keyboard>/v" }));
        }

        private static string[] BindingPaths(InputAction action)
        {
            return action.bindings
                .Where(binding => !binding.isComposite)
                .Select(binding => binding.path)
                .Where(path => !string.IsNullOrEmpty(path))
                .ToArray();
        }
    }
}