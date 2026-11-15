using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Enemy;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Enemy.Tests.EditMode
{
    public class ContactDamageCooldownTests
    {
        private static readonly EntityId TargetA = EntityId.FromULong(1);
        private static readonly EntityId TargetB = EntityId.FromULong(2);
        private static readonly EntityId TargetC = EntityId.FromULong(7);

        [Test]
        public void CanHit_Initially_ReturnsTrue()
        {
            var cooldown = new ContactDamageCooldown();

            Assert.That(cooldown.CanHit(TargetA), Is.True);
        }

        [Test]
        public void MarkHit_BlocksUntilCooldownElapses()
        {
            var cooldown = new ContactDamageCooldown();

            cooldown.MarkHit(TargetC, 0.5f);
            Assert.That(cooldown.CanHit(TargetC), Is.False);

            cooldown.Tick(0.4f);
            Assert.That(cooldown.CanHit(TargetC), Is.False);

            cooldown.Tick(0.2f);
            Assert.That(cooldown.CanHit(TargetC), Is.True);
        }

        [Test]
        public void MarkHit_DoesNotBlockOtherTargets()
        {
            var cooldown = new ContactDamageCooldown();

            cooldown.MarkHit(TargetA, 1f);

            Assert.That(cooldown.CanHit(TargetB), Is.True);
        }
    }
}
