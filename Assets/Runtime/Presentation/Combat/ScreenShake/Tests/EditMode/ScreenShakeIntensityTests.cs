using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Combat.ScreenShake;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Combat.ScreenShake;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Combat.ScreenShake.Tests.EditMode
{
    public class ScreenShakeIntensityTests
    {
        private ScreenShakeIntensitySettings settings;

        [SetUp]
        public void SetUp()
        {
            this.settings = new ScreenShakeIntensitySettings
            {
                IncomingContactBase = 0.85f,
                IncomingStrikeBase = 1f,
                IncomingGenericBase = 0.9f,
                OutgoingHitBase = 0.45f,
                TimedBlockBase = 1.35f,
                ParryDeflectBase = 1.4f,
                BossTierScalar = 1f,
                EliteTierScalar = 0.65f,
                NormalTierScalar = 0.35f,
                ReferenceDamage = 20f,
                ParryReferenceAmount = 20f,
                MinForce = 0.05f,
                MaxForce = 1.5f,
            };
        }

        [Test]
        public void ComputeForce_TimedBlock_StrongerThanEatingSameHit()
        {
            var eaten = ScreenShakeIntensity.ComputeForce(
                ScreenShakeAttackKind.IncomingStrike,
                ScreenShakeEnemyTier.Boss,
                20f,
                this.settings);
            var blocked = ScreenShakeIntensity.ComputeForce(
                ScreenShakeAttackKind.TimedBlock,
                ScreenShakeEnemyTier.Boss,
                20f,
                this.settings);

            Assert.That(eaten, Is.EqualTo(1f).Within(0.0001f));
            Assert.That(blocked, Is.EqualTo(1.35f).Within(0.0001f));
            Assert.That(blocked, Is.GreaterThan(eaten));
        }

        [Test]
        public void ComputeForce_BossIncomingStrike_ScalesWithDamage()
        {
            var low = ScreenShakeIntensity.ComputeForce(
                ScreenShakeAttackKind.IncomingStrike,
                ScreenShakeEnemyTier.Boss,
                10f,
                this.settings);
            var high = ScreenShakeIntensity.ComputeForce(
                ScreenShakeAttackKind.IncomingStrike,
                ScreenShakeEnemyTier.Boss,
                20f,
                this.settings);

            Assert.That(low, Is.EqualTo(0.5f).Within(0.0001f));
            Assert.That(high, Is.EqualTo(1f).Within(0.0001f));
            Assert.That(high, Is.GreaterThan(low));
        }

        [Test]
        public void ComputeForce_EnemyTiers_BossGreaterThanEliteGreaterThanNormal()
        {
            var boss = ScreenShakeIntensity.ComputeForce(
                ScreenShakeAttackKind.OutgoingHit,
                ScreenShakeEnemyTier.Boss,
                20f,
                this.settings);
            var elite = ScreenShakeIntensity.ComputeForce(
                ScreenShakeAttackKind.OutgoingHit,
                ScreenShakeEnemyTier.Elite,
                20f,
                this.settings);
            var normal = ScreenShakeIntensity.ComputeForce(
                ScreenShakeAttackKind.OutgoingHit,
                ScreenShakeEnemyTier.Normal,
                20f,
                this.settings);

            Assert.That(boss, Is.EqualTo(0.45f).Within(0.0001f));
            Assert.That(elite, Is.EqualTo(0.45f * 0.65f).Within(0.0001f));
            Assert.That(normal, Is.EqualTo(0.45f * 0.35f).Within(0.0001f));
            Assert.That(boss, Is.GreaterThan(elite));
            Assert.That(elite, Is.GreaterThan(normal));
        }

        [Test]
        public void ComputeForce_Overkill_ClampsToMax()
        {
            var force = ScreenShakeIntensity.ComputeForce(
                ScreenShakeAttackKind.IncomingStrike,
                ScreenShakeEnemyTier.Boss,
                999f,
                this.settings);

            Assert.That(force, Is.EqualTo(1.5f).Within(0.0001f));
        }

        [Test]
        public void ComputeForce_BelowMin_ReturnsZero()
        {
            var force = ScreenShakeIntensity.ComputeForce(
                ScreenShakeAttackKind.OutgoingHit,
                ScreenShakeEnemyTier.Normal,
                1f,
                this.settings);

            // 0.45 * 0.35 * (1/20) = 0.007875 < MinForce 0.05
            Assert.That(force, Is.EqualTo(0f));
        }

        [Test]
        public void ComputeForce_InvalidInputs_ReturnZero()
        {
            Assert.That(
                ScreenShakeIntensity.ComputeForce(
                    ScreenShakeAttackKind.None,
                    ScreenShakeEnemyTier.Boss,
                    20f,
                    this.settings),
                Is.EqualTo(0f));
            Assert.That(
                ScreenShakeIntensity.ComputeForce(
                    ScreenShakeAttackKind.IncomingStrike,
                    ScreenShakeEnemyTier.None,
                    20f,
                    this.settings),
                Is.EqualTo(0f));
            Assert.That(
                ScreenShakeIntensity.ComputeForce(
                    ScreenShakeAttackKind.IncomingStrike,
                    ScreenShakeEnemyTier.Boss,
                    0f,
                    this.settings),
                Is.EqualTo(0f));
            Assert.That(
                ScreenShakeIntensity.ComputeForce(
                    ScreenShakeAttackKind.IncomingStrike,
                    ScreenShakeEnemyTier.Boss,
                    20f,
                    null),
                Is.EqualTo(0f));
        }
    }
}
