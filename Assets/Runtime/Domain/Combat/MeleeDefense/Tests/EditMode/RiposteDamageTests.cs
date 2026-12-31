using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Combat.MeleeDefense;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.MeleeDefense
{
    public class RiposteDamageTests
    {
        private sealed class FakeRiposte : IRiposteVulnerable
        {
            public bool Open;
            public bool IsRiposteVulnerable => this.Open;

            public void ArmRiposteVulnerability(float duration)
            {
                this.Open = duration > 0f;
            }

            public bool TryConsumeRiposte()
            {
                if (!this.Open)
                {
                    return false;
                }

                this.Open = false;
                return true;
            }
        }

        [Test]
        public void Resolve_WhenVulnerable_AppliesMultiplierAndConsumes()
        {
            var target = new FakeRiposte { Open = true };

            var amount = RiposteDamage.Resolve(20f, 1.5f, target, out var wasRiposte);

            Assert.That(wasRiposte, Is.True);
            Assert.That(amount, Is.EqualTo(30f));
            Assert.That(target.IsRiposteVulnerable, Is.False);
        }

        [Test]
        public void Resolve_WhenWindowClosed_UsesNormalDamage()
        {
            var target = new FakeRiposte { Open = false };

            var amount = RiposteDamage.Resolve(20f, 1.5f, target, out var wasRiposte);

            Assert.That(wasRiposte, Is.False);
            Assert.That(amount, Is.EqualTo(20f));
        }

        [Test]
        public void Resolve_WithNullTarget_UsesNormalDamage()
        {
            var amount = RiposteDamage.Resolve(20f, 1.5f, null, out var wasRiposte);

            Assert.That(wasRiposte, Is.False);
            Assert.That(amount, Is.EqualTo(20f));
        }
    }
}
