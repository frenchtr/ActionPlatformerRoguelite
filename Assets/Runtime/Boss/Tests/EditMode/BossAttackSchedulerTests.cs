using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Boss;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode
{
    public class BossAttackSchedulerTests
    {
        [Test]
        public void Begin_EntersTelegraph()
        {
            var scheduler = new BossAttackScheduler();
            scheduler.Begin(0.5f, 0.2f, 0.3f);

            Assert.That(scheduler.Phase, Is.EqualTo(BossAttackPhase.Telegraph));
            Assert.That(scheduler.JustEnteredTelegraph, Is.True);
            Assert.That(scheduler.IsBusy, Is.True);
        }

        [Test]
        public void Tick_AdvancesTelegraphToActiveToRecoveryToIdle()
        {
            var scheduler = new BossAttackScheduler();
            scheduler.Begin(0.5f, 0.2f, 0.3f);

            scheduler.Tick(0.5f);
            Assert.That(scheduler.Phase, Is.EqualTo(BossAttackPhase.Active));
            Assert.That(scheduler.JustEnteredActive, Is.True);

            scheduler.Tick(0.2f);
            Assert.That(scheduler.Phase, Is.EqualTo(BossAttackPhase.Recovery));
            Assert.That(scheduler.JustEnteredRecovery, Is.True);

            scheduler.Tick(0.3f);
            Assert.That(scheduler.Phase, Is.EqualTo(BossAttackPhase.Idle));
            Assert.That(scheduler.JustCompleted, Is.True);
            Assert.That(scheduler.IsBusy, Is.False);
        }

        [Test]
        public void Cancel_ReturnsToIdle()
        {
            var scheduler = new BossAttackScheduler();
            scheduler.Begin(1f, 1f, 1f);
            scheduler.Cancel();

            Assert.That(scheduler.Phase, Is.EqualTo(BossAttackPhase.Idle));
            Assert.That(scheduler.IsBusy, Is.False);
        }
    }
}
