using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Combat.ScreenShake;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Combat.ScreenShake;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Combat.ScreenShake.Tests.EditMode
{
    public class ScreenShakeVelocitySettingsTests
    {
        [Test]
        public void Sample_UsesInjectedRandomWithinEachAxisRange()
        {
            var settings = new ScreenShakeVelocitySettings
            {
                X = new Vector2(-0.2f, 0.2f),
                Y = new Vector2(-0.45f, -0.25f),
                Z = new Vector2(-0.05f, 0.05f),
            };

            var calls = 0;
            Vector3 SampleAt(float t)
            {
                return settings.Sample((min, max) =>
                {
                    calls++;
                    return Mathf.Lerp(min, max, t);
                });
            }

            var low = SampleAt(0f);
            var high = SampleAt(1f);
            var mid = SampleAt(0.5f);

            Assert.That(calls, Is.EqualTo(9));
            Assert.That(low, Is.EqualTo(new Vector3(-0.2f, -0.45f, -0.05f)).Using(Vector3EqualityComparer.Instance));
            Assert.That(high, Is.EqualTo(new Vector3(0.2f, -0.25f, 0.05f)).Using(Vector3EqualityComparer.Instance));
            Assert.That(mid.x, Is.EqualTo(0f).Within(0.0001f));
            Assert.That(mid.y, Is.EqualTo(-0.35f).Within(0.0001f));
            Assert.That(mid.z, Is.EqualTo(0f).Within(0.0001f));
        }

        [Test]
        public void Sample_NormalizesSwappedMinMax()
        {
            var settings = new ScreenShakeVelocitySettings
            {
                X = new Vector2(0.3f, -0.1f),
                Y = new Vector2(0.2f, 0.2f),
                Z = new Vector2(0.5f, -0.5f),
            };

            var sampled = settings.Sample((min, max) =>
            {
                Assert.That(min, Is.LessThanOrEqualTo(max));
                return min;
            });

            Assert.That(sampled, Is.EqualTo(new Vector3(-0.1f, 0.2f, -0.5f)).Using(Vector3EqualityComparer.Instance));
        }

        [Test]
        public void Sample_NullRandomRange_Throws()
        {
            var settings = new ScreenShakeVelocitySettings();
            Assert.That(() => settings.Sample(null), Throws.ArgumentNullException);
        }

        private sealed class Vector3EqualityComparer : System.Collections.Generic.IEqualityComparer<Vector3>
        {
            public static readonly Vector3EqualityComparer Instance = new();

            public bool Equals(Vector3 x, Vector3 y) =>
                Mathf.Approximately(x.x, y.x)
                && Mathf.Approximately(x.y, y.y)
                && Mathf.Approximately(x.z, y.z);

            public int GetHashCode(Vector3 obj) => obj.GetHashCode();
        }
    }
}
