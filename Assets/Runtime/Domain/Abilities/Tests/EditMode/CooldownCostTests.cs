using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Abilities;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode
{
    public class CooldownCostTests
    {
        private sealed class TestEntity : IHasAbilityCooldown
        {
            public IAbilityCooldown AbilityCooldown { get; set; }
        }

        [Test]
        public void Configure_StartsReadyWithConfiguredDuration()
        {
            var entity = new TestEntity();
            var go = new GameObject("Cooldown");
            var cost = go.AddComponent<CooldownCost>();
            cost.Configure(entity, null, 4f);
            entity.AbilityCooldown = cost;

            Assert.That(cost.IsReady, Is.True);
            Assert.That(cost.Remaining, Is.EqualTo(0f));
            Assert.That(cost.Duration, Is.EqualTo(4f));
            Assert.That(cost.GetReadyPercentage(), Is.EqualTo(1f));

            Object.DestroyImmediate(go);
        }

        [Test]
        public void Commit_WhenReady_StartsCooldownAndPublishesSignals()
        {
            var entity = new TestEntity();
            var bus = new SignalBus();
            AbilityCastSignal? cast = null;
            AbilityCooldownChangedSignal? changed = null;
            bus.Subscribe<AbilityCastSignal>(signal => cast = signal);
            bus.Subscribe<AbilityCooldownChangedSignal>(signal => changed = signal);

            var go = new GameObject("Cooldown");
            var cost = go.AddComponent<CooldownCost>();
            cost.Configure(entity, bus, 5f);
            entity.AbilityCooldown = cost;

            Assert.That(cost.Evaluate(null), Is.True);
            cost.Commit(null);

            Assert.That(cost.IsReady, Is.False);
            Assert.That(cost.Remaining, Is.EqualTo(5f));
            Assert.That(cost.GetReadyPercentage(), Is.EqualTo(0f));
            Assert.That(cast, Is.Not.Null);
            Assert.That(cast.Value.Target, Is.SameAs(entity));
            Assert.That(changed, Is.Not.Null);
            Assert.That(changed.Value.Target, Is.SameAs(entity));
            Assert.That(changed.Value.Remaining, Is.EqualTo(5f));
            Assert.That(changed.Value.Duration, Is.EqualTo(5f));
            Assert.That(changed.Value.IsReady, Is.False);

            Object.DestroyImmediate(go);
        }

        [Test]
        public void Evaluate_WhileCooling_ReturnsFalse()
        {
            var entity = new TestEntity();
            var go = new GameObject("Cooldown");
            var cost = go.AddComponent<CooldownCost>();
            cost.Configure(entity, null, 3f);
            cost.Commit(null);

            Assert.That(cost.Evaluate(null), Is.False);
            Assert.That(cost.IsReady, Is.False);

            Object.DestroyImmediate(go);
        }

        [Test]
        public void Tick_ReducesRemainingPublishesProgressAndBecomesReady()
        {
            var entity = new TestEntity();
            var bus = new SignalBus();
            var changedCount = 0;
            AbilityCooldownChangedSignal? lastChanged = null;
            bus.Subscribe<AbilityCooldownChangedSignal>(signal =>
            {
                changedCount++;
                lastChanged = signal;
            });

            var go = new GameObject("Cooldown");
            var cost = go.AddComponent<CooldownCost>();
            cost.Configure(entity, bus, 4f);
            cost.Commit(null);
            changedCount = 0;

            cost.Tick(1f);
            Assert.That(cost.IsReady, Is.False);
            Assert.That(cost.Remaining, Is.EqualTo(3f));
            Assert.That(cost.GetReadyPercentage(), Is.EqualTo(0.25f).Within(0.0001f));
            Assert.That(changedCount, Is.EqualTo(1));
            Assert.That(lastChanged, Is.Not.Null);
            Assert.That(lastChanged.Value.IsReady, Is.False);

            cost.Tick(3f);
            Assert.That(cost.IsReady, Is.True);
            Assert.That(cost.Remaining, Is.EqualTo(0f));
            Assert.That(cost.GetReadyPercentage(), Is.EqualTo(1f));
            Assert.That(changedCount, Is.EqualTo(2));
            Assert.That(lastChanged.Value.Target, Is.SameAs(entity));
            Assert.That(lastChanged.Value.IsReady, Is.True);

            Object.DestroyImmediate(go);
        }

        [Test]
        public void ResetCooldown_ClearsCooldownAndPublishesChanged()
        {
            var entity = new TestEntity();
            var bus = new SignalBus();
            AbilityCooldownChangedSignal? changed = null;
            bus.Subscribe<AbilityCooldownChangedSignal>(signal => changed = signal);

            var go = new GameObject("Cooldown");
            var cost = go.AddComponent<CooldownCost>();
            cost.Configure(entity, bus, 4f);
            cost.Commit(null);
            changed = null;

            cost.ResetCooldown();

            Assert.That(cost.IsReady, Is.True);
            Assert.That(cost.Remaining, Is.EqualTo(0f));
            Assert.That(cost.GetReadyPercentage(), Is.EqualTo(1f));
            Assert.That(changed, Is.Not.Null);
            Assert.That(changed.Value.IsReady, Is.True);
            Assert.That(changed.Value.Remaining, Is.EqualTo(0f));

            Object.DestroyImmediate(go);
        }
    }
}
