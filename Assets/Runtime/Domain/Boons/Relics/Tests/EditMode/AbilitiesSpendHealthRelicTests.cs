using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Abilities;
using TravisRFrench.ActionPlatformerRoguelite.Content.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.Mana;
using TravisRFrench.ActionPlatformerRoguelite.Content.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Application.Boons.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons.Relics;
using TravisRFrench.Signals;
using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Application.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.StartingWeapons;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Boons.Relics
{
    public class AbilitiesSpendHealthRelicTests
    {
        [Test]
        public void Apply_ConvertsManaCostToHealthCost_AndCastSpendsHealth()
        {
            var bus = new SignalBus();
            var root = new GameObject(nameof(Apply_ConvertsManaCostToHealthCost_AndCastSpendsHealth));
            var healthHost = root.AddComponent<HealthHost>();
            var health = healthHost.Init(bus, 100f);
            var manaHost = root.AddComponent<ManaHost>();
            var mana = manaHost.Init(bus, 100f);
            var caster = root.AddComponent<AbilityCasterModule>();

            var abilityGo = new GameObject("SignaturePulse");
            abilityGo.transform.SetParent(root.transform);
            var ability = abilityGo.AddComponent<Ability>();
            abilityGo.AddComponent<PressTrigger>();
            var cooldown = abilityGo.AddComponent<CooldownCost>();
            var manaCost = abilityGo.AddComponent<ManaCost>();
            manaCost.Amount = 25f;
            abilityGo.AddComponent<SelfAim>();
            abilityGo.AddComponent<SphereAoEResolver>();
            abilityGo.AddComponent<InstantDelivery>();
            abilityGo.AddComponent<DamageEffect>();

            cooldown.Configure(caster, bus, 0f);
            ability.AutoBindFromSiblings();
            ability.BindCaster(caster);
            SetField(caster, "ability", ability);

            var inventory = new RelicInventory();
            var host = new FakeHost(inventory, caster);

            var relic = ScriptableObject.CreateInstance<RelicDefinition>();
            SetField(relic, "id", "blood-price");
            SetField(relic, "displayName", "Blood Price");
            SetField(
                relic,
                "description",
                "Abilities cost health instead of mana. Power traded for your own blood.");
            var convert = ScriptableObject.CreateInstance<ConvertAbilityCostToHealthEffectTemplate>();
            SetField(relic, "effects", new EffectTemplate[] { convert });

            relic.Apply(host);

            Assert.That(inventory.Owns(relic), Is.True);
            Assert.That(abilityGo.GetComponent<ManaCost>(), Is.SameAs(manaCost));
            Assert.That(manaCost.enabled, Is.False);
            Assert.That(ability.ManaCost, Is.Null);
            Assert.That(ability.HealthCost, Is.Not.Null);
            Assert.That(ability.HealthCost.Amount, Is.EqualTo(25f));

            Assert.That(ability.TryActivate(), Is.True);
            Assert.That(health.Current.Value, Is.EqualTo(75f));
            Assert.That(mana.Current.Value, Is.EqualTo(100f));

            relic.Apply(host);
            Assert.That(inventory.Owns(relic), Is.True);

            Object.DestroyImmediate(convert);
            Object.DestroyImmediate(relic);
            Object.DestroyImmediate(root);
        }

        [Test]
        public void ConvertManaCostToHealthCost_BlocksWhenHealthBelowCost()
        {
            var bus = new SignalBus();
            var root = new GameObject(nameof(ConvertManaCostToHealthCost_BlocksWhenHealthBelowCost));
            var healthHost = root.AddComponent<HealthHost>();
            var health = healthHost.Init(bus, 100f);
            health.Spend(null, 90f);
            var manaHost = root.AddComponent<ManaHost>();
            manaHost.Init(bus, 100f);
            var caster = root.AddComponent<AbilityCasterModule>();

            var abilityGo = new GameObject("SignaturePulse");
            abilityGo.transform.SetParent(root.transform);
            var ability = abilityGo.AddComponent<Ability>();
            abilityGo.AddComponent<PressTrigger>();
            var cooldown = abilityGo.AddComponent<CooldownCost>();
            var manaCost = abilityGo.AddComponent<ManaCost>();
            manaCost.Amount = 25f;
            abilityGo.AddComponent<SelfAim>();
            abilityGo.AddComponent<SphereAoEResolver>();
            abilityGo.AddComponent<InstantDelivery>();
            abilityGo.AddComponent<DamageEffect>();

            cooldown.Configure(caster, bus, 0f);
            ability.AutoBindFromSiblings();
            ability.BindCaster(caster);

            ability.ConvertManaCostToHealthCost();

            Assert.That(cooldown.IsReady, Is.True);
            Assert.That(ability.TryActivate(), Is.False);
            Assert.That(health.Current.Value, Is.EqualTo(10f));

            Object.DestroyImmediate(root);
        }

        private static void SetField(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(
                fieldName,
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, fieldName);
            field.SetValue(target, value);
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

        private sealed class FakeHost : IRunHost
        {
            private readonly IRelicInventory inventory;
            private readonly IAbilityLoadout ability;

            public FakeHost(IRelicInventory inventory, IAbilityLoadout ability)
            {
                this.inventory = inventory;
                this.ability = ability;
            }

            public bool TryGet<T>(out T capability) where T : class
            {
                if (this.inventory is T inv)
                {
                    capability = inv;
                    return true;
                }

                if (this.ability is T loadout)
                {
                    capability = loadout;
                    return true;
                }

                capability = null;
                return false;
            }
        }
    }
}
