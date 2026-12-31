using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.ActionPlatformerRoguelite.Application.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Content.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Encounters;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters.Tests.EditMode
{
    public class EncounterClearTrackerTests
    {
        [Test]
        public void TryPublishCleared_PublishesOnce_WithRoomId()
        {
            var bus = new SignalBus();
            string publishedRoomId = null;
            var publishCount = 0;
            bus.Subscribe<RoomClearedSignal>(signal =>
            {
                publishCount++;
                publishedRoomId = signal.RoomId;
            });

            var tracker = new EncounterClearTracker();
            tracker.Configure(bus, "ArenaA");

            Assert.That(tracker.TryPublishCleared(isCleared: false), Is.False);
            Assert.That(publishCount, Is.EqualTo(0));

            Assert.That(tracker.TryPublishCleared(isCleared: true), Is.True);
            Assert.That(publishCount, Is.EqualTo(1));
            Assert.That(publishedRoomId, Is.EqualTo("ArenaA"));

            Assert.That(tracker.TryPublishCleared(isCleared: true), Is.False);
            Assert.That(publishCount, Is.EqualTo(1));
        }

        [Test]
        public void TryPublishCleared_SuppressPublish_Skips()
        {
            var bus = new SignalBus();
            var publishCount = 0;
            bus.Subscribe<RoomClearedSignal>(_ => publishCount++);

            var tracker = new EncounterClearTracker();
            tracker.Configure(bus, "Endless");

            Assert.That(tracker.TryPublishCleared(isCleared: true, suppressPublish: true), Is.False);
            Assert.That(publishCount, Is.EqualTo(0));
        }

        [Test]
        public void TryConsumeDeath_OnlyRemovesRegisteredIds()
        {
            var tracker = new EncounterClearTracker();
            var go = new GameObject("Tracked");
            try
            {
                var target = go.AddComponent<FakeHasHealthBehaviour>();
                var id = target.GetEntityId();
                tracker.Register(id);
                Assert.That(tracker.TrackedAliveCount, Is.EqualTo(1));

                Assert.That(
                    tracker.TryConsumeDeath(new DiedSignal { Target = null }),
                    Is.False);
                Assert.That(tracker.TrackedAliveCount, Is.EqualTo(1));

                Assert.That(
                    tracker.TryConsumeDeath(new DiedSignal { Target = target }),
                    Is.True);
                Assert.That(tracker.TrackedAliveCount, Is.EqualTo(0));
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        private sealed class FakeHasHealthBehaviour : MonoBehaviour, IHasHealth
        {
            public IHealth Health => null;
        }
    }
}
