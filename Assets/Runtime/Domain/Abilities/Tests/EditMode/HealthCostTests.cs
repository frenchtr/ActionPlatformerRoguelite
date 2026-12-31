using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Abilities;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.Mana;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode
{
    public class HealthCostTests
    {
        [Test]
        public void Evaluate_WhenAffordable_ReturnsTrue()
        {
            var owner = CreateOwnerWithHealth(100f, out _);
            var costGo = new GameObject("HealthCost");
            var cost = costGo.AddComponent<HealthCost>();
            cost.Amount = 25f;

            var context = new AbilityContext();
            context.ResetForCast(null, null, owner);

            Assert.That(cost.Evaluate(context), Is.True);

            Object.DestroyImmediate(costGo);
            Object.DestroyImmediate(owner);
        }

        [Test]
        public void Evaluate_WhenInsufficientHealth_ReturnsFalse()
        {
            var owner = CreateOwnerWithHealth(20f, out var health);
            health.Spend(null, 10f);

            var costGo = new GameObject("HealthCost");
            var cost = costGo.AddComponent<HealthCost>();
            cost.Amount = 25f;

            var context = new AbilityContext();
            context.ResetForCast(null, null, owner);

            Assert.That(cost.Evaluate(context), Is.False);

            Object.DestroyImmediate(costGo);
            Object.DestroyImmediate(owner);
        }

        [Test]
        public void Evaluate_WhenOwnerHasNoHealth_ReturnsFalse()
        {
            var owner = new GameObject("OwnerWithoutHealth");
            var costGo = new GameObject("HealthCost");
            var cost = costGo.AddComponent<HealthCost>();
            cost.Amount = 25f;

            var context = new AbilityContext();
            context.ResetForCast(null, null, owner);

            Assert.That(cost.Evaluate(context), Is.False);

            Object.DestroyImmediate(costGo);
            Object.DestroyImmediate(owner);
        }

        [Test]
        public void Commit_SpendsConfiguredAmount_WithoutSpendingMana()
        {
            var bus = new SignalBus();
            HealthSpentSignal? spent = null;
            bus.Subscribe<HealthSpentSignal>(signal => spent = signal);

            var owner = CreateOwnerWithHealth(100f, out var health, bus);
            var manaHost = owner.AddComponent<ManaHost>();
            var mana = manaHost.Init(bus, 100f);

            var costGo = new GameObject("HealthCost");
            var cost = costGo.AddComponent<HealthCost>();
            cost.Amount = 25f;

            var context = new AbilityContext();
            context.ResetForCast(null, null, owner);
            cost.Commit(context);

            Assert.That(health.Current.Value, Is.EqualTo(75f));
            Assert.That(mana.Current.Value, Is.EqualTo(100f));
            Assert.That(spent, Is.Not.Null);
            Assert.That(spent.Value.Source, Is.SameAs(cost));
            Assert.That(spent.Value.Target, Is.SameAs(owner.GetComponent<IHasHealth>()));
            Assert.That(spent.Value.Amount, Is.EqualTo(25f));

            Object.DestroyImmediate(costGo);
            Object.DestroyImmediate(owner);
        }

        private static GameObject CreateOwnerWithHealth(
            float maximum,
            out Health health,
            ISignalBus signalBus = null)
        {
            var owner = new GameObject("HealthOwner");
            var host = owner.AddComponent<HealthHost>();
            health = host.Init(signalBus, maximum);
            return owner;
        }

        private sealed class HealthHost : MonoBehaviour, IHasHealth
        {
            public Health Health { get; private set; }

            IHealth IHasHealth.Health => this.Health;

            public Health Init(ISignalBus signalBus, float maximum)
            {
                this.Health = new Health(this, signalBus, maximum);
                return this.Health;
            }

            private void OnDestroy()
            {
                this.Health?.Dispose();
            }
        }

        private sealed class ManaHost : MonoBehaviour, IHasMana
        {
            public Mana Mana { get; private set; }

            IMana IHasMana.Mana => this.Mana;

            public Mana Init(ISignalBus signalBus, float maximum)
            {
                this.Mana = new Mana(this, signalBus, maximum);
                return this.Mana;
            }

            private void OnDestroy()
            {
                this.Mana?.Dispose();
            }
        }
    }
}
