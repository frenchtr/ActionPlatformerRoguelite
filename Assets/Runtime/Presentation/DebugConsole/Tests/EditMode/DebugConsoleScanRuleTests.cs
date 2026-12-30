using System;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using NUnit.Framework;
using QFSW.QC;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.DebugConsole;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.DebugConsole.Tests.EditMode
{
    public class DebugConsoleScanRuleTests
    {
        private readonly DebugConsoleScanRule rule = new DebugConsoleScanRule();

        [Test]
        public void ShouldScan_AllowsCommandAssemblies()
        {
            Assert.That(
                rule.ShouldScan(typeof(DebugConsoleScanRule).Assembly),
                Is.EqualTo(ScanRuleResult.Accept));
            Assert.That(
                rule.ShouldScan(LoadedAssembly(DebugConsoleScanRule.QuantumConsoleAssemblyName)),
                Is.EqualTo(ScanRuleResult.Accept));
            Assert.That(
                rule.ShouldScan(LoadedAssembly(DebugConsoleScanRule.QuantumConsoleExtrasAssemblyName)),
                Is.EqualTo(ScanRuleResult.Accept));
        }

        [Test]
        public void ShouldScan_RejectsAssembliesWithoutCommands()
        {
            Assert.That(rule.ShouldScan(LoadedAssembly("UniTask")), Is.EqualTo(ScanRuleResult.Reject));
        }

        [Test]
        public void ShouldScan_RejectsCompilerGeneratedTypes()
        {
            Assert.That(rule.ShouldScan(typeof(GeneratedType)), Is.EqualTo(ScanRuleResult.Reject));
            Assert.That(rule.ShouldScan(typeof(OrdinaryType)), Is.EqualTo(ScanRuleResult.Accept));
        }

        private static Assembly LoadedAssembly(string assemblyName)
        {
            var assembly = AppDomain.CurrentDomain.GetAssemblies()
                .FirstOrDefault(candidate => candidate.GetName().Name == assemblyName);
            Assert.That(assembly, Is.Not.Null, $"Assembly '{assemblyName}' is not loaded.");
            return assembly;
        }

        [CompilerGenerated]
        private sealed class GeneratedType
        {
        }

        private sealed class OrdinaryType
        {
        }
    }
}
