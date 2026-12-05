using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rest;
using TravisRFrench.Signals;
using UnityEngine;
using HealthModel = TravisRFrench.ActionPlatformerRoguelite.Runtime.Health.Health;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Rest
{
    public sealed class RestHealTests
    {
        private sealed class FakeEntity : IHasHealth
        {
            public IHealth Health { get; set; }
        }

        [Test]
        public void AmountForMaximum_IsTwentyFivePercent()
        {
            Assert.That(RestHeal.AmountForMaximum(100f), Is.EqualTo(25f).Within(0.001f));
            Assert.That(RestHeal.AmountForMaximum(80f), Is.EqualTo(20f).Within(0.001f));
        }

        [Test]
        public void AmountForMaximum_NonPositive_ReturnsZero()
        {
            Assert.That(RestHeal.AmountForMaximum(0f), Is.EqualTo(0f));
            Assert.That(RestHeal.AmountForMaximum(-10f), Is.EqualTo(0f));
        }

        [Test]
        public void TryHeal_HealsOnceThenSpends()
        {
            var bus = new SignalBus();
            var entity = new FakeEntity();
            var health = new HealthModel(entity, bus, 100f);
            entity.Health = health;
            health.TakeDamage(null, 40f, null);
            Assert.That(health.Current.Value, Is.EqualTo(60f).Within(0.001f));

            var go = new GameObject(nameof(TryHeal_HealsOnceThenSpends));
            try
            {
                var box = go.AddComponent<BoxCollider>();
                box.isTrigger = true;
                var interactable = go.AddComponent<RestHealInteractable>();

                Assert.That(interactable.TryHeal(health), Is.True);
                Assert.That(health.Current.Value, Is.EqualTo(85f).Within(0.001f));
                Assert.That(interactable.IsSpent, Is.True);

                Assert.That(interactable.TryHeal(health), Is.False);
                Assert.That(health.Current.Value, Is.EqualTo(85f).Within(0.001f));
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }
    }
}
