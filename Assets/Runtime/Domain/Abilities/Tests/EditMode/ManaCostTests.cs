using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Abilities;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.Mana;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode
{
    public class ManaCostTests
    {
        [Test]
        public void Evaluate_WhenAffordable_ReturnsTrue()
        {
            var owner = CreateOwnerWithMana(100f, out _);
            var costGo = new GameObject("ManaCost");
            var cost = costGo.AddComponent<ManaCost>();
            cost.Amount = 25f;

            var context = new AbilityContext();
            context.ResetForCast(null, null, owner);

            Assert.That(cost.Evaluate(context), Is.True);

            Object.DestroyImmediate(costGo);
            Object.DestroyImmediate(owner);
        }

        [Test]
        public void Evaluate_WhenInsufficientMana_ReturnsFalse()
        {
            var owner = CreateOwnerWithMana(20f, out var mana);
            mana.Spend(null, 10f);

            var costGo = new GameObject("ManaCost");
            var cost = costGo.AddComponent<ManaCost>();
            cost.Amount = 25f;

            var context = new AbilityContext();
            context.ResetForCast(null, null, owner);

            Assert.That(cost.Evaluate(context), Is.False);

            Object.DestroyImmediate(costGo);
            Object.DestroyImmediate(owner);
        }

        [Test]
        public void Evaluate_WhenManaFrozen_ReturnsTrueEvenIfInsufficient()
        {
            var owner = CreateOwnerWithMana(20f, out var mana);
            mana.Spend(null, 10f);
            mana.IsFrozen = true;

            var costGo = new GameObject("ManaCost");
            var cost = costGo.AddComponent<ManaCost>();
            cost.Amount = 25f;

            var context = new AbilityContext();
            context.ResetForCast(null, null, owner);

            Assert.That(cost.Evaluate(context), Is.True);

            Object.DestroyImmediate(costGo);
            Object.DestroyImmediate(owner);
        }

        [Test]
        public void Commit_WhenManaFrozen_DoesNotSpend()
        {
            var owner = CreateOwnerWithMana(100f, out var mana);
            mana.IsFrozen = true;

            var costGo = new GameObject("ManaCost");
            var cost = costGo.AddComponent<ManaCost>();
            cost.Amount = 25f;

            var context = new AbilityContext();
            context.ResetForCast(null, null, owner);
            cost.Commit(context);

            Assert.That(mana.Current.Value, Is.EqualTo(100f));

            Object.DestroyImmediate(costGo);
            Object.DestroyImmediate(owner);
        }

        [Test]
        public void Evaluate_WhenOwnerHasNoMana_ReturnsFalse()
        {
            var owner = new GameObject("OwnerWithoutMana");
            var costGo = new GameObject("ManaCost");
            var cost = costGo.AddComponent<ManaCost>();
            cost.Amount = 25f;

            var context = new AbilityContext();
            context.ResetForCast(null, null, owner);

            Assert.That(cost.Evaluate(context), Is.False);

            Object.DestroyImmediate(costGo);
            Object.DestroyImmediate(owner);
        }

        [Test]
        public void Commit_SpendsConfiguredAmount()
        {
            var bus = new SignalBus();
            SpentSignal? spent = null;
            bus.Subscribe<SpentSignal>(signal => spent = signal);

            var owner = CreateOwnerWithMana(100f, out var mana, bus);
            var costGo = new GameObject("ManaCost");
            var cost = costGo.AddComponent<ManaCost>();
            cost.Amount = 25f;

            var context = new AbilityContext();
            context.ResetForCast(null, null, owner);
            cost.Commit(context);

            Assert.That(mana.Current.Value, Is.EqualTo(75f));
            Assert.That(spent, Is.Not.Null);
            Assert.That(spent.Value.Source, Is.SameAs(cost));
            Assert.That(spent.Value.Target, Is.SameAs(owner.GetComponent<IHasMana>()));
            Assert.That(spent.Value.Amount, Is.EqualTo(25f));

            Object.DestroyImmediate(costGo);
            Object.DestroyImmediate(owner);
        }

        private static GameObject CreateOwnerWithMana(float maximum, out Mana mana, ISignalBus signalBus = null)
        {
            var owner = new GameObject("ManaOwner");
            var host = owner.AddComponent<ManaHost>();
            mana = host.Init(signalBus, maximum);
            return owner;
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
