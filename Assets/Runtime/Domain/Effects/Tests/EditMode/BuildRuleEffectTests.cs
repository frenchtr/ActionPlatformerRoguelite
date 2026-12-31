using System.Collections.Generic;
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
using TravisRFrench.ActionPlatformerRoguelite.Content.Stats;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Stats;
using TravisRFrench.Signals;
using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Application.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.StartingWeapons;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Effects
{
    public class BuildRuleEffectTests
    {
        [Test]
        public void ModifyStat_LeavesBase_RaisesValue_AndRecordsRelicSource()
        {
            var health = CreateHealth(100f);
            var relic = CreateRelic("iron-heart");
            var template = CreateMaxHealthModifier(25f);
            var host = new Host().With<IHasHealth>(new HealthOwner(health));
            var situation = new EffectSituation(host, relic);

            var first = template.Create(situation);
            var second = template.Create(situation);
            Assert.AreNotSame(first, second);
            first.Invoke();

            Assert.That(health.Maximum.Base, Is.EqualTo(100f).Within(0.001f));
            Assert.That(health.Maximum.Value, Is.EqualTo(125f).Within(0.001f));
            Assert.That(health.Maximum.Modifiers.Count, Is.EqualTo(1));
            Assert.That(health.Maximum.Modifiers[0].Source, Is.SameAs(relic));
            Assert.That(health.Maximum.Modifiers[0].Mode, Is.EqualTo(ModifierStackingMode.Additive));

            Object.DestroyImmediate(template);
            Object.DestroyImmediate(relic);
            health.Dispose();
        }

        [Test]
        public void TwoAdditiveMaxHealthRelics_Sum_AndRemoveOneSourceLeavesTheOther()
        {
            var health = CreateHealth(100f);
            var iron = CreateRelic("iron-heart");
            var oak = CreateRelic("blood-oak");
            var ironTemplate = CreateMaxHealthModifier(25f);
            var oakTemplate = CreateMaxHealthModifier(40f);
            var host = new Host().With<IHasHealth>(new HealthOwner(health));

            ironTemplate.Create(new EffectSituation(host, iron)).Invoke();
            oakTemplate.Create(new EffectSituation(host, oak)).Invoke();

            Assert.That(health.Maximum.Base, Is.EqualTo(100f).Within(0.001f));
            Assert.That(health.Maximum.Value, Is.EqualTo(165f).Within(0.001f));

            var removed = health.Maximum.RemoveModifiersFromSource(iron);

            Assert.That(removed, Is.EqualTo(1));
            Assert.That(health.Maximum.Base, Is.EqualTo(100f).Within(0.001f));
            Assert.That(health.Maximum.Value, Is.EqualTo(140f).Within(0.001f));
            Assert.That(health.Maximum.Modifiers.Count, Is.EqualTo(1));
            Assert.That(health.Maximum.Modifiers[0].Source, Is.SameAs(oak));

            Object.DestroyImmediate(ironTemplate);
            Object.DestroyImmediate(oakTemplate);
            Object.DestroyImmediate(iron);
            Object.DestroyImmediate(oak);
            health.Dispose();
        }

        [Test]
        public void ModifyThenHeal_ReachesTheNewCurrent()
        {
            var health = CreateHealth(100f);
            var relic = CreateRelic("iron-heart");
            var modify = CreateMaxHealthModifier(25f);
            var heal = ScriptableObject.CreateInstance<HealEffectTemplate>();
            SetField(heal, "amount", 25f);
            var host = new Host().With<IHasHealth>(new HealthOwner(health));
            var situation = new EffectSituation(host, relic);

            modify.Create(situation).Invoke();
            Assert.That(health.Current.Value, Is.EqualTo(100f).Within(0.001f));

            heal.Create(situation).Invoke();

            Assert.That(health.Maximum.Base, Is.EqualTo(100f).Within(0.001f));
            Assert.That(health.Maximum.Value, Is.EqualTo(125f).Within(0.001f));
            Assert.That(health.Current.Value, Is.EqualTo(125f).Within(0.001f));

            Object.DestroyImmediate(modify);
            Object.DestroyImmediate(heal);
            Object.DestroyImmediate(relic);
            health.Dispose();
        }

        [Test]
        public void ReduceAbilityCooldown_Subtracts_AndFloorsAtHalfSecond()
        {
            var loadout = new CooldownLoadout(4f);
            var template = ScriptableObject.CreateInstance<ReduceAbilityCooldownEffectTemplate>();
            SetField(template, "amount", 0.5f);
            var host = new Host().With<IAbilityLoadout>(loadout);
            var situation = new EffectSituation(host, CreateRelic("swift-mind"));

            template.Create(situation).Invoke();
            Assert.That(loadout.CooldownDuration, Is.EqualTo(3.5f).Within(0.001f));

            loadout.SetCooldownDuration(1f);
            SetField(template, "amount", 10f);
            template.Create(situation).Invoke();
            Assert.That(loadout.CooldownDuration, Is.EqualTo(ReduceAbilityCooldownEffect.MinimumDuration).Within(0.001f));

            Object.DestroyImmediate((Object)situation.Source);
            Object.DestroyImmediate(template);
        }

        [Test]
        public void RelicWithTemplates_DoesNotAlsoWriteBase()
        {
            var health = CreateHealth(100f);
            var inventory = new RelicInventory();
            var owner = new HealthOwner(health);
            var host = new Host()
                .With<IRelicInventory>(inventory)
                .With<IHasHealth>(owner);
            var relic = CreateRelic("iron-heart");
            var template = CreateMaxHealthModifier(10f);
            SetField(relic, "effects", new EffectTemplate[] { template });

            relic.Apply(host);

            Assert.That(inventory.Owns(relic), Is.True);
            Assert.That(health.Maximum.Base, Is.EqualTo(100f).Within(0.001f));
            Assert.That(health.Maximum.Value, Is.EqualTo(110f).Within(0.001f));
            Assert.That(health.Current.Value, Is.EqualTo(100f).Within(0.001f));
            Assert.That(health.Maximum.Modifiers[0].Source, Is.SameAs(relic));

            Object.DestroyImmediate(template);
            Object.DestroyImmediate(relic);
            health.Dispose();
        }

        [Test]
        public void ConvertAbilityCost_TogglesAuthoredManaCostOff_WithoutDestroyingIt()
        {
            var bus = new SignalBus();
            var root = new GameObject(nameof(ConvertAbilityCost_TogglesAuthoredManaCostOff_WithoutDestroyingIt));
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

            var template = ScriptableObject.CreateInstance<ConvertAbilityCostToHealthEffectTemplate>();
            var host = new Host().With<IAbilityLoadout>(caster);
            template.Create(new EffectSituation(host, template)).Invoke();

            Assert.That(abilityGo.GetComponent<ManaCost>(), Is.SameAs(manaCost));
            Assert.That(manaCost.enabled, Is.False);
            Assert.That(ability.ManaCost, Is.Null);
            Assert.That(ability.HealthCost, Is.Not.Null);
            Assert.That(ability.HealthCost.Amount, Is.EqualTo(25f));
            Assert.That(ability.TryActivate(), Is.True);
            Assert.That(health.Current.Value, Is.EqualTo(75f));
            Assert.That(mana.Current.Value, Is.EqualTo(100f));

            caster.SetSpendsHealthInsteadOfMana(false);
            Assert.That(manaCost.enabled, Is.True);
            Assert.That(ability.ManaCost, Is.SameAs(manaCost));
            Assert.That(ability.HealthCost, Is.Null);

            Object.DestroyImmediate(template);
            Object.DestroyImmediate(root);
        }

        private static Health CreateHealth(float maximum)
        {
            return new Health(new HealthOwner(null), new SignalBus(), maximum);
        }

        private static RelicDefinition CreateRelic(string id)
        {
            var relic = ScriptableObject.CreateInstance<RelicDefinition>();
            relic.name = id;
            SetField(relic, "id", id);
            SetField(relic, "displayName", id);
            return relic;
        }

        private static ModifyStatEffectTemplate CreateMaxHealthModifier(float amount)
        {
            var template = ScriptableObject.CreateInstance<ModifyStatEffectTemplate>();
            SetField(template, "statTarget", EffectStatTarget.MaximumHealth);
            SetField(template, "mode", ModifierStackingMode.Additive);
            SetField(template, "value", amount);
            return template;
        }

        private static void SetField(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(
                fieldName,
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, fieldName);
            field.SetValue(target, value);
        }

        private sealed class HealthOwner : IHasHealth
        {
            public HealthOwner(IHealth health)
            {
                this.Health = health;
            }

            public IHealth Health { get; set; }
        }

        private sealed class Host : IRunHost
        {
            private readonly Dictionary<System.Type, object> map = new();

            public Host With<T>(T capability) where T : class
            {
                this.map[typeof(T)] = capability;
                return this;
            }

            public bool TryGet<T>(out T capability) where T : class
            {
                if (this.map.TryGetValue(typeof(T), out var value) && value is T typed)
                {
                    capability = typed;
                    return true;
                }

                capability = null;
                return false;
            }
        }

        private sealed class CooldownLoadout : IAbilityLoadout
        {
            private float duration;

            public CooldownLoadout(float duration)
            {
                this.duration = duration;
            }

            public IAbilityCooldown Cooldown => null;

            public float CooldownDuration => this.duration;

            
            public IStat Damage { get; } = null;

            public IStat Radius { get; } = null;

            public void ReduceCost(float amount)
            {
            }

            public float GetAbilityCostAmount()
            {
                return 0f;
            }

            public bool IsEvolved { get; private set; }

            public void SetCooldownDuration(float value)
            {
                this.duration = value;
            }

            public void Evolve(float cooldownReduction)
            {
                this.IsEvolved = true;
            }

            public void Reset()
            {
            }

            public void ConvertManaCostToHealthCost()
            {
            }

            public void SetSpendsHealthInsteadOfMana(bool spendHealth)
            {
            }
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
