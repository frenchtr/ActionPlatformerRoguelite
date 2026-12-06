using System.Threading.Tasks;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode
{
    public class RunResetStreamingTests
    {
        [Test]
        public void InvalidateStreaming_RejectsTheEpochCapturedBeforeReset()
        {
            var window = new EncounterWindowCoordinator(new EncounterChainNavigator());
            var captured = window.StreamingEpoch;

            window.InvalidateStreaming();

            Assert.That(window.IsStreamingCurrent(captured), Is.False);
            Assert.That(window.IsStreamingCurrent(window.StreamingEpoch), Is.True);
        }

        [Test]
        public async Task StaleWire_LeavesTheReplacementSeamArmed()
        {
            var navigator = new EncounterChainNavigator();
            navigator.SetWireTarget(5);
            var seam = new ChainSeamCoordinator(
                navigator,
                () => null,
                () => false,
                () => false,
                () => 1);

            await seam.WireAdvanceListenerAsync(0);

            Assert.That(navigator.WiredAdvanceTargetIndex, Is.EqualTo(5));
        }

        [Test]
        public async Task CurrentWire_ClearsAStaleTargetWhenTheChainIsGone()
        {
            var navigator = new EncounterChainNavigator();
            navigator.SetWireTarget(5);
            var seam = new ChainSeamCoordinator(
                navigator,
                () => null,
                () => false,
                () => false,
                () => 1);

            await seam.WireAdvanceListenerAsync(1);

            Assert.That(navigator.WiredAdvanceTargetIndex, Is.EqualTo(-1));
        }

        [Test]
        public void GeneratedRooms_UnloadOnRunReset_ShellStays()
        {
            Assert.That(RunSceneRetention.ShouldUnloadOnRunReset("Combat_01", "Gameplay"), Is.True);
            Assert.That(RunSceneRetention.ShouldUnloadOnRunReset("Gate", "Gameplay"), Is.True);
            Assert.That(RunSceneRetention.ShouldUnloadOnRunReset("Boss", "Gameplay"), Is.True);
            Assert.That(RunSceneRetention.ShouldUnloadOnRunReset("Hub", "Gameplay"), Is.True);
            Assert.That(RunSceneRetention.ShouldUnloadOnRunReset("Elite", "Gameplay"), Is.True);

            Assert.That(RunSceneRetention.ShouldUnloadOnRunReset("Gameplay", "Gameplay"), Is.False);
            Assert.That(RunSceneRetention.ShouldUnloadOnRunReset("Run", "Gameplay"), Is.False);
            Assert.That(RunSceneRetention.ShouldUnloadOnRunReset("DontDestroyOnLoad", "Gameplay"), Is.False);
            Assert.That(RunSceneRetention.ShouldUnloadOnRunReset(string.Empty, "Gameplay"), Is.False);
            Assert.That(RunSceneRetention.ShouldUnloadOnRunReset(null, "Gameplay"), Is.False);
        }
    }
}
