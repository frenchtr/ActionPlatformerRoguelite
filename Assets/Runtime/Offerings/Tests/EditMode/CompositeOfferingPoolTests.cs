using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Ability;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Stats;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Offerings
{
    public class CompositeOfferingPoolTests
    {
        [Test]
        public void Draw_ReturnsRequestedCount_WithoutDuplicates()
        {
            var pool = CreateComposite(
                CreateSustainPool(
                    CreateSustain("A"),
                    CreateSustain("B"),
                    CreateSustain("C"),
                    CreateSustain("D"),
                    CreateSustain("E")));

            var drawn = pool.Draw(3, CreateFullHost(), new System.Random(7));

            Assert.AreEqual(3, drawn.Count);
            Assert.AreEqual(3, new HashSet<IOffering>(drawn).Count);
        }

        [Test]
        public void Draw_WithFixedSeed_IsDeterministic()
        {
            var pool = CreateComposite(
                CreateSustainPool(
                    CreateSustain("A"),
                    CreateSustain("B"),
                    CreateSustain("C"),
                    CreateSustain("D")));

            var host = CreateFullHost();
            var first = pool.Draw(3, host, new System.Random(42));
            var second = pool.Draw(3, host, new System.Random(42));

            Assert.AreEqual(first.Count, second.Count);
            for (var i = 0; i < first.Count; i++)
            {
                Assert.AreSame(first[i], second[i]);
            }
        }

        [Test]
        public void Draw_WhenCountExceedsPool_ReturnsEntirePool()
        {
            var pool = CreateComposite(
                CreateSustainPool(
                    CreateSustain("A"),
                    CreateSustain("B")));

            var drawn = pool.Draw(5, CreateFullHost(), new System.Random(1));

            Assert.AreEqual(2, drawn.Count);
        }

        [Test]
        public void Draw_SkipsExcludedOfferings_WithoutDuplicates()
        {
            var a = CreateSustain("A");
            var b = CreateSustain("B");
            var c = CreateSustain("C");
            var d = CreateSustain("D");
            var e = CreateSustain("E");
            var pool = CreateComposite(CreateSustainPool(a, b, c, d, e));

            var drawn = pool.Draw(3, CreateFullHost(), new System.Random(1), new[] { a, b, c });

            Assert.AreEqual(2, drawn.Count);
            var drawnSet = new HashSet<IOffering>(drawn);
            Assert.IsFalse(drawnSet.Contains(a));
            Assert.IsFalse(drawnSet.Contains(b));
            Assert.IsFalse(drawnSet.Contains(c));
            Assert.AreEqual(2, drawnSet.Count);
        }

        [Test]
        public void Draw_MixesKindsFromProviders()
        {
            var sustain = CreateSustain("Mending");
            var weapon = CreateWeaponUpgrade("Sharpened Edge");
            var ability = CreateAbilityUpgrade("Quickened Focus");

            var pool = CreateComposite(
                CreateSustainPool(sustain),
                CreateStaticProvider(OfferingKind.WeaponUpgrade, weapon),
                CreateStaticProvider(OfferingKind.AbilityUpgrade, ability));

            var drawn = pool.Draw(3, CreateFullHost(), new System.Random(3));

            Assert.AreEqual(3, drawn.Count);
            var kinds = new HashSet<OfferingKind>();
            for (var i = 0; i < drawn.Count; i++)
            {
                kinds.Add(drawn[i].Kind);
            }

            Assert.That(kinds, Does.Contain(OfferingKind.Sustain));
            Assert.That(kinds, Does.Contain(OfferingKind.WeaponUpgrade));
            Assert.That(kinds, Does.Contain(OfferingKind.AbilityUpgrade));
        }

        [Test]
        public void DrawOfKind_ReturnsOnlyThatKind()
        {
            var sustain = CreateSustain("Mending");
            var weapon = CreateWeaponUpgrade("Sharpened Edge");
            var ability = CreateAbilityUpgrade("Quickened Focus");
            var pool = CreateComposite(
                CreateSustainPool(sustain),
                CreateStaticProvider(OfferingKind.WeaponUpgrade, weapon),
                CreateStaticProvider(OfferingKind.AbilityUpgrade, ability));
            var host = CreateFullHost();

            Assert.AreSame(weapon, pool.DrawOfKind(OfferingKind.WeaponUpgrade, host, new System.Random(1)));
            Assert.AreSame(sustain, pool.DrawOfKind(OfferingKind.Sustain, host, new System.Random(1)));
            Assert.AreSame(ability, pool.DrawOfKind(OfferingKind.AbilityUpgrade, host, new System.Random(1)));
            Assert.IsNull(pool.DrawOfKind(OfferingKind.Relic, host, new System.Random(1)));
        }

        [Test]
        public void DrawOfKind_WhenNoneCanOffer_ReturnsNull()
        {
            var weapon = CreateWeaponUpgrade("Sharpened Edge");
            var pool = CreateComposite(CreateStaticProvider(OfferingKind.WeaponUpgrade, weapon));

            Assert.IsNull(pool.DrawOfKind(OfferingKind.WeaponUpgrade, new MultiHost(), new System.Random(1)));
        }

        private static CompositeOfferingPool CreateComposite(params ScriptableObject[] providers)
        {
            var pool = ScriptableObject.CreateInstance<CompositeOfferingPool>();
            SetField(pool, "providers", providers);
            return pool;
        }

        private static OfferingPool CreateSustainPool(params OfferingDefinition[] offerings)
        {
            var pool = ScriptableObject.CreateInstance<OfferingPool>();
            SetField(pool, "offerings", offerings);
            return pool;
        }

        private static StaticOfferingProvider CreateStaticProvider(OfferingKind kind, params ScriptableObject[] offerings)
        {
            var provider = ScriptableObject.CreateInstance<StaticOfferingProvider>();
            SetField(provider, "kind", kind);
            SetField(provider, "offerings", offerings);
            return provider;
        }

        private static OfferingDefinition CreateSustain(string name)
        {
            var offering = ScriptableObject.CreateInstance<OfferingDefinition>();
            offering.name = name;
            SetField(offering, "displayName", name);
            SetField(offering, "effectType", OfferingEffectType.Heal);
            SetField(offering, "amount", 10f);
            return offering;
        }

        private static WeaponDamageUpgradeOffering CreateWeaponUpgrade(string name)
        {
            var offering = ScriptableObject.CreateInstance<WeaponDamageUpgradeOffering>();
            offering.name = name;
            SetField(offering, "displayName", name);
            SetField(offering, "amount", 10f);
            return offering;
        }

        private static AbilityCooldownUpgradeOffering CreateAbilityUpgrade(string name)
        {
            var offering = ScriptableObject.CreateInstance<AbilityCooldownUpgradeOffering>();
            offering.name = name;
            SetField(offering, "displayName", name);
            SetField(offering, "amount", 0.5f);
            return offering;
        }

        private static IOfferingHost CreateFullHost()
        {
            return new MultiHost()
                .With<IHasHealth>(new FakeHasHealth())
                .With<IWeaponLoadout>(new FakeWeaponLoadout())
                .With<IAbilityLoadout>(new FakeAbilityLoadout());
        }

        private static void SetField(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(
                fieldName,
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, fieldName);
            field.SetValue(target, value);
        }

        private sealed class MultiHost : IOfferingHost
        {
            private readonly Dictionary<System.Type, object> map = new();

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

        private sealed class FakeHasHealth : IHasHealth
        {
            public IHealth Health { get; } = null;
        }

        private sealed class FakeWeaponLoadout : IWeaponLoadout
        {
            private readonly float baselineDamage = 20f;

            public IStat Damage { get; } = new Stat { Base = 20f };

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
            private readonly float baselineDuration = 4f;
            private float duration = 4f;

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
