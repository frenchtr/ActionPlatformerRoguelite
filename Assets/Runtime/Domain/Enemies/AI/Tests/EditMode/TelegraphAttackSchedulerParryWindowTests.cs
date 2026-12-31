using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.AI
{
    public class TelegraphAttackSchedulerParryWindowTests
    {
        [Test]
        public void PreImpactWindow_OpensOnlyInLateTelegraph()
        {
            var scheduler = new TelegraphAttackScheduler();
            scheduler.Begin(telegraphDuration: 0.5f, activeDuration: 0.2f, recoveryDuration: 0.3f, preImpactDefenseWindowDuration: 0.2f);

            Assert.That(scheduler.Phase, Is.EqualTo(AttackExecutionPhase.Telegraph));
            Assert.That(scheduler.IsInPreImpactDefenseWindow, Is.False);

            scheduler.Tick(0.25f);
            Assert.That(scheduler.IsInPreImpactDefenseWindow, Is.False);
            Assert.That(scheduler.RemainingPreImpactDefenseWindow, Is.EqualTo(0f));

            scheduler.Tick(0.05f);
            Assert.That(scheduler.Remaining, Is.EqualTo(0.2f).Within(0.0001f));
            Assert.That(scheduler.IsInPreImpactDefenseWindow, Is.True);
            Assert.That(scheduler.RemainingPreImpactDefenseWindow, Is.EqualTo(0.2f).Within(0.0001f));

            scheduler.Tick(0.2f);
            Assert.That(scheduler.Phase, Is.EqualTo(AttackExecutionPhase.Active));
            Assert.That(scheduler.IsInPreImpactDefenseWindow, Is.False);
        }

        [Test]
        public void ZeroPreImpactWindow_NeverOpens()
        {
            var scheduler = new TelegraphAttackScheduler();
            scheduler.Begin(0.3f, 0.1f, 0.1f, preImpactDefenseWindowDuration: 0f);
            scheduler.Tick(0.29f);
            Assert.That(scheduler.IsInPreImpactDefenseWindow, Is.False);
        }

        [Test]
        public void Cancel_ClearsPreImpactWindow()
        {
            var scheduler = new TelegraphAttackScheduler();
            scheduler.Begin(0.4f, 0.1f, 0.1f, 0.2f);
            scheduler.Tick(0.25f);
            Assert.That(scheduler.IsInPreImpactDefenseWindow, Is.True);

            scheduler.Cancel();
            Assert.That(scheduler.Phase, Is.EqualTo(AttackExecutionPhase.Idle));
            Assert.That(scheduler.IsInPreImpactDefenseWindow, Is.False);
            Assert.That(scheduler.IsBusy, Is.False);
        }
    }
}
