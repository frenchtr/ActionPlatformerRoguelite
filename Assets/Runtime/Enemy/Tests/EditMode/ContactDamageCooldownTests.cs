using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Enemy;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Enemy.Tests.EditMode
{
    public class ContactDamageCooldownTests
    {
        [Test]
        public void CanHit_Initially_ReturnsTrue()
        {
            var cooldown = new ContactDamageCooldown();

            Assert.That(cooldown.CanHit(EntityId.FromULong(1)), Is.True);
        }

        [Test]
        public void MarkHit_BlocksUntilCooldownElapses()
        {
            var cooldown = new ContactDamageCooldown();
            var target = EntityId.FromULong(7);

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

            cooldown.MarkHit(EntityId.FromULong(1), 1f);

            Assert.That(cooldown.CanHit(EntityId.FromULong(2)), Is.True);
        }
    }
}
