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
        private readonly List<Object> plans = new();

        [TearDown]
        public void DestroyPlans()
        {
            for (var i = 0; i < this.plans.Count; i++)
            {
                if (this.plans[i] != null)
                {
                    Object.DestroyImmediate(this.plans[i]);
                }
            }

            this.plans.Clear();
        }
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
            spawn0.transform.rotation = Quaternion.Euler(0f, 90f, 0f);

            var spawn1 = new GameObject("Spawn_1");
            spawn1.transform.SetParent(root.transform, false);
            spawn1.transform.position = new Vector3(148f, 1f, 0f);
            spawn1.transform.rotation = Quaternion.Euler(0f, -90f, 0f);

            var spawn2 = new GameObject("Spawn_2");
            spawn2.transform.SetParent(root.transform, false);
            spawn2.transform.position = new Vector3(154f, 0f, 0f);

            var spawn3 = new GameObject("Spawn_3");
            spawn3.transform.SetParent(root.transform, false);
            spawn3.transform.position = new Vector3(160f, 2f, 0f);
            spawn3.transform.rotation = Quaternion.Euler(0f, 15f, 0f);

            try
            {
                var director = root.AddComponent<RoomWaveDirector>();
                SetPrivate(director, "startOnEnable", false);
                SetPrivate(director, "beginOnRoomEnter", false);
                SetPrivate(
                    director,
                    "spawnPoints",
                    new[] { spawn0.transform, spawn1.transform, spawn2.transform, spawn3.transform });
                UseChaffBudgets(director, enemyTemplate, 2);

                director.BeginEncounter();
                var spawnMethod = typeof(RoomWaveDirector).GetMethod(
                    "SpawnWave",
                    BindingFlags.Instance | BindingFlags.NonPublic);
                Assert.That(spawnMethod, Is.Not.Null);
                spawnMethod.Invoke(
                    director,
                    new object[]
                    {
                        new WaveDefinition
                        {
                            Count = 2,
                            Prefabs = new[] { enemyTemplate, enemyTemplate },
                        },
                    });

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
                AssertOnSpawnPoint(
                    spawned0,
                    spawn0.transform,
                    spawn1.transform,
                    spawn2.transform,
                    spawn3.transform);
                AssertOnSpawnPoint(
                    spawned1,
                    spawn0.transform,
                    spawn1.transform,
                    spawn2.transform,
                    spawn3.transform);
                Assert.That(spawned0.transform.position, Is.Not.EqualTo(spawned1.transform.position));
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

        [Test]
        public void SpawnWave_WhenWaveExceedsUseRatio_SpawnsAtMostSixtyPercent()
        {
            var cleanup = new List<GameObject>();
            var root = new GameObject("WaveSpawnUseRatio");
            root.SetActive(false);
            cleanup.Add(root);

            var enemyTemplate = new GameObject("EnemyTemplate");
            enemyTemplate.SetActive(false);
            cleanup.Add(enemyTemplate);
            enemyTemplate.AddComponent<HealthBehaviour>();

            const int pointCount = 10;
            var points = new Transform[pointCount];
            for (var i = 0; i < pointCount; i++)
            {
                var spawn = new GameObject($"Spawn_{i}");
                spawn.transform.SetParent(root.transform, false);
                spawn.transform.position = new Vector3(i * 3f, 0f, 0f);
                points[i] = spawn.transform;
            }

            try
            {
                var director = root.AddComponent<RoomWaveDirector>();
                SetPrivate(director, "startOnEnable", false);
                SetPrivate(director, "beginOnRoomEnter", false);
                SetPrivate(director, "telegraphSeconds", 0f);
                SetPrivate(director, "spawnPoints", points);
                UseChaffBudgets(director, enemyTemplate, 10);

                director.BeginEncounter();
                InvokeTick(director, 0f);

                var expected = WaveSpawnLayout.ResolveCount(10, pointCount);
                Assert.That(expected, Is.EqualTo(6));
                Assert.That(director.AliveCount, Is.EqualTo(expected));
                var seen = new List<Vector3>();
                for (var i = 0; i < pointCount; i++)
                {
                    var spawned = FindSpawned(root.scene, $"EnemyTemplate_W0_{i}");
                    if (i < expected)
                    {
                        Assert.That(spawned, Is.Not.Null, $"EnemyTemplate_W0_{i}");
                        cleanup.Add(spawned);
                        AssertOnSpawnPoint(spawned, points);
                        for (var s = 0; s < seen.Count; s++)
                        {
                            Assert.That(spawned.transform.position, Is.Not.EqualTo(seen[s]));
                        }

                        seen.Add(spawned.transform.position);
                    }
                    else
                    {
                        Assert.That(spawned, Is.Null, $"EnemyTemplate_W0_{i}");
                    }
                }
            }
            finally
            {
                for (var i = 0; i < cleanup.Count; i++)
                {
                    if (cleanup[i] != null)
                    {
                        UnityEngine.Object.DestroyImmediate(cleanup[i]);
                    }
                }
            }
        }

        [Test]
        public void SpawnWave_WhenWaveExceedsPoints_SpawnsOnePerPoint()
        {
            var cleanup = new List<GameObject>();
            var root = new GameObject("WaveSpawnShortfall");
            root.SetActive(false);
            cleanup.Add(root);

            var enemyTemplate = new GameObject("EnemyTemplate");
            enemyTemplate.SetActive(false);
            cleanup.Add(enemyTemplate);
            enemyTemplate.AddComponent<HealthBehaviour>();

            var spawn = new GameObject("Spawn_Only");
            spawn.transform.SetParent(root.transform, false);
            spawn.transform.position = new Vector3(4f, 1f, 2f);
            spawn.transform.rotation = Quaternion.Euler(0f, 45f, 0f);

            try
            {
                var director = root.AddComponent<RoomWaveDirector>();
                SetPrivate(director, "startOnEnable", false);
                SetPrivate(director, "beginOnRoomEnter", false);
                SetPrivate(director, "telegraphSeconds", 0f);
                SetPrivate(director, "spawnPoints", new[] { spawn.transform });
                UseChaffBudgets(director, enemyTemplate, 3);

                director.BeginEncounter();
                InvokeTick(director, 0f);

                Assert.That(director.AliveCount, Is.EqualTo(1));
                var spawned = FindSpawned(root.scene, "EnemyTemplate_W0_0");
                Assert.That(spawned, Is.Not.Null);
                cleanup.Add(spawned);
                Assert.That(FindSpawned(root.scene, "EnemyTemplate_W0_1"), Is.Null);
                AssertOnSpawnPoint(spawned, spawn.transform);
            }
            finally
            {
                for (var i = 0; i < cleanup.Count; i++)
                {
                    if (cleanup[i] != null)
                    {
                        UnityEngine.Object.DestroyImmediate(cleanup[i]);
                    }
                }
            }
        }

        [Test]
        public void SetWaveBudget_AfterOpen_KeepsThatWave_AndChangesTheNext()
        {
            var cleanup = new List<GameObject>();
            var root = new GameObject("BudgetDirector");
            root.SetActive(false);
            cleanup.Add(root);

            var enemyTemplate = new GameObject("EnemyTemplate");
            enemyTemplate.SetActive(false);
            cleanup.Add(enemyTemplate);
            enemyTemplate.AddComponent<HealthBehaviour>();

            const int pointCount = 10;
            var points = new Transform[pointCount];
            for (var i = 0; i < pointCount; i++)
            {
                var spawn = new GameObject($"Spawn_{i}");
                spawn.transform.SetParent(root.transform, false);
                spawn.transform.position = new Vector3(i * 3f, 0f, 0f);
                points[i] = spawn.transform;
            }

            try
            {
                var director = root.AddComponent<RoomWaveDirector>();
                SetPrivate(director, "startOnEnable", false);
                SetPrivate(director, "beginOnRoomEnter", false);
                SetPrivate(director, "telegraphSeconds", 0f);
                SetPrivate(director, "spawnPoints", points);
                UseChaffBudgets(director, enemyTemplate, 3, 5);

                director.BeginEncounter();
                director.SetWaveBudget(0, 9);
                director.SetWaveBudget(1, 1);
                InvokeTick(director, 0f);

                Assert.That(director.AliveCount, Is.EqualTo(3));
                for (var i = 0; i < 3; i++)
                {
                    var spawned = FindSpawned(root.scene, $"EnemyTemplate_W0_{i}");
                    Assert.That(spawned, Is.Not.Null, $"EnemyTemplate_W0_{i}");
                    cleanup.Add(spawned);
                    director.WaveState.NotifyEnemyDied();
                }

                InvokeTick(director, 0f);
                Assert.That(director.AliveCount, Is.EqualTo(1));
                var next = FindSpawned(root.scene, "EnemyTemplate_W1_0");
                Assert.That(next, Is.Not.Null);
                cleanup.Add(next);
                Assert.That(FindSpawned(root.scene, "EnemyTemplate_W1_1"), Is.Null);
            }
            finally
            {
                for (var i = 0; i < cleanup.Count; i++)
                {
                    if (cleanup[i] != null)
                    {
                        UnityEngine.Object.DestroyImmediate(cleanup[i]);
                    }
                }
            }
        }

        private static void AssertOnSpawnPoint(GameObject enemy, params Transform[] points)
        {
            Transform match = null;
            for (var i = 0; i < points.Length; i++)
            {
                var expected = points[i].position;
                expected.y += WaveSpawnLayout.DefaultSpawnLift;
                if (Vector3.Distance(enemy.transform.position, expected) < 0.001f)
                {
                    match = points[i];
                    break;
                }
            }

            Assert.That(match, Is.Not.Null, $"Enemy at {enemy.transform.position} did not land on a spawn point.");
            Assert.That(Quaternion.Angle(enemy.transform.rotation, match.rotation), Is.LessThan(0.01f));
        }

        private static GameObject FindSpawned(UnityEngine.SceneManagement.Scene scene, string objectName)
        {
            var roots = scene.GetRootGameObjects();
            for (var i = 0; i < roots.Length; i++)
            {
                if (roots[i].name == objectName)
                {
                    return roots[i];
                }
            }

            return null;
        }

        private static void InvokeTick(RoomWaveDirector director, float deltaTime)
        {
            var method = typeof(RoomWaveDirector).GetMethod(
                "TickEncounter",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(method, Is.Not.Null);
            method.Invoke(director, new object[] { deltaTime });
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

        [Test]
        public void LastWave_SpendsTheRemainingWallet_UpToTheSpawnCap()
        {
            var cleanup = new List<GameObject>();
            var root = new GameObject("RemainderDirector");
            root.SetActive(false);
            cleanup.Add(root);

            var enemyTemplate = new GameObject("EnemyTemplate");
            enemyTemplate.SetActive(false);
            cleanup.Add(enemyTemplate);
            enemyTemplate.AddComponent<HealthBehaviour>();

            const int pointCount = 40;
            var points = new Transform[pointCount];
            for (var i = 0; i < pointCount; i++)
            {
                var spawn = new GameObject($"Spawn_{i}");
                spawn.transform.SetParent(root.transform, false);
                spawn.transform.position = new Vector3(i * 3f, 0f, 0f);
                points[i] = spawn.transform;
            }

            try
            {
                var director = root.AddComponent<RoomWaveDirector>();
                SetPrivate(director, "startOnEnable", false);
                SetPrivate(director, "beginOnRoomEnter", false);
                SetPrivate(director, "telegraphSeconds", 0f);
                SetPrivate(director, "spawnPoints", points);
                var table = ScriptableObject.CreateInstance<SpawnTable>();
                SetPrivate(
                    table,
                    "entries",
                    new[] { new SpawnTableEntry { Prefab = enemyTemplate, Cost = 1, Priority = 1 } });
                var plan = ScriptableObject.CreateInstance<EncounterPlan>();
                SetPrivate(
                    plan,
                    "waves",
                    new[]
                    {
                        new EncounterWave { Budget = 4 },
                        new EncounterWave { SpendRemainder = true },
                    });
                SetPrivate(director, "spawnTable", table);
                SetPrivate(director, "encounterPlan", plan);
                this.plans.Add(table);
                this.plans.Add(plan);

                director.BeginEncounter();
                InvokeTick(director, 0f);

                Assert.That(director.AliveCount, Is.EqualTo(4));
                var opening = new EncounterBudgetDebugSnapshot();
                director.CopyBudgetDebug(opening);
                Assert.That(opening.WalletCurrent, Is.EqualTo(EncounterBudget.DefaultCeiling - 4));
                Assert.That(opening.RemainderWaves[1], Is.True);

                for (var i = 0; i < 4; i++)
                {
                    var spawned = FindSpawned(root.scene, $"EnemyTemplate_W0_{i}");
                    Assert.That(spawned, Is.Not.Null, $"EnemyTemplate_W0_{i}");
                    cleanup.Add(spawned);
                    director.WaveState.NotifyEnemyDied();
                }

                InvokeTick(director, 0f);

                var cap = WaveSpawnLayout.ResolveCount(int.MaxValue, pointCount);
                Assert.That(cap, Is.EqualTo(24));
                Assert.That(director.AliveCount, Is.EqualTo(cap));
                var closed = new EncounterBudgetDebugSnapshot();
                director.CopyBudgetDebug(closed);
                Assert.That(closed.WalletCurrent, Is.EqualTo(0));
                for (var i = 0; i < cap; i++)
                {
                    var spawned = FindSpawned(root.scene, $"EnemyTemplate_W1_{i}");
                    Assert.That(spawned, Is.Not.Null, $"EnemyTemplate_W1_{i}");
                    cleanup.Add(spawned);
                }
            }
            finally
            {
                for (var i = 0; i < cleanup.Count; i++)
                {
                    if (cleanup[i] != null)
                    {
                        UnityEngine.Object.DestroyImmediate(cleanup[i]);
                    }
                }
            }
        }

        [Test]
        public void SetWaveBudget_ReplacesARemainderWaveWithAFixedCeiling()
        {
            var cleanup = new List<GameObject>();
            var root = new GameObject("OverrideRemainder");
            root.SetActive(false);
            cleanup.Add(root);

            var enemyTemplate = new GameObject("EnemyTemplate");
            enemyTemplate.SetActive(false);
            cleanup.Add(enemyTemplate);
            enemyTemplate.AddComponent<HealthBehaviour>();

            const int pointCount = 10;
            var points = new Transform[pointCount];
            for (var i = 0; i < pointCount; i++)
            {
                var spawn = new GameObject($"Spawn_{i}");
                spawn.transform.SetParent(root.transform, false);
                spawn.transform.position = new Vector3(i * 3f, 0f, 0f);
                points[i] = spawn.transform;
            }

            try
            {
                var director = root.AddComponent<RoomWaveDirector>();
                SetPrivate(director, "startOnEnable", false);
                SetPrivate(director, "beginOnRoomEnter", false);
                SetPrivate(director, "telegraphSeconds", 0f);
                SetPrivate(director, "spawnPoints", points);
                var table = ScriptableObject.CreateInstance<SpawnTable>();
                SetPrivate(
                    table,
                    "entries",
                    new[] { new SpawnTableEntry { Prefab = enemyTemplate, Cost = 1, Priority = 1 } });
                var plan = ScriptableObject.CreateInstance<EncounterPlan>();
                SetPrivate(plan, "waves", new[] { new EncounterWave { SpendRemainder = true } });
                SetPrivate(director, "spawnTable", table);
                SetPrivate(director, "encounterPlan", plan);
                this.plans.Add(table);
                this.plans.Add(plan);

                director.SetWaveBudget(0, 2);
                director.BeginEncounter();
                InvokeTick(director, 0f);

                Assert.That(director.AliveCount, Is.EqualTo(2));
                var snapshot = new EncounterBudgetDebugSnapshot();
                director.CopyBudgetDebug(snapshot);
                Assert.That(snapshot.WalletCurrent, Is.EqualTo(EncounterBudget.DefaultCeiling - 2));
                Assert.That(snapshot.RemainderWaves[0], Is.False);
                Assert.That(EncounterBudgetDebug.Format(snapshot), Does.Contain("budgets [2]"));
            }
            finally
            {
                for (var i = 0; i < cleanup.Count; i++)
                {
                    if (cleanup[i] != null)
                    {
                        UnityEngine.Object.DestroyImmediate(cleanup[i]);
                    }
                }
            }
        }

        private void UseChaffBudgets(RoomWaveDirector director, GameObject prefab, params int[] budgets)
        {
            var table = ScriptableObject.CreateInstance<SpawnTable>();
            SetPrivate(
                table,
                "entries",
                new[] { new SpawnTableEntry { Prefab = prefab, Cost = 1, Priority = 1 } });
            var plan = ScriptableObject.CreateInstance<EncounterPlan>();
            var waves = new EncounterWave[budgets.Length];
            for (var i = 0; i < budgets.Length; i++)
            {
                waves[i] = new EncounterWave { Budget = budgets[i] };
            }

            SetPrivate(plan, "waves", waves);
            SetPrivate(director, "spawnTable", table);
            SetPrivate(director, "encounterPlan", plan);
            this.plans.Add(table);
            this.plans.Add(plan);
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
