using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Abilities;
using TravisRFrench.ActionPlatformerRoguelite.Application.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Content.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Content.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;
using TravisRFrench.ActionPlatformerRoguelite.Content.Stats;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Stats;
using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Application.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.StartingWeapons;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Offerings
{
    public class UpgradeOfferingTests
    {
        [Test]
        public void WeaponDamageUpgrade_AddsToDamageBase()
        {
            var offering = ScriptableObject.CreateInstance<BoonTemplate>();
            var modify = ScriptableObject.CreateInstance<ModifyStatEffectTemplate>();
            SetField(modify, "statTarget", EffectStatTarget.AttackPower);
            SetField(modify, "mode", ModifierStackingMode.Additive);
            SetField(modify, "value", 10f);
            SetField(offering, "kind", BoonKind.WeaponUpgrade);
            SetField(offering, "effects", new EffectTemplate[] { modify });
            var damage = new Stat { Base = 20f };
            var host = new MultiHost().With<IWeaponLoadout>(new FakeWeaponLoadout(damage));

            Assert.IsTrue(offering.CanApply(host));
            offering.Apply(host);

            Assert.That(damage.Base, Is.EqualTo(20f));
            Assert.That(damage.Value, Is.EqualTo(30f));
            Assert.That(damage.Modifiers.Count, Is.EqualTo(1));
            Assert.That(damage.Modifiers[0].Source, Is.SameAs(offering));
            Assert.That(offering.Kind, Is.EqualTo(BoonKind.WeaponUpgrade));

            Object.DestroyImmediate(modify);
            Object.DestroyImmediate(offering);
        }

        [Test]
        public void AbilityCooldownUpgrade_ReducesDuration_WithFloor()
        {
            var offering = ScriptableObject.CreateInstance<BoonTemplate>();
            var cooldown = ScriptableObject.CreateInstance<ReduceAbilityCooldownEffectTemplate>();
            SetField(offering, "kind", BoonKind.AbilityUpgrade);
            SetField(cooldown, "amount", 0.5f);
            SetField(offering, "effects", new EffectTemplate[] { cooldown });
            var loadout = new FakeAbilityLoadout(4f);
            var host = new MultiHost().With<IAbilityLoadout>(loadout);

            Assert.IsTrue(offering.CanApply(host));
            offering.Apply(host);
            Assert.That(loadout.CooldownDuration, Is.EqualTo(3.5f));

            SetField(cooldown, "amount", 10f);
            offering.Apply(host);
            Assert.That(loadout.CooldownDuration, Is.EqualTo(AbilityCasterModule.MinimumCooldownDuration));
            Assert.That(offering.Kind, Is.EqualTo(BoonKind.AbilityUpgrade));

            Object.DestroyImmediate(cooldown);
        }

        [Test]
        public void WeaponLoadout_Reset_RestoresBaselineDamageAndClearsEvolved()
        {
            var damage = new Stat { Base = 20f };
            var loadout = new FakeWeaponLoadout(damage);
            loadout.AddDamageBonus(10f);
            loadout.Evolve(5f);

            Assert.That(damage.Base, Is.EqualTo(35f));
            Assert.That(loadout.IsEvolved, Is.True);

            loadout.Reset();

            Assert.That(damage.Base, Is.EqualTo(20f));
            Assert.That(loadout.IsEvolved, Is.False);
        }

        [Test]
        public void AbilityLoadout_Reset_RestoresBaselineCooldownAndClearsEvolved()
        {
            var loadout = new FakeAbilityLoadout(4f);
            loadout.SetCooldownDuration(2.5f);
            loadout.Evolve(1f);

            Assert.That(loadout.CooldownDuration, Is.EqualTo(1.5f));
            Assert.That(loadout.IsEvolved, Is.True);

            loadout.Reset();

            Assert.That(loadout.CooldownDuration, Is.EqualTo(4f));
            Assert.That(loadout.IsEvolved, Is.False);
        }

        private static void SetField(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(
                fieldName,
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, fieldName);
            field.SetValue(target, value);
        }

        private sealed class MultiHost : IRunHost
        {
            private readonly System.Collections.Generic.Dictionary<System.Type, object> map = new();

            public MultiHost With<T>(T capability) where T : class
            {
                this.map[typeof(T)] = capability;
                return this;
            }

            public bool TryGet<T>(out T capability) where T : class
            {
                if (this.map.TryGetValue(typeof(T), out var value))
                {
                    capability = (T)value;
                    return true;
                }

                capability = null;
                return false;
            }
        }

        private sealed class FakeWeaponLoadout : IWeaponLoadout
        {
            private readonly float baselineDamage;

            public FakeWeaponLoadout(IStat damage)
            {
                this.Damage = damage;
                this.baselineDamage = damage is Stat stat ? stat.Base : 0f;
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

        private sealed class FakeAbilityLoadout : IAbilityLoadout
        {
            private readonly float baselineDuration;
            private float duration;

            public FakeAbilityLoadout(float duration)
            {
                this.baselineDuration = duration;
                this.duration = duration;
            }

            public IAbilityCooldown Cooldown { get; } = null;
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
    }
}
