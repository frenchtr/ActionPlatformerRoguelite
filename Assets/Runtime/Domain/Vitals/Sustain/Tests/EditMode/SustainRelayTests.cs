using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Content.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.Mana;
using TravisRFrench.ActionPlatformerRoguelite.Content.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Weapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.Sustain;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Sustain
{
    public class SustainRelayTests
    {
        [Test]
        public void OnKill_RestoresHealthAndMana_ForOwnKillsOnly()
        {
            var go = new GameObject(nameof(OnKill_RestoresHealthAndMana_ForOwnKillsOnly));
            var hasHealth = go.AddComponent<FakeHasHealthBehaviour>();
            var hasMana = go.AddComponent<FakeHasManaBehaviour>();
            var relay = go.AddComponent<SustainOnKillRelay>();
            var bus = ScriptableObject.CreateInstance<ScriptableSignalBus>();
            bus.Initialize();
            SetField(relay, "signalBus", bus);
            ForceAwake(relay);
            relay.enabled = false;
            relay.enabled = true;
            InvokePrivate(relay, "Subscribe");

            var signalBus = (ISignalBus)bus;
            var health = new Health(hasHealth, signalBus, 100f);
            var mana = new global::TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.Mana.Mana(
                hasMana,
                signalBus,
                50f);
            hasHealth.Bind(health);
            hasMana.Bind(mana);
            health.TakeDamage(null, 30f, null);
            mana.Spend(null, 20f);

            var register = ScriptableObject.CreateInstance<RegisterSustainOnKillEffectTemplate>();
            SetField(register, "healthAmount", 5f);
            SetField(register, "manaAmount", 4f);
            register.Create(new EffectSituation(relay, relay)).Invoke();

            var killer = go.AddComponent<FakeDamageSourceBehaviour>();
            signalBus.Publish(new KilledSignal { Killer = killer, Target = new FakeHasHealth() });

            Assert.That(health.Current.Value, Is.EqualTo(75f).Within(0.001f));
            Assert.That(mana.Current.Value, Is.EqualTo(34f).Within(0.001f));

            var foreign = new GameObject("foreign");
            var foreignKiller = foreign.AddComponent<FakeDamageSourceBehaviour>();
            signalBus.Publish(new KilledSignal { Killer = foreignKiller, Target = new FakeHasHealth() });
            Assert.That(health.Current.Value, Is.EqualTo(75f).Within(0.001f));

            health.Dispose();
            mana.Dispose();
            Object.DestroyImmediate(register);
            Object.DestroyImmediate(bus);
            Object.DestroyImmediate(foreign);
            Object.DestroyImmediate(go);
        }

        [Test]
        public void OnWeaponHit_Restores_WhenWeaponModuleHitsForeignTarget()
        {
            var go = new GameObject(nameof(OnWeaponHit_Restores_WhenWeaponModuleHitsForeignTarget));
            var hasHealth = go.AddComponent<FakeHasHealthBehaviour>();
            var relay = go.AddComponent<SustainOnWeaponHitRelay>();
            var attack = go.AddComponent<WeaponModule>();
            var bus = ScriptableObject.CreateInstance<ScriptableSignalBus>();
            bus.Initialize();
            SetField(relay, "signalBus", bus);
            ForceAwake(relay);
            relay.enabled = false;
            relay.enabled = true;
            InvokePrivate(relay, "Subscribe");

            var signalBus = (ISignalBus)bus;
            var health = new Health(hasHealth, signalBus, 100f);
            hasHealth.Bind(health);
            health.TakeDamage(null, 20f, null);

            var register = ScriptableObject.CreateInstance<RegisterSustainOnWeaponHitEffectTemplate>();
            SetField(register, "healthAmount", 3f);
            register.Create(new EffectSituation(relay, relay)).Invoke();

            var victim = new GameObject("victim");
            var victimHealth = victim.AddComponent<FakeHasHealthBehaviour>();
            signalBus.Publish(new DamagedSignal
            {
                Source = attack,
                Target = victimHealth,
                Amount = 5f,
            });

            Assert.That(health.Current.Value, Is.EqualTo(83f).Within(0.001f));

            signalBus.Publish(new DamagedSignal
            {
                Source = attack,
                Target = hasHealth,
                Amount = 5f,
            });
            Assert.That(health.Current.Value, Is.EqualTo(83f).Within(0.001f));

            health.Dispose();
            Object.DestroyImmediate(register);
            Object.DestroyImmediate(bus);
            Object.DestroyImmediate(victim);
            Object.DestroyImmediate(go);
        }

        private sealed class FakeHasHealth : IHasHealth
        {
            public IHealth Health { get; set; }
        }

        private sealed class FakeHasHealthBehaviour : MonoBehaviour, IHasHealth
        {
            private IHealth health;

            public IHealth Health => this.health;

            public void Bind(IHealth bound) => this.health = bound;
        }

        private sealed class FakeHasManaBehaviour : MonoBehaviour, IHasMana
        {
            private IMana mana;

            public IMana Mana => this.mana;

            public void Bind(IMana bound) => this.mana = bound;
        }

        private sealed class FakeDamageSourceBehaviour : MonoBehaviour, IDamageSource
        {
        }

        private static void ForceAwake(MonoBehaviour behaviour)
        {
            var method = behaviour.GetType().GetMethod(
                "Awake",
                BindingFlags.Instance | BindingFlags.NonPublic);
            method?.Invoke(behaviour, null);
        }

        private static void InvokePrivate(object target, string methodName)
        {
            var method = target.GetType().GetMethod(
                methodName,
                BindingFlags.Instance | BindingFlags.NonPublic);
            method?.Invoke(target, null);
        }

        private static void SetField(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(
                fieldName,
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, fieldName);
            field.SetValue(target, value);
        }
    }
}