using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Application.Events;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Events;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Events;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms.Rest;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Rooms.Rest;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;
using RoomModule = TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms.Room;

using TravisRFrench.ActionPlatformerRoguelite.Domain.Homes;
namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Events
{
    public sealed class DungeonEventRoomTests
    {
        private const string PrefabPath = "Assets/Runtime/Content/Rooms/Environments/Event.prefab";
        private const string ScenePath = "Assets/Scenes/Gameplay/Rooms/Event.unity";

        [Test]
        public void EventScene_InstancesTheDungeonShell_AndWiresTheBroker()
        {
            // Opening a room scene in this editor logs a pre-existing native import
            // error for MetaCurrencyWallet.cs. It is not part of this room.
            LogAssert.ignoreFailingMessages = true;
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            LogAssert.ignoreFailingMessages = false;
            try
            {
                var roots = scene.GetRootGameObjects();
                Assert.That(roots.Length, Is.EqualTo(1));
                var root = roots[0];
                Assert.That(root.name, Is.EqualTo("Event"));
                Assert.That(
                    PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(root),
                    Is.EqualTo(PrefabPath));
                Assert.That(root.transform.Find("SetDressing"), Is.Null);
                Assert.That(root.transform.Find("Campfire"), Is.Null);
                Assert.That(root.GetComponentInChildren<RestHealInteractable>(true), Is.Null);
                Assert.That(root.transform.Find("Shell"), Is.Not.Null);
                Assert.That(CountNamed(root.transform, "SM_Env_Tiles_02"), Is.GreaterThan(0));
                Assert.That(FindNamed(root.transform, "DoorWest"), Is.Not.Null);
                Assert.That(FindNamed(root.transform, "DoorEast"), Is.Not.Null);

                var module = root.GetComponent<LevelModule>();
                Assert.That(module, Is.Not.Null);
                Assert.That(module.PreviousCoupler.transform.localPosition.x, Is.EqualTo(-25f).Within(0.01f));
                Assert.That(module.NextCoupler.transform.localPosition.x, Is.EqualTo(25f).Within(0.01f));

                var room = root.GetComponent<RoomModule>();
                Assert.That(room, Is.Not.Null);
                Assert.That(room.RoomType, Is.EqualTo(RoomType.Event));
                Assert.That(room.RoomId, Is.EqualTo("Event"));

                var enter = root.transform.Find("Triggers/Enter");
                var box = enter != null ? enter.GetComponent<BoxCollider>() : null;
                Assert.That(box, Is.Not.Null);
                Assert.That(box.size.x, Is.GreaterThanOrEqualTo(50f));

                var npc = root.GetComponentInChildren<EventNpcInteractable>(true);
                Assert.That(npc, Is.Not.Null);
                var serialized = new SerializedObject(npc);
                var conversation = serialized.FindProperty("conversation").objectReferenceValue;
                Assert.That(conversation, Is.Not.Null);
                Assert.That(
                    AssetDatabase.GetAssetPath(conversation),
                    Is.EqualTo("Assets/Runtime/Content/Dialogs/Conversations/The Broker.conversation"));
                Assert.That(
                    AssetDatabase.GetAssetPath(serialized.FindProperty("emptyConversation").objectReferenceValue),
                    Is.EqualTo("Assets/Runtime/Content/Dialogs/Conversations/The Broker Has Nothing.conversation"));
                Assert.That(
                    AssetDatabase.GetAssetPath(serialized.FindProperty("swapService").objectReferenceValue),
                    Is.EqualTo("Assets/Runtime/Content/Events/Boon Swap Service.asset"));
                Assert.That(serialized.FindProperty("signalBus").objectReferenceValue, Is.Not.Null);
                Assert.That(serialized.FindProperty("promptLabel").stringValue, Is.EqualTo("Talk"));
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        private static int CountNamed(Transform parent, string name)
        {
            var count = parent.name == name ? 1 : 0;
            for (var i = 0; i < parent.childCount; i++)
            {
                count += CountNamed(parent.GetChild(i), name);
            }

            return count;
        }

        private static Transform FindNamed(Transform parent, string name)
        {
            if (parent.name == name)
            {
                return parent;
            }

            for (var i = 0; i < parent.childCount; i++)
            {
                var found = FindNamed(parent.GetChild(i), name);
                if (found != null)
                {
                    return found;
                }
            }

            return null;
        }
    }
}
