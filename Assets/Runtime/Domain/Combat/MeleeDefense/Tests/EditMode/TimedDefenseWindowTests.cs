using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Combat.MeleeDefense;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.MeleeDefense
{
    public class TimedDefenseWindowTests
    {
        [Test]
        public void Open_MakesWindowAvailableUntilElapsed()
        {
            var window = new TimedDefenseWindow();
            Assert.That(window.IsOpen, Is.False);

            window.Open(0.5f);
            Assert.That(window.IsOpen, Is.True);
            Assert.That(window.Remaining, Is.EqualTo(0.5f));

            window.Tick(0.4f);
            Assert.That(window.IsOpen, Is.True);

            window.Tick(0.2f);
            Assert.That(window.IsOpen, Is.False);
            Assert.That(window.Remaining, Is.EqualTo(0f));
        }

        [Test]
        public void TryConsume_ClosesOpenWindowOnce()
        {
            var window = new TimedDefenseWindow();
            window.Open(1f);

            Assert.That(window.TryConsume(), Is.True);
            Assert.That(window.IsOpen, Is.False);
            Assert.That(window.TryConsume(), Is.False);
        }

        [Test]
        public void Close_EndsWindowImmediately()
        {
            var window = new TimedDefenseWindow();
            window.Open(1f);
            window.Close();
            Assert.That(window.IsOpen, Is.False);
        }
    }
}
