using System.Collections.Generic;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Offerings;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Offerings
{
    public class OfferingPoolTests
    {
        [Test]
        public void Draw_ReturnsRequestedCount_WithoutDuplicates()
        {
            var pool = ScriptableObject.CreateInstance<OfferingPool>();
            var offerings = new[]
            {
                CreateOffering("A"),
                CreateOffering("B"),
                CreateOffering("C"),
                CreateOffering("D"),
                CreateOffering("E"),
            };
            SetOfferings(pool, offerings);

            var drawn = pool.Draw(3, new System.Random(7));

            Assert.AreEqual(3, drawn.Count);
            Assert.AreEqual(3, new HashSet<IOffering>(drawn).Count);
        }

        [Test]
        public void Draw_WithFixedSeed_IsDeterministic()
        {
            var pool = ScriptableObject.CreateInstance<OfferingPool>();
            SetOfferings(pool, new[]
            {
                CreateOffering("A"),
                CreateOffering("B"),
                CreateOffering("C"),
                CreateOffering("D"),
            });

            var first = pool.Draw(3, new System.Random(42));
            var second = pool.Draw(3, new System.Random(42));

            Assert.AreEqual(first.Count, second.Count);
            for (var i = 0; i < first.Count; i++)
            {
                Assert.AreSame(first[i], second[i]);
            }
        }

        [Test]
        public void Draw_WhenCountExceedsPool_ReturnsEntirePool()
        {
            var pool = ScriptableObject.CreateInstance<OfferingPool>();
            SetOfferings(pool, new[]
            {
                CreateOffering("A"),
                CreateOffering("B"),
            });

            var drawn = pool.Draw(5, new System.Random(1));

            Assert.AreEqual(2, drawn.Count);
        }

        private static OfferingDefinition CreateOffering(string name)
        {
            var offering = ScriptableObject.CreateInstance<OfferingDefinition>();
            offering.name = name;
            return offering;
        }

        private static void SetOfferings(OfferingPool pool, OfferingDefinition[] offerings)
        {
            var field = typeof(OfferingPool).GetField(
                "offerings",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            Assert.IsNotNull(field);
            field.SetValue(pool, offerings);
        }
    }
}
