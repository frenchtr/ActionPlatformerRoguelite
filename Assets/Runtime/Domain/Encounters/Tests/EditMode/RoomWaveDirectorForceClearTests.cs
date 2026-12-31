using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms;
using TravisRFrench.ActionPlatformerRoguelite.Application.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.StartingWeapons;
using TravisRFrench.Signals;
using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Application.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Content.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters;
using RoomModule = TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms.Room;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters.Tests.EditMode
{
    public class RoomWaveDirectorForceClearTests
    {
        [TearDown]
        public void ResetPace()
        {
            HordeBudgetPace.Reset();
        }

        [Test]
        public void DebugForceClear_PublishesOnce_WhenEndlessSuppressesTheRealClear()
        {
            var roomGo = new GameObject("EndlessHorde");
            roomGo.SetActive(false);
            var bus = ScriptableObject.CreateInstance<ScriptableSignalBus>();
            var cleared = new List<RoomClearedSignal>();
            ((ISignalBus)bus).Subscribe<RoomClearedSignal>(cleared.Add);
            var enemy = new GameObject("EnemyTemplate");
            enemy.SetActive(false);
            var table = ScriptableObject.CreateInstance<SpawnTable>();
            var formation = ScriptableObject.CreateInstance<Formation>();
            try
            {
                var room = roomGo.AddComponent<RoomModule>();
                room.Configure(RoomType.Horde, "EndlessHorde");
                var directorGo = new GameObject("WaveDirector");
                directorGo.transform.SetParent(roomGo.transform, false);
                var director = directorGo.AddComponent<RoomWaveDirector>();
                Set(director, "startOnEnable", false);
                Set(director, "beginOnRoomEnter", false);
                Set(director, "endlessMode", true);
                Set(director, "telegraphSeconds", 0f);
                Set(director, "signalBus", bus);
                Set(director, "spawnPoints", SpawnPoints(directorGo.transform, 8));
                Set(table, "entries", new[]
                {
                    new SpawnTableEntry { Prefab = enemy, Cost = 1, Priority = 1 },
                });
                Set(formation, "members", new[]
                {
                    new FormationMember { Prefab = enemy, Ratio = 1 },
                });
                Set(director, "spawnTable", table);
                Set(director, "formations", new[] { formation });
                Set(director, "maximumBudget", 4);

                Invoke(director, "Awake");
                Invoke(director, "OnEnable");

                Assert.That(director.IsDormant, Is.True);
                Assert.That(director.DebugForceClear(), Does.Contain("Cleared horde 'EndlessHorde'"));
                Assert.That(director.IsCleared, Is.True);
                Assert.That(director.EndlessMode, Is.True);
                Assert.That(cleared, Has.Count.EqualTo(1));
                Assert.That(cleared[0].RoomId, Is.EqualTo("EndlessHorde"));
                Assert.That(cleared[0].SuppressClearFanfare, Is.False);

                Invoke(director, "Update");
                Assert.That(director.AliveCount, Is.EqualTo(0));
                Assert.That(director.DebugForceClear(), Does.Contain("already cleared"));
                Assert.That(cleared, Has.Count.EqualTo(1));
            }
            finally
            {
                Object.DestroyImmediate(roomGo);
                Object.DestroyImmediate(enemy);
                Object.DestroyImmediate(bus);
                Object.DestroyImmediate(table);
                Object.DestroyImmediate(formation);
            }
        }

        private static Transform[] SpawnPoints(Transform parent, int count)
        {
            var points = new Transform[count];
            for (var i = 0; i < count; i++)
            {
                var spawn = new GameObject($"Spawn_{i}");
                spawn.transform.SetParent(parent, false);
                spawn.transform.position = new Vector3(i * 3f, 0f, 0f);
                points[i] = spawn.transform;
            }

            return points;
        }

        private static void Set(object target, string fieldName, object value)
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
