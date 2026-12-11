using System.Reflection;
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

        [SetUp]
        public void SetUp()
        {
            this.enemy = new GameObject(nameof(EnemyHitInterruptTests));
            this.player = new GameObject("PlayerTarget");
            this.player.transform.position = new Vector3(3f, 0f, 0f);

            this.enemy.SetActive(false);
            this.health = this.enemy.AddComponent<HealthBehaviour>();
            this.enemy.AddComponent<AICommandBridge>();
            var sensor = this.enemy.AddComponent<PlayerTargetSensor>();
            this.chase = this.enemy.AddComponent<ChaseBehaviour>();
            this.slash = this.enemy.AddComponent<MeleeSlashBehaviour>();
            this.interrupt = this.enemy.AddComponent<EnemyHitInterrupt>();
            this.enemy.SetActive(true);

            sensor.SetPlayerTarget(this.player.transform);
            SetPrivate(this.chase, "targetSensor", sensor);
            SetPrivate(this.interrupt, "healthBehaviour", this.health);
            SetPrivate(this.interrupt, "chase", this.chase);
            SetPrivate(this.interrupt, "combatVerbs", new AICombatBehaviourBase[] { this.slash });
            SetPrivate(this.interrupt, "verbs", new AIVerbBase[] { this.slash });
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
            SetPrivate(this.chase, "isRunning", true);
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
            var scheduler = GetPrivate<TelegraphAttackScheduler>(this.slash, "scheduler");
            scheduler.Begin(
                telegraphDuration: 0.05f,
                activeDuration: 0.4f,
                recoveryDuration: 0.2f);
            scheduler.Tick(0.05f);
            Assert.That(scheduler.Phase, Is.EqualTo(AttackExecutionPhase.Active));
            Assert.That(this.slash.IsRunning, Is.True);

            this.interrupt.HandleDamaged(new DamagedSignal
            {
                Target = this.health,
                Amount = 10f,
            });

            Assert.That(this.slash.IsRunning, Is.True);
            Assert.That(scheduler.Phase, Is.EqualTo(AttackExecutionPhase.Active));
            Assert.That(this.interrupt.IsStaggered, Is.False);
        }

        private static void SetPrivate(object target, string fieldName, object value)
        {
            var type = target.GetType();
            FieldInfo field = null;
            while (type != null && field == null)
            {
                field = type.GetField(
                    fieldName,
                    BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                type = type.BaseType;
            }

            Assert.That(field, Is.Not.Null, fieldName);
            field.SetValue(target, value);
        }

        private static T GetPrivate<T>(object target, string fieldName)
        {
            var type = target.GetType();
            FieldInfo field = null;
            while (type != null && field == null)
            {
                field = type.GetField(
                    fieldName,
                    BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                type = type.BaseType;
            }

            Assert.That(field, Is.Not.Null, fieldName);
            return (T)field.GetValue(target);
        }
    }
}
