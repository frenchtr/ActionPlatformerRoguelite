using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Enemy;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Enemy.Tests.EditMode
{
    public class ContactDamageCooldownTests
    {
        private sealed class StubHealth : IHasHealth
        {
            public IHealth Health => null;
        }

        [Test]
        public void CanHit_Initially_ReturnsTrue()
        {
            var cooldown = new ContactDamageCooldown();
            var target = new StubHealth();

            Assert.That(cooldown.CanHit(target), Is.True);
        }

        [Test]
        public void MarkHit_BlocksUntilCooldownElapses()
        {
            var cooldown = new ContactDamageCooldown();
            var target = new StubHealth();

            cooldown.MarkHit(target, 0.5f);
            Assert.That(cooldown.CanHit(target), Is.False);

            cooldown.Tick(0.4f);
            Assert.That(cooldown.CanHit(target), Is.False);

            cooldown.Tick(0.2f);
            Assert.That(cooldown.CanHit(target), Is.True);
        }

        [Test]
        public void MarkHit_DoesNotBlockOtherTargets()
        {
            var cooldown = new ContactDamageCooldown();
            var a = new StubHealth();
            var b = new StubHealth();

            cooldown.MarkHit(a, 1f);

            Assert.That(cooldown.CanHit(b), Is.True);
        }
    }
}
