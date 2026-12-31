using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Application.Encounters.Elite;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters.Elite;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Encounters.Elite;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Experience;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.ActionPlatformerRoguelite.Application.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Content.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Application.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Content.Stats;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Stats;
using TravisRFrench.Signals;
using UnityEngine;
using UnityEngine.TestTools;
using TravisRFrench.ActionPlatformerRoguelite.Application.Homes;
using TravisRFrench.ActionPlatformerRoguelite.Content.Homes;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Homes;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.PlayMode
{
    public class EliteEncounterClearPlayModeTests
    {
        [UnityTest]
        public IEnumerator EliteEncounter_Clear_PublishesRoomCleared_AndPushesOffering_WithoutEndingRun()
        {
            EncounterBudgetHost.Shared?.Fill();
            var busAsset = ScriptableObject.CreateInstance<ScriptableSignalBus>();
            var bus = (ISignalBus)busAsset;
            var cleared = new List<RoomClearedSignal>();
            var ended = new List<RunEndedSignal>();
            bus.Subscribe<RoomClearedSignal>(cleared.Add);
            bus.Subscribe<RunEndedSignal>(ended.Add);

            var playerGo = new GameObject("Player");
            var playerHealth = playerGo.AddComponent<HealthBehaviour>();
            // HealthBehaviour creates Health in Awake using serialized signalBus — inject via reflection after.
            yield return null;

            var wallet = ScriptableObject.CreateInstance<MetaCurrencyWallet>();
            using var tracker = new RunEndTracker(
                new FakeHasHealth(bus, 50f),
                new FakeHasExperience(1),
                bus,
                wallet,
                startTimeOverride: 0f);

            var offered = 0;
            using var flow = new EliteClearFlow(bus, tracker, () => offered++);

            var elitePrefab = new GameObject("ElitePrefab");
            elitePrefab.AddComponent<HealthBehaviour>();
            elitePrefab.AddComponent<EliteMarker>();
            elitePrefab.SetActive(false);

            var escortPrefab = new GameObject("EscortPrefab");
            escortPrefab.AddComponent<HealthBehaviour>();
            escortPrefab.SetActive(false);

            var root = new GameObject("EliteEncounter");
            root.SetActive(false);
            var shell = root.AddComponent<TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms.Room>();
            shell.Configure(
                TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms.RoomType.Elite,
                EliteEncounterDirector.DefaultRoomId);
            var eliteSpawn = new GameObject("EliteSpawn").transform;
            eliteSpawn.SetParent(root.transform);
            var escort0 = new GameObject("Escort0").transform;
            escort0.SetParent(root.transform);
            escort0.localPosition = new Vector3(-2f, 0f, 0f);
            var escort1 = new GameObject("Escort1").transform;
            escort1.SetParent(root.transform);
            escort1.localPosition = new Vector3(2f, 0f, 0f);
            var spare0 = new GameObject("Spare0").transform;
            spare0.SetParent(root.transform);
            spare0.localPosition = new Vector3(-4f, 0f, 0f);
            var spare1 = new GameObject("Spare1").transform;
            spare1.SetParent(root.transform);
            spare1.localPosition = new Vector3(4f, 0f, 0f);

            var table = ScriptableObject.CreateInstance<SpawnTable>();
            SetField(
                table,
                "entries",
                new[]
                {
                    new SpawnTableEntry
                    {
                        Prefab = escortPrefab,
                        Cost = 1,
                        Priority = 1,
                    },
                    new SpawnTableEntry
                    {
                        Prefab = elitePrefab,
                        Cost = 4,
                        Priority = 0,
                    },
                });
            var slash = ScriptableObject.CreateInstance<Formation>();
            SetField(slash, "members", new[]
            {
                new FormationMember { Prefab = escortPrefab, Ratio = 1 },
            });
            var eliteFormation = ScriptableObject.CreateInstance<Formation>();
            SetField(eliteFormation, "members", new[]
            {
                new FormationMember { Prefab = elitePrefab, Required = true, Ratio = 1 },
                new FormationMember { Prefab = escortPrefab, Ratio = 1 },
            });

            var director = root.AddComponent<EliteEncounterDirector>();
            SetField(director, "spawnTable", table);
            SetField(director, "formations", new[] { eliteFormation, slash });
            SetField(director, "maximumBudget", 6);
            SetField(director, "spawnPoints", new[] { eliteSpawn, escort0, escort1, spare0, spare1 });
            SetField(director, "signalBus", busAsset);
            SetField(director, "startOnEnable", false);
            SetField(director, "beginOnRoomEnter", false);
            SetField(director, "telegraphSeconds", 0f);

            // Assign signalBus on prefab HealthBehaviours before instantiate.
            SetField(elitePrefab.GetComponent<HealthBehaviour>(), "signalBus", busAsset);
            SetField(escortPrefab.GetComponent<HealthBehaviour>(), "signalBus", busAsset);

            root.SetActive(true);
            director.BeginEncounter();
            yield return null;

            Assert.That(director.AliveCount, Is.GreaterThan(0));

            for (var wave = 0; wave < 8 && !director.IsCleared; wave++)
            {
                var spawned = Object.FindObjectsByType<HealthBehaviour>(FindObjectsSortMode.None);
                foreach (var hb in spawned)
                {
                    if (hb == null || hb.gameObject == playerGo)
                    {
                        continue;
                    }

                    if (hb.Health == null)
                    {
                        continue;
                    }

                    // Skip inactive prefab templates.
                    if (!hb.gameObject.activeInHierarchy)
                    {
                        continue;
                    }

                    hb.Health.TakeDamage(null, 999f, null);
                }

                yield return null;
                yield return new WaitForFixedUpdate();
                yield return null;
            }

            Assert.That(director.IsCleared, Is.True);
            Assert.That(cleared.Count, Is.EqualTo(1));
            Assert.That(cleared[0].RoomId, Is.EqualTo(EliteEncounterDirector.DefaultRoomId));
            Assert.That(cleared[0].SuppressClearFanfare, Is.True);
            Assert.That(cleared[0].HoldExit, Is.True);
            Assert.That(offered, Is.EqualTo(1));
            Assert.That(flow.RewardGranted, Is.True);
            Assert.That(tracker.HasEnded, Is.False);
            Assert.That(ended.Count, Is.EqualTo(0));

            Object.Destroy(root);
            Object.Destroy(elitePrefab);
            Object.Destroy(escortPrefab);
            Object.Destroy(table);
            Object.Destroy(slash);
            Object.Destroy(eliteFormation);
            Object.Destroy(playerGo);
            Object.Destroy(busAsset);
            Object.Destroy(wallet);
        }

        private static void SetField(object target, string name, object value)
        {
            var type = target.GetType();
            while (type != null)
            {
                var field = type.GetField(
                    name,
                    System.Reflection.BindingFlags.Instance
                    | System.Reflection.BindingFlags.NonPublic
                    | System.Reflection.BindingFlags.Public);
                if (field != null)
                {
                    field.SetValue(target, value);
                    return;
                }

                type = type.BaseType;
            }

            Assert.Fail($"Field {name} not found on {target.GetType().Name}");
        }

        private sealed class FakeHasHealth : IHasHealth
        {
            public FakeHasHealth(ISignalBus bus, float maximum)
            {
                this.Health = new global::TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.Health(this, bus, maximum);
                this.Health.Reset();
            }

            public IHealth Health { get; }
        }

        private sealed class FakeHasExperience : IHasExperience
        {
            public FakeHasExperience(int level) => this.Experience = new FakeExperience(level);

            public IExperience Experience { get; }
        }

        private sealed class FakeExperience : IExperience
        {
            public FakeExperience(int level) => this.Level = level;

            public int Level { get; }
            public IStat Current { get; } = new FakeStat(0f);
            public IStat Required { get; } = new FakeStat(100f);

            public void Gain(IExperienceSource source, float amount)
            {
            }

            public void Reset()
            {
            }
        }

        private sealed class FakeStat : IStat
        {
            public FakeStat(float value) => this.Value = value;

            public float Base { get; set; }
            public float Value { get; }
            public IReadOnlyList<StatModifier> Modifiers { get; } = System.Array.Empty<StatModifier>();
            public event System.Action Changed
            {
                add { }
                remove { }
            }

            public void AddModifier(StatModifier modifier)
            {
            }

            public bool RemoveModifier(StatModifier modifier) => false;

            public int RemoveModifiersFromSource(object source) => 0;

            public void ClearModifiers()
            {
            }

            public void Recalculate()
            {
            }
        }
    }
}
