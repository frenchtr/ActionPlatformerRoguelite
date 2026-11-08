using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Boss;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode
{
    public class BossBrainTests
    {
        [Test]
        public void CyclesSlashSlamCharge_WithoutOverlapWhileBusy()
        {
            var brain = new BossBrain(gapBetweenAttacks: 0.5f, initialDelay: 0f);

            brain.Tick(0.01f, attackBusy: false);
            Assert.That(brain.PendingAttack, Is.EqualTo(BossAttackKind.Slash));

            brain.Tick(0.01f, attackBusy: true);
            Assert.That(brain.PendingAttack, Is.Null);

            brain.Tick(0.5f, attackBusy: false);
            Assert.That(brain.PendingAttack, Is.EqualTo(BossAttackKind.Slam));

            brain.Tick(0.5f, attackBusy: false);
            Assert.That(brain.PendingAttack, Is.EqualTo(BossAttackKind.Charge));

            brain.Tick(0.5f, attackBusy: false);
            Assert.That(brain.PendingAttack, Is.EqualTo(BossAttackKind.Slash));
        }

        [Test]
        public void InitialDelay_PreventsImmediateAttack()
        {
            var brain = new BossBrain(gapBetweenAttacks: 0.5f, initialDelay: 1f);
            brain.Tick(0.5f, attackBusy: false);
            Assert.That(brain.PendingAttack, Is.Null);

            brain.Tick(0.5f, attackBusy: false);
            Assert.That(brain.PendingAttack, Is.EqualTo(BossAttackKind.Slash));
        }
    }
}
