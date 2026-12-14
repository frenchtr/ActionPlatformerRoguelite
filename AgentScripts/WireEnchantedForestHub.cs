using System;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Wires EnchantedForestHub kitbash into a playable LevelModule prefab
// (Room Home/Hub + Couplers ±60 + Enter/Approach 120×10×24 + hub interactables),
// then points Assets/Scenes/Hub.unity at that prefab — same pattern as Rest/Shop.
// Home == Hub in this project (RoomType.Home, scene name Hub, roomId Hub).
// Uses reflection for Runtime types so script run still works if Input System churns.
public static class WireEnchantedForestHub
{
    const string KitbashScenePath = "Assets/Scenes/SyntyKitbash/EnchantedForestHub.unity";
    const string PrefabPath = "Assets/Scenes/SyntyKitbash/EnchantedForestHub.prefab";
    // Recipe + EditorBuildSettings use scene name "Hub" at Assets/Scenes/Hub.unity.
    const string GameplayScenePath = "Assets/Scenes/Hub.unity";

    // Match Gate/Shop/Rest/Event Travis coupler span — art HalfWidth stays at ±12.
    const float CouplerX = 60f;
    const float EnterX = 120f;
    const float EnterY = 10f;
    const float EnterZ = 24f;

    // Lived-in Home furniture anchors from BuildEnchantedForestHub.
    static readonly Vector3 PlayerSpawnLocal = new Vector3(-4f, 0.05f, 0f);
    static readonly Vector3 MetaShopLocal = new Vector3(5.6f, 0.5f, 3.2f);
    static readonly Vector3 AbilityLocal = new Vector3(-4.55f, 0.5f, 3.2f);
    static readonly Vector3 WeaponsLocal = new Vector3(7.6f, 0.5f, 2.8f);
    static readonly Vector3 BeginRunExitLocal = new Vector3(10.5f, 0.15f, 0f);

    const string SignalBusGuid = "c96a6d90602823a428fda4f52769b95d";
    const string InputGateGuid = "9386319385d2752998df3905ee9a7ebb";
    const string UiServiceGuid = "b90860fea269448bacf60a9b2d60a099";
    const string ActionsGuid = "052faaac586de48259a63d0c4782560b";
    const string RunSessionGuid = "2f18af52b57f46dcae601737ddb690ff";
    const string StarterKitGuid = "75a23d5c453d4e47a1d5ed03fa4241de";

