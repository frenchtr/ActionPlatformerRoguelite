using NUnit.Framework;
using PrimeTween;
using TravisRFrench.ActionPlatformerRoguelite.Infrastructure.TimelineAnimation;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode
{
    public class ClipValueEvaluatorTests
    {
        [Test]
        public void EvaluateVector3_Absolute_LinearMidpoint()
        {
            var value = ClipValueEvaluator.EvaluateVector3(
                Vector3.zero,
                new Vector3(10f, 0f, 0f),
                0.5f,
                new EaseSettings(Ease.Linear),
                ValueMode.Absolute,
                rest: new Vector3(100f, 0f, 0f));

            Assert.That(value.x, Is.EqualTo(5f).Within(1e-4f));
        }

        [Test]
        public void EvaluateVector3_Relative_AddsRest()
        {
            var rest = new Vector3(2f, 0f, 0f);
            var value = ClipValueEvaluator.EvaluateVector3(
                Vector3.zero,
                new Vector3(3f, 0f, 0f),
                1f,
                new EaseSettings(Ease.Linear),
                ValueMode.Relative,
                rest);

            Assert.That(value.x, Is.EqualTo(5f).Within(1e-4f));
        }

        [Test]
        public void ToContributionValue_Additive_ReturnsDeltaFromRest()
        {
            var rest = new Vector3(1f, 0f, 0f);
            var absolute = new Vector3(4f, 0f, 0f);
            var contribution = ClipValueEvaluator.ToContributionValue(absolute, rest, BlendMode.Additive);
            Assert.That(contribution.x, Is.EqualTo(3f).Within(1e-4f));
        }

        [Test]
        public void EvaluateQuaternion_Absolute_ReachesEnd()
        {
            var value = ClipValueEvaluator.EvaluateQuaternion(
                Vector3.zero,
                new Vector3(0f, 90f, 0f),
                1f,
                new EaseSettings(Ease.Linear),
                ValueMode.Absolute,
                Quaternion.identity);

            Assert.That(Quaternion.Angle(value, Quaternion.Euler(0f, 90f, 0f)), Is.LessThan(0.1f));
        }

        [Test]
        public void EvaluateQuaternion_Relative_MultipliesRest()
        {
            var rest = Quaternion.Euler(0f, 90f, 0f);
            var value = ClipValueEvaluator.EvaluateQuaternion(
                Vector3.zero,
                new Vector3(0f, 90f, 0f),
                1f,
                new EaseSettings(Ease.Linear),
                ValueMode.Relative,
                rest);

            Assert.That(Quaternion.Angle(value, Quaternion.Euler(0f, 180f, 0f)), Is.LessThan(0.1f));
        }

        [Test]
        public void EvaluateFloat_Relative_AddsRest()
        {
            var value = ClipValueEvaluator.EvaluateFloat(
                0f,
                0.25f,
                1f,
                new EaseSettings(Ease.Linear),
                ValueMode.Relative,
                rest: 0.5f);

            Assert.That(value, Is.EqualTo(0.75f).Within(1e-4f));
        }

        [Test]
        public void EvaluateVector2_Absolute_LinearMidpoint()
        {
            var value = ClipValueEvaluator.EvaluateVector2(
                Vector2.zero,
                new Vector2(10f, 0f),
                0.5f,
                new EaseSettings(Ease.Linear),
                ValueMode.Absolute,
                Vector2.zero);

            Assert.That(value.x, Is.EqualTo(5f).Within(1e-4f));
        }

        [Test]
        public void EvaluateColor_Absolute_ReachesEnd()
        {
            var value = ClipValueEvaluator.EvaluateColor(
                Color.black,
                Color.white,
                1f,
                new EaseSettings(Ease.Linear),
                ValueMode.Absolute,
                Color.red);

            Assert.That(value.r, Is.EqualTo(1f).Within(1e-4f));
            Assert.That(value.g, Is.EqualTo(1f).Within(1e-4f));
            Assert.That(value.b, Is.EqualTo(1f).Within(1e-4f));
        }
    }
}
