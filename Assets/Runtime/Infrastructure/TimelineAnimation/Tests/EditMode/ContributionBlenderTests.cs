using System.Collections.Generic;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Infrastructure.TimelineAnimation;
using TravisRFrench.ActionPlatformerRoguelite.Infrastructure.TimelineAnimation.Blending;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode
{
    public class ContributionBlenderTests
    {
        [Test]
        public void Vector3_NoContributions_ReturnsRest()
        {
            var rest = new Vector3(1f, 2f, 3f);
            var result = Vector3ContributionBlender.Instance.Blend(rest, new List<AnimationContribution<Vector3>>());
            Assert.That(result, Is.EqualTo(rest));
        }

        [Test]
        public void Vector3_SingleOverrideFullWeight_ReturnsValue()
        {
            var rest = Vector3.zero;
            var target = new Vector3(10f, 0f, 0f);
            var contributions = new List<AnimationContribution<Vector3>>
            {
                new AnimationContribution<Vector3>(target, 1f, BlendMode.Override),
            };

            var result = Vector3ContributionBlender.Instance.Blend(rest, contributions);
            Assert.That(result.x, Is.EqualTo(10f).Within(1e-4f));
        }

        [Test]
        public void Vector3_PartialOverrideWeight_LeavesRestInfluence()
        {
            var rest = Vector3.zero;
            var contributions = new List<AnimationContribution<Vector3>>
            {
                new AnimationContribution<Vector3>(new Vector3(10f, 0f, 0f), 0.5f, BlendMode.Override),
            };

            var result = Vector3ContributionBlender.Instance.Blend(rest, contributions);
            Assert.That(result.x, Is.EqualTo(5f).Within(1e-4f));
        }

        [Test]
        public void Vector3_OverlappingOverrides_WeightAverage()
        {
            var rest = Vector3.zero;
            var contributions = new List<AnimationContribution<Vector3>>
            {
                new AnimationContribution<Vector3>(new Vector3(0f, 0f, 0f), 1f, BlendMode.Override),
                new AnimationContribution<Vector3>(new Vector3(10f, 0f, 0f), 1f, BlendMode.Override),
            };

            var result = Vector3ContributionBlender.Instance.Blend(rest, contributions);
            Assert.That(result.x, Is.EqualTo(5f).Within(1e-4f));
        }

        [Test]
        public void Vector3_Additive_AddsOnTopOfRest()
        {
            var rest = new Vector3(1f, 0f, 0f);
            var contributions = new List<AnimationContribution<Vector3>>
            {
                new AnimationContribution<Vector3>(new Vector3(2f, 0f, 0f), 1f, BlendMode.Additive),
            };

            var result = Vector3ContributionBlender.Instance.Blend(rest, contributions);
            Assert.That(result.x, Is.EqualTo(3f).Within(1e-4f));
        }

        [Test]
        public void Vector3_OverridePlusAdditive_AppliesAdditiveAfterOverride()
        {
            var rest = Vector3.zero;
            var contributions = new List<AnimationContribution<Vector3>>
            {
                new AnimationContribution<Vector3>(new Vector3(10f, 0f, 0f), 1f, BlendMode.Override),
                new AnimationContribution<Vector3>(new Vector3(1f, 0f, 0f), 1f, BlendMode.Additive),
            };

            var result = Vector3ContributionBlender.Instance.Blend(rest, contributions);
            Assert.That(result.x, Is.EqualTo(11f).Within(1e-4f));
        }

        [Test]
        public void Vector3_ZeroWeight_Ignored()
        {
            var rest = new Vector3(3f, 0f, 0f);
            var contributions = new List<AnimationContribution<Vector3>>
            {
                new AnimationContribution<Vector3>(new Vector3(99f, 0f, 0f), 0f, BlendMode.Override),
            };

            var result = Vector3ContributionBlender.Instance.Blend(rest, contributions);
            Assert.That(result, Is.EqualTo(rest));
        }

        [Test]
        public void Quaternion_SingleOverride_ReturnsValue()
        {
            var rest = Quaternion.identity;
            var target = Quaternion.Euler(0f, 90f, 0f);
            var contributions = new List<AnimationContribution<Quaternion>>
            {
                new AnimationContribution<Quaternion>(target, 1f, BlendMode.Override),
            };

            var result = QuaternionContributionBlender.Instance.Blend(rest, contributions);
            Assert.That(Quaternion.Angle(result, target), Is.LessThan(0.1f));
        }

        [Test]
        public void Quaternion_Additive_AppliesDeltaOnTopOfRest()
        {
            var rest = Quaternion.identity;
            var delta = Quaternion.Euler(0f, 45f, 0f);
            var contributions = new List<AnimationContribution<Quaternion>>
            {
                new AnimationContribution<Quaternion>(delta, 1f, BlendMode.Additive),
            };

            var result = QuaternionContributionBlender.Instance.Blend(rest, contributions);
            Assert.That(Quaternion.Angle(result, delta), Is.LessThan(0.1f));
        }

        [Test]
        public void Float_OverridePlusAdditive_AppliesAdditiveAfterOverride()
        {
            var contributions = new List<AnimationContribution<float>>
            {
                new AnimationContribution<float>(0.5f, 1f, BlendMode.Override),
                new AnimationContribution<float>(0.1f, 1f, BlendMode.Additive),
            };

            var result = FloatContributionBlender.Instance.Blend(0f, contributions);
            Assert.That(result, Is.EqualTo(0.6f).Within(1e-4f));
        }

        [Test]
        public void Color_SingleOverride_ReturnsValue()
        {
            var target = new Color(1f, 0f, 0f, 1f);
            var contributions = new List<AnimationContribution<Color>>
            {
                new AnimationContribution<Color>(target, 1f, BlendMode.Override),
            };

            var result = ColorContributionBlender.Instance.Blend(Color.white, contributions);
            Assert.That(result.r, Is.EqualTo(1f).Within(1e-4f));
            Assert.That(result.g, Is.EqualTo(0f).Within(1e-4f));
        }

        [Test]
        public void Vector2_OverlappingOverrides_WeightAverage()
        {
            var contributions = new List<AnimationContribution<Vector2>>
            {
                new AnimationContribution<Vector2>(Vector2.zero, 1f, BlendMode.Override),
                new AnimationContribution<Vector2>(new Vector2(10f, 0f), 1f, BlendMode.Override),
            };

            var result = Vector2ContributionBlender.Instance.Blend(Vector2.zero, contributions);
            Assert.That(result.x, Is.EqualTo(5f).Within(1e-4f));
        }
    }
}
