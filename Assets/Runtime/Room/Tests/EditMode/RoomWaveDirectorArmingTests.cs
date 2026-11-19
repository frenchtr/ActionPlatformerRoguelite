using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using RoomModule = TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms.Room;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Room.Tests.EditMode
{
    public class RoomWaveDirectorArmingTests
    {
        [Test]
        public void StartOnEnable_BeginsEncounterImmediately()
        {
            var go = new GameObject("WaveDirector_StartOnEnable");
            go.SetActive(false);
            try
            {
                var director = go.AddComponent<RoomWaveDirector>();
                SetPrivate(director, "startOnEnable", true);
                SetPrivate(director, "beginOnRoomEnter", false);

                InvokeUnityMessage(director, "OnEnable");

                Assert.That(director.HasBegun, Is.True);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void BeginOnRoomEnter_DoesNotBeginUntilBeginEncounter()
        {
            var roomGo = new GameObject("HordeRoom");
            roomGo.SetActive(false);
            try
            {
                var room = roomGo.AddComponent<RoomModule>();
                var directorGo = new GameObject("WaveDirector_EnterGate");
                directorGo.transform.SetParent(roomGo.transform, false);
                var director = directorGo.AddComponent<RoomWaveDirector>();
                SetPrivate(director, "room", room);
                SetPrivate(director, "startOnEnable", false);
                SetPrivate(director, "beginOnRoomEnter", true);

                InvokeUnityMessage(director, "OnEnable");

                Assert.That(director.HasBegun, Is.False);
                Assert.That(director.IsDormant, Is.True);

                director.Wake();
                Assert.That(director.HasBegun, Is.True);
                Assert.That(director.IsDormant, Is.False);

                // Second call is a no-op (idempotent arming).
                director.BeginEncounter();
                Assert.That(director.HasBegun, Is.True);
            }
            finally
            {
                Object.DestroyImmediate(roomGo);
            }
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
    }
}
