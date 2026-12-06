using NUnit.Framework;
using UnityEngine;
using Random = System.Random;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Room.Tests.EditMode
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
        public void Select_CountAbovePointCount_UsesEachPointOnce()
        {
            var points = this.CreatePoints();
            try
            {
                var poses = WaveSpawnLayout.Select(points, 10, new Random(3));

                Assert.That(poses.Length, Is.EqualTo(points.Length));
                for (var i = 0; i < points.Length; i++)
                {
                    var matched = 0;
                    for (var p = 0; p < poses.Length; p++)
                    {
                        if (Matches(poses[p], points[i]))
                        {
                            matched++;
                        }
                    }

                    Assert.That(matched, Is.EqualTo(1), points[i].name);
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

                Assert.That(poses.Length, Is.EqualTo(2));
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
