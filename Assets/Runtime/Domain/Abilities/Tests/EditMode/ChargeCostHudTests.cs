using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode
{
    public class ChargeCostHudTests
    {
        private sealed class TestEntity : IHasAbilityCharges
        {
            public IAbilityCharges AbilityCharges { get; set; }
        }

        [Test]
        public void GetRechargeReadyPercentage_WhenFull_IsReady()
        {
            var go = new GameObject("Charges");
            var cost = go.AddComponent<ChargeCost>();
            cost.Configure(3, 8f);

            Assert.That(cost.Charges, Is.EqualTo(3));
            Assert.That(cost.GetRechargeReadyPercentage(), Is.EqualTo(1f));

            Object.DestroyImmediate(go);
        }

        [Test]
        public void Commit_SpendsChargeAndPublishesHudSignal()
        {
            var entity = new TestEntity();
            var bus = new SignalBus();
            AbilityChargesChangedSignal? changed = null;
            bus.Subscribe<AbilityChargesChangedSignal>(signal => changed = signal);

            var go = new GameObject("Charges");
            var cost = go.AddComponent<ChargeCost>();
            cost.Configure(3, 8f);
            cost.BindHud(entity, bus);
            entity.AbilityCharges = cost;

            cost.Commit(null);

            Assert.That(cost.Charges, Is.EqualTo(2));
            Assert.That(cost.GetRechargeReadyPercentage(), Is.EqualTo(0f).Within(0.0001f));
            Assert.That(changed.HasValue, Is.True);
            Assert.That(changed.Value.Target, Is.SameAs(entity));
            Assert.That(changed.Value.Charges, Is.EqualTo(2));
            Assert.That(changed.Value.MaxCharges, Is.EqualTo(3));

            Object.DestroyImmediate(go);
        }

        [Test]
        public void Tick_AdvancesRechargeReadyPercentage()
        {
            var go = new GameObject("Charges");
            var cost = go.AddComponent<ChargeCost>();
            cost.Configure(2, 4f);
            cost.Commit(null);

            cost.Tick(1f);

            Assert.That(cost.Charges, Is.EqualTo(1));
            Assert.That(cost.GetRechargeReadyPercentage(), Is.EqualTo(0.25f).Within(0.0001f));

            Object.DestroyImmediate(go);
        }
    }
}
