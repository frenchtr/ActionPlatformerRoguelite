using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Abilities;
using TravisRFrench.ActionPlatformerRoguelite.Application.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Content.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.ActionPlatformerRoguelite.Content.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;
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

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Boons.Relics
{
    public class RelicInventoryTests
    {
        [Test]
        public void TryAdd_AddsRelic_AndRejectsDuplicateId()
        {
            var inventory = new RelicInventory();
            var first = CreateRelic("iron-heart");
            var duplicate = CreateRelic("iron-heart");

            Assert.IsTrue(inventory.TryAdd(first));
            Assert.IsTrue(inventory.Owns(first));
            Assert.IsTrue(inventory.Owns(duplicate));
            Assert.IsFalse(inventory.TryAdd(duplicate));
            Assert.AreEqual(1, inventory.Relics.Count);
        }

        [Test]
        public void Clear_EmptiesOwnership_SoRelicCanBeOfferedAgain()
        {
            var inventory = new RelicInventory();
            var relic = CreateRelic("iron-heart");
            Assert.IsTrue(inventory.TryAdd(relic));
            var host = new FakeHost(inventory: inventory);
            Assert.IsFalse(relic.CanApply(host));

            inventory.Clear();

            Assert.AreEqual(0, inventory.Relics.Count);
            Assert.IsFalse(inventory.Owns(relic));
            Assert.IsTrue(relic.CanApply(host));
            Assert.IsTrue(inventory.TryAdd(relic));
        }

        [Test]
        public void Provider_ExcludesOwnedRelics()
        {
            var inventory = new RelicInventory();
            var owned = CreateRelic("keen-blade");
            var available = CreateRelic("glass-fang");
            inventory.TryAdd(owned);

            var host = new FakeHost(inventory: inventory, weapon: new FakeWeapon(10f));
            var provider = ScriptableObject.CreateInstance<RelicBoonProvider>();
            SetField(provider, "relics", new[] { owned, available });

            var into = new List<IBoon>();
            provider.CollectBoons(host, into);

            Assert.AreEqual(1, into.Count);
            Assert.AreSame(available, into[0]);
        }

        [Test]
        public void Apply_AddsToInventory_AndAppliesPassive()
        {
            var bus = new SignalBus();
            var healthOwner = new FakeHasHealth();
            var health = new global::TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.Health(
                healthOwner,
                bus,
                100f);
            healthOwner.Health = health;
            var inventory = new RelicInventory();
            var host = new FakeHost(inventory: inventory, health: healthOwner);
            var relic = CreateRelic("iron-heart");
            var modify = CreateMaxHealth(25f);
            var heal = CreateHeal(25f);
            SetField(relic, "effects", new EffectTemplate[] { modify, heal });

            relic.Apply(host);

            Assert.IsTrue(inventory.Owns(relic));
            Assert.AreEqual(100f, health.Maximum.Base, 0.001f);
            Assert.AreEqual(125f, health.Maximum.Value, 0.001f);
            Assert.AreEqual(125f, health.Current.Value, 0.001f);

            Object.DestroyImmediate(modify);
            Object.DestroyImmediate(heal);

            health.Dispose();
        }

        [Test]
        public void Apply_WeaponRelic_IncreasesDamage()
        {
            var inventory = new RelicInventory();
            var weapon = new FakeWeapon(20f);
            var host = new FakeHost(inventory: inventory, weapon: weapon);
            var relic = CreateRelic("keen-blade");
            var modify = CreateWeaponDamage(8f);
            SetField(relic, "effects", new EffectTemplate[] { modify });

            relic.Apply(host);

            Assert.AreEqual(20f, ((Stat)weapon.Damage).Base, 0.001f);
            Assert.AreEqual(28f, weapon.Damage.Value, 0.001f);
            Assert.AreSame(relic, weapon.Damage.Modifiers[0].Source);

            Object.DestroyImmediate(modify);
        }

        private static RelicDefinition CreateRelic(string id)
        {
            var relic = ScriptableObject.CreateInstance<RelicDefinition>();
            relic.name = id;
            SetField(relic, "id", id);
            SetField(relic, "displayName", id);
            SetField(relic, "description", $"{id} description");
            return relic;
        }

        private static ModifyStatEffectTemplate CreateMaxHealth(float amount)
        {
            var template = ScriptableObject.CreateInstance<ModifyStatEffectTemplate>();
            SetField(template, "statTarget", EffectStatTarget.MaximumHealth);
            SetField(template, "mode", ModifierStackingMode.Additive);
            SetField(template, "value", amount);
            return template;
        }

        private static HealEffectTemplate CreateHeal(float amount)
        {
            var template = ScriptableObject.CreateInstance<HealEffectTemplate>();
            SetField(template, "amount", amount);
            return template;
        }

        private static ModifyStatEffectTemplate CreateWeaponDamage(float amount)
        {
            var template = ScriptableObject.CreateInstance<ModifyStatEffectTemplate>();
            SetField(template, "statTarget", EffectStatTarget.WeaponDamage);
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

        private sealed class FakeHasHealth : IHasHealth
        {
            public IHealth Health { get; set; }
        }

        private sealed class FakeWeapon : IWeaponLoadout
        {
            private readonly float baselineDamage;

            public FakeWeapon(float damage)
            {
                this.baselineDamage = damage;
                this.Damage = new Stat { Base = damage };
            }

            public IStat Damage { get; }

            public bool IsEvolved { get; private set; }

            public void AddDamageBonus(float amount)
            {
                if (this.Damage is Stat damage && amount > 0f)
                {
                    damage.Base += amount;
                }
            }

            public void Evolve(float damageBonus)
            {
                this.IsEvolved = true;
                this.AddDamageBonus(damageBonus);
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
                if (this.Damage is Stat damage)
                {
                    damage.Base = this.baselineDamage;
                }
            }
        }

        private sealed class FakeAbility : IAbilityLoadout
        {
            private readonly float baselineDuration;
            private float duration;

            public FakeAbility(float duration)
            {
                this.baselineDuration = duration;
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
                this.duration = Mathf.Max(0.5f, this.duration - cooldownReduction);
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
                this.duration = this.baselineDuration;
            }

            public void ConvertManaCostToHealthCost()
            {
            }

            public void SetSpendsHealthInsteadOfMana(bool spendHealth)
            {
            }
        }

        private sealed class FakeHost : IRunHost
        {
            private readonly IRelicInventory inventory;
            private readonly IHasHealth health;
            private readonly IWeaponLoadout weapon;
            private readonly IAbilityLoadout ability;

            public FakeHost(
                IRelicInventory inventory = null,
                IHasHealth health = null,
                IWeaponLoadout weapon = null,
                IAbilityLoadout ability = null)
            {
                this.inventory = inventory;
                this.health = health;
                this.weapon = weapon;
                this.ability = ability;
            }

            public bool TryGet<T>(out T capability) where T : class
            {
                if (this.inventory is T inv)
                {
                    capability = inv;
                    return true;
                }

                if (this.health is T hp)
                {
                    capability = hp;
                    return true;
                }

                if (this.weapon is T wp)
                {
                    capability = wp;
                    return true;
                }

                if (this.ability is T ab)
                {
                    capability = ab;
                    return true;
                }

                capability = null;
                return false;
            }
        }
    }
}
