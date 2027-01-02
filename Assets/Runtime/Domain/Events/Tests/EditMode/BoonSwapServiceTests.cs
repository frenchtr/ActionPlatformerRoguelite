using System;
using System.Collections.Generic;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Application.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Content.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Application.Events;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Events;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Events;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.ActionPlatformerRoguelite.Content.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Application.Rewards;
using TravisRFrench.ActionPlatformerRoguelite.Application.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Content.Stats;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Stats;
using TravisRFrench.Signals;
using UnityEngine;
using Object = UnityEngine.Object;
using Random = System.Random;
using HealthState = TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.Health;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Events
{
    public sealed class BoonSwapServiceTests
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
        public void TryPrepare_IgnoresStarterRows_AndFormatsBothNames()
        {
            var owned = this.Boon("ZzOwned266", "Owned Boon");
            var replacement = this.Boon("ZzFree266", "Free Boon");
            var host = new Host();
            var bus = this.Bus();
            using var tracker = this.Tracker(bus);
            ISignalBus signals = bus;
            signals.Publish(new BoonGrantedSignal
            {
                Id = "not-a-real-asset",
                DisplayName = "Starter",
                Source = RunChoiceSource.Starter,
            });
            BoonGrant.ApplyAsReward(owned, host, bus, RunChoiceSource.Offering);
            var service = this.Service(bus);

            Assert.That(
                service.TryPrepare(host, tracker, this.Pool(owned, replacement), new Random(1)),
                Is.True);
            Assert.That(service.Sacrifice, Is.SameAs(owned));
            Assert.That(service.Replacement, Is.SameAs(replacement));
            Assert.That(
                service.Format(BoonSwapChoices.Line),
                Is.EqualTo("Give me ZzOwned266. Take ZzFree266."));
        }

        [Test]
        public void TryPrepare_WithNoSwappableBoon_PreparesNothing()
        {
            var replacement = this.Boon("ZzOnlyPool266", "Pool Boon");
            var host = new Host();
            var bus = this.Bus();
            using var tracker = this.Tracker(bus);
            var service = this.Service(bus);

            Assert.That(service.TryPrepare(host, tracker, this.Pool(replacement), new Random(1)), Is.False);
            Assert.That(service.HasOffer, Is.False);
            Assert.That(service.Format(BoonSwapChoices.Line), Is.EqualTo(BoonSwapChoices.Line));
        }

        [Test]
        public void TryPrepare_WhenThePoolHasNoOtherBoon_PreparesNothing()
        {
            var owned = this.Boon("ZzSolo266", "Solo");
            var host = new Host();
            var bus = this.Bus();
            using var tracker = this.Tracker(bus);
            BoonGrant.ApplyAsReward(owned, host, bus, RunChoiceSource.Offering);
            var service = this.Service(bus);

            Assert.That(service.TryPrepare(host, tracker, this.Pool(owned), new Random(1)), Is.False);
            Assert.That(service.HasOffer, Is.False);
        }

        [Test]
        public void TryPrepare_LastStack_SkipsABoonThatRequiresTheSacrifice()
        {
            var owned = this.UniqueBoon("ZzPrice266", "Price");
            var gated = this.Boon("ZzGated266", "Gated");
            var free = this.Boon("ZzOpen266", "Open");
            Set(gated, "prerequisites", new OfferingPrerequisite[] { this.Owns(owned) });
            var host = new Host();
            var bus = this.Bus();
            using var tracker = this.Tracker(bus);
            BoonGrant.ApplyAsReward(owned, host, bus, RunChoiceSource.Offering);
            var service = this.Service(bus);

            Assert.That(service.TryPrepare(host, tracker, this.Pool(owned, gated, free), new Random(1)), Is.True);
            Assert.That(service.Sacrifice, Is.SameAs(owned));
            Assert.That(service.Replacement, Is.SameAs(free));
        }

        [Test]
        public void TryPrepare_WhenAnotherStackRemains_CanOfferABoonThatRequiresIt()
        {
            var owned = this.UniqueBoon("ZzKept266", "Kept");
            var gated = this.Boon("ZzStill266", "Still");
            Set(gated, "prerequisites", new OfferingPrerequisite[] { this.Owns(owned) });
            var host = new Host();
            var bus = this.Bus();
            using var tracker = this.Tracker(bus);
            BoonGrant.ApplyAsReward(owned, host, bus, RunChoiceSource.Offering);
            BoonGrant.ApplyAsReward(owned, host, bus, RunChoiceSource.Offering);
            var service = this.Service(bus);

            Assert.That(service.TryPrepare(host, tracker, this.Pool(owned, gated), new Random(1)), Is.True);
            Assert.That(service.Sacrifice, Is.SameAs(owned));
            Assert.That(service.Replacement, Is.SameAs(gated));
        }

        [Test]
        public void TryPrepare_WhenARowCannotBeRebuilt_PreparesNothing()
        {
            var owned = this.Boon("ZzKnown266", "Known");
            var replacement = this.Boon("ZzOther266", "Other");
            var host = new Host();
            var bus = this.Bus();
            using var tracker = this.Tracker(bus);
            BoonGrant.ApplyAsReward(owned, host, bus, RunChoiceSource.Offering);
            ISignalBus signals = bus;
            signals.Publish(new BoonGrantedSignal
            {
                Id = "missing-row-266",
                DisplayName = "Missing",
                Source = RunChoiceSource.Offering,
            });
            var service = this.Service(bus);

            Assert.That(
                service.TryPrepare(host, tracker, this.Pool(owned, replacement), new Random(1)),
                Is.False);
        }

        [Test]
        public void Commit_SwapsTheNewestStack_AndKeepsTheUniqueHeal()
        {
            var heal = this.Heal("ZzMendSwap266", 25f);
            var owned = this.Boon("ZzGive266", "Give");
            var replacement = this.Boon("ZzTake266", "Take");
            var host = new Host();
            host.Health.Current.Base = 40f;
            var bus = this.Bus();
            using var tracker = this.Tracker(bus);
            heal.Apply(host);
            BoonGrant.ApplyAsReward(owned, host, bus, RunChoiceSource.Offering);
            var service = this.Service(bus);

            Assert.That(
                service.TryPrepare(host, tracker, this.Pool(owned, replacement), new Random(1), baselineMaxHp: 100f),
                Is.True);

            service.Commit();

            Assert.That(service.HasOffer, Is.False);
            Assert.That(tracker.Build.Count, Is.EqualTo(1));
            Assert.That(tracker.Build[0].Id, Is.EqualTo(replacement.name));
            Assert.That(host.Heals.Contains(heal), Is.True);
            Assert.That(host.Health.Current.Value, Is.EqualTo(65f).Within(0.001f));
            service.Commit();
            Assert.That(tracker.Build.Count, Is.EqualTo(1));
            host.Health.Dispose();
        }

        private BoonSwapService Service(ScriptableSignalBus bus)
        {
            var service = this.Track(ScriptableObject.CreateInstance<BoonSwapService>());
            Set(service, "signalBus", bus);
            var rewards = this.Track(ScriptableObject.CreateInstance<RewardService>());
            Set(rewards, "signalBus", bus);
            Set(service, "rewardService", rewards);
            return service;
        }

        private ScriptableSignalBus Bus()
        {
            return this.Track(ScriptableObject.CreateInstance<ScriptableSignalBus>());
        }

        private RunEndTracker Tracker(ISignalBus bus)
        {
            return new RunEndTracker(new IdleHealth(), null, bus, null, startTimeOverride: 0f);
        }

        private BoonTemplate UniqueBoon(string assetName, string displayName)
        {
            var boon = this.Boon(assetName, displayName);
            var effect = this.Track(ScriptableObject.CreateInstance<ModifyStatEffectTemplate>());
            Set(effect, "statTarget", EffectStatTarget.MaximumHealth);
            Set(effect, "mode", ModifierStackingMode.Additive);
            Set(effect, "value", 1f);
            Set(boon, "isUnique", true);
            Set(boon, "effects", new EffectTemplate[] { effect });
            return boon;
        }

        private BoonTemplate Boon(string assetName, string displayName)
        {
            _ = displayName;
            var effect = this.Track(ScriptableObject.CreateInstance<ModifyStatEffectTemplate>());
            Set(effect, "statTarget", EffectStatTarget.MaximumHealth);
            Set(effect, "mode", ModifierStackingMode.Additive);
            Set(effect, "value", 1f);
            var boon = this.Track(ScriptableObject.CreateInstance<BoonTemplate>());
            boon.name = assetName;
            Set(boon, "kind", BoonKind.StatUpgrade);
            Set(boon, "effects", new EffectTemplate[] { effect });
            return boon;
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

        private OwnsPrerequisite Owns(BoonTemplate required)
        {
            var prerequisite = this.Track(ScriptableObject.CreateInstance<OwnsPrerequisite>());
            Set(prerequisite, "required", required);
            return prerequisite;
        }

        private CompositeOfferingPool Pool(params BoonTemplate[] boons)
        {
            var provider = this.Track(ScriptableObject.CreateInstance<StaticBoonProvider>());
            Set(provider, "kind", BoonKind.StatUpgrade);
            Set(provider, "offerings", boons);
            var pool = this.Track(ScriptableObject.CreateInstance<CompositeOfferingPool>());
            Set(pool, "providers", new ScriptableObject[] { provider });
            return pool;
        }

        private T Track<T>(T asset)
            where T : Object
        {
            this.created.Add(asset);
            return asset;
        }

        private static void Set(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(
                fieldName,
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, fieldName);
            field.SetValue(target, value);
        }

        private sealed class IdleHealth : IHasHealth
        {
            public IHealth Health => null;
        }

        private sealed class Host : IRunHost, IHasHealth
        {
            private readonly Dictionary<System.Type, object> capabilities = new();

            public Host()
            {
                this.Health = new HealthState(this, null, 100f);
                this.Heals = new TakenHealSet();
                this.capabilities[typeof(IHasHealth)] = this;
                this.capabilities[typeof(ITakenHeals)] = this.Heals;
                this.capabilities[typeof(ITakenBoons)] = new TakenBoonSet();
                this.capabilities[typeof(IBoonInstances)] = new BoonInstanceSet();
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
