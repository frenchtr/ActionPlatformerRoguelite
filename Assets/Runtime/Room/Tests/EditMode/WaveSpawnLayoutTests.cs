using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Room;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Room.Tests.EditMode
{
    public class WaveSpawnLayoutTests
    {
        [Test]
        public void BuildPositions_SpreadsCountAcrossBand_WithMinSpacing()
        {
            var a = new GameObject("a").transform;
            var b = new GameObject("b").transform;
            a.position = new Vector3(-4f, 0f, 0f);
            b.position = new Vector3(4f, 0f, 0f);

            var positions = WaveSpawnLayout.BuildPositions(new[] { a, b }, 5, minSpacing: 1.25f);

            Assert.That(positions.Length, Is.EqualTo(5));
            Assert.That(positions[0].x, Is.EqualTo(-4f).Within(0.01f));
            Assert.That(positions[^1].x, Is.EqualTo(4f).Within(0.01f));
            for (var i = 1; i < positions.Length; i++)
            {
                Assert.That(positions[i].x - positions[i - 1].x, Is.GreaterThanOrEqualTo(1.24f));
                Assert.That(positions[i].y, Is.EqualTo(WaveSpawnLayout.DefaultSpawnLift).Within(0.001f));
            }

            Object.DestroyImmediate(a.gameObject);
            Object.DestroyImmediate(b.gameObject);
        }

        [Test]
        public void BuildPositions_ExpandsNarrowBand_WhenNeededForSpacing()
        {
            var a = new GameObject("a").transform;
            a.position = new Vector3(0f, 1f, 2f);

            var positions = WaveSpawnLayout.BuildPositions(new[] { a }, 3, minSpacing: 1.25f);

            Assert.That(positions.Length, Is.EqualTo(3));
            Assert.That(positions[1].x, Is.EqualTo(0f).Within(0.01f));
            Assert.That(positions[2].x - positions[0].x, Is.EqualTo(2.5f).Within(0.01f));
            Assert.That(positions[0].y, Is.EqualTo(1f + WaveSpawnLayout.DefaultSpawnLift).Within(0.001f));
            Assert.That(positions[0].z, Is.EqualTo(2f).Within(0.001f));

            Object.DestroyImmediate(a.gameObject);
        }
    }
}
