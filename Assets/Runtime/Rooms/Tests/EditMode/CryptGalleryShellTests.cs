using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Room;
using RoomModule = TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms.Room;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.ProBuilder;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Rooms
{
    public class CryptGalleryShellTests
    {
        private const string PrefabPath = "Assets/Runtime/Kitbash/Rooms/CryptGallery.prefab";

        private static readonly Vector3[] Spawns =
        {
            new(-18f, 0f, 0f),
            new(-17f, 6f, 0f),
            new(-9f, 8f, 0f),
            new(20.5f, 6f, 0f),
            new(-36.5f, 16f, 0f),
            new(38.4f, 16f, 0f),
        };

        private GameObject root;

        [SetUp]
        public void SetUp()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            Assume.That(prefab, Is.Not.Null, $"Missing {PrefabPath}. Run Action Roguelite/Build Crypt Gallery.");
            this.root = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            foreach (var mesh in this.root.GetComponentsInChildren<ProBuilderMesh>(true))
            {
                mesh.ToMesh();
                mesh.Refresh();
            }

            Physics.SyncTransforms();
        }

        [TearDown]
        public void TearDown()
        {
            if (this.root != null)
            {
                Object.DestroyImmediate(this.root);
            }
        }

        [Test]
        public void Couplers_SitOnTheWalkAtTheOuterFaces()
        {
            var module = this.root.GetComponent<LevelModule>();
            Assert.That(module.PreviousCoupler.transform.localPosition, Is.EqualTo(new Vector3(-42f, 0f, 0f)));
            Assert.That(module.NextCoupler.transform.localPosition, Is.EqualTo(new Vector3(42f, 0f, 0f)));

            var room = this.root.GetComponent<RoomModule>();
            Assert.That(room.RoomType, Is.EqualTo(RoomType.Horde));
            Assert.That(room.RoomId, Is.EqualTo("CryptGallery"));
        }

        [Test]
        public void SpawnPoints_SitOnTheirWalkHeights()
        {
            var points = this.root.GetComponentsInChildren<EnemySpawnPoint>();
            Assert.That(points, Has.Length.EqualTo(6));
            foreach (var expected in Spawns)
            {
                var found = false;
                foreach (var point in points)
                {
                    if (Mathf.Abs(point.transform.localPosition.y - expected.y) > 0.05f)
                    {
                        continue;
                    }

                    if (Vector3.Distance(point.transform.localPosition, expected) > 0.05f)
                    {
                        continue;
                    }

                    found = true;
                    break;
                }

                Assert.That(found, Is.True, $"Missing spawn at {expected}.");
            }
        }

        [Test]
        public void GalleryLips_AreOpenEdges()
        {
            // Just inside the slab the ramp climbs onto. The hit is that slab's top, not a ramp buried in it.
            AssertLip("landing", -21.8f, 6f, 4f);
            AssertLip("upper landing", -19.8f, 10f, 9f);
            AssertLip("choir", 18.2f, 6f, 4f);
            AssertLip("step", 27.8f, 8f, 6f);
            AssertLip("high step", 31.8f, 10f, 9f);
            AssertLip("door nook", -32.2f, 16f, 14f);
            AssertLip("vault floor", 36.2f, 16f, 14f);
        }

        [Test]
        public void Shaft_HasNoColliderBetweenTheFloorAndTheSpring()
        {
            foreach (var x in new[] { -5f, 0f, 5f })
            {
                foreach (var z in new[] { -5f, 0f, 5f })
                {
                    var hit = Physics.Raycast(
                        new Vector3(x, 21f, z),
                        Vector3.down,
                        out _,
                        20.5f,
                        Physics.DefaultRaycastLayers,
                        QueryTriggerInteraction.Ignore);
                    Assert.That(hit, Is.False, $"Shaft at ({x}, {z}) should be open from y = 0.5 to y = 21.");
                }
            }

            var enclosed = Physics.Raycast(
                new Vector3(0f, 10f, 0f),
                Vector3.forward,
                out var backWall,
                20f,
                Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore);
            Assert.That(enclosed, Is.True, "The back wall still closes the shaft.");
            Assert.That(backWall.point.z, Is.EqualTo(10f).Within(0.05f));
        }

        [Test]
        public void HighestWalk_Is16_AndTheSpringUnderside_Is22()
        {
            var highest = 0f;
            for (var x = -39f; x <= 39f; x += 1f)
            {
                if (!Physics.Raycast(
                        new Vector3(x, 20f, 0f),
                        Vector3.down,
                        out var hit,
                        20f,
                        Physics.DefaultRaycastLayers,
                        QueryTriggerInteraction.Ignore))
                {
                    continue;
                }

                highest = Mathf.Max(highest, hit.point.y);
            }

            Assert.That(highest, Is.EqualTo(16f).Within(0.05f));

            AssertSpring(-41f);
            AssertSpring(41f);
        }

        private static void AssertLip(string name, float x, float top, float underside)
        {
            var down = Physics.Raycast(
                new Vector3(x, top + 2f, 0f),
                Vector3.down,
                out var topHit,
                3f,
                Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore);
            Assert.That(down, Is.True, $"{name} lip should have a walk surface.");
            Assert.That(topHit.point.y, Is.EqualTo(top).Within(0.05f), $"{name} walk top.");
            Assert.That(AtomName(topHit), Does.Not.Contain("Ramp"), $"{name} lip is a ramp volume.");

            var up = Physics.Raycast(
                new Vector3(x, underside - 1.5f, 0f),
                Vector3.up,
                out var underHit,
                3f,
                Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore);
            Assert.That(up, Is.True, $"{name} should have air under the lip.");
            Assert.That(underHit.point.y, Is.EqualTo(underside).Within(0.05f), $"{name} underside.");
            Assert.That(AtomName(underHit), Does.Not.Contain("Ramp"), $"{name} ramp continues under the slab.");
        }

        private static void AssertSpring(float x)
        {
            var hit = Physics.Raycast(
                new Vector3(x, 10f, 0f),
                Vector3.up,
                out var spring,
                20f,
                Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore);
            Assert.That(hit, Is.True, $"Ceiling spring at x = {x}.");
            Assert.That(spring.point.y, Is.EqualTo(22f).Within(0.05f));
            Assert.That(AtomName(spring), Does.Contain("Ceiling"));
        }

        private static string AtomName(RaycastHit hit)
        {
            var transform = hit.collider.transform;
            return transform.parent != null ? transform.parent.name : transform.name;
        }
    }
}
