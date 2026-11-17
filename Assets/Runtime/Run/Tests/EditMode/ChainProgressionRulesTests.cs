using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Run
{
    public class ChainProgressionRulesTests
    {
        [Test]
        public void CanStartProgression_False_WhenAnyLockHeld()
        {
            Assert.That(ChainProgressionRules.CanStartProgression(true, false, false), Is.False);
            Assert.That(ChainProgressionRules.CanStartProgression(false, true, false), Is.False);
            Assert.That(ChainProgressionRules.CanStartProgression(false, false, true), Is.False);
        }

        [Test]
        public void CanStartProgression_True_WhenNoLocksHeld()
        {
            Assert.That(ChainProgressionRules.CanStartProgression(false, false, false), Is.True);
        }

        [Test]
        public void ShouldAbortPreloadAfterFailedLoad_True_WhenLoadFailed()
        {
            Assert.That(ChainProgressionRules.ShouldAbortPreloadAfterFailedLoad(loadSucceeded: false), Is.True);
            Assert.That(ChainProgressionRules.ShouldAbortPreloadAfterFailedLoad(loadSucceeded: true), Is.False);
        }

        [Test]
        public void ShouldDeferTrailingHubReanchor_True_WhenRunHasNotEnded()
        {
            Assert.That(ChainProgressionRules.ShouldDeferTrailingHubReanchor(runHasEnded: false), Is.True);
            Assert.That(ChainProgressionRules.ShouldDeferTrailingHubReanchor(runHasEnded: true), Is.False);
        }

        [Test]
        public void ShouldSealStartHubEast_True_WhenNextGateMissing()
        {
            Assert.That(ChainProgressionRules.ShouldSealStartHubEast(nextGateLoaded: false), Is.True);
            Assert.That(ChainProgressionRules.ShouldSealStartHubEast(nextGateLoaded: true), Is.False);
        }

        [Test]
        public void ShouldCatchUpGateByModulePosition_True_WhenPastModuleEvenIfNotInThroat()
        {
            Assert.That(
                ChainProgressionRules.ShouldCatchUpGateByModulePosition(
                    playerInThroat: false,
                    playerOnOrPastModule: true),
                Is.True);
            Assert.That(
                ChainProgressionRules.ShouldCatchUpGateByModulePosition(
                    playerInThroat: true,
                    playerOnOrPastModule: false),
                Is.True);
            Assert.That(
                ChainProgressionRules.ShouldCatchUpGateByModulePosition(
                    playerInThroat: false,
                    playerOnOrPastModule: false),
                Is.False);
        }

        [Test]
        public void CanCommitTrailingHubIndex_False_WhenHubMissing()
        {
            Assert.That(ChainProgressionRules.CanCommitTrailingHubIndex(trailingHubLoaded: false), Is.False);
            Assert.That(ChainProgressionRules.CanCommitTrailingHubIndex(trailingHubLoaded: true), Is.True);
        }

        [Test]
        public void ShouldRetryReanchorAtTrailingHub_True_OnlyWhenEndedWithHubLoaded()
        {
            Assert.That(
                ChainProgressionRules.ShouldRetryReanchorAtTrailingHub(
                    atTrailingHubIndex: true,
                    trailingHubLoaded: true,
                    reanchorInProgress: false,
                    runHasEnded: true),
                Is.True);
            Assert.That(
                ChainProgressionRules.ShouldRetryReanchorAtTrailingHub(
                    atTrailingHubIndex: true,
                    trailingHubLoaded: true,
                    reanchorInProgress: false,
                    runHasEnded: false),
                Is.False);
            Assert.That(
                ChainProgressionRules.ShouldRetryReanchorAtTrailingHub(
                    atTrailingHubIndex: true,
                    trailingHubLoaded: false,
                    reanchorInProgress: false,
                    runHasEnded: true),
                Is.False);
            Assert.That(
                ChainProgressionRules.ShouldRetryReanchorAtTrailingHub(
                    atTrailingHubIndex: false,
                    trailingHubLoaded: true,
                    reanchorInProgress: false,
                    runHasEnded: true),
                Is.False);
        }
    }
}
