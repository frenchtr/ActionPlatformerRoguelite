using System.Collections.Generic;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.Signals;
using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters.Tests.EditMode
{
    public class EncounterSessionTests
    {
        [Test]
        public void Wake_ArmsOnce_EvenWhenContentWakesAgain()
        {
            var script = new FakeScript();
            var session = new EncounterSession(script);
            script.OnArmed = () => session.Wake();

            session.Wake();
            session.Wake();

            Assert.That(script.ArmedCount, Is.EqualTo(1));
            Assert.That(session.HasBegun, Is.True);
            Assert.That(session.Phase, Is.EqualTo(EncounterSessionPhase.Armed));
        }

        [Test]
        public void EnterWhileLocked_DoesNotArm_WakeDoes()
        {
            var script = new FakeScript();
            var session = new EncounterSession(script);
            var view = new FakeView();
            var policy = ListeningPolicy();
            session.OnHostEnabled(policy, view);

            view.RaiseEntered();

            Assert.That(session.HasBegun, Is.False);
            Assert.That(script.ArmedCount, Is.EqualTo(0));
            Assert.That(script.EnterCount, Is.EqualTo(0));

            session.Wake();

            Assert.That(session.HasBegun, Is.True);
            Assert.That(script.ArmedCount, Is.EqualTo(1));
        }

        [Test]
        public void EnterWhileUnlocked_Arms_AndForwardsALaterEnter()
        {
            var script = new FakeScript();
            var session = new EncounterSession(script);
            var view = new FakeView { Unlocked = true };
            session.OnHostEnabled(ListeningPolicy(), view);

            view.RaiseEntered();

            Assert.That(session.HasBegun, Is.True);
            Assert.That(script.ArmedCount, Is.EqualTo(1));
            Assert.That(script.EnterCount, Is.EqualTo(1));

            view.RaiseEntered();

            Assert.That(script.ArmedCount, Is.EqualTo(1));
            Assert.That(script.EnterCount, Is.EqualTo(2));
        }

        [Test]
        public void StartOnEnable_Arms_UnlocksOnce_DoesNotListenForEnter()
        {
            var script = new FakeScript();
            var session = new EncounterSession(script);
            var view = new FakeView();
            var policy = new EncounterArmingPolicy
            {
                StartOnEnable = true,
                ListenForEnter = true,
                UnlockOnImmediateStart = true,
                SettleFramesBeforeInsideCheck = 2,
            };

            session.OnHostEnabled(policy, view);

            Assert.That(session.HasBegun, Is.True);
            Assert.That(script.ArmedCount, Is.EqualTo(1));
            Assert.That(view.UnlockCount, Is.EqualTo(1));
            Assert.That(view.SubscribeCount, Is.EqualTo(0));
        }

        [Test]
        public void SettleFramesTwo_InsideOnFirstCheckDoesNotArm_AfterTwoYieldsDoes()
        {
            var script = new FakeScript();
            var session = new EncounterSession(script);
            var view = new FakeView { Unlocked = true, Inside = true };
            var policy = new EncounterArmingPolicy
            {
                ListenForEnter = true,
                SettleFramesBeforeInsideCheck = 2,
            };
            session.Bind(policy, view, null, "Horde");

            var routine = session.RunStart(policy);

            Assert.That(routine.MoveNext(), Is.True);
            Assert.That(session.HasBegun, Is.False);
            Assert.That(routine.MoveNext(), Is.True);
            Assert.That(session.HasBegun, Is.False);
            Assert.That(routine.MoveNext(), Is.False);
            Assert.That(session.HasBegun, Is.True);
            Assert.That(script.ArmedCount, Is.EqualTo(1));
        }

        [Test]
        public void SettleFramesZero_InsideCheckRunsBeforeTheEnumeratorYields()
        {
            var script = new FakeScript();
            var session = new EncounterSession(script);
            var view = new FakeView { Unlocked = true, Inside = true };
            var policy = new EncounterArmingPolicy
            {
                ListenForEnter = true,
                SettleFramesBeforeInsideCheck = 0,
            };
            session.Bind(policy, view, null, "Elite");

            var routine = session.RunStart(policy);

            Assert.That(session.HasBegun, Is.False);
            Assert.That(routine.MoveNext(), Is.False);
            Assert.That(session.HasBegun, Is.True);
            Assert.That(script.ArmedCount, Is.EqualTo(1));
        }

        [Test]
        public void ArmWhenRoomMissing_ArmsDuringBind()
        {
            var script = new FakeScript();
            var session = new EncounterSession(script);

            session.Bind(
                new EncounterArmingPolicy { ArmWhenRoomMissing = true },
                null,
                null,
                "Boss");

            Assert.That(session.HasBegun, Is.True);
            Assert.That(script.ArmedCount, Is.EqualTo(1));
            Assert.That(session.Phase, Is.EqualTo(EncounterSessionPhase.Armed));
        }

        [Test]
        public void ConsumedDeath_IsForwardedOnce_UnknownDeathIsNot()
        {
            var script = new FakeScript();
            var session = new EncounterSession(script);
            var bus = new SignalBus();
            var trackedGo = new GameObject("Tracked");
            var otherGo = new GameObject("Other");
            try
            {
                var tracked = trackedGo.AddComponent<FakeHasHealthBehaviour>();
                var other = otherGo.AddComponent<FakeHasHealthBehaviour>();
                session.Configure(bus, "Arena");
                session.Tracker.Register(tracked.GetEntityId());
                session.OnHostEnabled(default, null);
                session.OnHostEnabled(default, null);

                bus.Publish(new DiedSignal { Target = tracked });
                bus.Publish(new DiedSignal { Target = other });
                bus.Publish(new DiedSignal { Target = tracked });

                Assert.That(script.DeathCount, Is.EqualTo(1));
            }
            finally
            {
                Object.DestroyImmediate(trackedGo);
                Object.DestroyImmediate(otherGo);
            }
        }

        [Test]
        public void ScriptCleared_PublishesRoomClearedOnce_WithHostRoomId()
        {
            var script = new FakeScript();
            var session = new EncounterSession(script);
            var bus = new SignalBus();
            var published = new List<RoomClearedSignal>();
            bus.Subscribe<RoomClearedSignal>(published.Add);
            session.Configure(bus, "Pit-9");
            session.Wake();
            script.Cleared = true;

            session.Tick(0.16f);

            Assert.That(published, Has.Count.EqualTo(1));
            Assert.That(published[0].RoomId, Is.EqualTo("Pit-9"));
            Assert.That(session.Phase, Is.EqualTo(EncounterSessionPhase.Cleared));
            Assert.That(session.HasBegun, Is.True);
            Assert.That(session.IsDormant, Is.False);

            session.Tick(0.16f);

            Assert.That(published, Has.Count.EqualTo(1));
        }

        [Test]
        public void SuppressClearPublish_PublishesNothing_AndStaysArmed()
        {
            var script = new FakeScript { Suppress = true, Cleared = true };
            var session = new EncounterSession(script);
            var bus = new SignalBus();
            var published = new List<RoomClearedSignal>();
            bus.Subscribe<RoomClearedSignal>(published.Add);
            session.Configure(bus, "Endless");

            session.Wake();
            session.Tick(0.16f);

            Assert.That(published, Is.Empty);
            Assert.That(session.Phase, Is.EqualTo(EncounterSessionPhase.Armed));
            Assert.That(session.HasBegun, Is.True);
        }

        [Test]
        public void DebugForceCleared_PublishesOnce_WhenPublishIsSuppressed_AndALaterDeathDoesNot()
        {
            var script = new FakeScript { Suppress = true };
            var session = new EncounterSession(script);
            var bus = new SignalBus();
            var published = new List<RoomClearedSignal>();
            bus.Subscribe<RoomClearedSignal>(published.Add);
            var trackedGo = new GameObject("Tracked");
            try
            {
                var tracked = trackedGo.AddComponent<FakeHasHealthBehaviour>();
                session.Configure(bus, "Endless");
                session.ClearKind = RoomClearKind.Boss;
                session.OnHostEnabled(default, null);
                session.Wake();
                session.Tracker.Register(tracked.GetEntityId());
                session.Tick(0.16f);

                Assert.That(published, Is.Empty);
                Assert.That(session.Phase, Is.EqualTo(EncounterSessionPhase.Armed));

                Assert.That(session.DebugForceCleared(), Is.True);

                Assert.That(published, Has.Count.EqualTo(1));
                Assert.That(published[0].RoomId, Is.EqualTo("Endless"));
                Assert.That(published[0].SuppressClearFanfare, Is.True);
                Assert.That(session.Phase, Is.EqualTo(EncounterSessionPhase.Cleared));

                Assert.That(session.DebugForceCleared(), Is.False);
                bus.Publish(new DiedSignal { Target = tracked });
                session.Tick(0.16f);

                Assert.That(published, Has.Count.EqualTo(1));
                Assert.That(script.DeathCount, Is.EqualTo(1));
            }
            finally
            {
                Object.DestroyImmediate(trackedGo);
            }
        }

        [Test]
        public void OnHostDisabled_DropsTheDeathSubscription()
        {
            var script = new FakeScript();
            var session = new EncounterSession(script);
            var bus = new SignalBus();
            var trackedGo = new GameObject("Tracked");
            try
            {
                var tracked = trackedGo.AddComponent<FakeHasHealthBehaviour>();
                session.Configure(bus, "Arena");
                session.Tracker.Register(tracked.GetEntityId());
                session.OnHostEnabled(default, null);
                session.OnHostDisabled();

                bus.Publish(new DiedSignal { Target = tracked });

                Assert.That(script.DeathCount, Is.EqualTo(0));
            }
            finally
            {
                Object.DestroyImmediate(trackedGo);
            }
        }

        private static EncounterArmingPolicy ListeningPolicy()
        {
            return new EncounterArmingPolicy
            {
                ListenForEnter = true,
                SettleFramesBeforeInsideCheck = 0,
            };
        }

        private sealed class FakeScript : IEncounterScript
        {
            public int ArmedCount;
            public int DeathCount;
            public int EnterCount;
            public bool Cleared;
            public bool Suppress;
            public System.Action OnArmed;

            public bool IsCleared => this.Cleared;

            public bool SuppressClearPublish => this.Suppress;

            public void OnSessionArmed()
            {
                this.ArmedCount++;
                this.OnArmed?.Invoke();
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
                this.EnterCount++;
            }
        }

        private sealed class FakeView : IRoomArmingView
        {
            private System.Action entered;

            public bool Unlocked { get; set; }

            public bool Inside { get; set; }

            public int UnlockCount { get; private set; }

            public int SubscribeCount { get; private set; }

            public bool InhabitantsUnlocked => this.Unlocked;

            public bool IsPlayerInside()
            {
                return this.Inside;
            }

            public void UnlockInhabitants()
            {
                this.UnlockCount++;
            }

            public void SubscribeEntered(System.Action handler)
            {
                this.SubscribeCount++;
                this.entered += handler;
            }

            public void UnsubscribeEntered(System.Action handler)
            {
                this.entered -= handler;
            }

            public void RaiseEntered()
            {
                this.entered?.Invoke();
            }
        }

        private sealed class FakeHasHealthBehaviour : MonoBehaviour, IHasHealth
        {
            public IHealth Health => null;
        }
    }
}
