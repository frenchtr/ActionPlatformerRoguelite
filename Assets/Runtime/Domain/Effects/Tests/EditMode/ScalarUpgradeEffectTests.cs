using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Abilities;
using TravisRFrench.ActionPlatformerRoguelite.Content.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.Mana;
using TravisRFrench.ActionPlatformerRoguelite.Content.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Weapons;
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
    public class ScalarUpgradeEffectTests
    {
        [Test]
        public void RestoreMana_RestoresCurrent()
        {
            var entity = new ManaEntity();
            var mana = entity.Mana;
            mana.Spend(null, 40f);
            var template = ScriptableObject.CreateInstance<RestoreManaEffectTemplate>();
            SetField(template, "amount", 15f);
            var host = new Host().With<IHasMana>(entity);
            template.Create(new EffectSituation(host, template)).Invoke();

            Assert.That(mana.Current.Value, Is.EqualTo(75f).Within(0.001f));

            Object.DestroyImmediate(template);
            mana.Dispose();
        }

        [Test]
        public void ReduceAbilityCost_FloorsAtZero()
        {
            var loadout = new TestAbilityLoadout { CostAmount = 10f };
            var template = ScriptableObject.CreateInstance<ReduceAbilityCostEffectTemplate>();
            SetField(template, "amount", 25f);
            var host = new Host().With<IAbilityLoadout>(loadout);
            template.Create(new EffectSituation(host, template)).Invoke();

            Assert.That(loadout.CostAmount, Is.EqualTo(0f).Within(0.001f));

            Object.DestroyImmediate(template);
        }

        [Test]
        public void ReduceAttackRecovery_FloorsAtMinimum()
        {
            var weapon = new TestWeaponLoadout { RecoveryDuration = 0.1f };
            var template = ScriptableObject.CreateInstance<ReduceAttackRecoveryEffectTemplate>();
            SetField(template, "amount", 0.2f);
            var host = new Host().With<IWeaponLoadout>(weapon);
            template.Create(new EffectSituation(host, template)).Invoke();

            Assert.That(weapon.RecoveryDuration, Is.EqualTo(WeaponModule.MinimumRecoveryDuration).Within(0.001f));

            Object.DestroyImmediate(template);
        }

        [Test]
        public void ReduceAttackWindup_FloorsAtMinimum()
        {
            var weapon = new TestWeaponLoadout { WindupDuration = 0.1f };
            var template = ScriptableObject.CreateInstance<ReduceAttackWindupEffectTemplate>();
            SetField(template, "amount", 0.2f);
            var host = new Host().With<IWeaponLoadout>(weapon);
            template.Create(new EffectSituation(host, template)).Invoke();

            Assert.That(weapon.WindupDuration, Is.EqualTo(WeaponModule.MinimumWindupDuration).Within(0.001f));

            Object.DestroyImmediate(template);
        }

        [Test]
        public void ReduceBlockChip_FloorsAtZero()
        {
            var block = new TestBlockTuning { ChipDamageFraction = 0.15f };
            var template = ScriptableObject.CreateInstance<ReduceBlockChipEffectTemplate>();
            SetField(template, "amount", 0.5f);
            var host = new Host().With<IBlockTuning>(block);
            template.Create(new EffectSituation(host, template)).Invoke();

            Assert.That(block.ChipDamageFraction, Is.EqualTo(0f).Within(0.001f));

            Object.DestroyImmediate(template);
        }

        [Test]
        public void AdjustDashCooldown_SubtractsAndFloorsAtZero()
        {
            var dash = new TestDashTuning { Cooldown = 0.4f };
            var template = ScriptableObject.CreateInstance<AdjustDashTuningEffectTemplate>();
            SetField(template, "field", DashTuningField.Cooldown);
            SetField(template, "amount", 1f);
            var host = new Host().With<IDashTuning>(dash);
            template.Create(new EffectSituation(host, template)).Invoke();

            Assert.That(dash.Cooldown, Is.EqualTo(0f).Within(0.001f));

            Object.DestroyImmediate(template);
        }

        [Test]
        public void AddDashContactDamage_StacksWhileEnabled()
        {
            var contact = new TestDashContact();
            var template = ScriptableObject.CreateInstance<AddDashContactDamageEffectTemplate>();
            SetField(template, "amount", 5f);
            var host = new Host().With<IDashContactDamage>(contact);
            var situation = new EffectSituation(host, template);

            template.Create(situation).Invoke();
            template.Create(situation).Invoke();

            Assert.That(contact.IsEnabled, Is.True);
            Assert.That(contact.Damage, Is.EqualTo(10f).Within(0.001f));

            contact.Disable();
            Assert.That(contact.Damage, Is.EqualTo(0f).Within(0.001f));

            Object.DestroyImmediate(template);
        }

        private static void SetField(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(
                fieldName,
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, fieldName);
            field.SetValue(target, value);
        }

        private sealed class ManaEntity : IHasMana
        {
            public ManaEntity()
            {
                this.Mana = new Mana(this, new SignalBus(), 100f);
            }

            public Mana Mana { get; }

            IMana IHasMana.Mana => this.Mana;
        }

        private sealed class Host : IRunHost
        {
            private readonly System.Collections.Generic.Dictionary<System.Type, object> map = new();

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

        private sealed class TestAbilityLoadout : IAbilityLoadout
        {
            public float CostAmount { get; set; }

            public IAbilityCooldown Cooldown => null;

            public float CooldownDuration => 0f;

            public IStat Damage { get; } = null;

            public IStat Radius { get; } = null;

            public bool IsEvolved => false;

            public void SetCooldownDuration(float duration)
            {
            }

            public void Evolve(float cooldownReduction)
            {
            }

            public void ReduceCost(float amount)
            {
                this.CostAmount = Mathf.Max(0f, this.CostAmount - amount);
            }

            public float GetAbilityCostAmount()
            {
                return this.CostAmount;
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

        private sealed class TestWeaponLoadout : IWeaponLoadout
        {
            public float RecoveryDuration { get; set; }

            public float WindupDuration { get; set; }

            public IStat Damage { get; } = new Stat();

            public bool IsEvolved => false;

            public void AddDamageBonus(float amount)
            {
            }

            public void Evolve(float damageBonus)
            {
            }

            public void ReduceRecoveryDuration(float amount)
            {
                this.RecoveryDuration = Mathf.Max(
                    WeaponModule.MinimumRecoveryDuration,
                    this.RecoveryDuration - amount);
            }

            public void ReduceWindupDuration(float amount)
            {
                this.WindupDuration = Mathf.Max(
                    WeaponModule.MinimumWindupDuration,
                    this.WindupDuration - amount);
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
            }
        }

        private sealed class TestBlockTuning : IBlockTuning
        {
            public float ChipDamageFraction { get; set; }

            public void CaptureBaseline()
            {
            }

            public void SetBaseline(float chipDamageFraction)
            {
                this.ChipDamageFraction = chipDamageFraction;
            }

            public void ResetTuning()
            {
            }
        }

        private sealed class TestDashTuning : IDashTuning
        {
            public float DashSpeed { get; set; }

            public float Duration { get; set; }

            public float Cooldown { get; set; }

            public float InvulnerabilityDuration { get; set; }

            public float InvulnerabilityDelay { get; set; }

            public void ResetTuning()
            {
            }
        }

        private sealed class TestDashContact : IDashContactDamage
        {
            public bool IsEnabled { get; private set; }

            public float Damage { get; private set; }

            public void Enable(float damage)
            {
                this.IsEnabled = true;
                this.Damage = damage;
            }

            public void AddDamage(float amount)
            {
                if (amount <= 0f)
                {
                    return;
                }

                if (!this.IsEnabled)
                {
                    this.IsEnabled = true;
                    this.Damage = 0f;
                }

                this.Damage += amount;
            }

            public void Disable()
            {
                this.IsEnabled = false;
                this.Damage = 0f;
            }
        }
    }
}