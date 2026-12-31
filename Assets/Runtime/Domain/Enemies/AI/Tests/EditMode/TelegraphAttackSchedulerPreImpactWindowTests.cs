using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.AI
{
    public class TelegraphAttackSchedulerPreImpactWindowTests
    {
        [Test]
        public void PreImpactWindow_IsClosed_UntilLateTelegraph()
        {
            var scheduler = new TelegraphAttackScheduler();
            scheduler.Begin(telegraphDuration: 1f, activeDuration: 0.2f, recoveryDuration: 0.1f, preImpactDefenseWindowDuration: 0.25f);

            Assert.That(scheduler.Phase, Is.EqualTo(AttackExecutionPhase.Telegraph));
            Assert.That(scheduler.IsInPreImpactDefenseWindow, Is.False);
            Assert.That(scheduler.RemainingPreImpactDefenseWindow, Is.EqualTo(0f));

            scheduler.Tick(0.7f);
            Assert.That(scheduler.IsInPreImpactDefenseWindow, Is.False);

            scheduler.Tick(0.1f);
            Assert.That(scheduler.Remaining, Is.EqualTo(0.2f).Within(0.0001f));
            Assert.That(scheduler.IsInPreImpactDefenseWindow, Is.True);
            Assert.That(scheduler.RemainingPreImpactDefenseWindow, Is.EqualTo(0.2f).Within(0.0001f));
        }

        [Test]
        public void PreImpactWindow_Closes_WhenActiveBegins()
        {
            var scheduler = new TelegraphAttackScheduler();
            scheduler.Begin(0.2f, 0.2f, 0.1f, preImpactDefenseWindowDuration: 0.2f);

            Assert.That(scheduler.IsInPreImpactDefenseWindow, Is.True);

            scheduler.Tick(0.2f);
            Assert.That(scheduler.JustEnteredActive, Is.True);
            Assert.That(scheduler.Phase, Is.EqualTo(AttackExecutionPhase.Active));
            Assert.That(scheduler.IsInPreImpactDefenseWindow, Is.False);
            Assert.That(scheduler.RemainingPreImpactDefenseWindow, Is.EqualTo(0f));
        }

        [Test]
        public void ZeroPreImpactWindow_NeverOpens()
        {
            var scheduler = new TelegraphAttackScheduler();
            scheduler.Begin(0.15f, 0.1f, 0f, preImpactDefenseWindowDuration: 0f);

            Assert.That(scheduler.IsInPreImpactDefenseWindow, Is.False);
            scheduler.Tick(0.1f);
            Assert.That(scheduler.IsInPreImpactDefenseWindow, Is.False);
        }
    }
}
