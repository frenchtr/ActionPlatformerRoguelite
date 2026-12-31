using System.Collections;
using KinematicCharacterController;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Application.Encounters.Boss;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters.Boss;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Encounters.Boss;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms;
using TravisRFrench.ActionPlatformerRoguelite.Application.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.StartingWeapons;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.PlayMode.Rooms
{
    public class LevelModuleAlignKccPlayModeTests
    {
        private Scene loadedBossScene;

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (this.loadedBossScene.IsValid() && this.loadedBossScene.isLoaded)
            {
                var unloadOp = SceneManager.UnloadSceneAsync(this.loadedBossScene);
                if (unloadOp != null)
                {
                    while (!unloadOp.isDone)
                    {
                        yield return null;
                    }
                }
            }

            this.loadedBossScene = default;
        }

        [UnityTest]
        public IEnumerator BossScene_SnappedToDistantCoupler_KeepsBossGroundedInsideRoom()
        {
            var loadOp = SceneManager.LoadSceneAsync("Boss", LoadSceneMode.Additive);
            Assert.That(loadOp, Is.Not.Null, "Boss scene must be in EditorBuildSettings.");
            while (!loadOp.isDone)
            {
                yield return null;
            }

            this.loadedBossScene = SceneManager.GetSceneByName("Boss");
            Assert.That(this.loadedBossScene.isLoaded, Is.True);

            FindBossModuleAndMarker(this.loadedBossScene, out var bossModule, out var bossMarker);
            Assert.That(bossModule, Is.Not.Null, "Boss scene should contain a LevelModule.");
            Assert.That(bossMarker, Is.Not.Null, "Boss scene should contain a BossMarker.");

            var motor = bossMarker.GetComponent<KinematicCharacterMotor>();
            Assert.That(motor, Is.Not.Null, "Boss should have a KinematicCharacterMotor.");

            var targetCouplerPosition = new Vector3(200f, 0f, 0f);
            LevelModuleAlign.SnapPreviousOntoWorldPoint(bossModule, targetCouplerPosition);

            var expectedX = bossMarker.transform.position.x;
            Assert.That(expectedX, Is.GreaterThan(200f), "Boss should be aligned inside the shifted Boss room.");

            for (var i = 0; i < 30; i++)
            {
                yield return new WaitForFixedUpdate();
            }

            Assert.That(
                bossMarker.transform.position.x,
                Is.EqualTo(expectedX).Within(1.0f),
                $"Boss snapped back away from aligned room (expected ~{expectedX}, actual {bossMarker.transform.position.x}).");
            Assert.That(
                bossMarker.transform.position.y,
                Is.GreaterThan(-0.15f).And.LessThan(1.0f),
                $"Boss fell through the floor (y={bossMarker.transform.position.y}).");
            Assert.That(
                motor.GroundingStatus.IsStableOnGround,
                Is.True,
                "Boss motor should remain stably grounded on the aligned Boss room floor.");
        }

        [UnityTest]
        public IEnumerator ModuleStreamer_ApplyWorldDelta_ShiftsChildMotorAndKeepsGrounded()
        {
            var loadOp = SceneManager.LoadSceneAsync("Boss", LoadSceneMode.Additive);
            Assert.That(loadOp, Is.Not.Null);
            while (!loadOp.isDone)
            {
                yield return null;
            }

            this.loadedBossScene = SceneManager.GetSceneByName("Boss");
            FindBossModuleAndMarker(this.loadedBossScene, out var bossModule, out var bossMarker);
            Assert.That(bossModule, Is.Not.Null);
            Assert.That(bossMarker, Is.Not.Null);

            LevelModuleAlign.SnapPreviousOntoWorldPoint(bossModule, new Vector3(180f, 0f, 0f));
            for (var i = 0; i < 5; i++)
            {
                yield return new WaitForFixedUpdate();
            }

            var posBefore = bossMarker.transform.position;
            var delta = new Vector3(-150f, 0f, 0f);
            var streamer = new ModuleStreamer();
            streamer.RegisterExisting(0, this.loadedBossScene, bossModule);
            streamer.ApplyWorldDelta(delta, playerRoot: null);

            for (var i = 0; i < 15; i++)
            {
                yield return new WaitForFixedUpdate();
            }

            Assert.That(
                bossMarker.transform.position.x,
                Is.EqualTo(posBefore.x + delta.x).Within(1.0f),
                "Child motor should shift by world delta during floating-origin recenter.");
            Assert.That(
                bossMarker.transform.position.y,
                Is.GreaterThan(-0.15f).And.LessThan(1.0f),
                $"Child motor fell through the floor after world delta (y={bossMarker.transform.position.y}).");
        }

        private static void FindBossModuleAndMarker(Scene scene, out LevelModule bossModule, out BossMarker bossMarker)
        {
            bossModule = null;
            bossMarker = null;
            var roots = scene.GetRootGameObjects();
            for (var i = 0; i < roots.Length; i++)
            {
                bossModule ??= roots[i].GetComponentInChildren<LevelModule>(true);
                bossMarker ??= roots[i].GetComponentInChildren<BossMarker>(true);
            }
        }
    }
}
