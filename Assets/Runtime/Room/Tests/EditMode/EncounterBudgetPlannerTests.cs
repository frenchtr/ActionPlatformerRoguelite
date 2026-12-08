using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Room;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Room.Tests.EditMode
{
    public class EncounterBudgetPlannerTests
    {
        [Test]
        public void EliteRoom_PlacesTheEliteFirst_ThenRemainderBuysFiller()
        {
            var chaff = new GameObject("chaff");
            var elite = new GameObject("elite");
            try
            {
                var planned = EncounterBudgetPlanner.Plan(
                    Catalog(chaff, elite),
                    budget: 6,
                    maxCount: 10,
                    random: new System.Random(1),
                    eliteRoom: true,
                    isElite: candidate => candidate == elite);

                Assert.That(planned, Has.Length.EqualTo(3));
                Assert.That(planned[0], Is.SameAs(elite));
                Assert.That(planned[1], Is.SameAs(chaff));
                Assert.That(planned[2], Is.SameAs(chaff));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(chaff);
                UnityEngine.Object.DestroyImmediate(elite);
            }
        }

        [Test]
        public void EliteRoom_StillPlacesTheElite_WhenTheWalletCannotPay()
        {
            var chaff = new GameObject("chaff");
            var elite = new GameObject("elite");
            try
            {
                var planned = EncounterBudgetPlanner.Plan(
                    Catalog(chaff, elite),
                    budget: 1,
                    maxCount: 10,
                    random: new System.Random(1),
                    eliteRoom: true,
                    isElite: candidate => candidate == elite);

                Assert.That(planned, Is.EqualTo(new[] { elite }));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(chaff);
                UnityEngine.Object.DestroyImmediate(elite);
            }
        }

        [Test]
        public void Horde_SpendsTheHigherPriorityFirst()
        {
            var chaff = new GameObject("chaff");
            var elite = new GameObject("elite");
            try
            {
                var planned = EncounterBudgetPlanner.Plan(
                    Catalog(chaff, elite),
                    budget: 4,
                    maxCount: 10,
                    random: new System.Random(1));

                Assert.That(planned, Has.Length.EqualTo(4));
                Assert.That(planned, Is.All.SameAs(chaff));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(chaff);
                UnityEngine.Object.DestroyImmediate(elite);
            }
        }

        [Test]
        public void Tier_StopsWhenNothingInItFits_AndACheaperTierContinues()
        {
            var pricey = new GameObject("pricey");
            var cheap = new GameObject("cheap");
            try
            {
                var entries = new List<EncounterPlanEntry>
                {
                    new() { Prefab = pricey, Cost = 3, Priority = 2 },
                    new() { Prefab = cheap, Cost = 1, Priority = 1 },
                };
                var planned = EncounterBudgetPlanner.Plan(
                    entries,
                    budget: 5,
                    maxCount: 10,
                    random: new System.Random(1));

                Assert.That(planned, Has.Length.EqualTo(3));
                Assert.That(planned[0], Is.SameAs(pricey));
                Assert.That(planned[1], Is.SameAs(cheap));
                Assert.That(planned[2], Is.SameAs(cheap));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(pricey);
                UnityEngine.Object.DestroyImmediate(cheap);
            }
        }

        [Test]
        public void Plan_HonorsMaxCount()
        {
            var chaff = new GameObject("chaff");
            try
            {
                var planned = EncounterBudgetPlanner.Plan(
                    new[] { new EncounterPlanEntry { Prefab = chaff, Cost = 1, Priority = 1 } },
                    budget: 10,
                    maxCount: 2,
                    random: new System.Random(1));

                Assert.That(planned, Has.Length.EqualTo(2));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(chaff);
            }
        }

        private static IReadOnlyList<EncounterPlanEntry> Catalog(GameObject chaff, GameObject elite)
        {
            return new[]
            {
                new EncounterPlanEntry { Prefab = chaff, Cost = 1, Priority = 1 },
                new EncounterPlanEntry { Prefab = elite, Cost = 4, Priority = 0 },
            };
        }
    }
}
