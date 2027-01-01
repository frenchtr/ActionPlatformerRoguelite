using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Weapons;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.Tests.EditMode
{
    public sealed class DamageTypeTests
    {
        private sealed class DummyEntity : IHasHealth
        {
            public IHealth Health { get; set; }
        }

        private sealed class RecordingMitigator : IIncomingDamageMitigator
        {
            public IDamageType LastType { get; private set; }

            public float MitigateIncomingDamage(IDamageSource source, float amount, IDamageType type)
            {
                this.LastType = type;
                return amount;
            }
        }

        [Test]
        public void PhysicalAndFireAssets_AreDistinctIdentityReferences()
        {
            var physical = DamageTypes.Physical;
            var fire = DamageTypes.Fire;

            Assert.That(physical, Is.Not.Null);
            Assert.That(fire, Is.Not.Null);
            Assert.That(physical, Is.InstanceOf<DamageType>());
            Assert.That(fire, Is.InstanceOf<DamageType>());
            Assert.That(physical, Is.Not.SameAs(fire));
            Assert.That(((DamageType)physical).name, Is.EqualTo("Physical"));
            Assert.That(((DamageType)fire).name, Is.EqualTo("Fire"));
        }

        [Test]
        public void TakeDamage_WithPhysical_PublishesPhysicalIdentity()
        {
            var health = CreateHealth(out var bus);
            IDamageType signaled = null;
            bus.Subscribe<DamagedSignal>(signal => signaled = signal.Type);

            health.TakeDamage(null, 10f, DamageTypes.Physical);

            Assert.That(signaled, Is.SameAs(DamageTypes.Physical));
            Assert.That(health.Current.Value, Is.EqualTo(90f));
        }

        [Test]
        public void TakeDamage_WithFire_PublishesFireIdentity()
        {
            var health = CreateHealth(out var bus);
            IDamageType signaled = null;
            bus.Subscribe<DamagedSignal>(signal => signaled = signal.Type);

            health.TakeDamage(null, 10f, DamageTypes.Fire);

            Assert.That(signaled, Is.SameAs(DamageTypes.Fire));
            Assert.That(health.Current.Value, Is.EqualTo(90f));
        }

        [Test]
        public void TakeDamage_WithNullType_DefaultsToPhysical()
        {
            var health = CreateHealth(out var bus);
            IDamageType signaled = null;
            bus.Subscribe<DamagedSignal>(signal => signaled = signal.Type);

            health.TakeDamage(null, 10f, null);

            Assert.That(signaled, Is.SameAs(DamageTypes.Physical));
            Assert.That(health.Current.Value, Is.EqualTo(90f));
        }

        [Test]
        public void TakeDamage_PassesResolvedTypeToTheFinalMitigationLayer()
        {
            var health = CreateHealth(out _);
            var physicalMitigator = new RecordingMitigator();
            health.AddDamageMitigator(physicalMitigator);

            health.TakeDamage(null, 10f, null);
            Assert.That(physicalMitigator.LastType, Is.SameAs(DamageTypes.Physical));

            var fireHealth = CreateHealth(out _);
            var fireMitigator = new RecordingMitigator();
            fireHealth.AddDamageMitigator(fireMitigator);

            fireHealth.TakeDamage(null, 10f, DamageTypes.Fire);
            Assert.That(fireMitigator.LastType, Is.SameAs(DamageTypes.Fire));
        }

        [Test]
        public void DamageEffect_DeclaresType_AndDefaultsToPhysical()
        {
            var physical = DamageTypes.Physical;
            var fire = DamageTypes.Fire as DamageType;
            Assert.That(physical, Is.Not.Null);
            Assert.That(fire, Is.Not.Null);

            var owner = new GameObject("DamageTypeCaster");
            var targetObject = new GameObject("DamageTypeTarget");
            targetObject.SetActive(false);
            try
            {
                var caster = owner.AddComponent<AbilityCasterModule>();
                var effect = owner.AddComponent<DamageEffect>();
                effect.Damage = 10f;
                effect.UseCasterDamage = false;

                Assert.That(effect.Type, Is.SameAs(physical));

                var healthBehaviour = targetObject.AddComponent<HealthBehaviour>();
                InvokeAwake(healthBehaviour);
                targetObject.SetActive(true);
                healthBehaviour.Health.Reset();
                var mitigator = new RecordingMitigator();
                healthBehaviour.Health.AddDamageMitigator(mitigator);

                var context = new AbilityContext
                {
                    Owner = owner,
                    Caster = caster,
                };
                context.Targets.Add(healthBehaviour);

                effect.Apply(context);
                Assert.That(mitigator.LastType, Is.SameAs(physical));
                Assert.That(healthBehaviour.Health.Current.Value, Is.EqualTo(90f));

                effect.Type = fire;
                healthBehaviour.Health.Reset();
                effect.Apply(context);
                Assert.That(mitigator.LastType, Is.SameAs(fire));
                Assert.That(healthBehaviour.Health.Current.Value, Is.EqualTo(90f));
            }
            finally
            {
                Object.DestroyImmediate(targetObject);
                Object.DestroyImmediate(owner);
            }
        }

        [Test]
        public void SwingDamageEffect_DeclaresType_AndDefaultsToPhysical()
        {
            var go = new GameObject("SwingDamageType");
            try
            {
                var effect = go.AddComponent<SwingDamageEffect>();
                Assert.That(effect.Type, Is.SameAs(DamageTypes.Physical));

                effect.Type = DamageTypes.Fire;
                Assert.That(effect.Type, Is.SameAs(DamageTypes.Fire));
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        private static Health CreateHealth(out SignalBus bus)
        {
            bus = new SignalBus();
            var entity = new DummyEntity();
            var health = new Health(entity, bus, 100f);
            entity.Health = health;
            return health;
        }

        private static void InvokeAwake(HealthBehaviour health)
        {
            typeof(HealthBehaviour)
                .GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)
                ?.Invoke(health, null);
        }
    }
}
