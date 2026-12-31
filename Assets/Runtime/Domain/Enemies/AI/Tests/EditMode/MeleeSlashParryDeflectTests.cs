using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI.Behavior;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.AI
{
    public class MeleeSlashParryDeflectTests
    {
        private GameObject go;
        private TestSlashBehaviour slash;

        [SetUp]
        public void SetUp()
        {
            this.go = new GameObject("ParrySlashEnemy");
            this.go.SetActive(false);
            this.slash = this.go.AddComponent<TestSlashBehaviour>();
            this.go.SetActive(true);
        }

        [TearDown]
        public void TearDown()
        {
            if (this.go != null)
            {
                Object.DestroyImmediate(this.go);
            }
        }

        [Test]
        public void AttackInParryWindow_DeflectsAndCancels()
        {
            Assert.That(this.slash.Begin(), Is.True);
            this.slash.Tick(0.35f);
            Assert.That(this.slash.IsParryWindowOpen, Is.True);

            var deflected = this.slash.TryDeflect(this.slash);
            Assert.That(deflected, Is.True);
            Assert.That(this.slash.IsRunning, Is.False);
            Assert.That(this.slash.IsParryWindowOpen, Is.False);
            Assert.That(this.slash.DeflectCount, Is.EqualTo(1));
        }

        [Test]
        public void AttackEarlyOutsideWindow_DoesNotDeflect()
        {
            Assert.That(this.slash.Begin(), Is.True);
            Assert.That(this.slash.IsParryWindowOpen, Is.False);

            var deflected = this.slash.TryDeflect(this.slash);
            Assert.That(deflected, Is.False);
            Assert.That(this.slash.IsRunning, Is.True);

            this.slash.Tick(0.1f);
            Assert.That(this.slash.IsParryWindowOpen, Is.False);
            Assert.That(this.slash.TryDeflect(this.slash), Is.False);
            Assert.That(this.slash.IsRunning, Is.True);
        }

        [Test]
        public void AfterDeflect_ActivePhaseNeverStarts()
        {
            Assert.That(this.slash.Begin(), Is.True);
            this.slash.Tick(0.35f);
            Assert.That(this.slash.TryDeflect(this.slash), Is.True);

            this.slash.Tick(1f);
            Assert.That(this.slash.ActiveEnterCount, Is.EqualTo(0));
            Assert.That(this.slash.IsRunning, Is.False);
        }

        private sealed class TestSlashBehaviour : AICombatBehaviourBase
        {
            public int DeflectCount { get; private set; }

            public int ActiveEnterCount { get; private set; }

            protected override CombatMoveId MoveId => CombatMoveId.MeleeSlash;

            protected override void Awake()
            {
                this.EnsureCallbacks();
            }

            public override bool Begin()
            {
                this.EnsureCallbacks();
                this.BeginScheduledAttack(0.5f, 0.2f, 0.3f);
                return true;
            }

            private bool callbacksBound;

            private void EnsureCallbacks()
            {
                if (this.callbacksBound)
                {
                    return;
                }

                this.callbacksBound = true;
                base.Awake();
                this.Timeline.Host.OnActiveEnter = () => this.ActiveEnterCount++;
                this.Timeline.Host.OnDeflected = _ => this.DeflectCount++;
            }
        }
    }
}
