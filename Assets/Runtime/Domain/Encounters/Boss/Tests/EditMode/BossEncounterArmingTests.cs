using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.ActionPlatformerRoguelite.Application.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Content.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms;
using TravisRFrench.Signals;
using UnityEngine;
using UnityEngine.TestTools;
using TravisRFrench.ActionPlatformerRoguelite.Application.Encounters.Boss;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters.Boss;
using RoomModule = TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms.Room;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters.Boss.Tests.EditMode
{
    public class BossEncounterArmingTests
    {
        [Test]
        public void MissingRoom_ArmsAndLogs()
        {
            LogAssert.Expect(
                LogType.Warning,
                "[BossEncounterActivator] No Room found in scene — arming immediately so the boss is not permanently dormant.");
            LogAssert.Expect(
                LogType.Error,
                "[BossEncounterActivator] Boss armed without HealthBehaviour — room clear will stall.");
            LogAssert.Expect(
                LogType.Warning,
                "[BossEncounterActivator] Encounter started but no signal bus or HealthBehaviour; HUD will not show.");

            var go = new GameObject("BossNoRoom");
            go.SetActive(false);
            try
            {
                var activator = go.AddComponent<BossEncounterActivator>();

                Assert.That(activator.IsArmed, Is.True);
                Assert.That(activator.IsDormant, Is.False);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void LockedEnter_DoesNotArm()
        {
            var roomGo = new GameObject("BossRoom");
            roomGo.SetActive(false);
            try
            {
                var room = roomGo.AddComponent<RoomModule>();
                var bossGo = new GameObject("Boss");
                bossGo.transform.SetParent(roomGo.transform, false);
                bossGo.AddComponent<HealthBehaviour>();
                var activator = bossGo.AddComponent<BossEncounterActivator>();

                Invoke(activator, "OnEnable");
                Invoke(activator, "OnRoomPlayerEntered", room);

                Assert.That(activator.IsArmed, Is.False);
                Assert.That(activator.IsDormant, Is.True);
            }
            finally
            {
                Object.DestroyImmediate(roomGo);
            }
        }

        [Test]
        public void EnterAfterWake_RaisesStartedSignalOnce()
        {
            var roomGo = new GameObject("BossRoom");
            roomGo.SetActive(false);
            var bus = ScriptableObject.CreateInstance<ScriptableSignalBus>();
            var started = new List<BossEncounterStartedSignal>();
            ((ISignalBus)bus).Subscribe<BossEncounterStartedSignal>(started.Add);
            try
            {
                var room = roomGo.AddComponent<RoomModule>();
                room.Configure(RoomType.Boss, BossClearFlow.DefaultRoomId);
                var bossGo = new GameObject("Boss");
                bossGo.transform.SetParent(roomGo.transform, false);
                bossGo.AddComponent<HealthBehaviour>();
                var activator = bossGo.AddComponent<BossEncounterActivator>();
                SetField(activator, "signalBus", bus);

                Invoke(activator, "OnEnable");
                activator.Wake();

                Assert.That(activator.IsArmed, Is.True);
                Assert.That(started, Is.Empty);

                room.UnlockInhabitants();
                Invoke(activator, "OnRoomPlayerEntered", room);
                Invoke(activator, "OnRoomPlayerEntered", room);

                Assert.That(started, Has.Count.EqualTo(1));
                Assert.That(started[0].RoomId, Is.EqualTo(BossClearFlow.DefaultRoomId));
                Assert.That(activator.IsArmed, Is.True);
            }
            finally
            {
                Object.DestroyImmediate(roomGo);
                Object.DestroyImmediate(bus);
            }
        }

        [Test]
        public void MissingRoom_DoesNotInventARoomId_AndStaysArmedAfterClear()
        {
            LogAssert.Expect(
                LogType.Warning,
                "[BossEncounterActivator] No Room found in scene — arming immediately so the boss is not permanently dormant.");
            LogAssert.Expect(
                LogType.Warning,
                "[BossEncounterActivator] Encounter started but no signal bus or HealthBehaviour; HUD will not show.");

            var go = new GameObject("BossNoRoom");
            go.SetActive(false);
            var bus = ScriptableObject.CreateInstance<ScriptableSignalBus>();
            var cleared = new List<RoomClearedSignal>();
            ((ISignalBus)bus).Subscribe<RoomClearedSignal>(cleared.Add);
            try
            {
                var health = go.AddComponent<HealthBehaviour>();
                var activator = go.AddComponent<BossEncounterActivator>();
                SetField(activator, "signalBus", bus);
                Invoke(activator, "OnEnable");

                ((ISignalBus)bus).Publish(new DiedSignal { Target = health });

                Assert.That(activator.IsArmed, Is.True);
                Assert.That(activator.IsDormant, Is.False);
                Assert.That(cleared, Has.Count.EqualTo(1));
                Assert.That(string.IsNullOrEmpty(cleared[0].RoomId), Is.True);
                Assert.That(cleared[0].SuppressClearFanfare, Is.True);
            }
            finally
            {
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(bus);
            }
        }

        [Test]
        public void DebugForceClear_PublishesOnceWithoutKilling_AndALaterDeathDoesNotPublishAgain()
        {
            var roomGo = new GameObject("BossRoom");
            roomGo.SetActive(false);
            var bus = ScriptableObject.CreateInstance<ScriptableSignalBus>();
            var cleared = new List<RoomClearedSignal>();
            ((ISignalBus)bus).Subscribe<RoomClearedSignal>(cleared.Add);
            try
            {
                var room = roomGo.AddComponent<RoomModule>();
                room.Configure(RoomType.Boss, "Boss_A");
                var bossGo = new GameObject("Boss");
                bossGo.transform.SetParent(roomGo.transform, false);
                var health = bossGo.AddComponent<HealthBehaviour>();
                var combat = bossGo.AddComponent<CombatStub>();
                combat.enabled = true;
                var activator = bossGo.AddComponent<BossEncounterActivator>();
                SetField(activator, "signalBus", bus);
                SetField(activator, "combatBehaviours", new Behaviour[] { combat });

                Invoke(activator, "Awake");
                Invoke(activator, "OnEnable");

                Assert.That(activator.IsDormant, Is.True);
                Assert.That(activator.DebugForceClear(), Does.Contain("Cleared boss 'Boss_A'"));
                Assert.That(activator.IsDormant, Is.False);
                Assert.That(cleared, Has.Count.EqualTo(1));
                Assert.That(cleared[0].RoomId, Is.EqualTo("Boss_A"));
                Assert.That(cleared[0].SuppressClearFanfare, Is.True);
                Assert.That(combat.enabled, Is.False);
                Assert.That(health.Health == null || !health.Health.IsDead, Is.True);

                activator.BeginCombat();
                Assert.That(combat.enabled, Is.False);
                Assert.That(activator.DebugForceClear(), Does.Contain("already cleared"));

                ((ISignalBus)bus).Publish(new DiedSignal { Target = health });

                Assert.That(cleared, Has.Count.EqualTo(1));
                Assert.That(health.Health == null || !health.Health.IsDead, Is.True);
            }
            finally
            {
                Object.DestroyImmediate(roomGo);
                Object.DestroyImmediate(bus);
            }
        }

        private sealed class CombatStub : MonoBehaviour
        {
        }

        private static void Invoke(object target, string methodName, params object[] args)
        {
            var method = target.GetType().GetMethod(
                methodName,
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.That(method, Is.Not.Null, methodName);
            method.Invoke(target, args);
        }

        private static void SetField(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(
                fieldName,
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, fieldName);
            field.SetValue(target, value);
        }
    }
}
