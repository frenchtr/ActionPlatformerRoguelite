using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Screens.Pause;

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
    }
}
