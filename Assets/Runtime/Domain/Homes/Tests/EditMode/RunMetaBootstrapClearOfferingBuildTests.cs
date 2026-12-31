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
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.ActionPlatformerRoguelite.Application.Homes;
using TravisRFrench.ActionPlatformerRoguelite.Content.Homes;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Homes;
using TravisRFrench.ActionPlatformerRoguelite.Content.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Combat.IncomingDamageReduction;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;
using TravisRFrench.ActionPlatformerRoguelite.Application.Boons.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.RunEconomy;
using TravisRFrench.ActionPlatformerRoguelite.Content.Stats;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Stats;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.Sustain;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.VitalRegen;
using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Application.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.StartingWeapons;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Homes
{
    public class RunMetaBootstrapClearBoonBuildTests
    {
        [Test]
        public void ClearBoonBuild_ClearsRelicsEvolutionsAndLoadouts()
        {
            var inventory = new RelicInventory();
            var relic = CreateRelic("iron-heart");
            Assert.IsTrue(inventory.TryAdd(relic));

            var evolutions = new EvolutionState();
            Assert.IsTrue(evolutions.TryAcquire("crimson-arc"));

            var weapon = new FakeWeapon(20f);
            weapon.AddDamageBonus(12f);
            weapon.Evolve(8f);

            var ability = new FakeAbility(4f);
            ability.SetCooldownDuration(2f);
            ability.Evolve(0.5f);

            var host = new FakeHost(inventory, evolutions, weapon, ability);

            BoonBuild.Clear(BoonBuildParts.FromHost(host));

            Assert.AreEqual(0, inventory.Relics.Count);
            Assert.IsFalse(inventory.Owns(relic));
            Assert.IsFalse(evolutions.Owns("crimson-arc"));
            Assert.IsFalse(weapon.IsEvolved);
            Assert.AreEqual(20f, weapon.Damage.Value, 0.001f);
            Assert.IsFalse(ability.IsEvolved);
            Assert.AreEqual(4f, ability.CooldownDuration, 0.001f);
        }

        [Test]
        public void ClearBoonBuild_ClearsMoveSpeedModifiersAndBlockTuning()
        {
            var move = new FakeMoveSpeed(8f);
            move.MoveSpeed.AddModifier(
                new StatModifier(new PriorityModifierGroup(0), ModifierStackingMode.Additive, 2f, this));
            var block = new FakeBlockTuning(0.5f) { ChipDamageFraction = 0.15f };
            var host = new CapabilityHost()
                .With<IHasMoveSpeed>(move)
                .With<IBlockTuning>(block);

            Assert.That(move.MoveSpeed.Value, Is.EqualTo(10f).Within(0.001f));

            BoonBuild.Clear(BoonBuildParts.FromHost(host));

            Assert.That(move.MoveSpeed.Modifiers.Count, Is.EqualTo(0));
            Assert.That(move.MoveSpeed.Value, Is.EqualTo(8f).Within(0.001f));
            Assert.That(block.ChipDamageFraction, Is.EqualTo(0.5f).Within(0.001f));
            Assert.That(block.ResetCalls, Is.EqualTo(1));
        }

        [Test]
        public void ClearBoonBuild_AllowsPreviouslyOwnedRelicAndEvolutionAgain()
        {
            var inventory = new RelicInventory();
            var relic = CreateRelic("keen-blade");
            inventory.TryAdd(relic);

            var evolutions = new EvolutionState();
            evolutions.TryAcquire("crimson-arc");

            var weapon = new FakeWeapon(20f);
            weapon.Evolve(10f);

            var host = new FakeHost(inventory, evolutions, weapon, new FakeAbility(3f));
            Assert.IsFalse(relic.CanApply(host));
            Assert.IsFalse(evolutions.TryAcquire("crimson-arc"));

            BoonBuild.Clear(BoonBuildParts.FromHost(host));

            Assert.IsTrue(relic.CanApply(host));
            Assert.IsTrue(evolutions.TryAcquire("crimson-arc"));
            Assert.IsFalse(weapon.IsEvolved);
        }

        [Test]
        public void ClearBoonBuild_ClearsScalarsSustainAndTuning()
        {
            var scalars = new FakeRunRewardScalars();
            scalars.XpGain.AddModifier(
                new StatModifier(new PriorityModifierGroup(0), ModifierStackingMode.Additive, 0.5f, this));

            var sustainKill = new FakeSustainRelay();
            var sustainHit = new FakeSustainRelay();
            sustainKill.Add(1f, 2f);
            sustainHit.Add(3f, 0f);

            var vitalRegen = new FakeVitalRegen { HealthPerSecond = 4f };
            var damageReduction = new FakeIncomingDamageReduction { ReductionFraction = 0.4f };

            var host = new CapabilityHost()
                .With<IRunRewardScalars>(scalars)
                .With<ISustainOnKillRelay>(sustainKill)
                .With<ISustainOnWeaponHitRelay>(sustainHit)
                .With<IVitalRegen>(vitalRegen)
                .With<IIncomingDamageReduction>(damageReduction);

            BoonBuild.Clear(BoonBuildParts.FromHost(host));

            Assert.That(scalars.XpGain.Value, Is.EqualTo(1f).Within(0.001f));
            Assert.That(sustainKill.EntryCount, Is.EqualTo(0));
            Assert.That(sustainHit.EntryCount, Is.EqualTo(0));
            Assert.That(vitalRegen.HealthPerSecond, Is.EqualTo(0f).Within(0.001f));
            Assert.That(damageReduction.ReductionFraction, Is.EqualTo(0f).Within(0.001f));
        }

        [Test]
        public void ClearBoonBuild_ClearsTakenUniqueOfferings()
        {
            var taken = new TakenHealSet();
            var offering = ScriptableObject.CreateInstance<HealOffering>();
            offering.name = "Second Wind";
            SetField(offering, "displayName", "Second Wind");
            SetField(offering, "isUnique", true);

            var host = new FakeHost(
                new RelicInventory(),
                new EvolutionState(),
                new FakeWeapon(20f),
                new FakeAbility(4f),
                taken,
                new FakeHasHealth());

            taken.Mark(offering);
            Assert.IsTrue(taken.Contains(offering));
            Assert.IsFalse(offering.CanOffer(host));

            BoonBuild.Clear(BoonBuildParts.FromHost(host));

            Assert.IsFalse(taken.Contains(offering));
            Assert.IsTrue(offering.CanOffer(host));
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

        private static void SetField(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(
                fieldName,
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, fieldName);
            field.SetValue(target, value);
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

        private sealed class FakeMoveSpeed : IHasMoveSpeed
        {
            public FakeMoveSpeed(float baseSpeed)
            {
                this.MoveSpeed = new Stat { Base = baseSpeed };
            }

            public IStat MoveSpeed { get; }
        }

        private sealed class FakeRunRewardScalars : IRunRewardScalars
        {
            public FakeRunRewardScalars()
            {
                this.XpGain = new Stat { Base = 1f };
                this.GoldGain = new Stat { Base = 1f };
                this.ShopPrice = new Stat { Base = 1f };
            }

            public IStat XpGain { get; }

            public IStat GoldGain { get; }

            public IStat ShopPrice { get; }

            public void Reset()
            {
                (this.XpGain as Stat)?.ClearModifiers();
                (this.GoldGain as Stat)?.ClearModifiers();
                (this.ShopPrice as Stat)?.ClearModifiers();
            }
        }

        private sealed class FakeSustainRelay : ISustainOnKillRelay, ISustainOnWeaponHitRelay
        {
            public int EntryCount { get; private set; }

            public void Add(float health, float mana)
            {
                this.EntryCount++;
            }

            public void Clear()
            {
                this.EntryCount = 0;
            }
        }

        private sealed class FakeVitalRegen : IVitalRegen
        {
            private float baseline;

            public float HealthPerSecond { get; set; }

            public float ManaPerSecond { get; set; }

            public void AddHealthRegen(float amount) => this.HealthPerSecond += amount;

            public void AddManaRegen(float amount) => this.ManaPerSecond += amount;

            public void CaptureBaseline() => this.baseline = this.HealthPerSecond;

            public void ResetTuning() => this.HealthPerSecond = this.baseline;
        }

        private sealed class FakeIncomingDamageReduction : IIncomingDamageReduction
        {
            private float baseline;

            public float ReductionFraction { get; set; }

            public float MaxReduction => 0.8f;

            public void AddReduction(float amount) => this.ReductionFraction += amount;

            public void CaptureBaseline() => this.baseline = this.ReductionFraction;

            public void ResetTuning() => this.ReductionFraction = this.baseline;
        }

        private sealed class FakeBlockTuning : IBlockTuning
        {
            private readonly float baseline;

            public FakeBlockTuning(float baseline)
            {
                this.baseline = baseline;
                this.ChipDamageFraction = baseline;
            }

            public float ChipDamageFraction { get; set; }

            public int ResetCalls { get; private set; }

            public void CaptureBaseline()
            {
            }

            public void SetBaseline(float chipDamageFraction)
            {
                this.ChipDamageFraction = chipDamageFraction;
            }

            public void ResetTuning()
            {
                this.ResetCalls++;
                this.ChipDamageFraction = this.baseline;
            }
        }

        private sealed class CapabilityHost : IRunHost
        {
            private readonly System.Collections.Generic.Dictionary<System.Type, object> map = new();

            public CapabilityHost With<T>(T capability) where T : class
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

        private sealed class FakeHasHealth : IHasHealth
        {
            public IHealth Health => null;
        }

        private sealed class FakeHost : IRunHost
        {
            private readonly IRelicInventory inventory;
            private readonly IEvolutionState evolutions;
            private readonly IWeaponLoadout weapon;
            private readonly IAbilityLoadout ability;
            private readonly ITakenHeals taken;
            private readonly IHasHealth health;

            public FakeHost(
                IRelicInventory inventory,
                IEvolutionState evolutions,
                IWeaponLoadout weapon,
                IAbilityLoadout ability,
                ITakenHeals taken = null,
                IHasHealth health = null)
            {
                this.inventory = inventory;
                this.evolutions = evolutions;
                this.weapon = weapon;
                this.ability = ability;
                this.taken = taken;
                this.health = health;
            }

            public bool TryGet<T>(out T capability) where T : class
            {
                if (this.inventory is T inv)
                {
                    capability = inv;
                    return true;
                }

                if (this.evolutions is T evo)
                {
                    capability = evo;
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

                if (this.taken is T takenCapability)
                {
                    capability = takenCapability;
                    return true;
                }

                if (this.health is T healthCapability)
                {
                    capability = healthCapability;
                    return true;
                }

                capability = null;
                return false;
            }
        }
    }
}
