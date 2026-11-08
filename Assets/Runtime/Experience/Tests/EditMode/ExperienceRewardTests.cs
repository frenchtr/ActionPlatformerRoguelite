using System.Collections.Generic;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Experience;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.Signals;
using ExperienceModel = TravisRFrench.ActionPlatformerRoguelite.Runtime.Experience.Experience;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Experience
{
    public class ExperienceRewardTests
    {
        [Test]
        public void GrantOnKill_AppliesRewardAmountToKillerExperience()
        {
            var bus = new SignalBus();
            var killerEntity = new FakeHasExperience();
            using var experience = new ExperienceModel(killerEntity, bus, baseRequired: 100f);
            killerEntity.Experience = experience;

            var reward = new FakeExperienceReward(25f);
            experience.Gain(reward, reward.Amount);

            Assert.That(experience.Current.Value, Is.EqualTo(25f));
            Assert.That(experience.Level, Is.EqualTo(1));
        }

        [Test]
        public void DiedSignal_CarriesKillerSource_ForExperienceGrantResolution()
        {
            var bus = new SignalBus();
            var victim = new FakeHasHealth(bus, 10f);
            var killer = new FakeDamageSource();
            var deaths = new List<DiedSignal>();
            bus.Subscribe<DiedSignal>(signal => deaths.Add(signal));

            victim.Health.TakeDamage(killer, 10f, null);

            Assert.That(deaths.Count, Is.EqualTo(1));
            Assert.That(deaths[0].Source, Is.SameAs(killer));
            Assert.That(deaths[0].Target, Is.SameAs(victim));
        }

        [Test]
        public void Killable_PublishesKiller_ForExperienceGrantResolution()
        {
            var bus = new SignalBus();
            var victim = new FakeHasHealth(bus, 10f);
            var killer = new FakeDamageSource();
            var kills = new List<KilledSignal>();
            bus.Subscribe<KilledSignal>(signal => kills.Add(signal));

            using var killable = new Killable(victim, bus, destroyOnKill: false);
            victim.Health.TakeDamage(killer, 10f, null);

            Assert.That(kills.Count, Is.EqualTo(1));
            Assert.That(kills[0].Killer, Is.SameAs(killer));
            Assert.That(kills[0].Target, Is.SameAs(victim));
        }

        private sealed class FakeExperienceReward : IExperienceReward
        {
            public FakeExperienceReward(float amount)
            {
                this.Amount = amount;
            }

            public float Amount { get; }
        }

        private sealed class FakeHasExperience : IHasExperience
        {
            public IExperience Experience { get; set; }
        }

        private sealed class FakeHasHealth : IHasHealth
        {
            public FakeHasHealth(ISignalBus signalBus, float maximum)
            {
                this.Health = new global::TravisRFrench.ActionPlatformerRoguelite.Runtime.Health.Health(
                    this,
                    signalBus,
                    maximum);
                this.Health.Reset();
            }

            public IHealth Health { get; }
        }

        private sealed class FakeDamageSource : IDamageSource
        {
        }
    }
}
