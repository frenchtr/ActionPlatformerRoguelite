using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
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

        [Test]
        public void SpawnWave_SyncsSpawnedEnemyMotorInitialTickPosition_ToSpawnPoint()
        {
            var cleanup = new List<GameObject>();
            var root = new GameObject("WaveSpawnSyncTest");
            cleanup.Add(root);

            var enemyTemplate = new GameObject("EnemyTemplate");
            enemyTemplate.SetActive(false);
            cleanup.Add(enemyTemplate);
            enemyTemplate.AddComponent<HealthBehaviour>();
            enemyTemplate.AddComponent<CharacterMovementController>();

            var spawn0 = new GameObject("Spawn_0");
            spawn0.transform.SetParent(root.transform, false);
            spawn0.transform.position = new Vector3(142f, 0f, 0f);

            var spawn1 = new GameObject("Spawn_1");
            spawn1.transform.SetParent(root.transform, false);
            spawn1.transform.position = new Vector3(148f, 0f, 0f);

            try
            {
                var director = root.AddComponent<RoomWaveDirector>();
                SetPrivate(director, "startOnEnable", false);
                SetPrivate(director, "beginOnRoomEnter", false);
                SetPrivate(director, "enemyPrefab", enemyTemplate);
                SetPrivate(director, "spawnPoints", new[] { spawn0.transform, spawn1.transform });
                SetPrivate(director, "waves", new[] { new WaveDefinition { Count = 2, DelayBeforeSpawn = 0f } });

                director.BeginEncounter();
                var spawnMethod = typeof(RoomWaveDirector).GetMethod(
                    "SpawnWave",
                    BindingFlags.Instance | BindingFlags.NonPublic);
                Assert.That(spawnMethod, Is.Not.Null);
                spawnMethod.Invoke(director, new object[] { new WaveDefinition { Count = 2, DelayBeforeSpawn = 0f } });

                var roots = root.scene.GetRootGameObjects();
                GameObject spawned0 = null;
                GameObject spawned1 = null;
                for (var i = 0; i < roots.Length; i++)
                {
                    if (roots[i].name == "EnemyTemplate_W0_0")
                    {
                        spawned0 = roots[i];
                    }
                    else if (roots[i].name == "EnemyTemplate_W0_1")
                    {
                        spawned1 = roots[i];
                    }
                }

                if (spawned0 != null)
                {
                    cleanup.Add(spawned0);
                }

                if (spawned1 != null)
                {
                    cleanup.Add(spawned1);
                }

                Assert.That(spawned0, Is.Not.Null);
                Assert.That(spawned1, Is.Not.Null);

                AssertMotorInitialTickMatchesTransform(spawned0);
                AssertMotorInitialTickMatchesTransform(spawned1);
            }
            finally
            {
                for (var i = 0; i < cleanup.Count; i++)
                {
                    if (cleanup[i] != null)
                    {
                        Object.DestroyImmediate(cleanup[i]);
                    }
                }
            }
        }

        private static void AssertMotorInitialTickMatchesTransform(GameObject enemy)
        {
            MonoBehaviour motor = null;
            var behaviours = enemy.GetComponents<MonoBehaviour>();
            for (var i = 0; i < behaviours.Length; i++)
            {
                if (behaviours[i] != null && behaviours[i].GetType().Name == "KinematicCharacterMotor")
                {
                    motor = behaviours[i];
                    break;
                }
            }

            Assert.That(motor, Is.Not.Null);
            var posField = motor.GetType().GetField("InitialTickPosition", BindingFlags.Instance | BindingFlags.Public);
            Assert.That(posField, Is.Not.Null);

            var initialTickPos = (Vector3)posField.GetValue(motor);
            Assert.That(initialTickPos, Is.EqualTo(enemy.transform.position).Within(0.001f));
            Assert.That(initialTickPos.x, Is.GreaterThan(140f));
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
