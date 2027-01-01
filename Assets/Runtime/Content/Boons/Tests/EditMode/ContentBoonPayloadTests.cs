using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons.Evolutions;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Content.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons.Evolutions;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Stats;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Boons
{
    public class ContentBoonPayloadTests
    {
        [Test]
        public void BoonTemplate_Apply_UsesNewPayloadPathForStatEffects()
        {
            var health = new Health(new HealthOwner(null), new SignalBus(), 100f);
            var host = new Host().With<IHasHealth>(new HealthOwner(health));
            var modify = CreateMaxHealthModifier(25f);
            var boon = ScriptableObject.CreateInstance<BoonTemplate>();
            boon.name = "payload-upgrade";
            SetField(boon, "effects", new EffectTemplate[] { modify });

            boon.Apply(host);

            Assert.That(health.Maximum.Value, Is.EqualTo(125f).Within(0.001f));
            Assert.That(health.Maximum.Modifiers[0].Source, Is.SameAs(boon));

            Object.DestroyImmediate(modify);
            Object.DestroyImmediate(boon);
            health.Dispose();
        }

        [Test]
        public void BoonTemplate_Apply_UsesNewPayloadPathForCooldownEffects()
        {
            var loadout = new AbilityLoadout(3.5f);
            var host = new Host().With<IAbilityLoadout>(loadout);
            var modify = ScriptableObject.CreateInstance<ReduceAbilityCooldownEffectTemplate>();
            SetField(modify, "amount", 0.2f);
            var boon = ScriptableObject.CreateInstance<BoonTemplate>();
            boon.name = "payload-cooldown";
            SetField(boon, "kind", BoonKind.AbilityUpgrade);
            SetField(boon, "effects", new EffectTemplate[] { modify });

            boon.Apply(host);

            Assert.That(loadout.CooldownDuration, Is.EqualTo(3.3f).Within(0.001f));

            Object.DestroyImmediate(modify);
            Object.DestroyImmediate(boon);
        }

        [Test]
        public void RelicDefinition_Apply_ResolvesRankBeforeEffectCreation()
        {
            var health = new Health(new HealthOwner(null), new SignalBus(), 100f);
            var inventory = new RelicInventory();
            var host = new Host()
                .With<IHasHealth>(new HealthOwner(health))
                .With<IRelicInventory>(inventory);
            var modify = CreateMaxHealthModifier(5f);
            var relic = ScriptableObject.CreateInstance<RelicDefinition>();
            relic.name = "ranked-relic";
            SetField(relic, "id", "ranked-relic");
            SetField(relic, "maxStacks", 2);
            SetField(relic, "rankMode", BoonRankMode.Absolute);
            SetField(relic, "rankValues", new[] { 0.25f, 0.5f });
            SetField(relic, "effects", new EffectTemplate[] { modify });

            relic.Apply(host);

            Assert.That(inventory.Owns(relic), Is.True);
            Assert.That(health.Maximum.Value, Is.EqualTo(105f).Within(0.001f));
            Assert.That(relic.RankValues, Is.EqualTo(new[] { 0.25f, 0.5f }));

            Object.DestroyImmediate(modify);
            Object.DestroyImmediate(relic);
            health.Dispose();
        }

        [Test]
        public void EvolutionDefinition_Apply_UsesNewPayloadPath()
        {
            var health = new Health(new HealthOwner(null), new SignalBus(), 100f);
            var host = new Host()
                .With<IHasHealth>(new HealthOwner(health))
                .With<IWeaponLoadout>(new WeaponLoadout())
                .With<IEvolutionState>(new EvolutionState());
            var modify = CreateMaxHealthModifier(8f);
            var evolution = ScriptableObject.CreateInstance<EvolutionDefinition>();
            evolution.name = "payload-evolution";
            SetField(evolution, "id", "payload-evolution");
            SetField(evolution, "effects", new EffectTemplate[] { modify });

            evolution.Apply(host);

            Assert.That(health.Maximum.Value, Is.EqualTo(108f).Within(0.001f));

            Object.DestroyImmediate(modify);
            Object.DestroyImmediate(evolution);
            health.Dispose();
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

        private sealed class AbilityLoadout : IAbilityLoadout
        {
            public AbilityLoadout(float duration)
            {
                this.CooldownDuration = duration;
            }

            public IAbilityCooldown Cooldown => null;

            public float CooldownDuration { get; private set; }

            public IStat Damage => null;

            public IStat Radius => null;

            public bool IsEvolved => false;

            public void SetCooldownDuration(float duration)
            {
                this.CooldownDuration = duration;
            }

            public void Evolve(float cooldownReduction)
            {
            }

            public void ReduceCost(float amount)
            {
            }

            public float GetAbilityCostAmount()
            {
                return 0f;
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

        private sealed class WeaponLoadout : IWeaponLoadout
        {
            public IStat Damage { get; } = new Stat();

            public bool IsEvolved { get; private set; }

            public void AddDamageBonus(float amount)
            {
            }

            public void Evolve(float damageBonus)
            {
                this.IsEvolved = true;
            }

            public void ReduceRecoveryDuration(float amount)
            {
            }

            public void ReduceWindupDuration(float amount)
            {
            }

            public void AddActiveDuration(float amount)
            {
            }

            public void AddHitboxSize(float additive)
            {
            }

            public void AddForwardReach(float amount)
            {
            }

            public void AddRiposteMultiplier(float amount)
            {
            }

            public void Reset()
            {
                this.IsEvolved = false;
            }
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
    }
}
