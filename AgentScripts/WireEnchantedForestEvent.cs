using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Wires EnchantedForestEvent kitbash into a playable LevelModule prefab
// (Room + Couplers + Enter/Approach + EventNpc), then points
// Gameplay/Rooms/Event.unity at that prefab — same pattern as Crossroads/Shop.
// UnityEngine-only shells; Room/LevelModule/Trigger/Coupler/EventNpcInteractable
// MonoBehaviours are YAML-patched afterward (game assembly blocked on Input System).
public static class WireEnchantedForestEvent
{
    const string KitbashScenePath = "Assets/Scenes/SyntyKitbash/EnchantedForestEvent.unity";
    const string PrefabPath = "Assets/Scenes/SyntyKitbash/EnchantedForestEvent.prefab";
    const string GameplayScenePath = "Assets/Scenes/Gameplay/Rooms/Event.unity";

    // Match Gate/Shop mid-chain coupler span (±60). Event visual shell is ±12 but
    // run snaps use intentional coupler spacing, not art width.
    const float CouplerX = 60f;
    const float EnterX = 120f;
    const float EnterY = 10f;
    const float EnterZ = 24f;

    // Moonwell approach — path stones lead into the pool/shrines at z≈5.5.
    static readonly Vector3 EventNpcLocal = new Vector3(0f, 1f, 4.2f);

    public static string All()
    {
        var report = new StringBuilder();
        var scene = EditorSceneManager.OpenScene(KitbashScenePath, OpenSceneMode.Single);
        var root = GameObject.Find("EnchantedForestEvent");
        if (root == null)
        {
            return "FAIL missing EnchantedForestEvent root";
        }

        DestroyNamed(root.transform, "Couplers");
        DestroyNamed(root.transform, "Triggers");
        DestroyNamed(root.transform, "EventNpc");

        var couplers = new GameObject("Couplers");
        couplers.transform.SetParent(root.transform, false);
        var previous = CreateChild(couplers.transform, "PreviousRoom", new Vector3(-CouplerX, 0f, 0f));
        var next = CreateChild(couplers.transform, "NextRoom", new Vector3(CouplerX, 0f, 0f));

        var triggers = new GameObject("Triggers");
        triggers.transform.SetParent(root.transform, false);
        var enter = CreateVolume(triggers.transform, "EnterTrigger", EnterX, EnterY, EnterZ);
        var approach = CreateVolume(triggers.transform, "ApproachTrigger", EnterX, EnterY, EnterZ);

        var npc = CreateEventNpc(root.transform, EventNpcLocal);

        var gates = root.transform.Find("Gates");
        if (gates != null && !gates.gameObject.activeSelf)
        {
            gates.gameObject.SetActive(true);
        }

        EditorSceneManager.MarkSceneDirty(scene);
        PrefabUtility.SaveAsPrefabAsset(root, PrefabPath, out var success);
        if (!success)
        {
            return "FAIL SaveAsPrefabAsset " + PrefabPath;
        }

        report.Append("prefab=").Append(PrefabPath);
        report.Append(" west=").Append(previous.transform.localPosition.x);
        report.Append(" east=").Append(next.transform.localPosition.x);
        report.Append(" enter=").Append(EnterX).Append('x').Append(EnterY).Append('x').Append(EnterZ);
        report.Append(" npc=").Append(npc.name);
        report.Append(" approach=").Append(approach.name);
        report.Append(" enterName=").Append(enter.name);
        report.Append(" gatesActive=").Append(gates != null && gates.gameObject.activeSelf);

        WriteThinScene(KitbashScenePath, PrefabPath, "EnchantedForestEvent");
        WriteThinScene(GameplayScenePath, PrefabPath, "EnchantedForestEvent");
        report.Append(" gameplay=").Append(GameplayScenePath);
        report.Append(" kitbashSceneThinned=1");
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        return report.ToString();
    }

    static GameObject CreateEventNpc(Transform parent, Vector3 localPosition)
    {
        var go = new GameObject("EventNpc");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPosition;
        go.transform.localRotation = Quaternion.identity;
        go.transform.localScale = Vector3.one;

        // Invisible talk volume over the moonwell approach — Synty well/shrines are the visual.
        var box = go.AddComponent<BoxCollider>();
        box.isTrigger = true;
        box.center = new Vector3(0f, 0.75f, 0f);
        box.size = new Vector3(3.5f, 2.5f, 3.5f);
        return go;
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
            Object.DestroyImmediate(child.gameObject);
        }
    }

    static void WriteThinScene(string scenePath, string prefabPath, string instanceName)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        if (prefab == null)
        {
            throw new System.InvalidOperationException("Missing prefab " + prefabPath);
        }

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
        instance.name = instanceName;
        instance.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        EditorSceneManager.SaveScene(scene, scenePath);
    }
}
