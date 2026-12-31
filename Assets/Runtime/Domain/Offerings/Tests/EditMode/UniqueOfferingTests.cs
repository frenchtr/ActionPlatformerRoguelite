using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Application.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Health;
using TravisRFrench.ActionPlatformerRoguelite.Content.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Domain.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Content.Stats;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Stats;
using UnityEditor;
using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Application.Run;
using TravisRFrench.ActionPlatformerRoguelite.Content.Run;
using TravisRFrench.ActionPlatformerRoguelite.Content.Run.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Run;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Run.StartingWeapons;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Offerings
{
    public class UniqueOfferingTests
    {
        private const string PlayerPrefabPath = "Assets/Runtime/Content/PlayerCharacter/PlayerCharacter.prefab";

        [Test]
        public void UniqueSustain_CanOfferOnce_ThenDropsOut()
        {
            var offering = CreateSustain("Second Wind", isUnique: true, amount: 15f);
            var host = new SustainHost();
            host.Health.Current.Base = 20f;

            Assert.IsTrue(offering.CanOffer(host));

            offering.Apply(host);

            Assert.That(host.Health.Current.Value, Is.EqualTo(35f));
            Assert.IsTrue(host.Taken.Contains(offering));
            Assert.IsFalse(offering.CanOffer(host));
        }

        [Test]
        public void RepeatableSustain_StaysOfferableAfterApply()
        {
            var offering = CreateSustain("Mending", isUnique: false, amount: 15f);
            var host = new SustainHost();
            host.Health.Current.Base = 20f;

            offering.Apply(host);

            Assert.That(host.Health.Current.Value, Is.EqualTo(35f));
            Assert.IsFalse(host.Taken.Contains(offering));
            Assert.IsTrue(offering.CanOffer(host));

            offering.Apply(host);

            Assert.That(host.Health.Current.Value, Is.EqualTo(50f));
        }

        [Test]
        public void UniqueWeaponUpgrade_CanOfferOnce_ThenDropsOut()
        {
            var offering = CreateWeaponUpgrade(isUnique: true, amount: 10f);
            var damage = new Stat { Base = 20f };
            var taken = new TakenBoonSet();
            var host = new CapabilityHost()
                .With<IWeaponLoadout>(new FakeWeaponLoadout(damage))
                .With<ITakenBoons>(taken);

            Assert.IsTrue(offering.CanApply(host));

            offering.Apply(host);

            Assert.That(damage.Base, Is.EqualTo(30f));
            Assert.IsTrue(taken.Contains(offering));
            Assert.IsFalse(offering.CanApply(host));
        }

        [Test]
        public void Draw_OmitsTakenUniqueOffering_AndKeepsTheOthers()
        {
            var uniqueOffering = CreateSustain("Iron Skin", isUnique: true, amount: 10f);
            var repeatable = CreateSustain("Mending", isUnique: false, amount: 10f);
            var host = new SustainHost();
            host.Health.Current.Base = 40f;

            uniqueOffering.Apply(host);
            Assert.IsFalse(uniqueOffering.CanOffer(host));

            var pool = ScriptableObject.CreateInstance<CompositeOfferingPool>();
            var sustainPool = ScriptableObject.CreateInstance<OfferingPool>();
            SetField(sustainPool, "offerings", new[] { uniqueOffering, repeatable });
            SetField(pool, "providers", new ScriptableObject[] { sustainPool });

            var drawn = pool.Draw(2, host, new System.Random(1));

            Assert.AreEqual(1, drawn.Count);
            Assert.AreSame(repeatable, drawn[0].Heal);
        }

        [Test]
        public void PlayerPrefab_HasTakenBoonBehaviour()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);

            Assert.IsNotNull(prefab);
            Assert.IsNotNull(prefab.GetComponent<TakenBoonBehaviour>());
        }

        private static HealOffering CreateSustain(string name, bool isUnique, float amount)
        {
            var offering = ScriptableObject.CreateInstance<HealOffering>();
            offering.name = name;
            SetField(offering, "displayName", name);
            SetField(offering, "effectType", OfferingEffectType.Heal);
            SetField(offering, "amount", amount);
            SetField(offering, "isUnique", isUnique);
            return offering;
        }

        private static WeaponDamageBoon CreateWeaponUpgrade(bool isUnique, float amount)
        {
            var offering = ScriptableObject.CreateInstance<WeaponDamageBoon>();
            offering.name = "Sharpened Edge";
            SetField(offering, "displayName", "Sharpened Edge");
            SetField(offering, "amount", amount);
            SetField(offering, "isUnique", isUnique);
            return offering;
        }

        private static void SetField(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(
                fieldName,
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, fieldName);
            field.SetValue(target, value);
        }

        private sealed class SustainHost : IRunHost, IHasHealth
        {
            public SustainHost()
            {
                this.Taken = new TakenHealSet();
                this.Health = new Health(this, null, 100f);
            }

            public TakenHealSet Taken { get; }

            public Health Health { get; }

            IHealth IHasHealth.Health => this.Health;

            public bool TryGet<T>(out T capability) where T : class
            {
                if (typeof(T) == typeof(IHasHealth))
                {
                    capability = (T)(object)this;
                    return true;
                }

                if (this.Taken is T taken)
                {
                    capability = taken;
                    return true;
                }

                capability = null;
                return false;
            }
        }

        private sealed class CapabilityHost : IRunHost
        {
            private readonly Dictionary<System.Type, object> map = new();

            public CapabilityHost With<T>(T capability) where T : class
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
            public FakeWeaponLoadout(IStat damage)
            {
                this.Damage = damage;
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
            }
        }
    }
}
