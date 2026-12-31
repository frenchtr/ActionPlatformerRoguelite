using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Application.Encounters.Elite;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters.Elite;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Encounters.Elite;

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
        public void NextWave_WaitsUntilTheCurrentSquadIsDead()
        {
            var state = new EliteEncounterState();
            state.StartEncounter(2, 1);

            state.NotifyTargetDied();

            Assert.That(state.IsCleared, Is.False);
            Assert.That(state.AwaitingNextWave, Is.True);

            state.BeginNextWave(2);
            Assert.That(state.WaveIndex, Is.EqualTo(1));
            Assert.That(state.AliveCount, Is.EqualTo(2));
            Assert.That(state.IsCleared, Is.False);

            state.NotifyTargetDied();
            state.NotifyTargetDied();
            Assert.That(state.IsCleared, Is.True);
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
