using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Abilities;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode
{
    public class AbilityCancelCastTests
    {
        private GameObject host;
        private Ability ability;
        private TimedWindup windup;
        private ActiveWindowDelivery window;
        private TimedRecovery recovery;

        [SetUp]
        public void SetUp()
        {
            this.host = new GameObject(nameof(AbilityCancelCastTests));
            this.host.SetActive(false);
            this.ability = this.host.AddComponent<Ability>();
            this.host.AddComponent<PressTrigger>();
            this.windup = this.host.AddComponent<TimedWindup>();
            this.window = this.host.AddComponent<ActiveWindowDelivery>();
            this.recovery = this.host.AddComponent<TimedRecovery>();
            this.windup.SetDuration(0.2f);
            this.window.SetDuration(0.12f);
            this.recovery.SetDuration(0.5f);
            this.ability.AutoBindFromSiblings();
            this.host.SetActive(true);
        }

        [TearDown]
        public void TearDown()
        {
            if (this.host != null)
            {
                Object.DestroyImmediate(this.host);
            }
        }

        [Test]
        public void CancelCast_DuringWindup_ReturnsToIdleWithoutFiring()
        {
            this.ability.Trigger.Pull();
            Assert.That(this.ability.State, Is.EqualTo(AbilityState.Windup));

            Assert.That(this.ability.CancelCast(includeActive: false), Is.True);

            Assert.That(this.ability.State, Is.EqualTo(AbilityState.Idle));
            Assert.That(this.window.IsActive, Is.False);
            this.ability.Tick(0.2f);
            Assert.That(this.ability.State, Is.EqualTo(AbilityState.Idle));
        }

        [Test]
        public void CancelCast_DuringActive_EndsTheWindowAndSkipsRecovery()
        {
            this.windup.SetDuration(0f);
            this.ability.Trigger.Pull();
            Assert.That(this.ability.State, Is.EqualTo(AbilityState.Firing));
            Assert.That(this.window.IsActive, Is.True);

            Assert.That(this.ability.CancelCast(includeActive: true), Is.True);

            Assert.That(this.ability.State, Is.EqualTo(AbilityState.Idle));
            Assert.That(this.window.IsActive, Is.False);
            this.ability.Tick(0.2f);
            Assert.That(this.ability.State, Is.EqualTo(AbilityState.Idle));
        }

        [Test]
        public void CancelCast_DuringRecovery_ReturnsToIdle()
        {
            this.EnterRecovery();

            Assert.That(this.ability.CancelCast(includeActive: false), Is.True);

            Assert.That(this.ability.State, Is.EqualTo(AbilityState.Idle));
        }

        [Test]
        public void CancelCast_WithoutActive_LeavesTheHitWindowRunning()
        {
            this.windup.SetDuration(0f);
            this.ability.Trigger.Pull();

            Assert.That(this.ability.CancelCast(includeActive: false), Is.False);

            Assert.That(this.ability.State, Is.EqualTo(AbilityState.Firing));
            Assert.That(this.window.IsActive, Is.True);
        }

        [Test]
        public void RequestStop_DuringRecovery_LeavesTheCastInRecovery()
        {
            this.EnterRecovery();

            this.ability.RequestStop();

            Assert.That(this.ability.State, Is.EqualTo(AbilityState.Recovery));
        }

        private void EnterRecovery()
        {
            this.windup.SetDuration(0f);
            this.ability.Trigger.Pull();
            this.ability.Tick(0.2f);
            Assert.That(this.ability.State, Is.EqualTo(AbilityState.Recovery));
        }
    }
}
