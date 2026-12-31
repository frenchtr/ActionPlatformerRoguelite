using TravisRFrench.ActionPlatformerRoguelite.Content.Dialogs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Dialogs;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Dialogs;
using TravisRFrench.ActionPlatformerRoguelite.Application.Events;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Events;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Events;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Editor.Events
{
    /// <summary>
    /// Dungeon event chamber.
    /// Experience: a quiet enclosed room where the player talks to the Broker, then leaves.
    /// Encounter type: event.
    /// Restrictions: same PolygonDungeon shell, doors, and coupler span as Rest. No set dressing.
    /// </summary>
    public static class BuildDungeonEventRoom
    {
        private const string RestPrefabPath = "Assets/Runtime/Content/Rooms/Environments/Rest.prefab";
        private const string EventPrefabPath = "Assets/Runtime/Content/Rooms/Environments/Event.prefab";
        private const string GameplayScenePath = "Assets/Scenes/Gameplay/Rooms/Event.unity";

        private const string ActionsGuid = "052faaac586de48259a63d0c4782560b";
        private const string SignalBusGuid = "c96a6d90602823a428fda4f52769b95d";
        private const string InputGateGuid = "9386319385d2752998df3905ee9a7ebb";
        private const string UiServiceGuid = "b90860fea269448bacf60a9b2d60a099";
        private const string ConversationGuid = "0b978e4bedd0b74d5b5822516c074ab3";
        private const string EmptyConversationGuid = "b43981667fc81e5d19fd1385caaec44c";
        private const string SwapServiceGuid = "7a3881c5ba72dd369a7a00639e274609";
        private const string RewardServiceGuid = "981e35ff466713ee4999b90ee110396b";
        private const string OfferingPoolGuid = "047bd6be76e943df81fd522eb62cafcf";

        public static void Build()
        {
            var report = All();
            Debug.Log(report);
            if (!report.StartsWith("ok"))
            {
                throw new System.InvalidOperationException(report);
            }
        }

        public static string All()
        {
            var rest = PrefabUtility.LoadPrefabContents(RestPrefabPath);
            try
            {
                rest.name = "Event";
                var light = ReparentChamberLight(rest.transform);
                DestroyChild(rest.transform, "SetDressing");
                DestroyChild(rest.transform, "Campfire");

                var room = rest.GetComponent<Room>();
                if (room == null)
                {
                    return "fail missing Room on Rest shell";
                }

                var serializedRoom = new SerializedObject(room);
                serializedRoom.FindProperty("roomType").intValue = (int)RoomType.Event;
                serializedRoom.FindProperty("roomId").stringValue = "Event";
                serializedRoom.ApplyModifiedPropertiesWithoutUndo();

                var npc = CreateEventNpc(rest.transform);
                if (npc == null)
                {
                    return "fail EventNpc wiring";
                }

                if (light != null)
                {
                    light.localPosition = new Vector3(0f, 4.5f, 2.5f);
                }

                var saved = PrefabUtility.SaveAsPrefabAsset(rest, EventPrefabPath);
                if (saved == null)
                {
                    return "fail SaveAsPrefabAsset " + EventPrefabPath;
                }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(rest);
            }

            WriteThinScene();
            AssetDatabase.SaveAssets();
            return "ok prefab=" + EventPrefabPath + " scene=" + GameplayScenePath;
        }

        private static Transform ReparentChamberLight(Transform root)
        {
            var campfire = root.Find("Campfire");
            if (campfire == null)
            {
                return null;
            }

            var light = campfire.Find("Point Light");
            if (light == null)
            {
                return null;
            }

            light.SetParent(root, true);
            light.name = "ChamberLight";
            return light;
        }

        private static EventNpcInteractable CreateEventNpc(Transform root)
        {
            var npcObject = new GameObject("EventNpc");
            npcObject.transform.SetParent(root, false);
            npcObject.transform.localPosition = new Vector3(0f, 0f, 2.5f);
            npcObject.transform.localRotation = Quaternion.identity;
            npcObject.transform.localScale = Vector3.one;

            var box = npcObject.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.center = new Vector3(0f, 0.75f, 0f);
            box.size = new Vector3(3.5f, 2.5f, 3.5f);

            var npc = npcObject.AddComponent<EventNpcInteractable>();
            var serialized = new SerializedObject(npc);
            AssignAsset(serialized, "actions", ActionsGuid);
            AssignAsset(serialized, "signalBus", SignalBusGuid);
            AssignAsset(serialized, "inputGate", InputGateGuid);
            AssignAsset(serialized, "uiService", UiServiceGuid);
            AssignConversation(serialized, "conversation", ConversationGuid);
            AssignConversation(serialized, "emptyConversation", EmptyConversationGuid);
            AssignAsset(serialized, "swapService", SwapServiceGuid);
            AssignAsset(serialized, "rewardService", RewardServiceGuid);
            AssignAsset(serialized, "offeringPool", OfferingPoolGuid);
            serialized.FindProperty("playerTag").stringValue = "Player";
            serialized.FindProperty("promptLabel").stringValue = "Talk";
            serialized.ApplyModifiedPropertiesWithoutUndo();

            if (serialized.FindProperty("conversation").objectReferenceValue == null
                || serialized.FindProperty("emptyConversation").objectReferenceValue == null
                || serialized.FindProperty("swapService").objectReferenceValue == null
                || serialized.FindProperty("signalBus").objectReferenceValue == null)
            {
                return null;
            }

            return npc;
        }

        private static void AssignConversation(SerializedObject serialized, string property, string guid)
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            var assets = AssetDatabase.LoadAllAssetsAtPath(path);
            ConversationAsset conversation = null;
            for (var i = 0; i < assets.Length; i++)
            {
                if (assets[i] is ConversationAsset found)
                {
                    conversation = found;
                    break;
                }
            }

            serialized.FindProperty(property).objectReferenceValue = conversation;
        }

        private static void AssignAsset(SerializedObject serialized, string property, string guid)
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            var asset = AssetDatabase.LoadAssetAtPath<Object>(path);
            serialized.FindProperty(property).objectReferenceValue = asset;
        }

        private static void WriteThinScene()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(EventPrefabPath);
            if (prefab == null)
            {
                throw new System.InvalidOperationException("Missing prefab " + EventPrefabPath);
            }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            instance.name = "Event";
            instance.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            if (!EditorSceneManager.SaveScene(scene, GameplayScenePath))
            {
                throw new System.InvalidOperationException("Failed to save " + GameplayScenePath);
            }
        }

        private static void DestroyChild(Transform parent, string name)
        {
            var child = parent.Find(name);
            if (child != null)
            {
                Object.DestroyImmediate(child.gameObject);
            }
        }
    }
}
