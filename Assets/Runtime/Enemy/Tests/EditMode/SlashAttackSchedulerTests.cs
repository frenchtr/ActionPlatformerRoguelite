using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Enemy;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Enemy.Tests.EditMode
{
    public class SlashAttackSchedulerTests
    {
        [Test]
        public void Tick_AfterInitialDelay_ActivatesSlash()
        {
            var scheduler = new SlashAttackScheduler(initialDelay: 0.5f);

            scheduler.Tick(0.4f, interval: 2f, activeDuration: 0.2f);
            Assert.That(scheduler.IsActive, Is.False);
            Assert.That(scheduler.JustActivated, Is.False);

            scheduler.Tick(0.2f, interval: 2f, activeDuration: 0.2f);
            Assert.That(scheduler.IsActive, Is.True);
            Assert.That(scheduler.JustActivated, Is.True);
        }

        [Test]
        public void Tick_DuringActiveWindow_DeactivatesAfterDuration()
        {
            var scheduler = new SlashAttackScheduler(initialDelay: 0f);

            scheduler.Tick(0.01f, interval: 2f, activeDuration: 0.2f);
            Assert.That(scheduler.IsActive, Is.True);

            scheduler.Tick(0.25f, interval: 2f, activeDuration: 0.2f);
            Assert.That(scheduler.IsActive, Is.False);
            Assert.That(scheduler.JustDeactivated, Is.True);
        }

        [Test]
        public void Tick_AfterDeactivate_WaitsFullIntervalBeforeNextSlash()
        {
            var scheduler = new SlashAttackScheduler(initialDelay: 0f);

            scheduler.Tick(0.01f, interval: 1f, activeDuration: 0.1f);
            scheduler.Tick(0.2f, interval: 1f, activeDuration: 0.1f);
            Assert.That(scheduler.IsActive, Is.False);

            scheduler.Tick(0.9f, interval: 1f, activeDuration: 0.1f);
            Assert.That(scheduler.IsActive, Is.False);

            scheduler.Tick(0.2f, interval: 1f, activeDuration: 0.1f);
            Assert.That(scheduler.IsActive, Is.True);
            Assert.That(scheduler.JustActivated, Is.True);
        }
    }
}
