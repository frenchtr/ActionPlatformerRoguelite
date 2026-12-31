using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Application.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Content.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Encounters;
using UnityEngine;
using UnityEngine.TestTools;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms;
using RoomModule = TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms.Room;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms.Tests.EditMode
{
    public class RoomDormancyTests
    {
        [Test]
        public void UnlockInhabitants_WakesDormantWaveDirector()
        {
            var roomGo = new GameObject("HordeRoom");
            roomGo.SetActive(false);
            try
            {
                var room = roomGo.AddComponent<RoomModule>();
                var directorGo = new GameObject("WaveDirector");
                directorGo.transform.SetParent(roomGo.transform, false);
                var director = directorGo.AddComponent<RoomWaveDirector>();
                SetPrivate(director, "room", room);
                SetPrivate(director, "startOnEnable", false);
                SetPrivate(director, "beginOnRoomEnter", true);

                roomGo.SetActive(true);
                InvokeUnityMessage(director, "OnEnable");

                Assert.That(room.InhabitantsUnlocked, Is.False);
                Assert.That(director.IsDormant, Is.True);
                Assert.That(director.HasBegun, Is.False);

                LogAssert.Expect(LogType.Error, "[RoomWaveDirector] FirstArena missing formation");
                room.UnlockInhabitants();

                Assert.That(room.InhabitantsUnlocked, Is.True);
                Assert.That(director.IsDormant, Is.False);
                Assert.That(director.HasBegun, Is.True);

                room.UnlockInhabitants();
                Assert.That(director.HasBegun, Is.True);
            }
            finally
            {
                Object.DestroyImmediate(roomGo);
            }
        }

        [Test]
        public void BeginOnRoomEnter_StaysDormantUntilUnlocked()
        {
            var roomGo = new GameObject("EliteRoom");
            roomGo.SetActive(false);
            try
            {
                var room = roomGo.AddComponent<RoomModule>();
                var directorGo = new GameObject("WaveDirector_Locked");
                directorGo.transform.SetParent(roomGo.transform, false);
                var director = directorGo.AddComponent<RoomWaveDirector>();
                SetPrivate(director, "room", room);
                SetPrivate(director, "startOnEnable", false);
                SetPrivate(director, "beginOnRoomEnter", true);

                InvokeUnityMessage(director, "OnEnable");
                InvokePrivate(director, "OnRoomPlayerEntered", room);

                Assert.That(director.HasBegun, Is.False, "Room enter must not wake locked inhabitants.");

                LogAssert.Expect(LogType.Error, "[RoomWaveDirector] FirstArena missing formation");
                room.UnlockInhabitants();
                Assert.That(director.HasBegun, Is.True);
            }
            finally
            {
                Object.DestroyImmediate(roomGo);
            }
        }

        [Test]
        public void RoomDormancy_WakeEncounters_IgnoresMissingRoot()
        {
            Assert.DoesNotThrow(() => RoomDormancy.WakeEncounters((Component)null));
            Assert.DoesNotThrow(() => RoomDormancy.WakeEncounters((GameObject)null));
        }

        private static void SetPrivate(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(
                fieldName,
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, $"Missing field '{fieldName}'");
            field.SetValue(target, value);
        }

        private static void InvokeUnityMessage(object target, string methodName)
        {
            var method = target.GetType().GetMethod(
                methodName,
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.That(method, Is.Not.Null, $"Missing method '{methodName}'");
            method.Invoke(target, null);
        }

        private static void InvokePrivate(object target, string methodName, params object[] args)
        {
            var method = target.GetType().GetMethod(
                methodName,
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.That(method, Is.Not.Null, $"Missing method '{methodName}'");
            method.Invoke(target, args);
        }
    }
}
