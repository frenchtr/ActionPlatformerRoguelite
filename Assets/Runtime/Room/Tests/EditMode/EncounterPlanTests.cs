using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Room.Tests.EditMode
{
    public class EncounterPlanTests
    {
        [Test]
        public void Resolve_StopsAFixedWaveAtItsCeiling()
        {
            var plan = Plan(
                new EncounterWave { Budget = 4 },
                new EncounterWave { SpendRemainder = true });

            try
            {
                Assert.That(plan.WaveCount, Is.EqualTo(2));
                Assert.That(plan.Resolve(0, 28), Is.EqualTo(4));
                Assert.That(plan.Resolve(0, 2), Is.EqualTo(2));
                Assert.That(plan.SpendsRemainder(0), Is.False);
            }
            finally
            {
                Object.DestroyImmediate(plan);
            }
        }

        [Test]
        public void Resolve_LastWaveTakesTheWallet()
        {
            var plan = Plan(
                new EncounterWave { Budget = 4 },
                new EncounterWave { SpendRemainder = true });

            try
            {
                Assert.That(plan.SpendsRemainder(1), Is.True);
                Assert.That(plan.Resolve(1, 24), Is.EqualTo(24));
                Assert.That(plan.Resolve(1, 0), Is.EqualTo(0));
                Assert.That(plan.Resolve(2, 24), Is.EqualTo(0));
            }
            finally
            {
                Object.DestroyImmediate(plan);
            }
        }

        private static EncounterPlan Plan(params EncounterWave[] waves)
        {
            var plan = ScriptableObject.CreateInstance<EncounterPlan>();
            var field = typeof(EncounterPlan).GetField(
                "waves",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null);
            field.SetValue(plan, waves);
            return plan;
        }
    }
}
