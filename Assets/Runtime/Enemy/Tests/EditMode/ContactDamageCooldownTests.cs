using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Enemy;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Enemy.Tests.EditMode
{
    public class ContactDamageCooldownTests
    {
        private sealed class FakeHasHealth : IHasHealth
        {
            public IHealth Health { get; set; }
        }

        [Test]
        public void CanHit_Initially_ReturnsTrue()
        {
            var cooldown = new ContactDamageCooldown();
            var target = new FakeHasHealth();

            Assert.That(cooldown.CanHit(target), Is.True);
        }

        [Test]
        public void MarkHit_BlocksUntilCooldownElapses()
        {
            var cooldown = new ContactDamageCooldown();
            var target = new FakeHasHealth();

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
            var a = new FakeHasHealth();
            var b = new FakeHasHealth();

            cooldown.MarkHit(a, 1f);

            Assert.That(cooldown.CanHit(b), Is.True);
        }
    }
}
