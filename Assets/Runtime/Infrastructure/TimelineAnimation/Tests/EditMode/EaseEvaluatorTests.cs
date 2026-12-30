using NUnit.Framework;
using PrimeTween;
using TravisRFrench.ActionPlatformerRoguelite.Infrastructure.TimelineAnimation;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode
{
    public class EaseEvaluatorTests
    {
        [Test]
        public void Evaluate_Linear_ReturnsNormalizedTime()
        {
            var settings = new EaseSettings(Ease.Linear);
            Assert.That(EaseEvaluator.Evaluate(0f, settings), Is.EqualTo(0f));
            Assert.That(EaseEvaluator.Evaluate(0.5f, settings), Is.EqualTo(0.5f).Within(1e-5f));
            Assert.That(EaseEvaluator.Evaluate(1f, settings), Is.EqualTo(1f));
        }

        [Test]
        public void Evaluate_Default_MapsToLinear()
        {
            var settings = new EaseSettings(Ease.Default);
            Assert.That(EaseEvaluator.Evaluate(0.25f, settings), Is.EqualTo(0.25f).Within(1e-5f));
        }

        [Test]
        public void Evaluate_CustomCurve_UsesAnimationCurve()
        {
            var curve = AnimationCurve.Linear(0f, 0f, 1f, 1f);
            curve.AddKey(new Keyframe(0.5f, 1f));
            var settings = new EaseSettings(Ease.Custom, curve);
            var value = EaseEvaluator.Evaluate(0.5f, settings);
            Assert.That(value, Is.EqualTo(curve.Evaluate(0.5f)).Within(1e-5f));
        }

        [Test]
        public void Evaluate_CustomWithoutCurve_FallsBackToNormalizedTime()
        {
            var settings = new EaseSettings(Ease.Custom, null);
            Assert.That(EaseEvaluator.Evaluate(0.7f, settings), Is.EqualTo(0.7f).Within(1e-5f));
        }

        [Test]
        public void Evaluate_ClampsNormalizedTime()
        {
            var settings = new EaseSettings(Ease.Linear);
            Assert.That(EaseEvaluator.Evaluate(-1f, settings), Is.EqualTo(0f));
            Assert.That(EaseEvaluator.Evaluate(2f, settings), Is.EqualTo(1f));
        }

        [Test]
        public void Evaluate_OutQuad_DiffersFromLinearAtMidpoint()
        {
            var linear = EaseEvaluator.Evaluate(0.5f, new EaseSettings(Ease.Linear));
            var outQuad = EaseEvaluator.Evaluate(0.5f, new EaseSettings(Ease.OutQuad));
            Assert.That(outQuad, Is.Not.EqualTo(linear).Within(1e-4f));
            Assert.That(outQuad, Is.GreaterThan(linear));
        }
    }
}
