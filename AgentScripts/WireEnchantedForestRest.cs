using System;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Wires EnchantedForestRest kitbash into a playable LevelModule prefab
// (Room + Couplers ±60 + Enter/Approach 120×10×24 + RestHealInteractable),
// then points Gameplay/Rooms/Rest.unity at that prefab — same pattern as Shop/Crossroads.
// Uses reflection for Runtime types so script run still works if Input System churns.
public static class WireEnchantedForestRest
{
    const string KitbashScenePath = "Assets/Scenes/SyntyKitbash/EnchantedForestRest.unity";
    const string PrefabPath = "Assets/Scenes/SyntyKitbash/EnchantedForestRest.prefab";
    const string GameplayScenePath = "Assets/Scenes/Gameplay/Rooms/Rest.unity";

    // Couplers sit on the outer footpath tiles so the passage floor meets the path.
    const float CouplerWest = 12f;
    const float CouplerEast = 11f;
    const float EnterX = 24f;
    const float EnterY = 10f;
    const float EnterZ = 24f;
    const float HalfWidth = 11f;

    // Campfire nook from BuildEnchantedForestRest (FX_Fire_01).
    static readonly Vector3 RestObjectLocal = new Vector3(1.7f, 0.5f, 2.55f);

    const string SignalBusGuid = "c96a6d90602823a428fda4f52769b95d";
    const string InputGateGuid = "9386319385d2752998df3905ee9a7ebb";

    public static string All()
    {
        var report = new StringBuilder();
        var scene = EditorSceneManager.OpenScene(KitbashScenePath, OpenSceneMode.Single);
        var root = GameObject.Find("EnchantedForestRest");
        if (root == null)
        {
            return "FAIL missing EnchantedForestRest root — run BuildEnchantedForestRest.All first";
        }

        EnsureEdgePaths(root.transform);
        DestroyNamed(root.transform, "Couplers");
        DestroyNamed(root.transform, "Triggers");
        DestroyNamed(root.transform, "RestObject");
        DestroyNamed(root.transform, "RestHeal");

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

        var restObject = CreateChild(root.transform, "RestObject", RestObjectLocal);
        var restBox = restObject.AddComponent<BoxCollider>();
        restBox.isTrigger = true;
        restBox.size = new Vector3(3f, 3f, 3f);
        restBox.center = new Vector3(0f, 1f, 0f);
        var heal = AddRuntimeComponent(
            restObject,
            "TravisRFrench.ActionPlatformerRoguelite.Runtime.Rest.RestHealInteractable");
        AssignAsset(heal, "signalBus", SignalBusGuid);
        AssignAsset(heal, "inputGate", InputGateGuid);
        AssignString(heal, "promptLabel", "Rest");
        AssignString(heal, "playerTag", "Player");

        // Keep Synty door visuals active — Rest is not a Gate module.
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
        AssignInt(room, "roomType", 5); // RoomType.Rest
        AssignString(room, "roomId", "Rest");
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
        report.Append(" snap=±").Append(HalfWidth);
        report.Append(" enter=").Append(EnterX).Append('x').Append(EnterY).Append('x').Append(EnterZ);
        report.Append(" restObject=").Append(restObject.name);
        report.Append(" heal=").Append(heal != null);
        report.Append(" room=").Append(room != null);
        report.Append(" levelModule=").Append(levelModule != null);
        report.Append(" gatesActive=").Append(gates != null && gates.gameObject.activeSelf);

        WriteThinScene(KitbashScenePath, PrefabPath, "EnchantedForestRest");
        WriteThinScene(GameplayScenePath, PrefabPath, "EnchantedForestRest");
        report.Append(" gameplay=").Append(GameplayScenePath);
        report.Append(" kitbashSceneThinned=1");
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        return report.ToString();
    }

    // Mirrors KitbashSegmentPath (script run cannot see sibling AgentScripts files).
    const float PathZ = 1.25f;
    const float PathStep = 2.5f;
    const float EdgePad = 1f;
    const float StubInward = 5f;

    static void EnsureEdgePaths(Transform root)
    {
        ClearNamed(root, "EdgePaths");
        ClearNamed(root, "ThroughPath");
        RemoveTrackFootpaths(root, HalfWidth);
        var ground = root.Find("Ground");
        if (ground != null)
        {
            RemoveTrackFootpaths(ground, HalfWidth);
            ClearNamed(ground, "EdgePaths");
        }

        var edgePaths = new GameObject("EdgePaths");
        edgePaths.transform.SetParent(root, false);
        PlaceExitStubs(edgePaths.transform, HalfWidth);
        EnsureSnapMarkers(root, HalfWidth);
    }

    static void ClearNamed(Transform root, string childName)
    {
        var existing = root.Find(childName);
        if (existing != null)
        {
            UnityEngine.Object.DestroyImmediate(existing.gameObject);
        }
    }

    static void EnsureSnapMarkers(Transform root, float halfWidth)
    {
        ClearNamed(root, "SnapWest");
        ClearNamed(root, "SnapEast");
        var west = new GameObject("SnapWest");
        west.transform.SetParent(root, false);
        west.transform.position = new Vector3(-halfWidth, 0f, 0f);
        var east = new GameObject("SnapEast");
        east.transform.SetParent(root, false);
        east.transform.position = new Vector3(halfWidth, 0f, 0f);
    }

    static void PlaceExitStubs(Transform parent, float halfWidth)
    {
        PlacePathRange(parent, -halfWidth - EdgePad, -halfWidth + StubInward);
        PlacePathRange(parent, halfWidth - StubInward, halfWidth + EdgePad);
    }

    static void PlacePathRange(Transform parent, float xMin, float xMax)
    {
        var index = Mathf.RoundToInt(xMin / PathStep);
        for (var x = xMin; x <= xMax + 0.01f; x += PathStep)
        {
            var name = Mathf.Abs(index) % 2 == 0 ? "SM_Env_Footpath_01" : "SM_Env_Footpath_02";
            PlaceFootpath(name, new Vector3(x, 0f, PathZ), parent);
            index++;
        }
    }

    static void RemoveTrackFootpaths(Transform searchRoot, float halfWidth)
    {
        var toRemove = new System.Collections.Generic.List<GameObject>();
        foreach (var transform in searchRoot.GetComponentsInChildren<Transform>(true))
        {
            if (!transform.name.StartsWith("SM_Env_Footpath"))
            {
                continue;
            }

            var x = transform.position.x;
            if (x < -halfWidth - EdgePad - 1f || x > halfWidth + EdgePad + 1f)
            {
                continue;
            }

            if (Mathf.Abs(transform.position.z - PathZ) > 1.25f && Mathf.Abs(transform.position.z - 1.05f) > 0.4f)
            {
                continue;
            }

            toRemove.Add(transform.gameObject);
        }

        foreach (var go in toRemove)
        {
            UnityEngine.Object.DestroyImmediate(go);
        }
    }

    static void PlaceFootpath(string name, Vector3 position, Transform parent)
    {
        string path = null;
        foreach (var guid in AssetDatabase.FindAssets(name + " t:Prefab"))
        {
            var candidate = AssetDatabase.GUIDToAssetPath(guid);
            if (candidate.EndsWith("/" + name + ".prefab") && candidate.Contains("PolygonElvenRealm"))
            {
                path = candidate;
                break;
            }
        }

        if (path == null)
        {
            return;
        }

        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        instance.transform.SetParent(parent, false);
        instance.transform.SetPositionAndRotation(position, Quaternion.identity);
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
