using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Content.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Content.Homes;
using TravisRFrench.ActionPlatformerRoguelite.Content.Stats;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Stats;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Effects
{
    public class EffectGrantsTests
    {
        [Test]
        public void Apply_TypedRunHost_AppliesModifyStatAndHealList()
        {
            var health = new Health(new HealthOwner(null), new SignalBus(), 100f);
            var host = new Host().With<IHasHealth>(new HealthOwner(health));
            var source = CreateRelic("iron-heart");
            var modify = CreateMaxHealthModifier(25f);
            var heal = ScriptableObject.CreateInstance<HealEffectTemplate>();
            SetField(heal, "amount", 25f);
            var effects = new EffectTemplate[] { modify, heal };

            new EffectsGrants().Apply(
                effects,
                EffectPayloads.From(EffectHosts.ForRunHost(host), source));

            Assert.That(health.Maximum.Base, Is.EqualTo(100f).Within(0.001f));
            Assert.That(health.Maximum.Value, Is.EqualTo(125f).Within(0.001f));
            Assert.That(health.Current.Value, Is.EqualTo(125f).Within(0.001f));
            Assert.That(health.Maximum.Modifiers[0].Source, Is.SameAs(source));

            Object.DestroyImmediate(modify);
            Object.DestroyImmediate(heal);
            Object.DestroyImmediate(source);
            health.Dispose();
        }

        [Test]
        public void Apply_TypedHealthHost_AppliesHomeUpgradeStat()
        {
            var health = new Health(new HealthOwner(null), new SignalBus(), 100f);
            var upgrade = ScriptableObject.CreateInstance<MetaUpgradeDefinition>();
            var modify = CreateMaxHealthModifier(20f);
            var effects = new EffectTemplate[] { modify };

            new EffectsGrants().Apply(effects, EffectPayloads.From(EffectHosts.ForHealth(health), upgrade));

            Assert.That(health.Maximum.Base, Is.EqualTo(100f).Within(0.001f));
            Assert.That(health.Maximum.Value, Is.EqualTo(120f).Within(0.001f));
            Assert.That(health.Maximum.Modifiers[0].Source, Is.SameAs(upgrade));

            Object.DestroyImmediate(modify);
            Object.DestroyImmediate(upgrade);
            health.Dispose();
        }

        [Test]
        public void Apply_PassesPayloadSubjectSourceAndMagnitude_ToEachTemplate()
        {
            var host = new Host();
            IEffectSource source = new FakeEffectSource();
            var template = ScriptableObject.CreateInstance<CaptureEffectTemplate>();
            var effects = new EffectTemplate[] { template };

            new EffectsGrants().Apply(
                effects,
                EffectPayloads.From(EffectHosts.ForRunHost(host), source, 2.5f));

            Assert.That(template.Captured.Subject, Is.Not.Null);
            Assert.That(template.Captured.Source, Is.SameAs(source));
            Assert.That(template.Captured.HasMagnitude, Is.True);
            Assert.That(template.Captured.Magnitude, Is.EqualTo(2.5f).Within(0.001f));

            new EffectsGrants().Apply(
                effects,
                EffectPayloads.From(EffectHosts.ForRunHost(host), source));

            Assert.That(template.Captured.HasMagnitude, Is.False);
            Assert.That(template.Captured.Magnitude, Is.EqualTo(1f).Within(0.001f));

            Object.DestroyImmediate(template);
        }

        [Test]
        public void Apply_EmptyListOrMissingHost_DoesNothing()
        {
            var template = ScriptableObject.CreateInstance<CaptureEffectTemplate>();
            var effects = new EffectTemplate[] { template };

            Assert.DoesNotThrow(() => new EffectsGrants().Apply(effects, default));
            Assert.DoesNotThrow(() =>
                new EffectsGrants().Apply(
                    System.Array.Empty<EffectTemplate>(),
                    EffectPayloads.From(EffectHosts.ForRunHost(new Host()), null)));
            Assert.That(template.Captured.Subject, Is.Null);

            Object.DestroyImmediate(template);
        }

        private static RelicDefinition CreateRelic(string id)
        {
            var relic = ScriptableObject.CreateInstance<RelicDefinition>();
            relic.name = id;
            SetField(relic, "id", id);
            SetField(relic, "displayName", id);
            return relic;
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

        private sealed class FakeEffectSource : IEffectSource
        {
        }

        private sealed class CaptureEffectTemplate : EffectTemplate
        {
            public EffectPayload Captured { get; private set; }

            public override IEffect Create(EffectPayload payload)
            {
                this.Captured = payload;
                return new NoOpEffect();
            }
        }

        private sealed class NoOpEffect : IEffect
        {
            public void Invoke()
            {
            }
        }
    }
}
