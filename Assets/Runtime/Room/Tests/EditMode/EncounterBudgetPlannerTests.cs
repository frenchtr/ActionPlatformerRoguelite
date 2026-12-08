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
        public void Guarantee_IsReservedFirst_ThenRemainderBuysFiller()
        {
            var chaff = new GameObject("chaff");
            var elite = new GameObject("elite");
            try
            {
                var planned = EncounterBudgetPlanner.Plan(
                    Catalog(chaff, elite),
                    budget: 6,
                    applyGuarantees: true,
                    maxCount: 10,
                    new System.Random(1));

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
        public void Guarantee_StillSpawns_WhenBudgetCannotPay_AndBuysNoFiller()
        {
            var chaff = new GameObject("chaff");
            var elite = new GameObject("elite");
            try
            {
                var planned = EncounterBudgetPlanner.Plan(
                    Catalog(chaff, elite),
                    budget: 1,
                    applyGuarantees: true,
                    maxCount: 10,
                    new System.Random(1));

                Assert.That(planned, Is.EqualTo(new[] { elite }));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(chaff);
                UnityEngine.Object.DestroyImmediate(elite);
            }
        }

        [Test]
        public void Filler_IgnoresGuaranteedEntries()
        {
            var chaff = new GameObject("chaff");
            var elite = new GameObject("elite");
            try
            {
                var planned = EncounterBudgetPlanner.Plan(
                    Catalog(chaff, elite),
                    budget: 4,
                    applyGuarantees: false,
                    maxCount: 10,
                    new System.Random(1));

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
        public void Filler_StopsWhenNothingAffordableRemains()
        {
            var pricey = new GameObject("pricey");
            try
            {
                var entries = new List<EncounterPlanEntry>
                {
                    new() { Prefab = pricey, Cost = 3, GuaranteeSpawn = false },
                };
                var planned = EncounterBudgetPlanner.Plan(
                    entries,
                    budget: 5,
                    applyGuarantees: false,
                    maxCount: 10,
                    new System.Random(1));

                Assert.That(planned, Has.Length.EqualTo(1));
                Assert.That(planned[0], Is.SameAs(pricey));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(pricey);
            }
        }

        [Test]
        public void Plan_HonorsMaxCount()
        {
            var chaff = new GameObject("chaff");
            try
            {
                var planned = EncounterBudgetPlanner.Plan(
                    new[] { new EncounterPlanEntry { Prefab = chaff, Cost = 1 } },
                    budget: 10,
                    applyGuarantees: false,
                    maxCount: 2,
                    new System.Random(1));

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
                new EncounterPlanEntry { Prefab = chaff, Cost = 1, GuaranteeSpawn = false },
                new EncounterPlanEntry { Prefab = elite, Cost = 4, GuaranteeSpawn = true },
            };
        }
    }
}
