using System;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Wires EnchantedForestEvent kitbash into a playable LevelModule prefab
// (Room + Couplers on the outer footpath + Enter/Approach 24×10×24 + EventNpcInteractable),
// then points Gameplay/Rooms/Event.unity at that prefab — same pattern as Shop/Rest.
// Uses reflection for Runtime types so script run still works if Input System churns.
public static class WireEnchantedForestEvent
{
    const string KitbashScenePath = "Assets/Scenes/SyntyKitbash/EnchantedForestEvent.unity";
    const string PrefabPath = "Assets/Scenes/SyntyKitbash/EnchantedForestEvent.prefab";
    const string GameplayScenePath = "Assets/Scenes/Gameplay/Rooms/Event.unity";

    // Couplers sit on the outer footpath tiles so the passage floor meets the path.
    const float CouplerWest = 11.5f;
    const float CouplerEast = 11f;
    const float EnterX = 24f;
    const float EnterY = 10f;
    const float EnterZ = 24f;

    // Moonwell approach — path stones lead into the pool/shrines at z≈5.5.
    static readonly Vector3 EventNpcLocal = new Vector3(0f, 1f, 4.2f);

    const string SignalBusGuid = "c96a6d90602823a428fda4f52769b95d";
    const string InputGateGuid = "9386319385d2752998df3905ee9a7ebb";
    const string UiServiceGuid = "b90860fea269448bacf60a9b2d60a099";
    const string ActionsGuid = "052faaac586de48259a63d0c4782560b";
    const string ConversationGuid = "0b978e4bedd0b74d5b5822516c074ab3";
    const string RewardServiceGuid = "981e35ff466713ee4999b90ee110396b";
    const string OfferingPoolGuid = "047bd6be76e943df81fd522eb62cafcf";

    public static string All()
    {
        var report = new StringBuilder();
        var scene = EditorSceneManager.OpenScene(KitbashScenePath, OpenSceneMode.Single);
        var root = GameObject.Find("EnchantedForestEvent");
        if (root == null)
        {
            return "FAIL missing EnchantedForestEvent root — run BuildEnchantedForestEvent.All first";
        }

        if (PrefabUtility.IsPartOfPrefabInstance(root))
        {
            PrefabUtility.UnpackPrefabInstance(root, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        }

        DestroyNamed(root.transform, "Couplers");
        DestroyNamed(root.transform, "Triggers");
        DestroyNamed(root.transform, "EventNpc");

        var couplers = new GameObject("Couplers");
        couplers.transform.SetParent(root.transform, false);
        var previous = CreateChild(couplers.transform, "PreviousRoom", new Vector3(-CouplerWest, 0f, 0f));
        var next = CreateChild(couplers.transform, "NextRoom", new Vector3(CouplerEast, 0f, 0f));
        var previousCoupler = AddRuntimeComponent(previous, "TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms.Coupler");
        var nextCoupler = AddRuntimeComponent(next, "TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms.Coupler");

        var triggers = new GameObject("Triggers");
        triggers.transform.SetParent(root.transform, false);
        var enter = CreateVolume(triggers.transform, "EnterTrigger", EnterX, EnterY, EnterZ);
        var approach = CreateVolume(triggers.transform, "ApproachTrigger", EnterX, EnterY, EnterZ);
        var enterTrigger = AddRuntimeComponent(enter, "TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Trigger");
        var approachTrigger = AddRuntimeComponent(approach, "TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Trigger");

        var npc = CreateChild(root.transform, "EventNpc", EventNpcLocal);
        var npcBox = npc.AddComponent<BoxCollider>();
        npcBox.isTrigger = true;
        npcBox.center = new Vector3(0f, 0.75f, 0f);
        npcBox.size = new Vector3(3.5f, 2.5f, 3.5f);
        var npcInteractable = AddRuntimeComponent(
            npc,
            "TravisRFrench.ActionPlatformerRoguelite.Runtime.Event.EventNpcInteractable");
        AssignAsset(npcInteractable, "actions", ActionsGuid);
        AssignAsset(npcInteractable, "signalBus", SignalBusGuid);
        AssignAsset(npcInteractable, "inputGate", InputGateGuid);
        AssignAsset(npcInteractable, "uiService", UiServiceGuid);
        AssignAsset(npcInteractable, "conversation", ConversationGuid);
        AssignAsset(npcInteractable, "rewardService", RewardServiceGuid);
        AssignAsset(npcInteractable, "offeringPool", OfferingPoolGuid);
        AssignString(npcInteractable, "promptLabel", "Talk");
        AssignString(npcInteractable, "playerTag", "Player");

        var gates = root.transform.Find("Gates");
        if (gates != null && !gates.gameObject.activeSelf)
        {
            gates.gameObject.SetActive(true);
        }

        StripExistingRoomWiring(root);
        var levelModule = AddRuntimeComponent(
            root,
            "TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms.LevelModule");
        var room = AddRuntimeComponent(
            root,
            "TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms.Room");

        AssignObjectRef(levelModule, "previous", previousCoupler);
        AssignObjectRef(levelModule, "next", nextCoupler);
        AssignInt(room, "roomType", 4); // RoomType.Event
        AssignString(room, "roomId", "Event");
        AssignObjectRef(room, "levelModule", levelModule);
        AssignObjectRef(room, "enterTrigger", enterTrigger);
        AssignObjectRef(room, "approachTrigger", approachTrigger);
        AssignAsset(room, "signalBus", SignalBusGuid);

        EditorSceneManager.MarkSceneDirty(scene);
        PrefabUtility.SaveAsPrefabAsset(root, PrefabPath, out var success);
        if (!success)
        {
            return "FAIL SaveAsPrefabAsset " + PrefabPath;
        }

        report.Append("prefab=").Append(PrefabPath);
        report.Append(" west=").Append(-CouplerWest);
        report.Append(" east=").Append(CouplerEast);
        report.Append(" enter=").Append(EnterX).Append('x').Append(EnterY).Append('x').Append(EnterZ);
        report.Append(" npc=").Append(npc.name);
        report.Append(" interactable=").Append(npcInteractable != null);
        report.Append(" room=").Append(room != null);
        report.Append(" levelModule=").Append(levelModule != null);
        report.Append(" gatesActive=").Append(gates != null && gates.gameObject.activeSelf);

        WriteThinScene(KitbashScenePath, PrefabPath, "EnchantedForestEvent");
        WriteThinScene(GameplayScenePath, PrefabPath, "EnchantedForestEvent");
        report.Append(" gameplay=").Append(GameplayScenePath);
        report.Append(" kitbashSceneThinned=1");
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        return report.ToString();
    }

    static void StripExistingRoomWiring(GameObject root)
    {
        DestroyComponentsOfType(root, "TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms.Room");
        DestroyComponentsOfType(root, "TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms.LevelModule");
    }

    static void DestroyComponentsOfType(GameObject go, string typeName)
    {
        var type = FindRuntimeType(typeName);
        if (type == null)
        {
            return;
        }

        foreach (var component in go.GetComponents(type))
        {
            UnityEngine.Object.DestroyImmediate(component);
        }
    }

    static Component AddRuntimeComponent(GameObject go, string typeName)
    {
        var type = FindRuntimeType(typeName);
        if (type == null)
        {
            throw new InvalidOperationException("Missing runtime type " + typeName);
        }

        return go.AddComponent(type);
    }

    static Type FindRuntimeType(string typeName)
    {
        var typed = Type.GetType(typeName + ", TravisRFrench.ActionPlatformerRoguelite.Runtime");
        if (typed != null)
        {
            return typed;
        }

        foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            typed = assembly.GetType(typeName);
            if (typed != null)
            {
                return typed;
            }
        }

        return null;
    }

