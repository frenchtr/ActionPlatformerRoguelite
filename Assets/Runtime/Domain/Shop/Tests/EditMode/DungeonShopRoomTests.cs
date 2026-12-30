using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms;
using TravisRFrench.ActionPlatformerRoguelite.Application.Shop;
using TravisRFrench.ActionPlatformerRoguelite.Content.Shop;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Shop;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Shop;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using RoomModule = TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms.Room;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Shop
{
    public sealed class DungeonShopRoomTests
    {
        private const string PrefabPath = "Assets/Runtime/Content/Environments/Shop.prefab";
        private const string ScenePath = "Assets/Scenes/Gameplay/Rooms/Shop.unity";

        [Test]
        public void Prefab_UsesDungeonShell_AndShopSequencing()
        {
            var root = PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                Assert.That(root.name, Is.EqualTo("Shop"));
                Assert.That(root.transform.Find("SetDressing"), Is.Null);
                Assert.That(root.transform.Find("Dressing"), Is.Null);

                var module = root.GetComponent<LevelModule>();
                Assert.That(module, Is.Not.Null);
                Assert.That(module.PreviousCoupler, Is.Not.Null);
                Assert.That(module.NextCoupler, Is.Not.Null);
                Assert.That(module.PreviousCoupler.transform.localPosition.x, Is.EqualTo(-25f).Within(0.01f));
                Assert.That(module.NextCoupler.transform.localPosition.x, Is.EqualTo(25f).Within(0.01f));

                var room = root.GetComponent<RoomModule>();
                Assert.That(room, Is.Not.Null);
                Assert.That(room.RoomType, Is.EqualTo(RoomType.Shop));
                Assert.That(room.RoomId, Is.EqualTo("Shop"));
                Assert.That(room.LevelModule, Is.SameAs(module));

                var enter = root.transform.Find("Triggers/Enter").GetComponent<BoxCollider>();
                Assert.That(enter.isTrigger, Is.True);
                Assert.That(enter.size.x, Is.GreaterThanOrEqualTo(50f));
                Assert.That(
                    enter.bounds.min.x,
                    Is.LessThanOrEqualTo(module.PreviousCoupler.transform.position.x));
                Assert.That(
                    enter.bounds.max.x,
                    Is.GreaterThanOrEqualTo(module.NextCoupler.transform.position.x));

                Assert.That(root.transform.Find("Doors/DoorWest"), Is.Not.Null);
                Assert.That(root.transform.Find("Doors/DoorEast"), Is.Not.Null);

                var counter = root.transform.Find("Counter");
                Assert.That(counter, Is.Not.Null);
                Assert.That(CountNamed(counter, "SM_Prop_Table_01"), Is.GreaterThanOrEqualTo(2));

                var interactable = counter.GetComponentInChildren<ShopCounterInteractable>(true);
                Assert.That(interactable, Is.Not.Null);
                Assert.That(interactable.GetComponent<Collider>().isTrigger, Is.True);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        [Test]
        public void ShopScene_InstancesTheDungeonShopPrefab()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Assert.That(scene.name, Is.EqualTo("Shop"));

            var room = Object.FindAnyObjectByType<RoomModule>();
            Assert.That(room, Is.Not.Null);
            Assert.That(room.RoomType, Is.EqualTo(RoomType.Shop));
            Assert.That(room.RoomId, Is.EqualTo("Shop"));
            Assert.That(
                PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(room.gameObject),
                Is.EqualTo(PrefabPath));
            Assert.That(room.GetComponentInChildren<ShopCounterInteractable>(true), Is.Not.Null);
        }

        private static int CountNamed(Transform root, string name)
        {
            var count = 0;
            foreach (var transform in root.GetComponentsInChildren<Transform>(true))
            {
                if (transform.name == name)
                {
                    count++;
                }
            }

            return count;
        }
    }
}
