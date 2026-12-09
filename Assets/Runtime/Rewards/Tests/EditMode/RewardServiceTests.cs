using System.Collections.Generic;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rewards;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Room;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using TravisRFrench.Signals;
using UnityEngine;
using UnityEngine.TestTools;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Rewards
{
    public sealed class RewardServiceTests
    {
        [Test]
        public void GrantWeaponUpgrade_DrawsThatKind_AndDoesNotClearTheRoom()
        {
            var bus = ScriptableObject.CreateInstance<ScriptableSignalBus>();
            var offering = CreateStub("Sharpened Edge", OfferingKind.WeaponUpgrade);
            var pool = CreatePool(offering);
            var rewards = CreateService(bus, pool);
            var clears = 0;
            OfferingTakenSignal? taken = null;
            ISignalBus listener = bus;
            listener.Subscribe<RoomClearedSignal>(_ => clears++);
            listener.Subscribe<OfferingTakenSignal>(signal => taken = signal);

            try
            {
                rewards.GrantWeaponUpgrade();

                Assert.That(offering.ApplyCount, Is.EqualTo(1));
                Assert.That(taken.HasValue, Is.True);
                Assert.That(taken.Value.DisplayName, Is.EqualTo("Sharpened Edge"));
                Assert.That(taken.Value.Source, Is.EqualTo(RunChoiceSource.Offering));
                Assert.That(clears, Is.EqualTo(0));
            }
            finally
            {
                DestroyPool(pool, offering);
                Object.DestroyImmediate(rewards);
                Object.DestroyImmediate(bus);
            }
        }

        [Test]
        public void GrantSpecific_SkipsThePool()
        {
            var bus = ScriptableObject.CreateInstance<ScriptableSignalBus>();
            var pooled = CreateStub("Pooled", OfferingKind.Sustain);
            var specific = CreateStub("Promised", OfferingKind.WeaponUpgrade);
            var pool = CreatePool(pooled);
            var rewards = CreateService(bus, pool);

            try
            {
                rewards.Grant(specific);

                Assert.That(specific.ApplyCount, Is.EqualTo(1));
                Assert.That(pooled.ApplyCount, Is.EqualTo(0));
            }
            finally
            {
                DestroyPool(pool, pooled);
                Object.DestroyImmediate(specific);
                Object.DestroyImmediate(rewards);
                Object.DestroyImmediate(bus);
            }
        }

        [Test]
        public void MissingPool_DoesNotGrant()
        {
            var bus = ScriptableObject.CreateInstance<ScriptableSignalBus>();
            var rewards = CreateService(bus, null);
            var taken = 0;
            ISignalBus listener = bus;
            listener.Subscribe<OfferingTakenSignal>(_ => taken++);
            LogAssert.Expect(LogType.Warning, "[Reward] No pool to draw WeaponUpgrade.");

            try
            {
                rewards.GrantWeaponUpgrade();
                Assert.That(taken, Is.EqualTo(0));
            }
            finally
            {
                Object.DestroyImmediate(rewards);
                Object.DestroyImmediate(bus);
            }
        }

        [Test]
        public void EmptyDraw_DoesNotGrant()
        {
            var bus = ScriptableObject.CreateInstance<ScriptableSignalBus>();
            var pool = ScriptableObject.CreateInstance<CompositeOfferingPool>();
            var rewards = CreateService(bus, pool);
            var taken = 0;
            ISignalBus listener = bus;
            listener.Subscribe<OfferingTakenSignal>(_ => taken++);
            LogAssert.Expect(LogType.Warning, "[Reward] No Relic offering could be drawn.");

            try
            {
                rewards.GrantRelic();
                Assert.That(taken, Is.EqualTo(0));
            }
            finally
            {
                Object.DestroyImmediate(pool);
                Object.DestroyImmediate(rewards);
                Object.DestroyImmediate(bus);
            }
        }

        private static RewardService CreateService(ScriptableSignalBus bus, CompositeOfferingPool pool)
        {
            var rewards = ScriptableObject.CreateInstance<RewardService>();
            var field = typeof(RewardService).GetField(
                "signalBus",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            field.SetValue(rewards, bus);
            rewards.BindPool(pool);
            return rewards;
        }

        private static RewardStub CreateStub(string displayName, OfferingKind kind)
        {
            var offering = ScriptableObject.CreateInstance<RewardStub>();
            offering.name = displayName;
            offering.DisplayName = displayName;
            offering.Kind = kind;
            return offering;
        }

        private static CompositeOfferingPool CreatePool(RewardStub offering)
        {
            var provider = ScriptableObject.CreateInstance<StaticOfferingProvider>();
            SetField(provider, "kind", offering.Kind);
            SetField(provider, "offerings", new ScriptableObject[] { offering });
            var pool = ScriptableObject.CreateInstance<CompositeOfferingPool>();
            SetField(pool, "providers", new ScriptableObject[] { provider });
            return pool;
        }

        private static void DestroyPool(CompositeOfferingPool pool, RewardStub offering)
        {
            var providers = GetField<ScriptableObject[]>(pool, "providers");
            if (providers != null)
            {
                for (var i = 0; i < providers.Length; i++)
                {
                    Object.DestroyImmediate(providers[i]);
                }
            }

            Object.DestroyImmediate(pool);
            Object.DestroyImmediate(offering);
        }

        private static void SetField(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(
                fieldName,
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            field.SetValue(target, value);
        }

        private static T GetField<T>(object target, string fieldName)
        {
            var field = target.GetType().GetField(
                fieldName,
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            return (T)field.GetValue(target);
        }

        private sealed class RewardStub : ScriptableObject, IOffering
        {
            public string DisplayName { get; set; } = string.Empty;

            public string Description => this.DisplayName;

            public Sprite Icon => null;

            public OfferingKind Kind { get; set; }

            public IReadOnlyList<BuildTag> Tags => System.Array.Empty<BuildTag>();

            public int ApplyCount { get; private set; }

            public bool CanOffer(IOfferingHost host) => true;

            public void Apply(IOfferingHost host)
            {
                this.ApplyCount++;
            }
        }
    }
}