    public static string All()
    {
        var report = new StringBuilder();
        var scene = EditorSceneManager.OpenScene(KitbashScenePath, OpenSceneMode.Single);
        var root = GameObject.Find("EnchantedForestHub");
        if (root == null)
        {
            return "FAIL missing EnchantedForestHub root — run BuildEnchantedForestHub.All first";
        }

        DestroyNamed(root.transform, "Couplers");
        DestroyNamed(root.transform, "Triggers");
        DestroyNamed(root.transform, "PlayerSpawn");
        DestroyNamed(root.transform, "MetaShopCounter");
        DestroyNamed(root.transform, "AbilityCounter");
        DestroyNamed(root.transform, "WeaponsCounter");
        DestroyNamed(root.transform, "BeginRunExit");

        var couplers = new GameObject("Couplers");
        couplers.transform.SetParent(root.transform, false);
        var previous = CreateChild(couplers.transform, "PreviousRoom", new Vector3(-CouplerX, 0f, 0f));
        var next = CreateChild(couplers.transform, "NextRoom", new Vector3(CouplerX, 0f, 0f));
        var previousCoupler = AddRuntimeComponent(previous, "TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms.Coupler");
        var nextCoupler = AddRuntimeComponent(next, "TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms.Coupler");

        var triggers = new GameObject("Triggers");
        triggers.transform.SetParent(root.transform, false);
        var enter = CreateVolume(triggers.transform, "EnterTrigger", EnterX, EnterY, EnterZ);
        var approach = CreateVolume(triggers.transform, "ApproachTrigger", EnterX, EnterY, EnterZ);
        var enterTrigger = AddRuntimeComponent(enter, "TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Trigger");
        var approachTrigger = AddRuntimeComponent(approach, "TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Trigger");

        var playerSpawn = CreateChild(root.transform, "PlayerSpawn", PlayerSpawnLocal);

        var meta = CreateInteractVolume(root.transform, "MetaShopCounter", MetaShopLocal, new Vector3(2.2f, 2.2f, 2.2f));
        var metaComp = AddRuntimeComponent(
            meta,
            "TravisRFrench.ActionPlatformerRoguelite.Runtime.Hub.HubMetaShopInteractable");
        WireHubInteractable(metaComp, "Meta Shop");

        var ability = CreateInteractVolume(root.transform, "AbilityCounter", AbilityLocal, new Vector3(2.2f, 2.2f, 2.2f));
        var abilityComp = AddRuntimeComponent(
            ability,
            "TravisRFrench.ActionPlatformerRoguelite.Runtime.Hub.HubSignatureAbilityInteractable");
        WireHubInteractable(abilityComp, "Abilities");

        var weapons = CreateInteractVolume(root.transform, "WeaponsCounter", WeaponsLocal, new Vector3(2.2f, 2.2f, 2.2f));
        var weaponsComp = AddRuntimeComponent(
            weapons,
            "TravisRFrench.ActionPlatformerRoguelite.Runtime.Hub.HubStartingWeaponInteractable");
        WireHubInteractable(weaponsComp, "Weapons");

        // Legacy begin-run volume near the east door — under Gameplay shell it no-ops
        // (Hub exit Gate owns run start). Kept so older flows still resolve the marker.
        var beginRun = CreateInteractVolume(root.transform, "BeginRunExit", BeginRunExitLocal, new Vector3(3f, 2.8f, 4f));
        var beginBox = beginRun.GetComponent<BoxCollider>();
        if (beginBox != null)
        {
            beginBox.center = new Vector3(0f, 1.2f, 0f);
        }

        var beginComp = AddRuntimeComponent(
            beginRun,
            "TravisRFrench.ActionPlatformerRoguelite.Runtime.Hub.BeginRunInteractable");
        AssignAsset(beginComp, "runSession", RunSessionGuid);
        AssignAsset(beginComp, "starterKit", StarterKitGuid);
        AssignString(beginComp, "playerTag", "Player");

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
        AssignInt(room, "roomType", 6); // RoomType.Home
        AssignString(room, "roomId", "Hub");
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
        report.Append(" west=").Append(-CouplerX);
        report.Append(" east=").Append(CouplerX);
        report.Append(" enter=").Append(EnterX).Append('x').Append(EnterY).Append('x').Append(EnterZ);
        report.Append(" spawn=").Append(playerSpawn.name);
        report.Append(" meta=").Append(metaComp != null);
        report.Append(" ability=").Append(abilityComp != null);
        report.Append(" weapons=").Append(weaponsComp != null);
        report.Append(" beginRun=").Append(beginComp != null);
        report.Append(" room=").Append(room != null);
        report.Append(" levelModule=").Append(levelModule != null);
        report.Append(" gatesActive=").Append(gates != null && gates.gameObject.activeSelf);

        WriteThinScene(KitbashScenePath, PrefabPath, "EnchantedForestHub");
        WriteThinScene(GameplayScenePath, PrefabPath, "EnchantedForestHub");
        report.Append(" gameplay=").Append(GameplayScenePath);
        report.Append(" kitbashSceneThinned=1");
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        return report.ToString();
    }

    static void WireHubInteractable(Component component, string promptLabel)
    {
        AssignAsset(component, "actions", ActionsGuid);
        AssignAsset(component, "signalBus", SignalBusGuid);
        AssignAsset(component, "inputGate", InputGateGuid);
        AssignAsset(component, "uiService", UiServiceGuid);
        AssignString(component, "playerTag", "Player");
        AssignString(component, "promptLabel", promptLabel);
    }

    static GameObject CreateInteractVolume(Transform parent, string name, Vector3 localPosition, Vector3 size)
    {
        var go = CreateChild(parent, name, localPosition);
        var box = go.AddComponent<BoxCollider>();
        box.isTrigger = true;
        box.size = size;
        box.center = new Vector3(0f, size.y * 0.25f, 0f);
        return go;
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

        var components = go.GetComponents(type);
        foreach (var component in components)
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
