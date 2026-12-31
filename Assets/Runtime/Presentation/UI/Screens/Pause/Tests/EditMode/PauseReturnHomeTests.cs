using System.Threading.Tasks;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Application.Run;
using TravisRFrench.ActionPlatformerRoguelite.Content.Run;
using TravisRFrench.ActionPlatformerRoguelite.Content.Run.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Run;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Run.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Screens.Pause;
using UnityEngine;
using UnityEngine.TestTools;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.UI.Screens.Pause
{
    public class PauseReturnHomeTests
    {
        [Test]
        public async Task ReturnUnderCover_CallsReturnHome_ThenDismisses()
        {
            var lifecycle = new FakeRunLifecycle();
            var interactable = true;
            var dismissed = false;

            await PauseReturnHome.ReturnUnderCoverAsync(
                lifecycle,
                value => interactable = value,
                () => dismissed = true);

            Assert.That(interactable, Is.False);
            Assert.That(lifecycle.ReturnHomeCalls, Is.EqualTo(1));
            Assert.That(dismissed, Is.True);
        }

        [Test]
        public async Task ReturnUnderCover_WithNullLifecycle_StillDismisses()
        {
            var dismissed = false;
            LogAssert.Expect(
                LogType.Error,
                "[PauseReturnHome] No RunController / IRunLifecycle — return home skipped.");

            await PauseReturnHome.ReturnUnderCoverAsync(
                null,
                _ => { },
                () => dismissed = true);

            Assert.That(dismissed, Is.True);
        }

        [Test]
        public async Task ReturnUnderCover_DismissesEvenWhenReturnThrows()
        {
            var lifecycle = new FakeRunLifecycle { ThrowOnReturn = true };
            var dismissed = false;

            try
            {
                await PauseReturnHome.ReturnUnderCoverAsync(
                    lifecycle,
                    _ => { },
                    () => dismissed = true);
                Assert.Fail("Expected return-home exception to propagate.");
            }
            catch (System.InvalidOperationException)
            {
            }

            Assert.That(dismissed, Is.True);
            Assert.That(lifecycle.ReturnHomeCalls, Is.EqualTo(1));
        }

        private sealed class FakeRunLifecycle : IRunLifecycle
        {
            public int ReturnHomeCalls { get; private set; }

            public bool ThrowOnReturn { get; set; }

            public bool RunActive => true;

            public Task BeginRunAsync(StarterKitDefinition starterKit) => Task.CompletedTask;

            public Task RecoverFromDeathAsync() => Task.CompletedTask;

            public Task ReturnHomeAsync()
            {
                this.ReturnHomeCalls++;
                if (this.ThrowOnReturn)
                {
                    throw new System.InvalidOperationException("return home failed");
                }

                return Task.CompletedTask;
            }
        }
    }
}
