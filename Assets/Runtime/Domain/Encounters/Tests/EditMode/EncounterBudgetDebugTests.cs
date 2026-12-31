using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Application.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Content.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters.Tests.EditMode
{
    public class EncounterBudgetDebugTests
    {
        [Test]
        public void Describe_ListsTheGuaranteeThenFiller_AndKeepsRemainder()
        {
            var chaff = new GameObject("PatrolSlash");
            var elite = new GameObject("Elite");
            try
            {
                var picks = new List<EncounterBudgetPick>();
                EncounterBudgetDebug.Describe(
                    Catalog(chaff, elite),
                    budget: 6,
                    new[] { elite, chaff, chaff },
                    picks,
                    out var spent,
                    out var remainder,
                    isElite: candidate => candidate == elite);

                Assert.That(picks, Has.Count.EqualTo(3));
                Assert.That(picks[0].Name, Is.EqualTo("Elite"));
                Assert.That(picks[0].Elite, Is.True);
                Assert.That(picks[0].Cost, Is.EqualTo(4));
                Assert.That(picks[1].Elite, Is.False);
                Assert.That(spent, Is.EqualTo(6));
                Assert.That(remainder, Is.EqualTo(0));
            }
            finally
            {
                Object.DestroyImmediate(chaff);
                Object.DestroyImmediate(elite);
            }
        }

        [Test]
        public void Describe_GuaranteeOverdraw_LeavesNothingForFiller()
        {
            var chaff = new GameObject("PatrolSlash");
            var elite = new GameObject("Elite");
            try
            {
                var picks = new List<EncounterBudgetPick>();
                EncounterBudgetDebug.Describe(
                    Catalog(chaff, elite),
                    budget: 1,
                    new[] { elite },
                    picks,
                    out var spent,
                    out var remainder,
                    isElite: candidate => candidate == elite);

                Assert.That(picks, Has.Count.EqualTo(1));
                Assert.That(spent, Is.EqualTo(4));
                Assert.That(remainder, Is.EqualTo(0));
            }
            finally
            {
                Object.DestroyImmediate(chaff);
                Object.DestroyImmediate(elite);
            }
        }

        [Test]
        public void Format_ShowsTheOpenedBudgetWhenTheSlotChanges()
        {
            var snapshot = new EncounterBudgetDebugSnapshot
            {
                RoomId = "Combat_01",
                Kind = "horde",
                WalletCurrent = 25,
                WalletCeiling = 28,
                Armed = true,
                WaveIndex = 0,
                WaveCount = 2,
                OpenedBudget = 3,
                SlotBudget = 9,
                Cap = 6,
                PointCount = 10,
                Spent = 3,
                Remainder = 0,
                Alive = 3,
            };
            snapshot.Picks.Add(new EncounterBudgetPick("PatrolSlash", 1, 1, false));
            snapshot.Picks.Add(new EncounterBudgetPick("PatrolSlash", 1, 1, false));
            snapshot.Picks.Add(new EncounterBudgetPick("PatrolSlash", 1, 1, false));
            snapshot.Budgets.Add(9);
            snapshot.Budgets.Add(5);

            var text = EncounterBudgetDebug.Format(snapshot);

            Assert.That(text, Does.Contain("25/28"));
            Assert.That(text, Does.Contain("Combat_01  horde"));
            Assert.That(text, Does.Contain("wave 1/2"));
            Assert.That(text, Does.Contain("opened budget 3  ceiling 9"));
            Assert.That(text, Does.Contain("PatrolSlash x3  cost 1"));
            Assert.That(text, Does.Contain("spent 3  left 0  alive 3"));
            Assert.That(text, Does.Contain("budgets [9]  5"));
            snapshot.RemainderWaves.Add(false);
            snapshot.RemainderWaves.Add(true);
            Assert.That(EncounterBudgetDebug.Format(snapshot), Does.Contain("budgets [9] rest"));
            Assert.That(text, Does.Not.Contain("F3"));
        }

        [Test]
        public void Format_MarksAGuaranteeOnItsOwnLine()
        {
            var snapshot = new EncounterBudgetDebugSnapshot
            {
                RoomId = "Elite",
                Kind = "elite",
                Armed = true,
                EliteRoom = true,
                WaveIndex = 0,
                WaveCount = 1,
                OpenedBudget = 6,
                SlotBudget = 6,
                Cap = 3,
                PointCount = 5,
                Spent = 6,
                Remainder = 0,
                Alive = 3,
            };
            snapshot.Picks.Add(new EncounterBudgetPick("Elite", 4, 0, true));
            snapshot.Picks.Add(new EncounterBudgetPick("PatrolSlash", 1, 1, false));
            snapshot.Picks.Add(new EncounterBudgetPick("PatrolSlash", 1, 1, false));
            snapshot.Budgets.Add(6);

            var text = EncounterBudgetDebug.Format(snapshot);

            Assert.That(text, Does.Contain("Elite  elite  cost 4"));
            Assert.That(text, Does.Contain("PatrolSlash x2  cost 1"));
        }

        [Test]
        public void Choose_PrefersTheLiveEncounterInThePlayersRoom()
        {
            var teaching = new FakeSource("TeachingHorde", begun: true, cleared: false);
            var combat = new FakeSource("Combat_01", begun: true, cleared: false);
            var sources = new IEncounterBudgetDebugSource[] { combat, teaching };

            var chosen = EncounterBudgetDebug.Choose("TeachingHorde", sources);

            Assert.That(chosen, Is.SameAs(teaching));
        }

        [Test]
        public void Choose_UsesALiveFightWhenThePlayerIsNotInARoom()
        {
            var dormant = new FakeSource("Combat_02", begun: false, cleared: false);
            var live = new FakeSource("Combat_01", begun: true, cleared: false);

            var chosen = EncounterBudgetDebug.Choose(null, new IEncounterBudgetDebugSource[] { dormant, live });

            Assert.That(chosen, Is.SameAs(live));
        }

        [Test]
        public void Director_KeepsTheOpenedBudgetAfterTheSlotChanges()
        {
            var root = new GameObject("BudgetOverlayDirector");
            root.SetActive(false);
            var enemy = new GameObject("PatrolSlash");
            enemy.SetActive(false);
            var points = new Transform[10];
            for (var i = 0; i < points.Length; i++)
            {
                var spawn = new GameObject($"Spawn_{i}");
                spawn.transform.SetParent(root.transform, false);
                spawn.transform.position = new Vector3(i * 3f, 0f, 0f);
                points[i] = spawn.transform;
            }

            try
            {
                var director = root.AddComponent<RoomWaveDirector>();
                Set(director, "startOnEnable", false);
                Set(director, "beginOnRoomEnter", false);
                Set(director, "telegraphSeconds", 0f);
                Set(director, "spawnPoints", points);
                var table = ScriptableObject.CreateInstance<SpawnTable>();
                Set(table, "entries", new[]
                {
                    new SpawnTableEntry { Prefab = enemy, Cost = 1, Priority = 1 },
                });
                var formation = ScriptableObject.CreateInstance<Formation>();
                Set(formation, "members", new[]
                {
                    new FormationMember { Prefab = enemy, Ratio = 1 },
                });
                Set(director, "spawnTable", table);
                Set(director, "formations", new[] { formation });
                Set(director, "maximumBudget", 3);

                var awake = typeof(RoomWaveDirector).GetMethod(
                    "Awake",
                    BindingFlags.Instance | BindingFlags.NonPublic);
                Assert.That(awake, Is.Not.Null);
                awake.Invoke(director, null);
                director.BeginEncounter();
                director.SetMaximumBudget(9);
                var snapshot = new EncounterBudgetDebugSnapshot();
                director.CopyBudgetDebug(snapshot);

                Assert.That(snapshot.Armed, Is.True);
                Assert.That(snapshot.OpenedBudget, Is.EqualTo(3));
                Assert.That(snapshot.SlotBudget, Is.EqualTo(3));
                Assert.That(snapshot.Picks, Has.Count.EqualTo(3));
                Assert.That(snapshot.Remainder, Is.EqualTo(0));
                Assert.That(snapshot.RoomMaximum, Is.EqualTo(3));
                Assert.That(EncounterBudgetDebug.Format(snapshot), Does.Contain("budget 3"));
                Assert.That(EncounterBudgetDebug.Format(snapshot), Does.Contain("room max 3"));
                Object.DestroyImmediate(table);
                Object.DestroyImmediate(formation);
            }
            finally
            {
                Object.DestroyImmediate(root);
                Object.DestroyImmediate(enemy);
            }
        }

        private static IReadOnlyList<SpawnTableEntry> Catalog(GameObject chaff, GameObject elite)
        {
            return new[]
            {
                new SpawnTableEntry { Prefab = chaff, Cost = 1, Priority = 1 },
                new SpawnTableEntry { Prefab = elite, Cost = 4, Priority = 0 },
            };
        }

        private static void Set(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, fieldName);
            field.SetValue(target, value);
        }

        private sealed class FakeSource : IEncounterBudgetDebugSource
        {
            public FakeSource(string roomId, bool begun, bool cleared)
            {
                this.RoomId = roomId;
                this.HasBegun = begun;
                this.IsCleared = cleared;
            }

            public string RoomId { get; }

            public bool HasBegun { get; }

            public bool IsCleared { get; }

            public void CopyBudgetDebug(EncounterBudgetDebugSnapshot snapshot)
            {
            }
        }
    }
}
