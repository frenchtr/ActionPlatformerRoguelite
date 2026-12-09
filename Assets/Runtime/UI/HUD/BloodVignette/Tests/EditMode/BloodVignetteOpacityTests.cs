using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.BloodVignette;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode
{
    public class BloodVignetteOpacityTests
    {
        private const float VisibleBelow = 0.5f;

        [Test]
        public void OpacityFor_FullHealth_IsClear()
        {
            Assert.That(BloodVignetteView.OpacityFor(1f, VisibleBelow), Is.EqualTo(0f));
        }

        [Test]
        public void OpacityFor_AtThreshold_IsClear()
        {
            Assert.That(BloodVignetteView.OpacityFor(0.5f, VisibleBelow), Is.EqualTo(0f));
        }

        [Test]
        public void OpacityFor_HalfwayThroughTheWindow_IsHalf()
        {
            Assert.That(BloodVignetteView.OpacityFor(0.25f, VisibleBelow), Is.EqualTo(0.5f).Within(0.0001f));
        }

        [Test]
        public void OpacityFor_EmptyHealth_IsOpaque()
        {
            Assert.That(BloodVignetteView.OpacityFor(0f, VisibleBelow), Is.EqualTo(1f));
        }
    }
}
