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
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons.Evolutions;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons.Evolutions;
using TravisRFrench.ActionPlatformerRoguelite.Content.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;
using TravisRFrench.ActionPlatformerRoguelite.Application.Boons.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Content.Stats;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Stats;
using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Application.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.StartingWeapons;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Boons.Evolutions
{
    public class EvolutionDefinitionTests
    {
        [Test]
        public void IsEligible_RequiresRelicAndUnevolvedTarget()
        {
            var evolution = CreateEvolution(
                "crimson-arc",
                EvolutionTarget.Weapon,
                "keen-blade",
                25f);
            var inventory = new RelicInventory();
            var weapon = new FakeWeapon(20f);
            var state = new EvolutionState();
            var host = new FakeHost(inventory, weapon, null, state);

            Assert.IsFalse(evolution.IsEligible(host));

            inventory.TryAdd(CreateOwnedRelic("keen-blade"));
            Assert.IsTrue(evolution.IsEligible(host));

            evolution.Apply(host);
            Assert.IsTrue(weapon.IsEvolved);
            Assert.AreEqual(20f, weapon.Damage.Base, 0.001f);
            Assert.AreEqual(45f, weapon.Damage.Value, 0.001f);
            Assert.AreEqual(1, weapon.Damage.Modifiers.Count);
            Assert.AreSame(evolution, weapon.Damage.Modifiers[0].Source);
            Assert.IsFalse(evolution.IsEligible(host));

            evolution.Apply(host);
            Assert.AreEqual(45f, weapon.Damage.Value, 0.001f);
        }

        [Test]
        public void Clear_AllowsReacquire_AndRestoresEligibilityWithLoadoutReset()
        {
            var evolution = CreateEvolution(
                "crimson-arc",
                EvolutionTarget.Weapon,
                "keen-blade",
                25f);
            var inventory = new RelicInventory();
            inventory.TryAdd(CreateOwnedRelic("keen-blade"));
            var weapon = new FakeWeapon(20f);
            var state = new EvolutionState();
            var host = new FakeHost(inventory, weapon, null, state);

            evolution.Apply(host);
            Assert.IsTrue(state.Owns(evolution.Id));
            Assert.IsFalse(evolution.IsEligible(host));

            state.Clear();
            weapon.Reset();

            Assert.IsFalse(state.Owns(evolution.Id));
            Assert.IsFalse(weapon.IsEvolved);
            Assert.AreEqual(20f, weapon.Damage.Value, 0.001f);
            Assert.IsTrue(evolution.IsEligible(host));
            Assert.IsTrue(state.TryAcquire(evolution.Id));
        }

        [Test]
        public void Provider_OnlyYieldsEligibleEvolutions()
        {
            var weaponEvo = CreateEvolution("crimson-arc", EvolutionTarget.Weapon, "keen-blade", 25f);
            var abilityEvo = CreateEvolution("echo-cast", EvolutionTarget.Ability, "swift-mind", 2f);
            var inventory = new RelicInventory();
            inventory.TryAdd(CreateOwnedRelic("keen-blade"));
            var host = new FakeHost(inventory, new FakeWeapon(10f), new FakeAbility(4f), new EvolutionState());

            var provider = ScriptableObject.CreateInstance<EvolveBoonProvider>();
            SetField(provider, "evolutions", new[] { weaponEvo, abilityEvo });

            var into = new List<IBoon>();
            provider.CollectBoons(host, into);

            Assert.AreEqual(1, into.Count);
            Assert.AreSame(weaponEvo, into[0]);
        }

        [Test]
        public void AbilityEvolution_ReducesCooldown_AndMarksEvolved()
        {
            var evolution = CreateEvolution("echo-cast", EvolutionTarget.Ability, "swift-mind", 2f);
            var inventory = new RelicInventory();
            inventory.TryAdd(CreateOwnedRelic("swift-mind"));
            var ability = new FakeAbility(4f);
            var host = new FakeHost(inventory, new FakeWeapon(10f), ability, new EvolutionState());

            evolution.Apply(host);

            Assert.IsTrue(ability.IsEvolved);
            Assert.AreEqual(2f, ability.CooldownDuration, 0.001f);

            evolution.Apply(host);
            Assert.AreEqual(2f, ability.CooldownDuration, 0.001f);
        }

        [Test]
        public void LiveCrimsonBrand_GrantsBrandRule_WithoutChangingWeaponDamage()
        {
            var evolution = LoadLive("Crimson Brand.asset");
            var inventory = new RelicInventory();
            var weapon = new FakeWeapon(20f);
            var rules = new FakeRules();
            var host = new FakeHost(inventory, weapon, null, new EvolutionState(), rules);

            Assert.IsFalse(evolution.IsEligible(host));

            inventory.TryAdd(CreateOwnedRelic("keen-blade"));
            Assert.IsTrue(evolution.IsEligible(host));

            evolution.Apply(host);

            Assert.IsTrue(weapon.IsEvolved);
            Assert.AreEqual(20f, weapon.Damage.Value, 0.001f);
            Assert.AreEqual(0, weapon.Damage.Modifiers.Count);
            Assert.AreEqual(BoonRuleId.CrimsonBrand, rules.Granted);
            Assert.AreEqual(evolution.RulePrimary, rules.Primary, 0.001f);
            Assert.AreEqual(evolution.RuleSecondary, rules.Secondary, 0.001f);
            Assert.IsFalse(evolution.IsEligible(host));
        }

        [Test]
        public void LiveSpellEcho_GrantsEchoRule_WithoutChangingCooldown()
        {
            var evolution = LoadLive("Spell Echo.asset");
            var inventory = new RelicInventory();
            var ability = new FakeAbility(4f);
            var rules = new FakeRules();
            var host = new FakeHost(inventory, new FakeWeapon(10f), ability, new EvolutionState(), rules);

            Assert.IsFalse(evolution.IsEligible(host));

            inventory.TryAdd(CreateOwnedRelic("swift-mind"));
            Assert.IsTrue(evolution.IsEligible(host));

            evolution.Apply(host);

            Assert.IsTrue(ability.IsEvolved);
            Assert.AreEqual(4f, ability.CooldownDuration, 0.001f);
            Assert.AreEqual(BoonRuleId.SpellEcho, rules.Granted);
            Assert.AreEqual(evolution.RulePrimary, rules.Primary, 0.001f);
            Assert.AreEqual(evolution.RuleSecondary, rules.Secondary, 0.001f);
            Assert.IsFalse(evolution.IsEligible(host));
        }

        private static EvolutionDefinition LoadLive(string fileName)
        {
            var path = "Assets/Runtime/Content/Boons/Evolutions/" + fileName;
            var evolution = UnityEditor.AssetDatabase.LoadAssetAtPath<EvolutionDefinition>(path);
            Assert.IsNotNull(evolution, path);
            return evolution;
        }

        private static EvolutionDefinition CreateEvolution(
            string id,
            EvolutionTarget target,
            string requiredRelicId,
            float amount)
        {
            var evolution = ScriptableObject.CreateInstance<EvolutionDefinition>();
            evolution.name = id;
            SetField(evolution, "id", id);
            SetField(evolution, "displayName", id);
            SetField(evolution, "description", $"{id} description");
            SetField(evolution, "target", target);
            SetField(evolution, "requiredRelicId", requiredRelicId);
            SetField(evolution, "effects", new EffectTemplate[] { CreateEffect(target, amount) });
            return evolution;
        }

        private static EffectTemplate CreateEffect(EvolutionTarget target, float amount)
        {
            if (target == EvolutionTarget.Ability)
            {
                var cooldown = ScriptableObject.CreateInstance<ReduceAbilityCooldownEffectTemplate>();
                SetField(cooldown, "amount", amount);
                return cooldown;
            }

            var modify = ScriptableObject.CreateInstance<ModifyStatEffectTemplate>();
            SetField(modify, "statTarget", EffectStatTarget.AttackPower);
            SetField(modify, "mode", ModifierStackingMode.Additive);
            SetField(modify, "value", amount);
            return modify;
        }

        private static IRelic CreateOwnedRelic(string id)
        {
            return new FakeRelic(id);
        }

        private static void SetField(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(
                fieldName,
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, fieldName);
            field.SetValue(target, value);
        }

        private sealed class FakeRelic : IRelic
        {
            public FakeRelic(string id)
            {
                this.Id = id;
            }

            public string Id { get; }
            public string DisplayName => this.Id;
            public string Description => this.Id;
            public Sprite Icon => null;
            public BoonRuleId Rule => BoonRuleId.None;

            public System.Collections.Generic.IReadOnlyList<TravisRFrench.ActionPlatformerRoguelite.Domain.Effects.EffectTemplate> Effects =>
                System.Array.Empty<TravisRFrench.ActionPlatformerRoguelite.Domain.Effects.EffectTemplate>();

            public void OnAcquired(IRunHost host)
            {
            }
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
                if (amount > 0f)
                {
                    ((Stat)this.Damage).Base += amount;
                }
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
                var damage = (Stat)this.Damage;
                damage.ClearModifiers();
                damage.Base = this.baselineDamage;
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

        private sealed class FakeRules : IBoonRules
        {
            public BoonRuleId Granted { get; private set; }

            public float Primary { get; private set; }

            public float Secondary { get; private set; }

            public bool Has(BoonRuleId rule)
            {
                return rule != BoonRuleId.None && this.Granted == rule;
            }

            public bool IsLocked(VerbLock verb)
            {
                return false;
            }

            public void Grant(BoonRuleId rule, float primary, float secondary)
            {
                this.Granted = rule;
                this.Primary = primary;
                this.Secondary = secondary;
            }

            public void Clear()
            {
                this.Granted = BoonRuleId.None;
                this.Primary = 0f;
                this.Secondary = 0f;
            }
        }

        private sealed class FakeHost : IRunHost
        {
            private readonly IRelicInventory inventory;
            private readonly IWeaponLoadout weapon;
            private readonly IAbilityLoadout ability;
            private readonly IEvolutionState evolutionState;
            private readonly IBoonRules rules;

            public FakeHost(
                IRelicInventory inventory,
                IWeaponLoadout weapon,
                IAbilityLoadout ability,
                IEvolutionState evolutionState,
                IBoonRules rules = null)
            {
                this.inventory = inventory;
                this.weapon = weapon;
                this.ability = ability;
                this.evolutionState = evolutionState;
                this.rules = rules;
            }

            public bool TryGet<T>(out T capability) where T : class
            {
                if (this.inventory is T inv)
                {
                    capability = inv;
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

                if (this.evolutionState is T st)
                {
                    capability = st;
                    return true;
                }

                if (this.rules is T granted)
                {
                    capability = granted;
                    return true;
                }

                capability = null;
                return false;
            }
        }
    }
}
