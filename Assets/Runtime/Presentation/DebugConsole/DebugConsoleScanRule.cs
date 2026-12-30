using System;
using System.Reflection;
using System.Runtime.CompilerServices;
using QFSW.QC;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.DebugConsole
{
    /// <summary>
    /// Limits Quantum Console's command scan to the assemblies that define commands,
    /// and skips compiler-generated state machines.
    /// </summary>
    public sealed class DebugConsoleScanRule : IQcScanRule
    {
        public const string ProjectAssemblyPrefix = "TravisRFrench.ActionPlatformerRoguelite.";
        public const string QuantumConsoleAssemblyName = "QFSW.QC";
        public const string QuantumConsoleExtrasAssemblyName = "QFSW.QC.Extras";

        public ScanRuleResult ShouldScan<T>(T entity)
            where T : ICustomAttributeProvider
        {
            if (entity is Assembly assembly)
            {
                return IsCommandAssembly(assembly.GetName().Name)
                    ? ScanRuleResult.Accept
                    : ScanRuleResult.Reject;
            }

            if (entity is Type type && type.IsDefined(typeof(CompilerGeneratedAttribute), inherit: false))
            {
                return ScanRuleResult.Reject;
            }

            return ScanRuleResult.Accept;
        }

        private static bool IsCommandAssembly(string assemblyName)
        {
            return assemblyName.StartsWith(ProjectAssemblyPrefix, StringComparison.Ordinal)
                || assemblyName == QuantumConsoleAssemblyName
                || assemblyName == QuantumConsoleExtrasAssemblyName;
        }
    }
}
