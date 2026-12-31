using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.HUD.BloodVignette;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode
{
    public class BloodVignetteOpacityTests
    {
        [Test]
        public void OpacityFor_DefaultCurve_IsClearAtFullHealth()
        {
            Assert.That(BloodVignetteView.OpacityFor(1f, BloodVignetteView.DefaultAlphaByHealth()), Is.EqualTo(0f));
        }

        [Test]
        public void OpacityFor_DefaultCurve_IsClearAtHalfHealth()
        {
            Assert.That(BloodVignetteView.OpacityFor(0.5f, BloodVignetteView.DefaultAlphaByHealth()), Is.EqualTo(0f).Within(0.0001f));
        }

        [Test]
        public void OpacityFor_DefaultCurve_IsHalfAtQuarterHealth()
        {
            Assert.That(BloodVignetteView.OpacityFor(0.25f, BloodVignetteView.DefaultAlphaByHealth()), Is.EqualTo(0.5f).Within(0.0001f));
        }

        [Test]
        public void OpacityFor_DefaultCurve_IsOpaqueWhenEmpty()
        {
            Assert.That(BloodVignetteView.OpacityFor(0f, BloodVignetteView.DefaultAlphaByHealth()), Is.EqualTo(1f));
        }

        [Test]
        public void OpacityFor_CustomCurve_UsesTheCurve()
        {
            var curve = AnimationCurve.Linear(0f, 1f, 1f, 0f);

            Assert.That(BloodVignetteView.OpacityFor(0.25f, curve), Is.EqualTo(0.75f).Within(0.0001f));
        }

        [Test]
        public void OpacityFor_MissingCurve_IsClear()
        {
            Assert.That(BloodVignetteView.OpacityFor(0f, null), Is.EqualTo(0f));
        }

        [Test]
        public void DisplayAlpha_OnIn_IsTheHealthCurveTarget()
        {
            Assert.That(BloodVignetteView.DisplayAlpha(0.5f, 1f, 0.25f), Is.EqualTo(0.5f).Within(0.0001f));
        }

        [Test]
        public void DisplayAlpha_OnIn_WhenTheCurveIsOpaque_IsOpaque()
        {
            Assert.That(BloodVignetteView.DisplayAlpha(1f, 1f, 0.25f), Is.EqualTo(1f).Within(0.0001f));
        }

        [Test]
        public void DisplayAlpha_OnOut_DropsFromThePeakByTheConfiguredAmount()
        {
            Assert.That(BloodVignetteView.DisplayAlpha(0.5f, 0f, 0.25f), Is.EqualTo(0.25f).Within(0.0001f));
        }

        [Test]
        public void DisplayAlpha_OnOut_ClampsAtClearWhenTheDropExceedsThePeak()
        {
            Assert.That(BloodVignetteView.DisplayAlpha(0.1f, 0f, 0.25f), Is.EqualTo(0f));
        }
    }
}
