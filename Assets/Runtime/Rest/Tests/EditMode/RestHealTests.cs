using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Mana;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rest;
using TravisRFrench.Signals;
using UnityEngine;
using HealthModel = TravisRFrench.ActionPlatformerRoguelite.Runtime.Health.Health;
using ManaModel = TravisRFrench.ActionPlatformerRoguelite.Runtime.Mana.Mana;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Rest
{
    public sealed class RestHealTests
    {
        private sealed class FakeEntity : IHasHealth, IHasMana
        {
            public IHealth Health { get; set; }

            public IMana Mana { get; set; }
        }

        [Test]
        public void HealthAmountForMaximum_IsTwentyFivePercent()
        {
            Assert.That(RestHeal.HealthAmountForMaximum(100f), Is.EqualTo(25f).Within(0.001f));
            Assert.That(RestHeal.HealthAmountForMaximum(80f), Is.EqualTo(20f).Within(0.001f));
        }

        [Test]
        public void ManaAmountForMaximum_IsFull()
        {
            Assert.That(RestHeal.ManaAmountForMaximum(100f), Is.EqualTo(100f).Within(0.001f));
            Assert.That(RestHeal.ManaAmountForMaximum(40f), Is.EqualTo(40f).Within(0.001f));
        }

        [Test]
        public void AmountHelpers_NonPositive_ReturnZero()
        {
            Assert.That(RestHeal.HealthAmountForMaximum(0f), Is.EqualTo(0f));
            Assert.That(RestHeal.HealthAmountForMaximum(-10f), Is.EqualTo(0f));
            Assert.That(RestHeal.ManaAmountForMaximum(0f), Is.EqualTo(0f));
            Assert.That(RestHeal.ManaAmountForMaximum(-10f), Is.EqualTo(0f));
        }

        [Test]
        public void TryRestore_HealsHealthAndFillsManaOnce()
        {
            var bus = new SignalBus();
            var entity = new FakeEntity();
            var health = new HealthModel(entity, bus, 100f);
            var mana = new ManaModel(entity, bus, 50f);
            entity.Health = health;
            entity.Mana = mana;
            health.TakeDamage(null, 40f, null);
            mana.Spend(null, 35f);
            Assert.That(health.Current.Value, Is.EqualTo(60f).Within(0.001f));
            Assert.That(mana.Current.Value, Is.EqualTo(15f).Within(0.001f));

            var go = new GameObject(nameof(TryRestore_HealsHealthAndFillsManaOnce));
            try
            {
                var box = go.AddComponent<BoxCollider>();
                box.isTrigger = true;
                var interactable = go.AddComponent<RestHealInteractable>();

                Assert.That(interactable.TryRestore(health, mana), Is.True);
                Assert.That(health.Current.Value, Is.EqualTo(85f).Within(0.001f));
                Assert.That(mana.Current.Value, Is.EqualTo(50f).Within(0.001f));
                Assert.That(interactable.IsSpent, Is.True);

                Assert.That(interactable.TryRestore(health, mana), Is.False);
                Assert.That(health.Current.Value, Is.EqualTo(85f).Within(0.001f));
                Assert.That(mana.Current.Value, Is.EqualTo(50f).Within(0.001f));
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void TryHeal_StillHealsHealthOnly()
        {
            var bus = new SignalBus();
            var entity = new FakeEntity();
            var health = new HealthModel(entity, bus, 100f);
            entity.Health = health;
            health.TakeDamage(null, 40f, null);

            var go = new GameObject(nameof(TryHeal_StillHealsHealthOnly));
            try
            {
                go.AddComponent<BoxCollider>().isTrigger = true;
                var interactable = go.AddComponent<RestHealInteractable>();

                Assert.That(interactable.TryHeal(health), Is.True);
                Assert.That(health.Current.Value, Is.EqualTo(85f).Within(0.001f));
                Assert.That(interactable.IsSpent, Is.True);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }
    }
}
