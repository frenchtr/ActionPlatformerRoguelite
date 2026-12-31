using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Application.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Content.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms;
using TravisRFrench.Signals;
using UnityEngine;
using UnityEngine.TestTools;
using TravisRFrench.ActionPlatformerRoguelite.Application.Encounters.Elite;
using RoomModule = TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms.Room;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters.Elite.Tests.EditMode
{
    public class EliteEncounterArmingTests
    {
        [Test]
        public void StartOnEnableFalse_StaysDormantThroughOnEnable_BeginEncounterReportsHasBegun()
        {
            var go = new GameObject("EliteDirector");
            go.SetActive(false);
            try
            {
                var director = go.AddComponent<EliteEncounterDirector>();
                Assert.That(director.HasBegun, Is.False);

                Invoke(director, "OnEnable");

                Assert.That(director.HasBegun, Is.False);
                Assert.That(director.IsDormant, Is.True);

                LogAssert.Expect(
                    LogType.Error,
                    "[EliteEncounterDirector] Elite missing spawn table or spawn points");
                SetField(director, "beginOnRoomEnter", false);
                director.BeginEncounter();

                Assert.That(director.HasBegun, Is.True);
                Assert.That(director.IsDormant, Is.False);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void ClearSignal_CarriesTheShellId()
        {
            var roomGo = new GameObject("EliteShell");
            roomGo.SetActive(false);
            var bus = ScriptableObject.CreateInstance<ScriptableSignalBus>();
            var cleared = new List<RoomClearedSignal>();
            ((ISignalBus)bus).Subscribe<RoomClearedSignal>(cleared.Add);
            try
            {
                var room = roomGo.AddComponent<RoomModule>();
                room.Configure(RoomType.Elite, "FromShell");
                var directorGo = new GameObject("Elite");
                directorGo.transform.SetParent(roomGo.transform, false);
                var director = directorGo.AddComponent<EliteEncounterDirector>();
                SetField(director, "signalBus", bus);

                LogAssert.Expect(
                    LogType.Error,
                    "[EliteEncounterDirector] FromShell missing spawn table or spawn points");
                SetField(director, "beginOnRoomEnter", false);
                director.BeginEncounter();

                Assert.That(cleared, Has.Count.EqualTo(1));
                Assert.That(cleared[0].RoomId, Is.EqualTo("FromShell"));
                Assert.That(director.RoomId, Is.EqualTo("FromShell"));
            }
            finally
            {
                Object.DestroyImmediate(roomGo);
                Object.DestroyImmediate(bus);
            }
        }

        private static void SetField(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(
                fieldName,
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, fieldName);
            field.SetValue(target, value);
        }

        private static void Invoke(object target, string methodName)
        {
            var method = target.GetType().GetMethod(
                methodName,
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.That(method, Is.Not.Null, methodName);
            method.Invoke(target, null);
        }
    }
}
