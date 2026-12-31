using KinematicCharacterController;
using NUnit.Framework;
using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.Tests.EditMode
{
    public class EnemyDeathFallTests
    {
        [Test]
        public void AirborneMotor_KeepsFalling()
        {
            var motor = CreateMotor(stableOnGround: false);
            try
            {
                Assert.That(EnemyDeath.ShouldKeepFalling(motor, 0f), Is.True);
                Assert.That(
                    EnemyDeath.ShouldKeepFalling(motor, EnemyDeath.MaxAirborneSeconds - 0.01f),
                    Is.True);
            }
            finally
            {
                Object.DestroyImmediate(motor.gameObject);
            }
        }

        [Test]
        public void GroundedMotor_StopsFalling()
        {
            var motor = CreateMotor(stableOnGround: true);
            try
            {
                Assert.That(EnemyDeath.ShouldKeepFalling(motor, 0f), Is.False);
            }
            finally
            {
                Object.DestroyImmediate(motor.gameObject);
            }
        }

        [Test]
        public void FallPastTheCap_StopsFalling()
        {
            var motor = CreateMotor(stableOnGround: false);
            try
            {
                Assert.That(
                    EnemyDeath.ShouldKeepFalling(motor, EnemyDeath.MaxAirborneSeconds),
                    Is.False);
            }
            finally
            {
                Object.DestroyImmediate(motor.gameObject);
            }
        }

        [Test]
        public void DisabledOrMissingMotor_StopsFalling()
        {
            Assert.That(EnemyDeath.ShouldKeepFalling(null, 0f), Is.False);

            var motor = CreateMotor(stableOnGround: false);
            try
            {
                motor.enabled = false;
                Assert.That(EnemyDeath.ShouldKeepFalling(motor, 0f), Is.False);
            }
            finally
            {
                Object.DestroyImmediate(motor.gameObject);
            }
        }

        private static KinematicCharacterMotor CreateMotor(bool stableOnGround)
        {
            var body = new GameObject("CorpseMotor");
            body.SetActive(false);
            body.AddComponent<CapsuleCollider>();
            var motor = body.AddComponent<KinematicCharacterMotor>();
            body.SetActive(true);
            motor.GroundingStatus = new CharacterGroundingReport
            {
                IsStableOnGround = stableOnGround,
                FoundAnyGround = stableOnGround,
                GroundNormal = Vector3.up,
            };
            return motor;
        }
    }
}
