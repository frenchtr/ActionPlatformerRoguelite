using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.AI;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.AI.Tests.EditMode
{
    public class EnemyHitInterruptTests
    {
        private GameObject enemy;
        private GameObject player;
        private HealthBehaviour health;
        private ChaseBehaviour chase;
        private MeleeSlashBehaviour slash;
        private EnemyHitInterrupt interrupt;
        private PlayerTargetSensor sensor;

        [SetUp]
        public void SetUp()
        {
            this.enemy = new GameObject(nameof(EnemyHitInterruptTests));
            this.player = new GameObject("PlayerTarget");
            this.enemy.SetActive(false);
            this.health = this.enemy.AddComponent<HealthBehaviour>();
            this.enemy.AddComponent<AICommandBridge>();
            this.sensor = this.enemy.AddComponent<PlayerTargetSensor>();
            this.chase = this.enemy.AddComponent<ChaseBehaviour>();
            this.slash = this.enemy.AddComponent<MeleeSlashBehaviour>();
            this.interrupt = this.enemy.AddComponent<EnemyHitInterrupt>();
            this.enemy.SetActive(true);
            this.sensor.SetPlayerTarget(this.player.transform);
        }

        [TearDown]
        public void TearDown()
        {
            if (this.enemy != null)
            {
                Object.DestroyImmediate(this.enemy);
            }

            if (this.player != null)
            {
                Object.DestroyImmediate(this.player);
            }
        }

        [Test]
        public void DamageDuringChase_CancelsChaseAndStaggers()
        {
            Assert.That(this.chase.Begin(1.5f), Is.True);
            Assert.That(this.chase.IsRunning, Is.True);

            this.interrupt.HandleDamaged(new DamagedSignal
            {
                Target = this.health,
                Amount = 10f,
            });

            Assert.That(this.chase.IsRunning, Is.False);
            Assert.That(this.interrupt.IsStaggered, Is.True);
            Assert.That(this.chase.CanRun, Is.False);
        }

        [Test]
        public void DamageDuringActiveSlash_DoesNotCancelOrStagger()
        {
            SetPrivate(this.slash, "telegraphDuration", 0.2f);
            SetPrivate(this.slash, "activeDuration", 0.2f);
            SetPrivate(this.slash, "recoveryDuration", 0.2f);
            Assert.That(this.slash.Begin(), Is.True);
            this.slash.Tick(0.25f);
            Assert.That(this.slash.IsRunning, Is.True);

            this.interrupt.HandleDamaged(new DamagedSignal
            {
                Target = this.health,
                Amount = 10f,
            });

            Assert.That(this.slash.IsRunning, Is.True);
            Assert.That(this.interrupt.IsStaggered, Is.False);
        }

        private static void SetPrivate(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(
                fieldName,
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, fieldName);
            field.SetValue(target, value);
        }
    }
}