    static void AssignAsset(Component component, string property, string guid)
    {
        if (component == null)
        {
            return;
        }

        var path = AssetDatabase.GUIDToAssetPath(guid);
        var asset = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(path);
        var so = new SerializedObject(component);
        var prop = so.FindProperty(property);
        if (prop == null)
        {
            return;
        }

        prop.objectReferenceValue = asset;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void AssignObjectRef(Component component, string property, UnityEngine.Object value)
    {
        if (component == null)
        {
            return;
        }

        var so = new SerializedObject(component);
        var prop = so.FindProperty(property);
        if (prop == null)
        {
            return;
        }

        prop.objectReferenceValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void AssignString(Component component, string property, string value)
    {
        if (component == null)
        {
            return;
        }

        var so = new SerializedObject(component);
        var prop = so.FindProperty(property);
        if (prop == null)
        {
            return;
        }

        prop.stringValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void AssignInt(Component component, string property, int value)
    {
        if (component == null)
        {
            return;
        }

        var so = new SerializedObject(component);
        var prop = so.FindProperty(property);
        if (prop == null)
        {
            return;
        }

        prop.intValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static GameObject CreateVolume(Transform parent, string name, float x, float y, float z)
    {
        var go = CreateChild(parent, name, Vector3.zero);
        var box = go.AddComponent<BoxCollider>();
        box.isTrigger = true;
        box.size = new Vector3(x, y, z);
        box.center = new Vector3(0f, y * 0.5f, 0f);
        return go;
    }

    static GameObject CreateChild(Transform parent, string name, Vector3 localPosition)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPosition;
        go.transform.localRotation = Quaternion.identity;
        go.transform.localScale = Vector3.one;
        return go;
    }

    static void DestroyNamed(Transform parent, string name)
    {
        var child = parent.Find(name);
        if (child != null)
        {
            UnityEngine.Object.DestroyImmediate(child.gameObject);
        }
    }

    static void WriteThinScene(string scenePath, string prefabPath, string instanceName)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        if (prefab == null)
        {
            throw new InvalidOperationException("Missing prefab " + prefabPath);
        }

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
        instance.name = instanceName;
        instance.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        EditorSceneManager.SaveScene(scene, scenePath);
    }
}
