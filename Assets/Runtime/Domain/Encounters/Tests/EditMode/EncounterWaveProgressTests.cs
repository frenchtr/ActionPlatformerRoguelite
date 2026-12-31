using System.Collections.Generic;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.Signals;
using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters.Tests.EditMode
{
    public class EncounterWaveProgressTests
    {
        [Test]
        public void Arm_PublishesTheOpeningFraction_AndALaterTickDoesNotRepeatIt()
        {
            var script = new FakeWaveScript
            {
                Progress = new WaveProgress(4, 4, 0, false, true),
            };
            var session = new EncounterSession(script);
            var bus = new SignalBus();
            var published = new List<WaveProgressSignal>();
            bus.Subscribe<WaveProgressSignal>(published.Add);
            session.Configure(bus, "Horde_01");

            session.Wake();

            Assert.That(published, Has.Count.EqualTo(1));
            Assert.That(published[0].RoomId, Is.EqualTo("Horde_01"));
            Assert.That(published[0].Show, Is.True);
            Assert.That(published[0].Completed, Is.EqualTo(0));
            Assert.That(published[0].Total, Is.EqualTo(4));

            session.Tick(0.16f);

            Assert.That(published, Has.Count.EqualTo(1));

            session.NotifyPlayerEntered();

            Assert.That(published, Has.Count.EqualTo(2));
            Assert.That(published[1].RoomId, Is.EqualTo("Horde_01"));
            Assert.That(published[1].Completed, Is.EqualTo(0));
            Assert.That(published[1].Total, Is.EqualTo(4));
            Assert.That(published[1].Show, Is.True);
        }

        [Test]
        public void WaveEndingDeath_PublishesCompletedCount_AndTheFullBarStaysShown()
        {
            var script = new FakeWaveScript
            {
                Progress = new WaveProgress(2, 2, 0, false, true),
            };
            var session = new EncounterSession(script);
            var bus = new SignalBus();
            var published = new List<WaveProgressSignal>();
            bus.Subscribe<WaveProgressSignal>(published.Add);
            var enemy = new GameObject("WaveEnemy");
            try
            {
                var health = enemy.AddComponent<FakeHasHealthBehaviour>();
                session.Configure(bus, "Elite_01");
                session.OnHostEnabled(default, null);
                session.Wake();
                session.Tracker.Register(health.GetEntityId());

                script.OnDied = () => script.Progress = new WaveProgress(1, 2, 1, false, true);
                bus.Publish(new DiedSignal { Target = health });

                Assert.That(published, Has.Count.EqualTo(2));
                Assert.That(published[1].Show, Is.True);
                Assert.That(published[1].Completed, Is.EqualTo(1));
                Assert.That(published[1].Total, Is.EqualTo(2));
                Assert.That(published[1].RoomId, Is.EqualTo("Elite_01"));

                session.Tracker.Register(health.GetEntityId());
                script.OnDied = () => script.Progress = new WaveProgress(0, 2, 2, false, true);
                bus.Publish(new DiedSignal { Target = health });

                Assert.That(published, Has.Count.EqualTo(3));
                Assert.That(published[2].Show, Is.True);
                Assert.That(published[2].Completed, Is.EqualTo(2));
                Assert.That(published[2].RoomId, Is.EqualTo("Elite_01"));
            }
            finally
            {
                Object.DestroyImmediate(enemy);
            }
        }

        [Test]
        public void Disable_PublishesHideStampedWithTheOpenRoom()
        {
            var script = new FakeWaveScript
            {
                Progress = new WaveProgress(3, 3, 0, false, true),
            };
            var session = new EncounterSession(script);
            var bus = new SignalBus();
            var published = new List<WaveProgressSignal>();
            bus.Subscribe<WaveProgressSignal>(published.Add);
            session.Configure(bus, "Horde_02");
            session.Wake();

            session.OnHostDisabled();

            Assert.That(published, Has.Count.EqualTo(2));
            Assert.That(published[1].Show, Is.False);
            Assert.That(published[1].RoomId, Is.EqualTo("Horde_02"));
            Assert.That(published[1].Total, Is.EqualTo(3));
        }

        [Test]
        public void BossScript_PublishesNothing()
        {
            var script = new FakeBossScript();
            var session = new EncounterSession(script);
            var bus = new SignalBus();
            var published = new List<WaveProgressSignal>();
            bus.Subscribe<WaveProgressSignal>(published.Add);
            var enemy = new GameObject("Boss");
            try
            {
                var health = enemy.AddComponent<FakeHasHealthBehaviour>();
                session.Configure(bus, "Boss");
                session.OnHostEnabled(default, null);
                session.Wake();
                session.Tick(0.16f);
                session.Tracker.Register(health.GetEntityId());
                bus.Publish(new DiedSignal { Target = health });
                session.OnHostDisabled();

                Assert.That(published, Is.Empty);
                Assert.That(script.DeathCount, Is.EqualTo(1));
            }
            finally
            {
                Object.DestroyImmediate(enemy);
            }
        }

        private sealed class FakeWaveScript : IEncounterScript, IWaveProgressSource
        {
            public WaveProgress Progress;

            public System.Action OnDied;

            public bool IsCleared => !this.Progress.Show && this.Progress.ClearedCount >= this.Progress.Total;

            public bool SuppressClearPublish => this.Progress.Endless;

            public bool TryCopyWaveProgress(out WaveProgress progress)
            {
                progress = this.Progress;
                return true;
            }

            public void OnSessionArmed()
            {
            }

            public void Tick(float deltaTime)
            {
            }

            public void OnCombatantDied()
            {
                this.OnDied?.Invoke();
            }

            public void OnPlayerEnteredRoom()
            {
            }
        }

        private sealed class FakeBossScript : IEncounterScript
        {
            public int DeathCount;

            public bool IsCleared => false;

            public bool SuppressClearPublish => false;

            public void OnSessionArmed()
            {
            }

            public void Tick(float deltaTime)
            {
            }

            public void OnCombatantDied()
            {
                this.DeathCount++;
            }

            public void OnPlayerEnteredRoom()
            {
            }
        }

        private sealed class FakeHasHealthBehaviour : MonoBehaviour, IHasHealth
        {
            public IHealth Health => null;
        }
    }
}
