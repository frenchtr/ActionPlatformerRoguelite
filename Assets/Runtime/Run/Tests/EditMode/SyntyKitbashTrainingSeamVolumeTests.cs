using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Room;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms;
using UnityEditor;
using UnityEngine;
using RoomModule = TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms.Room;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Run.Tests.EditMode
{
    /// <summary>
    /// Training/TeachingHorde seam locks — kept separate so Crossroads switch-light work
    /// can land in <see cref="SyntyKitbashSeamVolumeTests"/> without merge fights.
    /// </summary>
    public class SyntyKitbashTrainingSeamVolumeTests
    {
        private const string TrainingPrefabPath =
            "Assets/Scenes/SyntyKitbash/EnchantedForestTraining.prefab";

        [Test]
        public void Training_EnterSpansCouplers_AndKeepsTeachingWaveDirector()
        {
            var root = PrefabUtility.LoadPrefabContents(TrainingPrefabPath);
            try
            {
                Assert.That(root.name, Is.EqualTo("EnchantedForestTraining"));

                var module = root.GetComponent<LevelModule>();
                Assert.That(module, Is.Not.Null);
                Assert.That(
                    module.PreviousCoupler.transform.localPosition.x,
                    Is.EqualTo(-21f).Within(0.01f),
                    "Training previous coupler sits on the outer west footpath so the passage floor meets the path.");
                Assert.That(
                    module.NextCoupler.transform.localPosition.x,
                    Is.EqualTo(20f).Within(0.01f),
                    "Training next coupler sits on the outer east footpath so the passage floor meets the path.");

                var room = root.GetComponent<RoomModule>();
                Assert.That(room, Is.Not.Null);
                Assert.That(room.RoomType, Is.EqualTo(RoomType.Horde));
                Assert.That(room.RoomId, Is.EqualTo("TeachingHorde"));

                var enter = FindEnterSize(root);
                Assert.That(
                    enter.x,
                    Is.GreaterThanOrEqualTo(42f),
                    "Enter must cover coupler-to-coupler so TeachingHorde beginOnRoomEnter arms at the seam.");
                Assert.That(
                    enter.z,
                    Is.GreaterThanOrEqualTo(24f),
                    "Enter Z must cover dense kitbash GroundFill so presence is not missed on the play pad.");

                var director = root.GetComponentInChildren<RoomWaveDirector>(true);
                Assert.That(director, Is.Not.Null, "Teaching RoomWaveDirector must remain on the Training kitbash.");
                Assert.That(director.RoomId, Is.EqualTo("TeachingHorde"));
                Assert.That(director.WaitsForRoomEnter, Is.True);

                var snapWest = FindChildNamed(root.transform, "SnapWest");
                var snapEast = FindChildNamed(root.transform, "SnapEast");
                Assert.That(snapWest, Is.Not.Null);
                Assert.That(snapEast, Is.Not.Null);
                Assert.That(snapWest.localPosition.x, Is.EqualTo(-20f).Within(0.01f));
                Assert.That(snapEast.localPosition.x, Is.EqualTo(20f).Within(0.01f));

                Assert.That(FindChildNamed(root.transform, "Spawn_0"), Is.Not.Null);
                Assert.That(FindChildNamed(root.transform, "Spawn_1"), Is.Not.Null);
                Assert.That(FindChildNamed(root.transform, "Spawn_2"), Is.Not.Null);

                var gates = root.transform.Find("Gates");
                Assert.That(gates, Is.Not.Null);
                Assert.That(
                    gates.gameObject.activeSelf,
                    Is.True,
                    "Training keeps Synty door visuals (not a competing Gate module).");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static Vector3 FindEnterSize(GameObject root)
        {
            var enter = root.transform.Find("Triggers/Enter")
                        ?? root.transform.Find("Triggers/EnterTrigger")
                        ?? FindChildNamed(root.transform, "Enter")
                        ?? FindChildNamed(root.transform, "EnterTrigger");
            Assert.That(enter, Is.Not.Null, "Missing Enter trigger");
            var box = enter.GetComponent<BoxCollider>();
            Assert.That(box, Is.Not.Null);
            return box.size;
        }

        private static Transform FindChildNamed(Transform parent, string name)
        {
            if (parent.name == name)
            {
                return parent;
            }

            for (var i = 0; i < parent.childCount; i++)
            {
                var found = FindChildNamed(parent.GetChild(i), name);
                if (found != null)
                {
                    return found;
                }
            }

            return null;
        }
    }
}
