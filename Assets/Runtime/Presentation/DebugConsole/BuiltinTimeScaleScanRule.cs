using System;
using System.Reflection;
using QFSW.QC;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.DebugConsole
{
    /// <summary>
    /// Hides Quantum Console's built-in <c>time-scale</c> command.
    /// That setter writes <see cref="UnityEngine.Time.timeScale"/> directly, and
    /// <see cref="Timing.TimeScaleDriver"/> replaces it on the next LateUpdate.
    /// </summary>
    public sealed class BuiltinTimeScaleScanRule : IQcScanRule
    {
        private const string BuiltinTimeCommands = "QFSW.QC.Extras.TimeCommands";

        public ScanRuleResult ShouldScan<T>(T entity) where T : ICustomAttributeProvider
        {
            if (entity is Type type && type.FullName == BuiltinTimeCommands)
            {
                return ScanRuleResult.Reject;
            }

            return ScanRuleResult.Accept;
        }
    }
}
