using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.AI;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.AI.Behavior;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Blocker;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Combat;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Blocker.Tests.EditMode
{
    public class EnemyGuardBehaviourTests
    {
        private GameObject body;
        private HealthBehaviour healthBehaviour;
        private CharacterMovementController movement;
        private EnemyGuardBehaviour guard;
        private StubCombat combat;

        [SetUp]
        public void SetUp()
        {
            this.body = new GameObject("BlockerGuardBody");
            this.body.SetActive(false);
            this.body.transform.position = Vector3.zero;
            this.healthBehaviour = this.body.AddComponent<HealthBehaviour>();
            this.movement = this.body.AddComponent<CharacterMovementController>();
            this.movement.SetFacingSign(1);
            this.body.AddComponent<AICommandBridge>();
            this.body.AddComponent<PlayerTargetSensor>();
            this.combat = this.body.AddComponent<StubCombat>();
            this.guard = this.body.AddComponent<EnemyGuardBehaviour>();

            InvokeMessage(this.healthBehaviour, "Awake");
            InvokeMessage(this.guard, "Awake");
            this.body.SetActive(true);
            InvokeMessage(this.guard, "OnEnable");

            Assert.That(this.healthBehaviour.Health, Is.Not.Null);
            Assert.That(this.guard.IsGuarding, Is.True);
        }

        [TearDown]
        public void TearDown()
        {
            if (this.body != null)
            {
                Object.DestroyImmediate(this.body);
            }
        }

        [Test]
        public void FrontalHit_WhileGuarding_MitigatesToZero()
        {
            var attacker = this.CreateAttacker(x: 1f);
            try
            {
                this.healthBehaviour.Health.TakeDamage(attacker, 20f, null);
                Assert.That(this.healthBehaviour.Health.Current.Value, Is.EqualTo(100f));
            }
            finally
            {
                Object.DestroyImmediate(attacker.gameObject);
            }
        }

        [Test]
        public void BehindHit_WhileGuarding_TakesFullAmount()
        {
            var attacker = this.CreateAttacker(x: -1f);
            try
            {
                this.healthBehaviour.Health.TakeDamage(attacker, 20f, null);
                Assert.That(this.healthBehaviour.Health.Current.Value, Is.EqualTo(80f));
            }
            finally
            {
                Object.DestroyImmediate(attacker.gameObject);
            }
        }

        [Test]
        public void BusySlash_LetsHitsThrough()
        {
            this.combat.Running = true;
            Assert.That(this.guard.IsGuarding, Is.False);

            var attacker = this.CreateAttacker(x: 1f);
            try
            {
                this.healthBehaviour.Health.TakeDamage(attacker, 20f, null);
                Assert.That(this.healthBehaviour.Health.Current.Value, Is.EqualTo(80f));
            }
            finally
            {
                Object.DestroyImmediate(attacker.gameObject);
            }
        }

        [Test]
        public void OpenBreak_LetsHitsThrough()
        {
            this.guard.Break(GuardBreak.OpenSeconds);
            Assert.That(this.guard.IsGuarding, Is.False);

            var attacker = this.CreateAttacker(x: 1f);
            try
            {
                this.healthBehaviour.Health.TakeDamage(attacker, 20f, null);
                Assert.That(this.healthBehaviour.Health.Current.Value, Is.EqualTo(80f));
            }
            finally
            {
                Object.DestroyImmediate(attacker.gameObject);
            }
        }

        [Test]
        public void BreakWindow_ClosesAfterDuration()
        {
            this.guard.Break(0.25f);
            Assert.That(this.guard.IsGuarding, Is.False);
            this.guard.Tick(0.25f);
            Assert.That(this.guard.IsGuarding, Is.True);
        }

        private TestSource CreateAttacker(float x)
        {
            var attacker = new GameObject("Attacker");
            attacker.transform.position = new Vector3(x, 0f, 0f);
            return attacker.AddComponent<TestSource>();
        }

        private static void InvokeMessage(Object target, string methodName)
        {
            var method = target.GetType().GetMethod(
                methodName,
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            Assert.That(method, Is.Not.Null, methodName);
            method.Invoke(target, null);
        }

        private sealed class TestSource : MonoBehaviour, IDamageSource
        {
        }

        private sealed class StubCombat : AICombatBehaviourBase
        {
            public bool Running;

            protected override CombatMoveId MoveId => CombatMoveId.MeleeSlash;

            public override bool IsRunning => this.Running;

            public override bool Begin() => true;
        }
    }
}
