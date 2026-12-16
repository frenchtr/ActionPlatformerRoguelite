using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Room.Tests.EditMode
{
    public class FormationScheduleTests
    {
        private readonly List<Object> owned = new();

        [TearDown]
        public void DestroyOwned()
        {
            for (var i = 0; i < this.owned.Count; i++)
            {
                if (this.owned[i] != null)
                {
                    Object.DestroyImmediate(this.owned[i]);
                }
            }

            this.owned.Clear();
        }

        [Test]
        public void Ramp_SpendsTheWallet_AndRollsASharePastTheSlotCap()
        {
            var slash = new GameObject("slash");
            try
            {
                var waves = FormationSchedule.Build(
                    new[] { Line(slash) },
                    Catalog(slash, 1),
                    walletCurrent: 28,
                    maximumBudget: 0,
                    pointCount: 16);

                var cap = WaveSpawnLayout.ResolveCount(int.MaxValue, 16);
                Assert.That(cap, Is.EqualTo(9));
                var spent = 0;
                for (var i = 0; i < waves.Length; i++)
                {
                    Assert.That(waves[i].Prefabs.Length, Is.LessThanOrEqualTo(cap));
                    Assert.That(waves[i].Prefabs, Is.All.SameAs(slash));
                    spent += waves[i].Spent;
                }

                Assert.That(spent, Is.EqualTo(28));
                Assert.That(waves.Length, Is.GreaterThan(3));
                Assert.That(waves[waves.Length - 2].Prefabs.Length, Is.EqualTo(cap));
            }
            finally
            {
                Object.DestroyImmediate(slash);
            }
        }

        [Test]
        public void Core_IsPlacedBeforeTheRatio()
        {
            var slash = new GameObject("slash");
            var elite = new GameObject("elite");
            try
            {
                var waves = FormationSchedule.Build(
                    new[] { Package(elite, slash) },
                    Catalog(slash, 1, elite, 4),
                    walletCurrent: 6,
                    maximumBudget: 0,
                    pointCount: 20,
                    isElite: candidate => candidate == elite);

                Assert.That(waves, Has.Length.EqualTo(1));
                Assert.That(waves[0].Prefabs, Is.EqualTo(new[] { elite, slash, slash }));
                Assert.That(waves[0].Spent, Is.EqualTo(6));
            }
            finally
            {
                Object.DestroyImmediate(slash);
                Object.DestroyImmediate(elite);
            }
        }

        [Test]
        public void Fill_StopsInsteadOfSkippingToACheaperEnemy()
        {
            var pricey = new GameObject("pricey");
            var cheap = new GameObject("cheap");
            try
            {
                var formation = FormationOf(
                    new FormationMember { Prefab = pricey, Ratio = 1 },
                    new FormationMember { Prefab = cheap, Ratio = 1 });
                var waves = FormationSchedule.Build(
                    new[] { formation },
                    Catalog(cheap, 1, pricey, 3),
                    walletCurrent: 5,
                    maximumBudget: 0,
                    pointCount: 20);

                Assert.That(waves, Has.Length.EqualTo(1));
                Assert.That(waves[0].Prefabs, Is.EqualTo(new[] { pricey, cheap }));
                Assert.That(waves[0].Spent, Is.EqualTo(4));
            }
            finally
            {
                Object.DestroyImmediate(pricey);
                Object.DestroyImmediate(cheap);
            }
        }

        [Test]
        public void PricierCore_Wins()
        {
            var cheap = new GameObject("cheap");
            var pricey = new GameObject("pricey");
            try
            {
                var waves = FormationSchedule.Build(
                    new[] { Required(cheap), Required(pricey) },
                    Catalog(cheap, 1, pricey, 3),
                    walletCurrent: 5,
                    maximumBudget: 0,
                    pointCount: 20);

                Assert.That(waves[0].Prefabs, Is.EqualTo(new[] { pricey }));
                Assert.That(waves[0].FormationName, Is.EqualTo("pricey"));
            }
            finally
            {
                Object.DestroyImmediate(cheap);
                Object.DestroyImmediate(pricey);
            }
        }

        [Test]
        public void EliteFormation_IsUsedOnce()
        {
            var slash = new GameObject("slash");
            var elite = new GameObject("elite");
            try
            {
                var waves = FormationSchedule.Build(
                    new[] { Package(elite, slash), Line(slash) },
                    Catalog(slash, 1, elite, 4),
                    walletCurrent: 8,
                    maximumBudget: 0,
                    pointCount: 8,
                    isElite: candidate => candidate == elite);

                var elites = 0;
                var spent = 0;
                for (var i = 0; i < waves.Length; i++)
                {
                    spent += waves[i].Spent;
                    for (var p = 0; p < waves[i].Prefabs.Length; p++)
                    {
                        if (waves[i].Prefabs[p] == elite)
                        {
                            elites++;
                        }
                    }
                }

                Assert.That(elites, Is.EqualTo(1));
                Assert.That(spent, Is.EqualTo(8));
            }
            finally
            {
                Object.DestroyImmediate(slash);
                Object.DestroyImmediate(elite);
            }
        }

        [Test]
        public void RoomMaximum_CapsAFullerWallet()
        {
            var slash = new GameObject("slash");
            try
            {
                var waves = FormationSchedule.Build(
                    new[] { Line(slash) },
                    Catalog(slash, 1),
                    walletCurrent: 28,
                    maximumBudget: 3,
                    pointCount: 20);

                Assert.That(waves, Has.Length.EqualTo(1));
                Assert.That(waves[0].Prefabs, Has.Length.EqualTo(3));
                Assert.That(waves[0].Spent, Is.EqualTo(3));
            }
            finally
            {
                Object.DestroyImmediate(slash);
            }
        }

        [Test]
        public void TightPurse_OpensAShareForThePricierCore()
        {
            var cheap = new GameObject("cheap");
            var pricey = new GameObject("pricey");
            try
            {
                // TeachingHorde shape: budget 3, three points (slot cap 1). A rising drip of
                // 1-point shares must not strand the cost-2 flanker core.
                var waves = FormationSchedule.Build(
                    new[] { Required(cheap), Required(pricey) },
                    Catalog(cheap, 1, pricey, 2),
                    walletCurrent: 8,
                    maximumBudget: 3,
                    pointCount: 3);

                var sawPricey = false;
                var spent = 0;
                for (var i = 0; i < waves.Length; i++)
                {
                    spent += waves[i].Spent;
                    for (var p = 0; p < waves[i].Prefabs.Length; p++)
                    {
                        if (waves[i].Prefabs[p] == pricey)
                        {
                            sawPricey = true;
                        }
                    }
                }

                Assert.That(sawPricey, Is.True);
                Assert.That(spent, Is.EqualTo(3));
            }
            finally
            {
                Object.DestroyImmediate(cheap);
                Object.DestroyImmediate(pricey);
            }
        }

        [Test]
        public void RangedMix_IncludesAnArcherOnASmallWallet()
        {
            var ranged = new GameObject("RangedEnemy");
            var melee = new GameObject("MeleeEnemy");
            try
            {
                var formation = this.FormationOf(
                    new FormationMember { Prefab = ranged, Ratio = 1 },
                    new FormationMember { Prefab = melee, Ratio = 2 });
                var catalog = Catalog(ranged, 1, melee, 1);

                var one = FormationSchedule.Build(
                    new[] { formation },
                    catalog,
                    walletCurrent: 1,
                    maximumBudget: 0,
                    pointCount: 20);
                Assert.That(one, Has.Length.EqualTo(1));
                Assert.That(one[0].Prefabs, Is.EqualTo(new[] { ranged }));

                var six = FormationSchedule.Build(
                    new[] { formation },
                    catalog,
                    walletCurrent: 6,
                    maximumBudget: 0,
                    pointCount: 20);
                Assert.That(six, Has.Length.EqualTo(1));
                Assert.That(
                    six[0].Prefabs,
                    Is.EqualTo(new[] { ranged, melee, melee, ranged, melee, melee }));
            }
            finally
            {
                Object.DestroyImmediate(ranged);
                Object.DestroyImmediate(melee);
            }
        }

        [Test]
        public void UnsetMaximum_SpendsTheWallet()
        {
            var slash = new GameObject("slash");
            try
            {
                var waves = FormationSchedule.Build(
                    new[] { Line(slash) },
                    Catalog(slash, 1),
                    walletCurrent: 10,
                    maximumBudget: 0,
                    pointCount: 40);

                var spent = 0;
                for (var i = 0; i < waves.Length; i++)
                {
                    spent += waves[i].Spent;
                }

                Assert.That(spent, Is.EqualTo(10));
            }
            finally
            {
                Object.DestroyImmediate(slash);
            }
        }

        private Formation Line(GameObject prefab)
        {
            return this.FormationOf(new FormationMember { Prefab = prefab, Ratio = 1 });
        }

        private Formation Required(GameObject prefab)
        {
            var formation = this.FormationOf(new FormationMember { Prefab = prefab, Required = true, Ratio = 1 });
            formation.name = prefab.name;
            return formation;
        }

        private Formation Package(GameObject elite, GameObject escort)
        {
            var formation = this.FormationOf(
                new FormationMember { Prefab = elite, Required = true, Ratio = 1 },
                new FormationMember { Prefab = escort, Ratio = 1 });
            formation.name = "elite";
            return formation;
        }

        private Formation FormationOf(params FormationMember[] members)
        {
            var formation = ScriptableObject.CreateInstance<Formation>();
            this.owned.Add(formation);
            var field = typeof(Formation).GetField(
                "members",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null);
            field.SetValue(formation, members);
            return formation;
        }

        private static SpawnTableEntry[] Catalog(GameObject first, int firstCost, GameObject second = null, int secondCost = 0)
        {
            if (second == null)
            {
                return new[] { new SpawnTableEntry { Prefab = first, Cost = firstCost } };
            }

            return new[]
            {
                new SpawnTableEntry { Prefab = first, Cost = firstCost },
                new SpawnTableEntry { Prefab = second, Cost = secondCost },
            };
        }
    }
}
