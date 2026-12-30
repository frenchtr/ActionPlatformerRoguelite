using System.Reflection;
using NUnit.Framework;
using QFSW.QC;
using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.DebugConsole;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.DebugConsole.Tests.EditMode
{
    public class DebugConsoleStartupTests
    {
        [Test]
        public void Apply_OverridesPrefabDefaultsWithoutEnabling()
        {
            var go = new GameObject("console-startup-test");
            go.SetActive(false);
            try
            {
                var console = go.AddComponent<QuantumConsole>();
                Set(console, DebugConsoleStartup.ActivateOnStartupField, true);
                Set(console, DebugConsoleStartup.InitialiseOnStartupField, false);
                Set(console, DebugConsoleStartup.UseFuzzySearchField, true);
                Set(console, DebugConsoleStartup.InterceptWhilstInactiveField, true);

                DebugConsoleStartup.Apply(console);

                Assert.That(Read(console, DebugConsoleStartup.ActivateOnStartupField), Is.False);
                Assert.That(Read(console, DebugConsoleStartup.InitialiseOnStartupField), Is.True);
                Assert.That(Read(console, DebugConsoleStartup.UseFuzzySearchField), Is.False);
                Assert.That(Read(console, DebugConsoleStartup.InterceptWhilstInactiveField), Is.False);
                Assert.That(go.activeInHierarchy, Is.False);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        private static void Set(QuantumConsole console, string fieldName, bool value)
        {
            Field(fieldName).SetValue(console, value);
        }

        private static bool Read(QuantumConsole console, string fieldName)
        {
            return (bool)Field(fieldName).GetValue(console);
        }

        private static FieldInfo Field(string fieldName)
        {
            var field = typeof(QuantumConsole).GetField(
                fieldName,
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, $"Quantum Console has no field '{fieldName}'.");
            return field;
        }
    }
}
