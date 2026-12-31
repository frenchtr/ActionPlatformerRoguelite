using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Core;
using TravisRFrench.ActionPlatformerRoguelite.Infrastructure.Core;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.ActionPlatformerRoguelite.Application.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.StartingWeapons;
using Unity.Behavior;
using UnityEngine;
using UnityEngine.SceneManagement;
using TravisRFrench.ActionPlatformerRoguelite.Application.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Content.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms;
using RoomModule = TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms.Room;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters.Tests.EditMode
{
    public class RoomWaveArrivalTests
    {
        private const string EnemyName = "ArrivalEnemy";

        private readonly List<Object> owned = new();
        private GameObject player;

        [SetUp]
        public void SetUp()
        {
            EncounterBudgetHost.Shared?.Fill();
            this.player = new GameObject("ArrivalPlayer");
            this.player.tag = "Player";
            var capsule = this.player.AddComponent<CapsuleCollider>();
            capsule.radius = 0.5f;
            capsule.height = 2f;
            capsule.center = new Vector3(0f, 1f, 0f);
            this.PlacePlayer(new Vector3(-80f, 0f, 0f));
        }

        [TearDown]
        public void TearDown()
        {
            this.DestroyNamedRoots(EnemyName);
            for (var i = this.owned.Count - 1; i >= 0; i--)
            {
                if (this.owned[i] != null)
                {
                    Object.DestroyImmediate(this.owned[i]);
                }
            }

            this.owned.Clear();
            if (this.player != null)
            {
                Object.DestroyImmediate(this.player);
            }

            HordeBudgetPace.Reset();
        }

        [Test]
        public void GateUnlockOutside_SpawnsIdle_EnterEnablesAiOnce()
        {
            var fight = this.CreateFight(startOnEnable: false, beginOnRoomEnter: true);

            fight.Room.UnlockInhabitants();
            Tick(fight.Director);

            var started = fight.Director.WaveState;
            Assert.That(fight.Director.HasBegun, Is.True);
            Assert.That(started, Is.Not.Null);
            Assert.That(fight.Director.AliveCount, Is.GreaterThan(0));
            Assert.That(CountNamed(fight.Root.scene, EnemyName + "_W0_0"), Is.EqualTo(1));
            var agent = Agent(fight.Root.scene, EnemyName + "_W0_0");
            Assert.That(agent.enabled, Is.False);
            Assert.That(agent.gameObject.activeSelf, Is.True);

            this.PlacePlayer(fight.Root.transform.position);
            Poll(fight.Enter);
            var alive = fight.Director.AliveCount;

            Assert.That(fight.Director.WaveState, Is.SameAs(started));
            Assert.That(agent.enabled, Is.True);
            Assert.That(alive, Is.GreaterThan(0));
            Assert.That(CountNamed(fight.Root.scene, EnemyName + "_W0_0"), Is.EqualTo(1));

            this.PlacePlayer(new Vector3(-80f, 0f, 0f));
            Poll(fight.Enter);
            this.PlacePlayer(fight.Root.transform.position);
            Poll(fight.Enter);
            Tick(fight.Director);

            Assert.That(fight.Director.WaveState, Is.SameAs(started));
            Assert.That(fight.Director.AliveCount, Is.EqualTo(alive));
            Assert.That(agent.enabled, Is.True);
            Assert.That(CountNamed(fight.Root.scene, EnemyName + "_W0_0"), Is.EqualTo(1));
        }

        [Test]
        public void UnlockWhilePlayerIsAlreadyInside_SpawnsWithAi()
        {
            var fight = this.CreateFight(startOnEnable: false, beginOnRoomEnter: true);
            this.PlacePlayer(fight.Root.transform.position);

            fight.Room.UnlockInhabitants();

            Assert.That(fight.Director.WaveState, Is.Not.Null);
            Tick(fight.Director);
            Assert.That(fight.Director.AliveCount, Is.GreaterThan(0));
            Assert.That(CountNamed(fight.Root.scene, EnemyName + "_W0_0"), Is.EqualTo(1));
            Assert.That(Agent(fight.Root.scene, EnemyName + "_W0_0").enabled, Is.True);
        }

        [Test]
        public void PresencePoll_EnablesAiWithoutTriggerEntered()
        {
            var fight = this.CreateFight(startOnEnable: false, beginOnRoomEnter: true);

            fight.Room.UnlockInhabitants();
            Tick(fight.Director);

            var agent = Agent(fight.Root.scene, EnemyName + "_W0_0");
            Assert.That(agent.enabled, Is.False);

            // Player is inside the enter volume, but Trigger.FixedUpdate never ran —
            // dense kitbash volumes can miss Entered the same way.
            this.PlacePlayer(fight.Root.transform.position);
            Tick(fight.Director);

            Assert.That(agent.enabled, Is.True);
        }

        [Test]
        public void EnterWhileLocked_DoesNotStartWaves()
        {
            var fight = this.CreateFight(startOnEnable: false, beginOnRoomEnter: true);
            this.PlacePlayer(fight.Root.transform.position);
            Poll(fight.Enter);
            Tick(fight.Director);

            Assert.That(fight.Director.HasBegun, Is.False);
            Assert.That(fight.Director.WaveState, Is.Null);
            Assert.That(fight.Director.AliveCount, Is.EqualTo(0));
            Assert.That(CountNamed(fight.Root.scene, EnemyName + "_W0_0"), Is.EqualTo(0));
        }

        [Test]
        public void StartOnEnable_StartsWhileThePlayerIsOutside()
        {
            var fight = this.CreateFight(startOnEnable: true, beginOnRoomEnter: true);

            Assert.That(fight.Director.HasBegun, Is.True);
            Assert.That(fight.Director.WaveState, Is.Not.Null);
            Tick(fight.Director);
            Assert.That(fight.Director.AliveCount, Is.GreaterThan(0));
            Assert.That(CountNamed(fight.Root.scene, EnemyName + "_W0_0"), Is.EqualTo(1));
            Assert.That(Agent(fight.Root.scene, EnemyName + "_W0_0").enabled, Is.True);
        }

        [Test]
        public void BeginOnRoomEnterFalse_StartsOnArmWhileThePlayerIsOutside()
        {
            var fight = this.CreateFight(startOnEnable: false, beginOnRoomEnter: false);

            Assert.That(fight.Director.HasBegun, Is.False);
            fight.Director.BeginEncounter();

            Assert.That(fight.Director.WaveState, Is.Not.Null);
            Tick(fight.Director);
            Assert.That(fight.Director.AliveCount, Is.GreaterThan(0));
            Assert.That(CountNamed(fight.Root.scene, EnemyName + "_W0_0"), Is.EqualTo(1));
            Assert.That(Agent(fight.Root.scene, EnemyName + "_W0_0").enabled, Is.True);
        }

        private Fight CreateFight(bool startOnEnable, bool beginOnRoomEnter)
        {
            var root = new GameObject("ArrivalRoom");
            root.SetActive(false);
            root.transform.position = new Vector3(240f, 0f, 0f);
            this.owned.Add(root);

            var enterGo = new GameObject("EnterTrigger");
            enterGo.transform.SetParent(root.transform, false);
            var box = enterGo.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(20f, 8f, 8f);
            var enter = enterGo.AddComponent<Trigger>();

            var spawn = new GameObject("Spawn");
            spawn.transform.SetParent(root.transform, false);

            var enemy = new GameObject(EnemyName);
            enemy.SetActive(false);
            enemy.transform.SetParent(root.transform, false);
            enemy.AddComponent<HealthBehaviour>();
            enemy.AddComponent<BehaviorGraphAgent>();
            enemy.SetActive(true);

            var room = root.AddComponent<RoomModule>();
            room.Configure(TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms.RoomType.Horde, "ArrivalHorde");
            Set(room, "enterTrigger", enter);

            var directorGo = new GameObject("WaveDirector");
            directorGo.transform.SetParent(root.transform, false);
            var director = directorGo.AddComponent<RoomWaveDirector>();
            Set(director, "room", room);
            Set(director, "startOnEnable", startOnEnable);
            Set(director, "beginOnRoomEnter", beginOnRoomEnter);
            Set(director, "telegraphSeconds", 0f);
            Set(director, "spawnPoints", new[] { spawn.transform });
            this.UseSlash(director, enemy);

            root.SetActive(true);
            Invoke(enter, "Awake");
            Invoke(room, "Awake");
            Invoke(room, "OnEnable");
            Invoke(director, "Awake");
            Invoke(director, "OnEnable");
            return new Fight
            {
                Root = root,
                Room = room,
                Director = director,
                Enter = enter,
            };
        }

        private void UseSlash(RoomWaveDirector director, GameObject prefab)
        {
            var table = ScriptableObject.CreateInstance<SpawnTable>();
            Set(table, "entries", new[] { new SpawnTableEntry { Prefab = prefab, Cost = 1, Priority = 1 } });
            var formation = ScriptableObject.CreateInstance<Formation>();
            Set(formation, "members", new[] { new FormationMember { Prefab = prefab, Ratio = 1 } });
            Set(director, "spawnTable", table);
            Set(director, "formations", new[] { formation });
            Set(director, "maximumBudget", 1);
            this.owned.Add(table);
            this.owned.Add(formation);
        }

        private void PlacePlayer(Vector3 position)
        {
            this.player.transform.position = position;
            Physics.SyncTransforms();
        }

        private void DestroyNamedRoots(string prefix)
        {
            var scene = this.player != null ? this.player.scene : default;
            if (!scene.IsValid())
            {
                return;
            }

            var roots = scene.GetRootGameObjects();
            for (var i = 0; i < roots.Length; i++)
            {
                var root = roots[i];
                if (root != null && root.name.StartsWith(prefix, System.StringComparison.Ordinal))
                {
                    Object.DestroyImmediate(root);
                }
            }
        }

        private static BehaviorGraphAgent Agent(Scene scene, string objectName)
        {
            GameObject spawned = null;
            var roots = scene.GetRootGameObjects();
            for (var i = 0; i < roots.Length; i++)
            {
                if (roots[i] != null && roots[i].name == objectName)
                {
                    spawned = roots[i];
                    break;
                }
            }

            Assert.That(spawned, Is.Not.Null, objectName);
            var agent = spawned.GetComponent<BehaviorGraphAgent>();
            Assert.That(agent, Is.Not.Null, objectName);
            return agent;
        }

        private static int CountNamed(Scene scene, string objectName)
        {
            var count = 0;
            var roots = scene.GetRootGameObjects();
            for (var i = 0; i < roots.Length; i++)
            {
                if (roots[i] != null && roots[i].name == objectName)
                {
                    count++;
                }
            }

            return count;
        }

        private static void Invoke(object target, string methodName)
        {
            var method = target.GetType().GetMethod(
                methodName,
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.That(method, Is.Not.Null, methodName);
            method.Invoke(target, null);
        }

        private static void Tick(RoomWaveDirector director)
        {
            var method = typeof(RoomWaveDirector).GetMethod(
                "TickEncounter",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(method, Is.Not.Null);
            method.Invoke(director, new object[] { 0f });
        }

        private static void Poll(Trigger trigger)
        {
            var method = typeof(Trigger).GetMethod(
                "FixedUpdate",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(method, Is.Not.Null);
            method.Invoke(trigger, null);
        }

        private static void Set(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, fieldName);
            field.SetValue(target, value);
        }

        private sealed class Fight
        {
            public GameObject Root;
            public RoomModule Room;
            public RoomWaveDirector Director;
            public Trigger Enter;
        }
    }
}
