using System.Collections.Generic;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.ActionPlatformerRoguelite.Content.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Offerings;
using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Application.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.StartingWeapons;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Offerings
{
    public class OfferingPoolTests
    {
        [Test]
        public void CollectCandidates_AddsOfferingsHostCanTake()
        {
            var pool = ScriptableObject.CreateInstance<OfferingPool>();
            var offerings = new[]
            {
                CreateOffering("A"),
                CreateOffering("B"),
                CreateOffering("C"),
            };
            SetOfferings(pool, offerings);

            var into = new List<HealOffering>();
            pool.CollectHeals(new FakeHost(hasHealth: true), into);

            Assert.AreEqual(3, into.Count);
        }

        [Test]
        public void CollectCandidates_SkipsWhenHostLacksHealth()
        {
            var pool = ScriptableObject.CreateInstance<OfferingPool>();
            SetOfferings(pool, new[]
            {
                CreateOffering("A"),
                CreateOffering("B"),
            });

            var into = new List<HealOffering>();
            pool.CollectHeals(new FakeHost(hasHealth: false), into);

            Assert.AreEqual(0, into.Count);
        }

        [Test]
        public void CollectCandidates_SkipsNullEntries()
        {
            var pool = ScriptableObject.CreateInstance<OfferingPool>();
            SetOfferings(pool, new[]
            {
                CreateOffering("A"),
                null,
                CreateOffering("C"),
            });

            var into = new List<HealOffering>();
            pool.CollectHeals(new FakeHost(hasHealth: true), into);

            Assert.AreEqual(2, into.Count);
        }

        private static HealOffering CreateOffering(string name)
        {
            var offering = ScriptableObject.CreateInstance<HealOffering>();
            offering.name = name;
            return offering;
        }

        private static void SetOfferings(OfferingPool pool, HealOffering[] offerings)
        {
            var field = typeof(OfferingPool).GetField(
                "offerings",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            Assert.IsNotNull(field);
            field.SetValue(pool, offerings);
        }

        private sealed class FakeHost : IRunHost
        {
            private readonly bool hasHealth;

            public FakeHost(bool hasHealth)
            {
                this.hasHealth = hasHealth;
            }

            public bool TryGet<T>(out T capability) where T : class
            {
                if (this.hasHealth && typeof(T) == typeof(IHasHealth))
                {
                    capability = (T)(object)new FakeHasHealth();
                    return true;
                }

                capability = null;
                return false;
            }
        }

        private sealed class FakeHasHealth : IHasHealth
        {
            public IHealth Health { get; } = null;
        }
    }
}
