using System.Reflection;
using QFSW.QC;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.DebugConsole
{
    /// <summary>
    /// Overrides Quantum Console prefab defaults before the instance enables.
    /// </summary>
    public static class DebugConsoleStartup
    {
        public const string ActivateOnStartupField = "_activateOnStartup";
        public const string InitialiseOnStartupField = "_initialiseOnStartup";
        public const string UseFuzzySearchField = "_useFuzzySearch";
        public const string InterceptWhilstInactiveField = "_interceptWhilstInactive";

        public static void Apply(QuantumConsole console)
        {
            if (console == null)
            {
                return;
            }

            Set(console, ActivateOnStartupField, false);
            Set(console, InitialiseOnStartupField, true);
            Set(console, UseFuzzySearchField, false);
            Set(console, InterceptWhilstInactiveField, false);
        }

        private static void Set(QuantumConsole console, string fieldName, bool value)
        {
            var field = typeof(QuantumConsole).GetField(
                fieldName,
                BindingFlags.Instance | BindingFlags.NonPublic);
            if (field == null)
            {
                Debug.LogWarning($"[DebugConsoleStartup] Quantum Console has no field '{fieldName}'.");
                return;
            }

            field.SetValue(console, value);
        }
    }
}
