using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Ability;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Stats;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Relics
{
    public class RelicInventoryTests
    {
        [Test]
        public void TryAdd_AddsRelic_AndRejectsDuplicateId()
        {
            var inventory = new RelicInventory();
            var first = CreateRelic("iron-heart", RelicEffectType.IncreaseMaximumHealth, 10f);
            var duplicate = CreateRelic("iron-heart", RelicEffectType.IncreaseMaximumHealth, 10f);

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
            var relic = CreateRelic("iron-heart", RelicEffectType.IncreaseMaximumHealth, 10f);
            Assert.IsTrue(inventory.TryAdd(relic));
            var host = new FakeHost(inventory: inventory);
            Assert.IsFalse(relic.CanOffer(host));

            inventory.Clear();

            Assert.AreEqual(0, inventory.Relics.Count);
            Assert.IsFalse(inventory.Owns(relic));
            Assert.IsTrue(relic.CanOffer(host));
            Assert.IsTrue(inventory.TryAdd(relic));
        }

        [Test]
        public void Provider_ExcludesOwnedRelics()
        {
            var inventory = new RelicInventory();
            var owned = CreateRelic("keen-blade", RelicEffectType.IncreaseWeaponDamage, 5f);
            var available = CreateRelic("glass-fang", RelicEffectType.IncreaseWeaponDamage, 10f);
            inventory.TryAdd(owned);

            var host = new FakeHost(inventory: inventory, weapon: new FakeWeapon(10f));
            var provider = ScriptableObject.CreateInstance<RelicOfferingProvider>();
            SetField(provider, "relics", new[] { owned, available });

            var into = new List<IOffering>();
            provider.CollectCandidates(host, into);

            Assert.AreEqual(1, into.Count);
            Assert.AreSame(available, into[0]);
        }

        [Test]
        public void Apply_AddsToInventory_AndAppliesPassive()
        {
            var bus = new SignalBus();
            var healthOwner = new FakeHasHealth();
            var health = new global::TravisRFrench.ActionPlatformerRoguelite.Runtime.Health.Health(
                healthOwner,
                bus,
                100f);
            healthOwner.Health = health;
            var inventory = new RelicInventory();
            var host = new FakeHost(inventory: inventory, health: healthOwner);
            var relic = CreateRelic("iron-heart", RelicEffectType.IncreaseMaximumHealth, 25f);

            relic.Apply(host);

            Assert.IsTrue(inventory.Owns(relic));
            Assert.AreEqual(125f, health.Maximum.Value, 0.001f);
            Assert.AreEqual(125f, health.Current.Value, 0.001f);

            health.Dispose();
        }

        [Test]
        public void Apply_WeaponRelic_IncreasesDamage()
        {
            var inventory = new RelicInventory();
            var weapon = new FakeWeapon(20f);
            var host = new FakeHost(inventory: inventory, weapon: weapon);
            var relic = CreateRelic("keen-blade", RelicEffectType.IncreaseWeaponDamage, 8f);

            relic.Apply(host);

            Assert.AreEqual(28f, weapon.Damage.Value, 0.001f);
        }

        private static RelicDefinition CreateRelic(string id, RelicEffectType type, float amount)
        {
            var relic = ScriptableObject.CreateInstance<RelicDefinition>();
            relic.name = id;
            SetField(relic, "id", id);
            SetField(relic, "displayName", id);
            SetField(relic, "description", $"{id} description");
            SetField(relic, "effectType", type);
            SetField(relic, "amount", amount);
            return relic;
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

            public bool HasVolumeTrade { get; private set; }

            public float RecoveryDuration { get; private set; } = 0.27f;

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

            public void EnableVolumeTrade()
            {
                this.HasVolumeTrade = true;
                this.RecoveryDuration *= 0.5f;
            }

            public void Reset()
            {
                this.IsEvolved = false;
                this.HasVolumeTrade = false;
                this.RecoveryDuration = 0.27f;
                if (this.Damage is Stat damage)
                {
                    damage.ClearModifiers();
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

            public void Reset()
            {
                this.IsEvolved = false;
                this.duration = this.baselineDuration;
            }

            public void ConvertManaCostToHealthCost()
            {
            }
        }

        private sealed class FakeHost : IOfferingHost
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
