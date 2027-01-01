using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Content.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Conditions;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Stats;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.Mana;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Effects
{
    public class ContentEffectPayloadTests
    {
        [Test]
        public void Create_FromEffectPayload_AppliesModifyStatAndKeepsBoonSource()
        {
            var health = new Health(new HealthOwner(null), new SignalBus(), 100f);
            var host = new Host().With<IHasHealth>(new HealthOwner(health));
            var boon = CreateBoon("payload-boon");
            var modify = CreateMaxHealthModifier(25f);
            var payload = EffectPayloadSituations.ForBoon(host, boon);

            Assert.AreEqual(EffectSourceKind.Boon, payload.Source.Kind);
            Assert.AreSame(boon, payload.Source.Value);
            Assert.AreEqual(1f, payload.Magnitude, 0.001f);

            modify.Create(payload).Invoke();

            Assert.That(health.Maximum.Value, Is.EqualTo(125f).Within(0.001f));
            Assert.That(health.Maximum.Modifiers[0].Source, Is.SameAs(boon));

            Object.DestroyImmediate(modify);
            Object.DestroyImmediate(boon);
            health.Dispose();
        }

        [Test]
        public void Create_FromEffectPayload_HealsThroughUnwrappedBoonSource()
        {
            var health = new Health(new HealthOwner(null), new SignalBus(), 100f);
            health.TakeDamage(null, 40f, null);
            var host = new Host().With<IHasHealth>(new HealthOwner(health));
            var boon = CreateBoon("heal-boon");
            var heal = ScriptableObject.CreateInstance<HealEffectTemplate>();
            SetField(heal, "amount", 15f);
            var payload = EffectPayloadSituations.ForBoon(host, boon);

            heal.Create(payload).Invoke();

            Assert.That(health.Current.Value, Is.EqualTo(75f).Within(0.001f));

            Object.DestroyImmediate(heal);
            Object.DestroyImmediate(boon);
            health.Dispose();
        }

        [Test]
        public void Create_FromEffectSituation_StillAppliesForUnmigratedCallers()
        {
            var health = new Health(new HealthOwner(null), new SignalBus(), 100f);
            var host = new Host().With<IHasHealth>(new HealthOwner(health));
            var boon = CreateBoon("legacy-boon");
            var modify = CreateMaxHealthModifier(10f);
            var situation = new EffectSituation(EffectHosts.ForRunHost(host), boon);

            modify.Create(situation).Invoke();

            Assert.That(health.Maximum.Value, Is.EqualTo(110f).Within(0.001f));
            Assert.That(health.Maximum.Modifiers[0].Source, Is.SameAs(boon));

            Object.DestroyImmediate(modify);
            Object.DestroyImmediate(boon);
            health.Dispose();
        }

        [Test]
        public void Create_FromEffectPayload_KeepsRankOnManaBarrier()
        {
            var player = new GameObject(nameof(Create_FromEffectPayload_KeepsRankOnManaBarrier));
            player.SetActive(false);
            var signalBus = ScriptableObject.CreateInstance<ScriptableSignalBus>();
            var health = player.AddComponent<HealthBehaviour>();
            var mana = player.AddComponent<ManaBehaviour>();
            var bank = player.AddComponent<ConditionBank>();
            SetField(health, "signalBus", signalBus);
            SetField(mana, "signalBus", signalBus);
            Invoke(health, "Awake");
            Invoke(mana, "Awake");
            Invoke(health, "Start");
            Invoke(mana, "Start");
            player.SetActive(true);

            var condition = ScriptableObject.CreateInstance<ConditionTemplate>();
            SetField(condition, "id", "mana-barrier");
            SetField(condition, "duration", 0f);
            SetField(condition, "maxStacks", 1);
            SetField(condition, "persistsUntilRemoved", true);
            var effect = ScriptableObject.CreateInstance<EnableManaBarrierEffectTemplate>();
            SetField(effect, "conditionTemplate", condition);
            var boon = CreateBoon("barrier-boon");
            var host = new Host()
                .With<IHasHealth>(health)
                .With<IConditionBank>(bank);
            var payload = new EffectPayload(
                EffectHosts.ForRunHost(host),
                EffectSource.FromBoon(boon),
                player);

            effect.Create(payload, new EffectRank(1f)).Invoke();
            mana.Mana.Current.Base = 100f;
            health.Health.TakeDamage(null, 30f, null);

            Assert.That(bank.Conditions.Count, Is.EqualTo(1));
            Assert.That(mana.Mana.Current.Value, Is.EqualTo(70f).Within(0.01f));
            Assert.That(health.Health.Current.Value, Is.EqualTo(100f).Within(0.01f));

            Object.DestroyImmediate(condition);
            Object.DestroyImmediate(effect);
            Object.DestroyImmediate(boon);
            Object.DestroyImmediate(signalBus);
            Object.DestroyImmediate(player);
        }

        [Test]
        public void ConditionPayload_KeepsSubjectAndDeltaTime()
        {
            var go = new GameObject(nameof(ConditionPayload_KeepsSubjectAndDeltaTime));
            var bank = go.AddComponent<ConditionBank>();
            var payload = new ConditionPayload(bank, 0.25f);

            Assert.AreSame(bank, payload.Subject);
            Assert.AreEqual(0.25f, payload.DeltaTime, 0.001f);

            Object.DestroyImmediate(go);
        }

        private static StatUpgradeBoon CreateBoon(string id)
        {
            var boon = ScriptableObject.CreateInstance<StatUpgradeBoon>();
            boon.name = id;
            SetField(boon, "displayName", id);
            return boon;
        }

        private static ModifyStatEffectTemplate CreateMaxHealthModifier(float amount)
        {
            var template = ScriptableObject.CreateInstance<ModifyStatEffectTemplate>();
            SetField(template, "statTarget", EffectStatTarget.MaximumHealth);
            SetField(template, "mode", ModifierStackingMode.Additive);
            SetField(template, "value", amount);
            return template;
        }

        private static void SetField(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(
                fieldName,
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, fieldName);
            field.SetValue(target, value);
        }

        private static void Invoke(object target, string methodName)
        {
            var method = target.GetType().GetMethod(
                methodName,
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(method, methodName);
            method.Invoke(target, null);
        }

        private sealed class HealthOwner : IHasHealth
        {
            public HealthOwner(IHealth health)
            {
                this.Health = health;
            }

            public IHealth Health { get; set; }
        }

        private sealed class Host : IRunHost
        {
            private readonly Dictionary<System.Type, object> map = new();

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
    }
}
