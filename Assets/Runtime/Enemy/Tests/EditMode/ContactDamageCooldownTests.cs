using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Enemy;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Enemy.Tests.EditMode
{
    public class ContactDamageCooldownTests
    {
        [Test]
        public void CanHit_Initially_ReturnsTrue()
        {
            var cooldown = new ContactDamageCooldown();

            Assert.That(cooldown.CanHit(1), Is.True);
        }

        [Test]
        public void MarkHit_BlocksUntilCooldownElapses()
        {
            var cooldown = new ContactDamageCooldown();

            cooldown.MarkHit(7, 0.5f);
            Assert.That(cooldown.CanHit(7), Is.False);

            cooldown.Tick(0.4f);
            Assert.That(cooldown.CanHit(7), Is.False);

            cooldown.Tick(0.2f);
            Assert.That(cooldown.CanHit(7), Is.True);
        }

        [Test]
        public void MarkHit_DoesNotBlockOtherTargets()
        {
            var cooldown = new ContactDamageCooldown();

            cooldown.MarkHit(1, 1f);

            Assert.That(cooldown.CanHit(2), Is.True);
        }
    }
}
