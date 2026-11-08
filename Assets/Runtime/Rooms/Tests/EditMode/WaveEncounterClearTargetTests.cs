using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms.Tests.EditMode
{
    public class WaveEncounterClearTargetTests
    {
        [Test]
        public void KillTargets_CompletesWhenWaveBridgeReportsDead()
        {
            using var criteria = new KillTargetsClearCriteria();
            var bridge = new object();
            criteria.Register(bridge);
            criteria.Activate();

            Assert.That(criteria.IsMet, Is.False);

            criteria.ReportDead(bridge);

            Assert.That(criteria.IsMet, Is.True);
        }

        [Test]
        public void KillTargets_DoesNotCompleteWithOnlyStubCleared_WhileWaveBridgeAlive()
        {
            using var criteria = new KillTargetsClearCriteria();
            var stub = new object();
            var waveBridge = new object();
            criteria.Register(stub);
            criteria.Register(waveBridge);
            criteria.Activate();

            criteria.ReportDead(stub);

            Assert.That(criteria.IsMet, Is.False);

            criteria.ReportDead(waveBridge);

            Assert.That(criteria.IsMet, Is.True);
        }
    }
}
