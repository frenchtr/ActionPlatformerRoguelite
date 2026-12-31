using System.Collections.Generic;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Experience;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Health;
using TravisRFrench.ActionPlatformerRoguelite.Application.MetaProgression;
using TravisRFrench.ActionPlatformerRoguelite.Content.MetaProgression;
using TravisRFrench.ActionPlatformerRoguelite.Domain.MetaProgression;
using TravisRFrench.ActionPlatformerRoguelite.Application.Run;
using TravisRFrench.ActionPlatformerRoguelite.Content.Run;
using TravisRFrench.ActionPlatformerRoguelite.Content.Run.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Run;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Run.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Content.Stats;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Stats;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode
{
    public class RunAbandonmentTests
    {
        [Test]
        public void ClearWithoutPayout_EndsSessionAndResetsExperience_WithoutSummaryOrCurrency()
        {
            var session = ScriptableObject.CreateInstance<RunSession>();
            var wallet = ScriptableObject.CreateInstance<MetaCurrencyWallet>();
            try
            {
                session.BeginRun(null);
                Assert.That(session.IsActive, Is.True);

                var bus = new SignalBus();
                var ended = 0;
                bus.Subscribe<RunEndedSignal>(_ => ended++);
                var experience = new FakeHasExperience();
                var player = new FakeHasHealth(bus, 10f);

                using var tracker = new RunEndTracker(player, experience, bus, wallet, startTimeOverride: 0f);
                RunAbandonment.ClearWithoutPayout(session, tracker);

                Assert.That(session.IsActive, Is.False);
                Assert.That(experience.ResetCalls, Is.EqualTo(1));
                Assert.That(ended, Is.EqualTo(0));
                Assert.That(wallet.Balance, Is.EqualTo(0));
                Assert.That(tracker.HasEnded, Is.False);
            }
            finally
            {
                Object.DestroyImmediate(session);
                Object.DestroyImmediate(wallet);
            }
        }

        private sealed class FakeHasHealth : IHasHealth
        {
            public FakeHasHealth(ISignalBus bus, float maximum)
            {
                this.Health = new Health(this, bus, maximum);
                this.Health.Reset();
            }

            public IHealth Health { get; }
        }

        private sealed class FakeHasExperience : IHasExperience
        {
            public FakeHasExperience()
            {
                this.Experience = new FakeExperience();
            }

            public IExperience Experience { get; }

            public int ResetCalls => ((FakeExperience)this.Experience).ResetCalls;
        }

        private sealed class FakeExperience : IExperience
        {
            public int Level { get; } = 3;

            public int ResetCalls { get; private set; }

            public IStat Current { get; } = new FakeStat();

            public IStat Required { get; } = new FakeStat();

            public void Gain(IExperienceSource source, float amount)
            {
            }

            public void Reset()
            {
                this.ResetCalls++;
            }
        }

        private sealed class FakeStat : IStat
        {
            public float Base { get; } = 0f;

            public float Value => 0f;

            public IReadOnlyList<StatModifier> Modifiers { get; } = System.Array.Empty<StatModifier>();

            public event System.Action Changed
            {
                add { }
                remove { }
            }

            public void AddModifier(StatModifier modifier)
            {
            }

            public bool RemoveModifier(StatModifier modifier) => false;

            public int RemoveModifiersFromSource(object source) => 0;

            public void ClearModifiers()
            {
            }

            public void Recalculate()
            {
            }
        }
    }
}
