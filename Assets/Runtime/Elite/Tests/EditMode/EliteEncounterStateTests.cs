using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Elite;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode
{
    public class EliteEncounterStateTests
    {
        [Test]
        public void Start_WithTargets_TracksAliveUntilCleared()
        {
            var state = new EliteEncounterState();
            state.Start(3);

            Assert.That(state.HasStarted, Is.True);
            Assert.That(state.IsCleared, Is.False);
            Assert.That(state.AliveCount, Is.EqualTo(3));

            state.NotifyTargetDied();
            state.NotifyTargetDied();
            Assert.That(state.IsCleared, Is.False);
            Assert.That(state.AliveCount, Is.EqualTo(1));

            state.NotifyTargetDied();
            Assert.That(state.IsCleared, Is.True);
            Assert.That(state.AliveCount, Is.EqualTo(0));
        }

        [Test]
        public void Start_WithZeroTargets_IsImmediatelyCleared()
        {
            var state = new EliteEncounterState();
            state.Start(0);

            Assert.That(state.IsCleared, Is.True);
            Assert.That(state.AliveCount, Is.EqualTo(0));
        }

        [Test]
        public void NotifyTargetDied_BeforeStart_IsNoOp()
        {
            var state = new EliteEncounterState();
            state.NotifyTargetDied();

            Assert.That(state.HasStarted, Is.False);
            Assert.That(state.IsCleared, Is.False);
        }
    }
}
