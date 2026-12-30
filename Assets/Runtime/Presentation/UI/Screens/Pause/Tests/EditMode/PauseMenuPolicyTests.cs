using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Screens.Pause;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.UI.Screens.Pause
{
    public class PauseMenuPolicyTests
    {
        [Test]
        public void Toggle_WhenNothingOwnsTheScreen_ShowsPause()
        {
            var result = PauseMenuPolicy.Toggle(
                pauseIsActive: false,
                otherExclusiveScreen: false,
                anyOverlay: false);

            Assert.That(result, Is.EqualTo(PauseToggleResult.Shown));
        }

        [Test]
        public void Toggle_WhenPauseIsActive_HidesPause()
        {
            var result = PauseMenuPolicy.Toggle(
                pauseIsActive: true,
                otherExclusiveScreen: false,
                anyOverlay: false);

            Assert.That(result, Is.EqualTo(PauseToggleResult.Hidden));
        }

        [Test]
        public void Toggle_WhenAnotherExclusiveScreenIsOpen_IgnoresPause()
        {
            var result = PauseMenuPolicy.Toggle(
                pauseIsActive: false,
                otherExclusiveScreen: true,
                anyOverlay: false);

            Assert.That(result, Is.EqualTo(PauseToggleResult.Ignored));
        }

        [Test]
        public void Toggle_WhenAnOverlayIsOpen_IgnoresPause()
        {
            var result = PauseMenuPolicy.Toggle(
                pauseIsActive: false,
                otherExclusiveScreen: false,
                anyOverlay: true);

            Assert.That(result, Is.EqualTo(PauseToggleResult.Ignored));
        }

        [Test]
        public void ResumeOnCancel_WhenPauseIsOpen_Resumes()
        {
            Assert.IsTrue(PauseMenuPolicy.ResumeOnCancel(
                pauseIsActive: true,
                returningHome: false,
                openedThisFrame: false));
        }

        [Test]
        public void ResumeOnCancel_OnTheFramePauseOpened_DoesNotResume()
        {
            Assert.IsFalse(PauseMenuPolicy.ResumeOnCancel(
                pauseIsActive: true,
                returningHome: false,
                openedThisFrame: true));
        }

        [Test]
        public void ResumeOnCancel_WhileReturningHome_DoesNotResume()
        {
            Assert.IsFalse(PauseMenuPolicy.ResumeOnCancel(
                pauseIsActive: true,
                returningHome: true,
                openedThisFrame: false));
        }

        [Test]
        public void ResumeOnCancel_WhenPauseIsClosed_DoesNothing()
        {
            Assert.IsFalse(PauseMenuPolicy.ResumeOnCancel(
                pauseIsActive: false,
                returningHome: false,
                openedThisFrame: false));
        }

        [Test]
        public void ResumeOnCancel_WhenSettingsAreOpen_DoesNotResume()
        {
            Assert.IsFalse(PauseMenuPolicy.ResumeOnCancel(
                pauseIsActive: true,
                returningHome: false,
                openedThisFrame: false,
                settingsOpen: true));
        }

        [Test]
        public void CloseSettingsOnCancel_WhenSettingsAreOpen_ClosesSettings()
        {
            Assert.IsTrue(PauseMenuPolicy.CloseSettingsOnCancel(
                pauseIsActive: true,
                settingsOpen: true,
                openedThisFrame: false));
        }

        [Test]
        public void CloseSettingsOnCancel_OnTheFramePauseOpened_DoesNotClose()
        {
            Assert.IsFalse(PauseMenuPolicy.CloseSettingsOnCancel(
                pauseIsActive: true,
                settingsOpen: true,
                openedThisFrame: true));
        }

        [Test]
        public void CloseSettingsOnCancel_WhenSettingsAreClosed_DoesNothing()
        {
            Assert.IsFalse(PauseMenuPolicy.CloseSettingsOnCancel(
                pauseIsActive: true,
                settingsOpen: false,
                openedThisFrame: false));
        }
    }
}
