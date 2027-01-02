using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Weapons;
using TravisRFrench.Signals;
using UnityEditor;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.Tests.EditMode
{
    public sealed class DamageTypeTests
    {
        private const string PhysicalPath =
            "Assets/Runtime/Content/Vitals/Resources/Physical.asset";
        private const string FirePath =
            "Assets/Runtime/Content/Vitals/Resources/Fire.asset";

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
            var physical = LoadPhysical();
            var fire = LoadFire();

            Assert.That(physical, Is.Not.Null);
            Assert.That(fire, Is.Not.Null);
            Assert.That(physical, Is.Not.SameAs(fire));
            Assert.That(physical.name, Is.EqualTo("Physical"));
            Assert.That(fire.name, Is.EqualTo("Fire"));
            Assert.That(DamageType.None, Is.Not.SameAs(physical));
            Assert.That(DamageType.None, Is.Not.SameAs(fire));
            Assert.That(DamageType.None, Is.Not.InstanceOf<DamageType>());
        }

        [Test]
        public void TakeDamage_WithPhysical_PublishesPhysicalIdentity()
        {
            var physical = LoadPhysical();
            var health = CreateHealth(out var bus);
            IDamageType signaled = null;
            bus.Subscribe<DamagedSignal>(signal => signaled = signal.Type);

            health.TakeDamage(null, 10f, physical);

            Assert.That(signaled, Is.SameAs(physical));
            Assert.That(health.Current.Value, Is.EqualTo(90f));
        }

        [Test]
        public void TakeDamage_WithFire_PublishesFireIdentity()
        {
            var fire = LoadFire();
            var health = CreateHealth(out var bus);
            IDamageType signaled = null;
            bus.Subscribe<DamagedSignal>(signal => signaled = signal.Type);

            health.TakeDamage(null, 10f, fire);

            Assert.That(signaled, Is.SameAs(fire));
            Assert.That(health.Current.Value, Is.EqualTo(90f));
        }

        [Test]
        public void TakeDamage_WithNone_KeepsNone()
        {
            var health = CreateHealth(out var bus);
            IDamageType signaled = null;
            bus.Subscribe<DamagedSignal>(signal => signaled = signal.Type);

            health.TakeDamage(null, 10f, DamageType.None);

            Assert.That(signaled, Is.SameAs(DamageType.None));
            Assert.That(health.Current.Value, Is.EqualTo(90f));
        }

        [Test]
        public void TakeDamage_WithNullType_UsesNone()
        {
            var health = CreateHealth(out var bus);
            IDamageType signaled = null;
            bus.Subscribe<DamagedSignal>(signal => signaled = signal.Type);

            health.TakeDamage(null, 10f, null);

            Assert.That(signaled, Is.SameAs(DamageType.None));
            Assert.That(health.Current.Value, Is.EqualTo(90f));
        }

        [Test]
        public void TakeDamage_PassesTypeToTheFinalMitigationLayer()
        {
            var fire = LoadFire();
            var health = CreateHealth(out _);
            var noneMitigator = new RecordingMitigator();
            health.AddDamageMitigator(noneMitigator);

            health.TakeDamage(null, 10f, DamageType.None);
            Assert.That(noneMitigator.LastType, Is.SameAs(DamageType.None));

            var fireHealth = CreateHealth(out _);
            var fireMitigator = new RecordingMitigator();
            fireHealth.AddDamageMitigator(fireMitigator);

            fireHealth.TakeDamage(null, 10f, fire);
            Assert.That(fireMitigator.LastType, Is.SameAs(fire));
        }

        [Test]
        public void DamageEffect_DeclaresType_AndDefaultsToNone()
        {
            var physical = LoadPhysical();
            var fire = LoadFire();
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

                Assert.That(effect.Type, Is.SameAs(DamageType.None));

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
                Assert.That(mitigator.LastType, Is.SameAs(DamageType.None));
                Assert.That(healthBehaviour.Health.Current.Value, Is.EqualTo(90f));

                effect.Type = fire;
                healthBehaviour.Health.Reset();
                effect.Apply(context);
                Assert.That(mitigator.LastType, Is.SameAs(fire));
                Assert.That(healthBehaviour.Health.Current.Value, Is.EqualTo(90f));

                effect.Type = physical;
                healthBehaviour.Health.Reset();
                effect.Apply(context);
                Assert.That(mitigator.LastType, Is.SameAs(physical));
            }
            finally
            {
                Object.DestroyImmediate(targetObject);
                Object.DestroyImmediate(owner);
            }
        }

        [Test]
        public void SwingDamageEffect_DeclaresType_AndDefaultsToNone()
        {
            var fire = LoadFire();
            var go = new GameObject("SwingDamageType");
            try
            {
                var effect = go.AddComponent<SwingDamageEffect>();
                Assert.That(effect.Type, Is.SameAs(DamageType.None));

                effect.Type = fire;
                Assert.That(effect.Type, Is.SameAs(fire));
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        private static DamageType LoadPhysical()
        {
            return AssetDatabase.LoadAssetAtPath<DamageType>(PhysicalPath);
        }

        private static DamageType LoadFire()
        {
            return AssetDatabase.LoadAssetAtPath<DamageType>(FirePath);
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
