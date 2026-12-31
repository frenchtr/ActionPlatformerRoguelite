using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Application.Encounters.Boss;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters.Boss;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Encounters.Boss;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode
{
    public class BossEncounterStateTests
    {
        [Test]
        public void ArmedAlone_DoesNotStartEncounter()
        {
            var state = new BossEncounterState();

            Assert.That(state.NotifyArmed(), Is.False);
            Assert.That(state.HasStarted, Is.False);
        }

        [Test]
        public void PlayerEnteringAlone_DoesNotStartEncounter()
        {
            var state = new BossEncounterState();

            Assert.That(state.NotifyPlayerEntered(), Is.False);
            Assert.That(state.HasStarted, Is.False);
        }

        [Test]
        public void ArmedThenPlayerEntered_StartsEncounter()
        {
            var state = new BossEncounterState();
            state.NotifyArmed();

            Assert.That(state.NotifyPlayerEntered(), Is.True);
            Assert.That(state.HasStarted, Is.True);
        }

        [Test]
        public void PlayerEnteredThenArmed_StartsEncounter()
        {
            var state = new BossEncounterState();
            state.NotifyPlayerEntered();

            Assert.That(state.NotifyArmed(), Is.True);
            Assert.That(state.HasStarted, Is.True);
        }

        [Test]
        public void EncounterStartsOnlyOnce()
        {
            var state = new BossEncounterState();
            state.NotifyArmed();
            state.NotifyPlayerEntered();

            Assert.That(state.NotifyPlayerEntered(), Is.False);
            Assert.That(state.NotifyArmed(), Is.False);
        }
    }
}
