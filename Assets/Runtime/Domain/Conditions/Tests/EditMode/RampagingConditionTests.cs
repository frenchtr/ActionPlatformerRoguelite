using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Conditions;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Stats;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.Signals;
using UnityEditor;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Conditions
{
    public class RampagingConditionTests
    {
        private const string RampagingPath =
            "Assets/Runtime/Content/Conditions/Templates/Rampaging.asset";
        private const string RampagePath =
            "Assets/Runtime/Content/Boons/Relics/Rampage.asset";

        [Test]
        public void RampagingAsset_UsesSettledStackingPolicies()
        {
            var template = AssetDatabase.LoadAssetAtPath<ConditionTemplate>(RampagingPath);
            Assert.That(template, Is.Not.Null);
            Assert.That(template.DisplayName, Is.EqualTo("Rampaging"));
            Assert.That(template.MaxStacks, Is.EqualTo(3));
            Assert.That(template.StackRefreshMode, Is.EqualTo(ConditionStackRefreshMode.RefreshAll));
            Assert.That(template.DispelStackMode, Is.EqualTo(ConditionDispelStackMode.One));
            Assert.That(template.PersistsUntilRemoved, Is.False);
            Assert.That(template.Duration, Is.EqualTo(3f).Within(0.001f));
        }

        [Test]
        public void Rampage_GrantsRampagingOnKill_AndANewKillRefreshesLiveCopies()
        {
            var template = AssetDatabase.LoadAssetAtPath<ConditionTemplate>(RampagingPath);
            var relic = AssetDatabase.LoadAssetAtPath<RelicDefinition>(RampagePath);
            using var fixture = new Fixture();

            relic.Apply(fixture.Host);
            fixture.PublishOwnKill();

            Assert.That(fixture.Bank.Count(template), Is.EqualTo(1));
            Assert.That(fixture.Bank.Conditions[0].Template, Is.SameAs(template));
            Assert.That(fixture.Move.MoveSpeed.Value, Is.EqualTo(10f).Within(0.001f));

            fixture.Bank.Conditions[0].Time = 0.4f;
            fixture.PublishOwnKill();

            Assert.That(fixture.Bank.Count(template), Is.EqualTo(2));
            Assert.That(fixture.Bank.Conditions[0].Time, Is.EqualTo(3f).Within(0.001f));
            Assert.That(fixture.Bank.Conditions[1].Time, Is.EqualTo(3f).Within(0.001f));
            Assert.That(fixture.Move.MoveSpeed.Value, Is.EqualTo(12f).Within(0.001f));

            fixture.PublishOwnKill();
            fixture.PublishOwnKill();
            Assert.That(fixture.Bank.Count(template), Is.EqualTo(3));
            Assert.That(fixture.Move.MoveSpeed.Value, Is.EqualTo(14f).Within(0.001f));
        }

        private sealed class Fixture : System.IDisposable
        {
            public GameObject Root { get; }
            public MoveModule Move { get; }
            public ConditionBank Bank { get; }
            public IRunHost Host { get; }

            private readonly ScriptableSignalBus bus;
            private readonly ConditionOnKillRelay relay;
            private readonly RelicInventory inventory;
            private readonly FakeDamageSourceBehaviour killer;

            public Fixture()
            {
                this.Root = new GameObject(nameof(RampagingConditionTests));
                this.Move = this.Root.AddComponent<MoveModule>();
                this.Move.MaxStableSpeed = 8f;
                if (this.Move.MoveSpeed is Stat stat)
                {
                    stat.Base = 8f;
                }

                this.Bank = this.Root.AddComponent<ConditionBank>();
                this.relay = this.Root.AddComponent<ConditionOnKillRelay>();
                this.bus = ScriptableObject.CreateInstance<ScriptableSignalBus>();
                this.bus.Initialize();
                SetField(this.relay, "signalBus", this.bus);
                this.relay.enabled = false;
                this.relay.enabled = true;

                this.inventory = new RelicInventory();
                this.Host = new FakeHost(this.inventory, this.Bank, this.relay, this.Root);
                this.killer = this.Root.AddComponent<FakeDamageSourceBehaviour>();
            }

            public void PublishOwnKill()
            {
                ((ISignalBus)this.bus).Publish(new KilledSignal
                {
                    Target = new FakeHasHealth(),
                    Killer = this.killer,
                });
            }

            public void Dispose()
            {
                Object.DestroyImmediate(this.bus);
                Object.DestroyImmediate(this.Root);
            }
        }

        private sealed class FakeDamageSourceBehaviour : MonoBehaviour, IDamageSource
        {
        }

        private sealed class FakeHasHealth : IHasHealth
        {
            public IHealth Health { get; } = null;
        }

        private sealed class FakeHost : IRunHost
        {
            private readonly IRelicInventory inventory;
            private readonly IConditionBank bank;
            private readonly IConditionOnKillRelay relay;
            private readonly GameObject root;

            public FakeHost(
                IRelicInventory inventory,
                IConditionBank bank,
                IConditionOnKillRelay relay,
                GameObject root)
            {
                this.inventory = inventory;
                this.bank = bank;
                this.relay = relay;
                this.root = root;
            }

            public bool TryGet<T>(out T capability) where T : class
            {
                if (this.inventory is T inv)
                {
                    capability = inv;
                    return true;
                }

                if (this.bank is T b)
                {
                    capability = b;
                    return true;
                }

                if (this.relay is T r)
                {
                    capability = r;
                    return true;
                }

                if (this.root is T go)
                {
                    capability = go;
                    return true;
                }

                capability = null;
                return false;
            }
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
