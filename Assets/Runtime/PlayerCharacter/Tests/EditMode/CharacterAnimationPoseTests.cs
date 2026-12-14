using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.PlayerCharacter
{
    public class CharacterAnimationPoseTests
    {
        [Test]
        public void Map_ClampsSpeedBelowTheDeadzoneToZero()
        {
            var sample = CharacterAnimationPose.Map(Grounded(horizontalSpeed: 0.005f));

            Assert.That(sample.Speed, Is.EqualTo(0f));
            Assert.That(sample.LocomotionPlayback, Is.EqualTo(1f));
        }

        [Test]
        public void Map_KeepsPlaybackAtOneUntilSpeedPassesTheRunThreshold()
        {
            var below = CharacterAnimationPose.Map(Grounded(horizontalSpeed: 4f));
            Assert.That(below.Speed, Is.EqualTo(4f));
            Assert.That(below.LocomotionPlayback, Is.EqualTo(1f));

            var above = CharacterAnimationPose.Map(Grounded(horizontalSpeed: 12f));
            Assert.That(above.LocomotionPlayback, Is.EqualTo(12f / CharacterAnimationPose.RunReferenceSpeed).Within(0.0001f));
        }

        [Test]
        public void Map_UsesExactDashWeights_AndDoesNotSpeedTheDashClip()
        {
            var input = Grounded(horizontalSpeed: 18f);
            input.IsDashing = true;
            input.DashClipLength = 0.4f;
            input.DashDuration = CharacterAnimationPose.DashDuration;

            var sample = CharacterAnimationPose.Map(input);

            Assert.That(sample.DashWeight, Is.EqualTo(1f));
            Assert.That(sample.LocomotionWeight, Is.EqualTo(0f));
            Assert.That(sample.LocomotionPlayback, Is.EqualTo(1f));
            Assert.That(sample.DashPlayback, Is.EqualTo(0.4f / CharacterAnimationPose.DashDuration).Within(0.0001f));
            Assert.That(sample.IsBackstepping, Is.False);
        }

        [Test]
        public void Map_BackstepHoldsARetreatPose_WithoutTheForwardDash()
        {
            var input = Grounded(horizontalSpeed: 14f);
            input.IsBackstepping = true;

            var sample = CharacterAnimationPose.Map(input);

            Assert.That(sample.IsBackstepping, Is.True);
            Assert.That(sample.IsDashing, Is.False);
            Assert.That(sample.DashWeight, Is.EqualTo(0f));
            Assert.That(sample.LocomotionWeight, Is.EqualTo(0f));
            Assert.That(sample.LocomotionPlayback, Is.EqualTo(1f));
            Assert.That(sample.DashPlayback, Is.EqualTo(1f));
        }

        [Test]
        public void Map_GroundedAndAirborneWeightsAreComplements()
        {
            var grounded = CharacterAnimationPose.Map(Grounded(horizontalSpeed: 0f));
            Assert.That(grounded.GroundedWeight, Is.EqualTo(1f));
            Assert.That(grounded.AirborneWeight, Is.EqualTo(0f));

            var airborne = CharacterAnimationPose.Map(Grounded(horizontalSpeed: 0f, grounded: false));
            Assert.That(airborne.GroundedWeight, Is.EqualTo(0f));
            Assert.That(airborne.AirborneWeight, Is.EqualTo(1f));
        }

        [Test]
        public void DampGroundedWeight_SnapsToExactEnds()
        {
            Assert.That(CharacterAnimationPose.DampGroundedWeight(0.0004f, 0f, 0.02f, 0.08f), Is.EqualTo(0f));
            Assert.That(CharacterAnimationPose.DampGroundedWeight(0.9995f, 1f, 0.02f, 0.08f), Is.EqualTo(1f));
        }

        [Test]
        public void SwingStateSpeed_PutsTheStrikeAtTheEndOfTheActiveWindow()
        {
            Assert.That(CharacterAnimationPose.SwingStateSpeed(0.24f), Is.EqualTo(0.24f / 0.08f).Within(0.0001f));
            Assert.That(CharacterAnimationPose.SwingStateSpeed(0.24f, 0.55f), Is.EqualTo(0.24f / 0.55f).Within(0.0001f));
        }

        [Test]
        public void SwingPlayback_TracksTheTimeStillLeftUntilImpact()
        {
            Assert.That(
                CharacterAnimationPose.SwingPlayback(0.12f, 0.24f, 0.8f, 0.04f, 0f),
                Is.EqualTo(0.12f / 0.04f).Within(0.0001f));
        }

        [Test]
        public void SwingPlayback_HoldsTheStrikeUntilImpact()
        {
            Assert.That(CharacterAnimationPose.SwingPlayback(0.24f, 0.24f, 0.8f, 0.05f, 0f), Is.EqualTo(0f));
        }

        [Test]
        public void BowPhasePlayback_SpeedsKnockDrawAndLooseToTheTimeTheyHave()
        {
            CharacterAnimationPose.BowMarks(0.36f, 0.67f, out var pull, out var knock, out var loose, out var end);
            Assert.That(pull, Is.EqualTo(0.36f * CharacterAnimationPose.BowPullShare).Within(0.0001f));
            Assert.That(knock, Is.EqualTo(0.36f * (CharacterAnimationPose.BowPullShare + CharacterAnimationPose.BowKnockShare)).Within(0.0001f));
            Assert.That(loose, Is.EqualTo(0.36f).Within(0.0001f));
            Assert.That(end, Is.EqualTo(0.67f).Within(0.0001f));

            var pullWindow = 0.75f * CharacterAnimationPose.BowPullShare;
            Assert.That(
                CharacterAnimationPose.BowPhasePlayback(0f, 0f, pull, pullWindow),
                Is.EqualTo(pull / pullWindow).Within(0.0001f));

            var tail = end - loose;
            var recovery = 0.27f;
            Assert.That(
                CharacterAnimationPose.BowPhasePlayback(loose, loose, end, recovery),
                Is.EqualTo(tail / recovery).Within(0.0001f));
            Assert.That(CharacterAnimationPose.BowPhasePlayback(loose, knock, loose, 0.2f), Is.EqualTo(0f));
            Assert.That(CharacterAnimationPose.BowPhasePlayback(knock, knock, loose, 0f), Is.GreaterThan(1f));
        }

        [Test]
        public void SwingPlayback_PlaysTheTailAtAuthoredSpeed()
        {
            Assert.That(CharacterAnimationPose.SwingPlayback(0.24f, 0.24f, 0.8f, 0f, 0.28f), Is.EqualTo(1f));
            Assert.That(CharacterAnimationPose.SwingPlayback(0.24f, 0.24f, 0.8f, 0f, 0.05f), Is.EqualTo(1f));
            Assert.That(CharacterAnimationPose.SwingPlayback(0.8f, 0.24f, 0.8f, 0f, 0.1f), Is.EqualTo(0f));
        }

        [Test]
        public void UpperBodyWeight_IsZeroWhileEmpty_AndWhileDead()
        {
            Assert.That(CharacterAnimationPose.UpperBodyWeight(false, false, false), Is.EqualTo(0f));
            Assert.That(CharacterAnimationPose.UpperBodyWeight(true, false, false), Is.EqualTo(1f));
            Assert.That(CharacterAnimationPose.UpperBodyWeight(false, true, false), Is.EqualTo(1f));
            Assert.That(CharacterAnimationPose.UpperBodyWeight(true, true, true), Is.EqualTo(0f));
            Assert.That(CharacterAnimationPose.DeathWeight(true), Is.EqualTo(1f));
            Assert.That(CharacterAnimationPose.DeathWeight(false), Is.EqualTo(0f));
        }

        [Test]
        public void BowLayerWeights_KeepsTheSpineOnTheBaseLayer()
        {
            CharacterAnimationPose.BowLayerWeights(true, true, false, false, out var upper, out var arms);
            Assert.That(upper, Is.EqualTo(0f));
            Assert.That(arms, Is.EqualTo(1f));

            CharacterAnimationPose.BowLayerWeights(false, true, false, false, out upper, out arms);
            Assert.That(upper, Is.EqualTo(1f));
            Assert.That(arms, Is.EqualTo(0f));

            CharacterAnimationPose.BowLayerWeights(true, false, true, false, out upper, out arms);
            Assert.That(upper, Is.EqualTo(1f));
            Assert.That(arms, Is.EqualTo(0f));

            CharacterAnimationPose.BowLayerWeights(true, true, false, true, out upper, out arms);
            Assert.That(upper, Is.EqualTo(0f));
            Assert.That(arms, Is.EqualTo(0f));
        }

        [Test]
        public void VisualYaw_AimsHumanoidForwardAlongX()
        {
            Assert.That(CharacterAnimationPose.VisualYaw(1), Is.EqualTo(90f));
            Assert.That(CharacterAnimationPose.VisualYaw(-1), Is.EqualTo(-90f));
        }

        [Test]
        public void BowInHandRotation_StandsTheLimbsUpAndPointsAlongTheShot()
        {
            var right = CharacterAnimationPose.BowInHandRotation(1);
            Assert.That(Vector3.Angle(right * Vector3.up, Vector3.up), Is.EqualTo(0f).Within(0.001f));
            Assert.That(Vector3.Angle(right * Vector3.forward, Vector3.right), Is.EqualTo(0f).Within(0.001f));

            var left = CharacterAnimationPose.BowInHandRotation(-1);
            Assert.That(Vector3.Angle(left * Vector3.up, Vector3.up), Is.EqualTo(0f).Within(0.001f));
            Assert.That(Vector3.Angle(left * Vector3.forward, Vector3.left), Is.EqualTo(0f).Within(0.001f));
        }

        [Test]
        public void BowArmYaw_SwingsASideAimOntoTheShot()
        {
            Assert.That(CharacterAnimationPose.BowArmYaw(Vector3.forward, 1, out var yaw), Is.True);
            Assert.That(yaw, Is.EqualTo(90f).Within(0.001f));

            var shoulder = new GameObject("Shoulder");
            var hand = new GameObject("Hand");
            hand.transform.SetParent(shoulder.transform, false);
            hand.transform.localPosition = Vector3.forward;
            shoulder.transform.Rotate(Vector3.up, yaw, Space.World);
            var aimed = hand.transform.position;
            aimed.y = 0f;
            Assert.That(Vector3.Angle(aimed, Vector3.right), Is.EqualTo(0f).Within(0.001f));
            Object.DestroyImmediate(shoulder);

            Assert.That(CharacterAnimationPose.BowArmYaw(Vector3.right, 1, out _), Is.False);
            Assert.That(CharacterAnimationPose.BowArmYaw(Vector3.left, 1, out _), Is.False);
        }

        [Test]
        public void AimYawCorrection_TurnsAPosedBodyOntoTheAim()
        {
            Assert.That(CharacterAnimationPose.AimYawCorrection(Vector3.right, 1), Is.EqualTo(0f).Within(0.001f));
            Assert.That(CharacterAnimationPose.AimYawCorrection(Vector3.forward, 1), Is.EqualTo(90f).Within(0.001f));
            Assert.That(
                Mathf.Abs(CharacterAnimationPose.AimYawCorrection(Vector3.right, -1)),
                Is.EqualTo(180f).Within(0.001f));

            var chest = new GameObject("AimChest");
            var left = new GameObject("LeftShoulder");
            var right = new GameObject("RightShoulder");
            left.transform.SetParent(chest.transform, false);
            right.transform.SetParent(chest.transform, false);
            left.transform.localPosition = Vector3.left;
            right.transform.localPosition = Vector3.right;

            var facing = CharacterAnimationPose.ShoulderFacing(right.transform.position, left.transform.position);
            var correction = CharacterAnimationPose.AimYawCorrection(facing, 1);
            chest.transform.Rotate(Vector3.up, correction, Space.World);
            facing = CharacterAnimationPose.ShoulderFacing(right.transform.position, left.transform.position);

            Assert.That(Vector3.Angle(facing, Vector3.right), Is.EqualTo(0f).Within(0.001f));
            Object.DestroyImmediate(chest);
        }

        [Test]
        public void BodyFacing_StraightensASidewaysPelvisOntoTheAim()
        {
            var hips = new GameObject("Hips");
            var left = new GameObject("LeftLeg");
            var right = new GameObject("RightLeg");
            left.transform.SetParent(hips.transform, false);
            right.transform.SetParent(hips.transform, false);
            left.transform.localPosition = Vector3.left;
            right.transform.localPosition = Vector3.right;
            hips.transform.rotation = Quaternion.Euler(0f, 30f, 0f);

            var facing = CharacterAnimationPose.ShoulderFacing(right.transform.position, left.transform.position);
            var correction = CharacterAnimationPose.AimYawCorrection(facing, 1);
            hips.transform.Rotate(Vector3.up, correction, Space.World);
            facing = CharacterAnimationPose.ShoulderFacing(right.transform.position, left.transform.position);

            Assert.That(Vector3.Angle(facing, Vector3.right), Is.EqualTo(0f).Within(0.001f));
            Object.DestroyImmediate(hips);
        }

        [Test]
        public void Apply_DampsAnUnmovingBodyOffTheGround()
        {
            var body = new GameObject(nameof(this.Apply_DampsAnUnmovingBodyOffTheGround));
            var animator = body.AddComponent<CharacterAnimator>();

            var sample = animator.Apply(1f);

            Assert.That(sample.GroundedWeight, Is.EqualTo(0f));
            Assert.That(sample.AirborneWeight, Is.EqualTo(1f));
            Assert.That(sample.DashWeight, Is.EqualTo(0f));
            Assert.That(sample.IsBackstepping, Is.False);
            Object.DestroyImmediate(body);
        }

        [Test]
        public void Apply_RaisesBackstep_WhileTheModuleRetreats()
        {
            var body = new GameObject(nameof(this.Apply_RaisesBackstep_WhileTheModuleRetreats));
            body.SetActive(false);
            var backstep = body.AddComponent<BackstepModule>();
            var animator = body.AddComponent<CharacterAnimator>();
            body.SetActive(true);

            var context = new CharacterSimulationContext
            {
                Command = new CharacterCommand { BackstepDown = true },
                Motor = new CharacterMotorSnapshot { IsStableOnGround = true },
                DeltaTime = 0.016f,
                FacingSign = 1,
            };
            var velocity = Vector3.zero;
            backstep.ContributeVelocity(context, ref velocity);

            var sample = animator.Apply(0.016f);

            Assert.That(backstep.IsBackstepping, Is.True);
            Assert.That(sample.IsBackstepping, Is.True);
            Assert.That(sample.IsDashing, Is.False);
            Assert.That(sample.LocomotionWeight, Is.EqualTo(0f));
            Object.DestroyImmediate(body);
        }

        private static CharacterAnimationInput Grounded(float horizontalSpeed, bool grounded = true)
        {
            return new CharacterAnimationInput
            {
                HorizontalSpeed = horizontalSpeed,
                VerticalSpeed = 0f,
                Grounded = grounded,
                SpeedDeadzone = CharacterAnimationPose.SpeedDeadzone,
                RunReferenceSpeed = CharacterAnimationPose.RunReferenceSpeed,
                DashClipLength = CharacterAnimationPose.DashDuration,
                DashDuration = CharacterAnimationPose.DashDuration,
            };
        }
    }
}
