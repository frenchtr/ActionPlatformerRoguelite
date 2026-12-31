using NUnit.Framework;
using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters;
using Random = System.Random;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters.Tests.EditMode
{
    public class WaveSpawnLayoutTests
    {
        [Test]
        public void Select_SeededDraw_RepeatsAndStaysOnThePoints()
        {
            var points = this.CreatePoints();
            try
            {
                var first = WaveSpawnLayout.Select(points, 2, new Random(11));
                var again = WaveSpawnLayout.Select(points, 2, new Random(11));

                Assert.That(first.Length, Is.EqualTo(2));
                Assert.That(again.Length, Is.EqualTo(2));
                AssertPoseEqual(first[0], again[0]);
                AssertPoseEqual(first[1], again[1]);
                AssertMatchesAPoint(first[0], points);
                AssertMatchesAPoint(first[1], points);
                Assert.That(first[0].Position, Is.Not.EqualTo(first[1].Position));
            }
            finally
            {
                Destroy(points);
            }
        }

        [Test]
        public void Select_DifferentSeed_CanChooseAnotherPair()
        {
            var points = this.CreatePoints();
            try
            {
                var first = WaveSpawnLayout.Select(points, 2, new Random(11));
                var differed = false;
                for (var seed = 12; seed < 40; seed++)
                {
                    var other = WaveSpawnLayout.Select(points, 2, new Random(seed));
                    if (other[0].Position != first[0].Position || other[1].Position != first[1].Position)
                    {
                        differed = true;
                        break;
                    }
                }

                Assert.That(differed, Is.True);
            }
            finally
            {
                Destroy(points);
            }
        }

        [Test]
        public void ResolveCount_KeepsASmallWave_AndCapsALargeOneAtSixtyPercent()
        {
            const int points = 10;
            var low = (points * WaveSpawnLayout.MinUsePercent) / 100;

            Assert.That(WaveSpawnLayout.ResolveCount(low - 1, points), Is.EqualTo(low - 1));
            Assert.That(WaveSpawnLayout.ResolveCount(4, points), Is.EqualTo(4));
            Assert.That(
                WaveSpawnLayout.ResolveCount(points, points),
                Is.EqualTo((points * WaveSpawnLayout.MaxUsePercent) / 100));
            Assert.That(WaveSpawnLayout.ResolveCount(100, points), Is.EqualTo(6));
            Assert.That(WaveSpawnLayout.ResolveCount(13, 9), Is.EqualTo(5));
            Assert.That(WaveSpawnLayout.ResolveCount(3, 1), Is.EqualTo(1));
            Assert.That(WaveSpawnLayout.ResolveCount(0, points), Is.EqualTo(0));
            Assert.That(WaveSpawnLayout.ResolveCount(4, 0), Is.EqualTo(0));
        }

        [Test]
        public void Select_CountAboveTheUseCap_LeavesPointsEmpty()
        {
            var points = this.CreatePoints();
            try
            {
                var poses = WaveSpawnLayout.Select(points, 10, new Random(3));
                var expected = WaveSpawnLayout.ResolveCount(10, points.Length);

                Assert.That(poses.Length, Is.EqualTo(expected));
                Assert.That(poses.Length, Is.LessThan(points.Length));
                for (var i = 0; i < poses.Length; i++)
                {
                    AssertMatchesAPoint(poses[i], points);
                    for (var j = i + 1; j < poses.Length; j++)
                    {
                        Assert.That(poses[i].Position, Is.Not.EqualTo(poses[j].Position));
                    }
                }
            }
            finally
            {
                Destroy(points);
            }
        }

        [Test]
        public void Select_SkipsNullPoints_AndEmptyRequests()
        {
            var points = this.CreatePoints();
            try
            {
                var poses = WaveSpawnLayout.Select(
                    new[] { points[0], null, points[1] },
                    5,
                    new Random(1));

                Assert.That(poses.Length, Is.EqualTo(1));
                AssertMatchesAPoint(poses[0], new[] { points[0], points[1] });

                var wide = WaveSpawnLayout.Select(
                    new[] { points[0], null, points[1], points[2], points[3], points[4] },
                    3,
                    new Random(1));
                Assert.That(wide.Length, Is.EqualTo(3));

                Assert.That(WaveSpawnLayout.Select(null, 2, new Random(1)), Is.Empty);
                Assert.That(WaveSpawnLayout.Select(points, 0, new Random(1)), Is.Empty);
            }
            finally
            {
                Destroy(points);
            }
        }

        private Transform[] CreatePoints()
        {
            return new[]
            {
                Point("a", new Vector3(0f, 0f, 0f), 0f),
                Point("b", new Vector3(1f, 2f, 0f), 30f),
                Point("c", new Vector3(10f, 0f, 1f), 90f),
                Point("d", new Vector3(4f, 3f, -1f), 180f),
                Point("e", new Vector3(-6f, 1f, 2f), -45f),
            };
        }

        private static Transform Point(string name, Vector3 position, float yaw)
        {
            var go = new GameObject(name);
            go.transform.position = position;
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            return go.transform;
        }

        private static void AssertMatchesAPoint(WaveSpawnLayout.SpawnPose pose, Transform[] points)
        {
            for (var i = 0; i < points.Length; i++)
            {
                if (Matches(pose, points[i]))
                {
                    return;
                }
            }

            Assert.Fail($"Pose {pose.Position} did not match a spawn point.");
        }

        private static bool Matches(WaveSpawnLayout.SpawnPose pose, Transform point)
        {
            var expected = point.position;
            expected.y += WaveSpawnLayout.DefaultSpawnLift;
            return Vector3.Distance(pose.Position, expected) < 0.001f
                && Quaternion.Angle(pose.Rotation, point.rotation) < 0.01f;
        }

        private static void AssertPoseEqual(WaveSpawnLayout.SpawnPose a, WaveSpawnLayout.SpawnPose b)
        {
            Assert.That(Vector3.Distance(a.Position, b.Position), Is.LessThan(0.001f));
            Assert.That(Quaternion.Angle(a.Rotation, b.Rotation), Is.LessThan(0.01f));
        }

        private static void Destroy(Transform[] points)
        {
            for (var i = 0; i < points.Length; i++)
            {
                if (points[i] != null)
                {
                    UnityEngine.Object.DestroyImmediate(points[i].gameObject);
                }
            }
        }
    }
}
