using System.Collections.Generic;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Application.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Content.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.ActionPlatformerRoguelite.Content.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Application.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Content.Stats;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Stats;
using TravisRFrench.Signals;
using UnityEngine;
using HealthState = TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.Health;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Boons
{
    public sealed class BoonBuildReplayTests
    {
        private readonly List<Object> created = new();

        [TearDown]
        public void TearDown()
        {
            for (var i = 0; i < this.created.Count; i++)
            {
                if (this.created[i] != null)
                {
                    Object.DestroyImmediate(this.created[i]);
                }
            }
        }

        [Test]
        public void RemoveLatest_DropsOneStack_KeepsCurrentHealthAndUniqueHeal()
        {
            var heal = this.Heal("ZzMend266", 25f);
            var stat = this.Stat("ZzHaste266", 10f);
            var host = new Host(current: 40f, maximum: 100f);
            var bus = new SignalBus();
            using var tracker = new RunEndTracker(host, null, bus, null, startTimeOverride: 0f);

            heal.Apply(host);
            BoonGrant.ApplyAsReward(stat, host, bus, RunChoiceSource.Offering);
            BoonGrant.ApplyAsReward(stat, host, bus, RunChoiceSource.Offering);

            Assert.That(host.Health.Current.Value, Is.EqualTo(65f).Within(0.001f));
            Assert.That(tracker.Build.Count, Is.EqualTo(2));

            var result = BoonBuildReplay.RemoveLatest(host, tracker, stat, baselineMaxHp: 100f);

            Assert.That(result.Removed, Is.True);
            Assert.That(result.Unresolved, Is.Empty);
            Assert.That(tracker.Build.Count, Is.EqualTo(1));
            Assert.That(tracker.Build[0].Id, Is.EqualTo(stat.name));
            Assert.That(host.Heals.Contains(heal), Is.True);
            Assert.That(host.Health.Current.Value, Is.EqualTo(65f).Within(0.001f));
            Assert.That(host.Health.Maximum.Base, Is.EqualTo(100f).Within(0.001f));
            Assert.That(ModifierCount(host.Health.Maximum, stat), Is.EqualTo(1));
            host.Health.Dispose();
        }

        private HealOffering Heal(string assetName, float amount)
        {
            var heal = this.Track(ScriptableObject.CreateInstance<HealOffering>());
            heal.name = assetName;
            Set(heal, "displayName", assetName);
            Set(heal, "effectType", OfferingEffectType.Heal);
            Set(heal, "amount", amount);
            Set(heal, "isUnique", true);
            return heal;
        }

        private StatUpgradeBoon Stat(string assetName, float amount)
        {
            var effect = this.Track(ScriptableObject.CreateInstance<ModifyStatEffectTemplate>());
            Set(effect, "statTarget", EffectStatTarget.MaximumHealth);
            Set(effect, "mode", ModifierStackingMode.Additive);
            Set(effect, "value", amount);
            var boon = this.Track(ScriptableObject.CreateInstance<StatUpgradeBoon>());
            boon.name = assetName;
            Set(boon, "displayName", assetName);
            Set(boon, "effects", new EffectTemplate[] { effect });
            return boon;
        }

        private T Track<T>(T asset)
            where T : Object
        {
            this.created.Add(asset);
            return asset;
        }

        private static int ModifierCount(Stat stat, object source)
        {
            var count = 0;
            for (var i = 0; i < stat.Modifiers.Count; i++)
            {
                if (ReferenceEquals(stat.Modifiers[i].Source, source))
                {
                    count++;
                }
            }

            return count;
        }

        private static void Set(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(
                fieldName,
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, fieldName);
            field.SetValue(target, value);
        }

        private sealed class Host : IRunHost, IHasHealth
        {
            private readonly Dictionary<System.Type, object> capabilities = new();

            public Host(float current, float maximum)
            {
                this.Health = new HealthState(this, null, maximum);
                this.Health.Current.Base = current;
                this.Heals = new TakenHealSet();
                this.capabilities[typeof(IHasHealth)] = this;
                this.capabilities[typeof(ITakenHeals)] = this.Heals;
                this.capabilities[typeof(ITakenBoons)] = new TakenBoonSet();
            }

            public HealthState Health { get; }

            public TakenHealSet Heals { get; }

            IHealth IHasHealth.Health => this.Health;

            public bool TryGet<T>(out T capability)
                where T : class
            {
                if (this.capabilities.TryGetValue(typeof(T), out var value))
                {
                    capability = (T)value;
                    return true;
                }

                capability = null;
                return false;
            }
        }
    }
}
