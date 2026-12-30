using System.Collections;
using Hearthvale.Presentation.CameraSystem;
using Hearthvale.Presentation.Npc;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Hearthvale.Tests.PlayMode
{
    /// <summary>
    /// Verifies the D11 scope revision: clicking a roster row/portrait in observer mode requests a
    /// one-shot observer focus on that NPC, while resident mode and transitions never move the camera.
    /// </summary>
    public sealed class NpcRosterObserverFocusPlayModeTests
    {
        private const string VillageScenePath = "Assets/_Project/Scenes/Village.unity";

        [UnityTearDown]
        public IEnumerator TearDownVillage()
        {
            yield return UnloadSceneIfLoaded();
        }

        [UnityTest]
        public IEnumerator ObserverSelectionFocusesOnClickedNpcAndSwitchesBetweenNpcs()
        {
            yield return LoadVillage();
            var controller = FindCameraSystem();
            var view = FindRosterView();
            yield return WaitFrames(10);
            Assert.That(controller.IsInitialized, Is.True, controller.InitializationError);

            Assert.That(controller.RequestToggle(), Is.True);
            yield return WaitForPhase(controller, CameraTransitionPhase.StableObserver,
                controller.Rig.Config.TransitionDuration + 1f);

            var bran = FindNpc("Village/Npcs/BlacksmithBran");
            view.EntryButton(1).onClick.Invoke();
            yield return WaitFrames(3);
            Assert.That(view.SelectedIndex, Is.EqualTo(1));
            AssertPivotNear(controller.Rig.CurrentObserverPose.Pivot, bran.position, "BlacksmithBran");
            var branPivot = controller.Rig.CurrentObserverPose.Pivot;

            var sela = FindNpc("Village/Npcs/MerchantSela");
            view.EntryButton(2).onClick.Invoke();
            yield return WaitFrames(3);
            Assert.That(view.SelectedIndex, Is.EqualTo(2));
            AssertPivotNear(controller.Rig.CurrentObserverPose.Pivot, sela.position, "MerchantSela");
            Assert.That(HorizontalDistance(controller.Rig.CurrentObserverPose.Pivot, branPivot), Is.GreaterThan(1f),
                "Focusing a different NPC must move the observer pivot to the new NPC.");
        }

        [UnityTest]
        public IEnumerator ResidentSelectionExpandsDetailWithoutMovingCamera()
        {
            yield return LoadVillage();
            var controller = FindCameraSystem();
            var view = FindRosterView();
            yield return WaitFrames(12);
            Assert.That(controller.CurrentMode, Is.EqualTo(CameraMode.Resident));
            Assert.That(controller.Phase, Is.EqualTo(CameraTransitionPhase.StableResident));

            var cameraBefore = controller.Rig.TargetCamera.transform.position;
            view.EntryButton(2).onClick.Invoke();
            yield return WaitFrames(1);
            var cameraAfter = controller.Rig.TargetCamera.transform.position;

            Assert.That(view.SelectedIndex, Is.EqualTo(2), "Resident click must still expand the detail.");
            Assert.That(controller.CurrentMode, Is.EqualTo(CameraMode.Resident),
                "Resident click must not switch the camera into observer focus.");
            Assert.That(controller.Phase, Is.EqualTo(CameraTransitionPhase.StableResident));
            Assert.That(HorizontalDistance(cameraAfter, cameraBefore), Is.LessThan(1f),
                "Resident click must not snap the camera toward the clicked NPC.");
        }

        [UnityTest]
        public IEnumerator ClickDuringObserverTransitionIsIgnored()
        {
            yield return LoadVillage();
            var controller = FindCameraSystem();
            var view = FindRosterView();
            yield return WaitFrames(10);
            Assert.That(controller.IsInitialized, Is.True, controller.InitializationError);

            Assert.That(controller.RequestToggle(), Is.True);
            yield return null;
            Assert.That(controller.Phase, Is.EqualTo(CameraTransitionPhase.EnteringObserver));

            view.EntryButton(1).onClick.Invoke();
            yield return null;
            Assert.That(controller.Phase, Is.EqualTo(CameraTransitionPhase.EnteringObserver),
                "Clicking during the observer transition must not force a stable focus snapshot.");

            yield return WaitForPhase(controller, CameraTransitionPhase.StableObserver,
                controller.Rig.Config.TransitionDuration + 1f);

            var overview = controller.Rig.Config.CreateOverviewPose().Pivot;
            var bran = FindNpc("Village/Npcs/BlacksmithBran");
            var pivot = controller.Rig.CurrentObserverPose.Pivot;
            Assert.That(HorizontalDistance(pivot, overview), Is.LessThan(HorizontalDistance(pivot, bran.position)),
                "Ignored transition click must leave the observer at the overview preset, not the clicked NPC.");
        }

        [UnityTest]
        public IEnumerator FocusedObserverCameraDoesNotFollowAndStaysClear()
        {
            yield return LoadVillage();
            var controller = FindCameraSystem();
            var view = FindRosterView();
            yield return WaitFrames(10);

            Assert.That(controller.RequestToggle(), Is.True);
            yield return WaitForPhase(controller, CameraTransitionPhase.StableObserver,
                controller.Rig.Config.TransitionDuration + 1f);

            view.EntryButton(2).onClick.Invoke();
            yield return WaitFrames(3);

            var settled = controller.Rig.TargetCamera.transform.position;
            var settledPivot = controller.Rig.CurrentObserverPose.Pivot;
            for (var frame = 0; frame < 20; frame++)
            {
                yield return null;
                Assert.That(Vector3.Distance(controller.Rig.TargetCamera.transform.position, settled), Is.LessThan(0.1f),
                    "A focused observer camera must remain still (one-shot, not following).");
            }

            Assert.That(HorizontalDistance(controller.Rig.CurrentObserverPose.Pivot, settledPivot), Is.LessThan(0.1f));

            // Pass-through contract: focus may overlap buildings/trees; only ground/cliffs/map bounds constrain.
            Assert.That(settled.y, Is.GreaterThan(0.5f), "Focused observer camera must stay above the ground.");
            var config = controller.Rig.Config;
            Assert.That(controller.Rig.CurrentObserverPose.Pivot.x,
                Is.InRange(config.ObserverPivotMinX - 0.01f, config.ObserverPivotMaxX + 0.01f));
            Assert.That(controller.Rig.CurrentObserverPose.Pivot.z,
                Is.InRange(config.ObserverPivotMinZ - 0.01f, config.ObserverPivotMaxZ + 0.01f));
            Physics.SyncTransforms();
            var radius = config.CameraCollisionRadius - 0.02f;
            var overlaps = Physics.OverlapSphere(settled, radius, ~0, QueryTriggerInteraction.Ignore);
            foreach (var hit in overlaps)
            {
                Assert.That(IsObstacleCollider(hit), Is.False,
                    "Focused observer camera must not penetrate retained ground/cliff geometry at " + settled.ToString("F3"));
            }
        }

        [UnityTest]
        public IEnumerator ExitingAndReenteringObserverRestoresFocusedPose()
        {
            yield return LoadVillage();
            var controller = FindCameraSystem();
            var view = FindRosterView();
            yield return WaitFrames(10);

            Assert.That(controller.RequestToggle(), Is.True);
            yield return WaitForPhase(controller, CameraTransitionPhase.StableObserver,
                controller.Rig.Config.TransitionDuration + 1f);
            view.EntryButton(3).onClick.Invoke();
            yield return WaitFrames(3);
            var focused = controller.Rig.CurrentObserverPose;

            Assert.That(controller.RequestToggle(), Is.True);
            yield return WaitForPhase(controller, CameraTransitionPhase.StableResident,
                controller.Rig.Config.TransitionDuration + 1f);

            Assert.That(controller.RequestToggle(), Is.True);
            yield return WaitForPhase(controller, CameraTransitionPhase.StableObserver,
                controller.Rig.Config.TransitionDuration + 1f);
            yield return WaitFrames(2);

            var restored = controller.Rig.CurrentObserverPose;
            Assert.That(HorizontalDistance(restored.Pivot, focused.Pivot), Is.LessThan(1f),
                "Re-entering observer mode must restore the focused observer pivot.");
            Assert.That(restored.Yaw, Is.EqualTo(focused.Yaw).Within(1f));
            Assert.That(restored.Pitch, Is.EqualTo(focused.Pitch).Within(1f));
            Assert.That(restored.Distance, Is.EqualTo(focused.Distance).Within(1f));
        }

        private static void AssertPivotNear(Vector3 pivot, Vector3 npcPosition, string label)
        {
            Assert.That(HorizontalDistance(pivot, npcPosition), Is.LessThan(0.75f),
                "Observer pivot for " + label + " should sit over the NPC. pivot=" + pivot.ToString("F2") +
                " npc=" + npcPosition.ToString("F2"));
        }

        private static bool IsObstacleCollider(Collider collider)
        {
            if (collider == null || collider.isTrigger)
            {
                return false;
            }

            var transform = collider.transform;
            var path = transform.name;
            while (transform.parent != null)
            {
                transform = transform.parent;
                path = transform.name + "/" + path;
            }

            // Retained geometry only; buildings/trees/props/large obstacles/bridges are pass-through.
            return path.StartsWith("Village/Environment/Collision/Ground/") ||
                   path.StartsWith("Village/Environment/Collision/Cliffs/");
        }

        private static Transform FindNpc(string path)
        {
            var go = GameObject.Find(path);
            Assert.That(go, Is.Not.Null, path);
            return go.transform;
        }

        private static NpcRosterView FindRosterView()
        {
            var go = GameObject.Find("Village/DebugCanvas/NpcRosterPanel");
            Assert.That(go, Is.Not.Null, "NpcRosterPanel missing.");
            var view = go.GetComponent<NpcRosterView>();
            Assert.That(view, Is.Not.Null);
            return view;
        }

        private static CameraSystemController FindCameraSystem()
        {
            var controller = Object.FindObjectOfType<CameraSystemController>(true);
            Assert.That(controller, Is.Not.Null, "CameraSystemController missing.");
            return controller;
        }

        private static float HorizontalDistance(Vector3 first, Vector3 second)
        {
            first.y = 0f;
            second.y = 0f;
            return Vector3.Distance(first, second);
        }

        private static IEnumerator LoadVillage()
        {
            yield return UnloadSceneIfLoaded();
            var operation = SceneManager.LoadSceneAsync(VillageScenePath, LoadSceneMode.Single);
            Assert.That(operation, Is.Not.Null);
            yield return operation;
            var scene = SceneManager.GetSceneByPath(VillageScenePath);
            Assert.That(scene.IsValid() && scene.isLoaded, Is.True);
            SceneManager.SetActiveScene(scene);
            yield return WaitFrames(5);
        }

        private static IEnumerator UnloadSceneIfLoaded()
        {
            var scene = SceneManager.GetSceneByPath(VillageScenePath);
            if (scene.IsValid() && scene.isLoaded)
            {
                if (SceneManager.sceneCount == 1)
                {
                    SceneManager.CreateScene("NpcRosterObserverFocusTestHost");
                }

                yield return SceneManager.UnloadSceneAsync(scene);
            }
        }

        private static IEnumerator WaitForPhase(CameraSystemController controller, CameraTransitionPhase phase,
            float timeoutSeconds)
        {
            var deadline = Time.realtimeSinceStartup + timeoutSeconds;
            while (controller.Phase != phase && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }

            Assert.That(controller.Phase, Is.EqualTo(phase));
        }

        private static IEnumerator WaitFrames(int count)
        {
            for (var i = 0; i < count; i++)
            {
                yield return null;
            }
        }
    }
}
