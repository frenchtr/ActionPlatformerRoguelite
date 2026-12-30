using System.Threading.Tasks;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Application.Run;
using TravisRFrench.ActionPlatformerRoguelite.Content.Run;
using TravisRFrench.ActionPlatformerRoguelite.Content.Run.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Run;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Run.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Screens.RunSummary;
using UnityEngine;
using UnityEngine.TestTools;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.UI.Screens.RunSummary
{
    public class RunSummaryDeathRecoveryTests
    {
        [Test]
        public async Task RecoverUnderCover_CallsRecoverFromDeath_ThenDismisses()
        {
            var lifecycle = new FakeRunLifecycle();
            var returnInteractable = true;
            var dismissed = false;

            await RunSummaryDeathRecovery.RecoverUnderCoverAsync(
                lifecycle,
                interactable => returnInteractable = interactable,
                () => dismissed = true);

            Assert.That(returnInteractable, Is.False);
            Assert.That(lifecycle.RecoverCalls, Is.EqualTo(1));
            Assert.That(dismissed, Is.True);
        }

        [Test]
        public async Task RecoverUnderCover_WithNullLifecycle_StillDismisses()
        {
            var dismissed = false;
            LogAssert.Expect(
                LogType.Error,
                "[RunSummaryDeathRecovery] No RunController / IRunLifecycle — death recovery skipped.");

            await RunSummaryDeathRecovery.RecoverUnderCoverAsync(
                null,
                _ => { },
                () => dismissed = true);

            Assert.That(dismissed, Is.True);
        }

        [Test]
        public async Task RecoverUnderCover_DismissesEvenWhenRecoverThrows()
        {
            var lifecycle = new FakeRunLifecycle { ThrowOnRecover = true };
            var dismissed = false;

            try
            {
                await RunSummaryDeathRecovery.RecoverUnderCoverAsync(
                    lifecycle,
                    _ => { },
                    () => dismissed = true);
                Assert.Fail("Expected recover exception to propagate.");
            }
            catch (System.InvalidOperationException)
            {
            }

            Assert.That(dismissed, Is.True);
            Assert.That(lifecycle.RecoverCalls, Is.EqualTo(1));
        }

        private sealed class FakeRunLifecycle : IRunLifecycle
        {
            public int RecoverCalls { get; private set; }

            public bool ThrowOnRecover { get; set; }

            public bool RunActive => false;

            public Task BeginRunAsync(StarterKitDefinition starterKit) => Task.CompletedTask;

            public Task RecoverFromDeathAsync()
            {
                this.RecoverCalls++;
                if (this.ThrowOnRecover)
                {
                    throw new System.InvalidOperationException("recover failed");
                }

                return Task.CompletedTask;
            }

            public Task ReturnHomeAsync()
            {
                return Task.CompletedTask;
            }
        }
    }
}
