using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.AI
{
    public class TelegraphAttackSchedulerTests
    {
        [Test]
        public void Begin_SetsTelegraphDurationAndZeroProgress()
        {
            var scheduler = new TelegraphAttackScheduler();

            scheduler.Begin(telegraphDuration: 1f, activeDuration: 0.2f, recoveryDuration: 0.3f);

            Assert.That(scheduler.Phase, Is.EqualTo(AttackExecutionPhase.Telegraph));
            Assert.That(scheduler.JustEnteredTelegraph, Is.True);
            Assert.That(scheduler.TelegraphDuration, Is.EqualTo(1f).Within(0.0001f));
            Assert.That(scheduler.Remaining, Is.EqualTo(1f).Within(0.0001f));
            Assert.That(scheduler.TelegraphProgress, Is.EqualTo(0f).Within(0.0001f));
        }

        [Test]
        public void TelegraphProgress_AdvancesFromZeroToOneAcrossTelegraph()
        {
            var scheduler = new TelegraphAttackScheduler();
            scheduler.Begin(1f, 0.2f, 0.3f);

            scheduler.Tick(0.25f);
            Assert.That(scheduler.Phase, Is.EqualTo(AttackExecutionPhase.Telegraph));
            Assert.That(scheduler.TelegraphProgress, Is.EqualTo(0.25f).Within(0.0001f));

            scheduler.Tick(0.25f);
            Assert.That(scheduler.TelegraphProgress, Is.EqualTo(0.5f).Within(0.0001f));

            scheduler.Tick(0.5f);
            Assert.That(scheduler.Phase, Is.EqualTo(AttackExecutionPhase.Active));
            Assert.That(scheduler.JustEnteredActive, Is.True);
            Assert.That(scheduler.TelegraphProgress, Is.EqualTo(1f).Within(0.0001f));
        }

        [Test]
        public void TelegraphProgress_StaysOneThroughActiveAndRecovery()
        {
            var scheduler = new TelegraphAttackScheduler();
            scheduler.Begin(0.1f, 0.2f, 0.2f);

            scheduler.Tick(0.1f);
            Assert.That(scheduler.Phase, Is.EqualTo(AttackExecutionPhase.Active));
            Assert.That(scheduler.TelegraphProgress, Is.EqualTo(1f).Within(0.0001f));

            scheduler.Tick(0.2f);
            Assert.That(scheduler.Phase, Is.EqualTo(AttackExecutionPhase.Recovery));
            Assert.That(scheduler.TelegraphProgress, Is.EqualTo(1f).Within(0.0001f));
        }

        [Test]
        public void Cancel_ResetsPhaseAndProgress()
        {
            var scheduler = new TelegraphAttackScheduler();
            scheduler.Begin(1f, 0.2f, 0.3f);
            scheduler.Tick(0.4f);

            scheduler.Cancel();

            Assert.That(scheduler.Phase, Is.EqualTo(AttackExecutionPhase.Idle));
            Assert.That(scheduler.IsBusy, Is.False);
            Assert.That(scheduler.TelegraphProgress, Is.EqualTo(0f).Within(0.0001f));
            Assert.That(scheduler.JustEnteredTelegraph, Is.False);
            Assert.That(scheduler.JustEnteredActive, Is.False);
        }

        [Test]
        public void Begin_ClampsTinyTelegraphDuration()
        {
            var scheduler = new TelegraphAttackScheduler();

            scheduler.Begin(0f, 0.2f, 0.3f);

            Assert.That(scheduler.TelegraphDuration, Is.EqualTo(0.01f).Within(0.0001f));
            Assert.That(scheduler.Remaining, Is.EqualTo(0.01f).Within(0.0001f));
        }

        [Test]
        public void PhaseEdges_FireOncePerTransition()
        {
            var scheduler = new TelegraphAttackScheduler();
            scheduler.Begin(0.1f, 0.1f, 0.1f);
            Assert.That(scheduler.JustEnteredTelegraph, Is.True);

            scheduler.Tick(0.05f);
            Assert.That(scheduler.JustEnteredTelegraph, Is.False);
            Assert.That(scheduler.JustEnteredActive, Is.False);

            scheduler.Tick(0.05f);
            Assert.That(scheduler.JustEnteredActive, Is.True);

            scheduler.Tick(0.01f);
            Assert.That(scheduler.JustEnteredActive, Is.False);

            scheduler.Tick(0.09f);
            Assert.That(scheduler.JustEnteredRecovery, Is.True);

            scheduler.Tick(0.1f);
            Assert.That(scheduler.JustCompleted, Is.True);
            Assert.That(scheduler.Phase, Is.EqualTo(AttackExecutionPhase.Idle));
        }
    }
}
