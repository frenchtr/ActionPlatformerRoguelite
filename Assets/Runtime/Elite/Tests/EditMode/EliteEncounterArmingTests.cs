using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Elite.Tests.EditMode
{
    public class EliteEncounterArmingTests
    {
        [Test]
        public void StartOnEnableFalse_StaysDormantThroughOnEnable_BeginEncounterReportsHasBegun()
        {
            var go = new GameObject("EliteDirector");
            go.SetActive(false);
            try
            {
                var director = go.AddComponent<EliteEncounterDirector>();
                Assert.That(director.HasBegun, Is.False);

                Invoke(director, "OnEnable");

                Assert.That(director.HasBegun, Is.False);
                Assert.That(director.IsDormant, Is.True);

                LogAssert.Expect(
                    LogType.Error,
                    "[EliteEncounterDirector] Elite missing elite prefab or spawn");
                LogAssert.Expect(
                    LogType.Error,
                    "[EliteEncounterDirector] Elite missing escort prefab");
                director.BeginEncounter();

                Assert.That(director.HasBegun, Is.True);
                Assert.That(director.IsDormant, Is.False);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        private static void Invoke(object target, string methodName)
        {
            var method = target.GetType().GetMethod(
                methodName,
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.That(method, Is.Not.Null, methodName);
            method.Invoke(target, null);
        }
    }
}
