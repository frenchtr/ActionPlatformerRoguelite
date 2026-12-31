using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters.Tests.EditMode
{
    public class EncounterArrivalTests
    {
        [Test]
        public void ArmOutside_HoldsUntilEnter_AndASecondEnterDoesNotRestart()
        {
            var arrival = new EncounterArrival();

            Assert.That(arrival.TryEngageOnArm(waitForPlayer: true, playerInside: false), Is.False);
            Assert.That(arrival.TryEngageOnEnter(), Is.True);
            Assert.That(arrival.TryEngageOnEnter(), Is.False);
            Assert.That(arrival.TryEngageOnArm(waitForPlayer: true, playerInside: true), Is.False);
        }

        [Test]
        public void ArmWhileInside_EngagesWithoutWaitingForEnter()
        {
            var arrival = new EncounterArrival();

            Assert.That(arrival.TryEngageOnArm(waitForPlayer: true, playerInside: true), Is.True);
            Assert.That(arrival.TryEngageOnEnter(), Is.False);
        }

        [Test]
        public void ArmWithoutWait_EngagesWhileThePlayerIsOutside()
        {
            var arrival = new EncounterArrival();

            Assert.That(arrival.TryEngageOnArm(waitForPlayer: false, playerInside: false), Is.True);
            Assert.That(arrival.TryEngageOnEnter(), Is.False);
        }

        [Test]
        public void EnterBeforeWaiting_DoesNotEngage()
        {
            var arrival = new EncounterArrival();

            Assert.That(arrival.TryEngageOnEnter(), Is.False);
            Assert.That(arrival.TryEngageOnArm(waitForPlayer: true, playerInside: false), Is.False);
        }
    }
}
