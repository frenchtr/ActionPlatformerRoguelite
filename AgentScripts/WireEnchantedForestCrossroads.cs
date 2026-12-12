using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Wires EnchantedForestCrossroads kitbash into a playable LevelModule prefab
// (Room + Couplers + Enter/Approach + CrossroadsBranchController destinations),
// then points Gameplay/Rooms/Crossroads.unity at that prefab — same pattern as Gate.
public static class WireEnchantedForestCrossroads
{
    const string KitbashScenePath = "Assets/Scenes/SyntyKitbash/EnchantedForestCrossroads.unity";
    const string PrefabPath = "Assets/Scenes/SyntyKitbash/EnchantedForestCrossroads.prefab";
    const string GameplayScenePath = "Assets/Scenes/Gameplay/Rooms/Crossroads.unity";
    const float CouplerX = 60f;
    const float EnterX = 120f;
    const float EnterY = 10f;
    const float EnterZ = 24f;

    // Outer runestones — left/right path pads north of the through-line.
    static readonly Vector3 DestinationALocal = new Vector3(-4.2f, 1f, 3.4f);
    static readonly Vector3 DestinationBLocal = new Vector3(4.4f, 1f, 3.3f);

    public static string All()
    {
        var report = new StringBuilder();
        var scene = EditorSceneManager.OpenScene(KitbashScenePath, OpenSceneMode.Single);
        var root = GameObject.Find("EnchantedForestCrossroads");
        if (root == null)
        {
            return "FAIL missing EnchantedForestCrossroads root";
        }

        DestroyNamed(root.transform, "Couplers");
        DestroyNamed(root.transform, "Triggers");
        DestroyNamed(root.transform, "DestinationA");
        DestroyNamed(root.transform, "DestinationB");
        DestroyNamed(root.transform, "CrossroadsObject");

        var couplers = new GameObject("Couplers");
        couplers.transform.SetParent(root.transform, false);
        var west = CreateChild(couplers.transform, "West", new Vector3(-CouplerX, 0f, 0f));
        var east = CreateChild(couplers.transform, "East", new Vector3(CouplerX, 0f, 0f));

        var triggers = new GameObject("Triggers");
        triggers.transform.SetParent(root.transform, false);
        var enter = CreateVolume(triggers.transform, "Enter", EnterX, EnterY, EnterZ);
        var approach = CreateVolume(triggers.transform, "Approach", EnterX, EnterY, EnterZ);

        var destA = CreateDestination(root.transform, "DestinationA", DestinationALocal);
        var destB = CreateDestination(root.transform, "DestinationB", DestinationBLocal);

        // Keep Synty Gates group active — west door + east tree portal are the seam visuals.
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
        report.Append(" west=").Append(west.transform.localPosition.x);
        report.Append(" east=").Append(east.transform.localPosition.x);
        report.Append(" enterZ=").Append(EnterZ);
        report.Append(" destA=").Append(destA.name);
        report.Append(" destB=").Append(destB.name);
        report.Append(" approach=").Append(approach.name);
        report.Append(" enter=").Append(enter.name);

        // Thin kitbash scene → prefab instance (matches OutdoorArena.unity).
        WriteThinScene(KitbashScenePath, PrefabPath, "EnchantedForestCrossroads");
        WriteThinScene(GameplayScenePath, PrefabPath, "EnchantedForestCrossroads");
        report.Append(" gameplay=").Append(GameplayScenePath);
        report.Append(" kitbashSceneThinned=1");
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        return report.ToString();
    }

    static GameObject CreateDestination(Transform parent, string name, Vector3 localPosition)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPosition;
        go.transform.localRotation = Quaternion.identity;
        go.transform.localScale = Vector3.one;

        // Invisible interact volume over the runestone — no whitebox pedestal mesh.
        var box = go.AddComponent<BoxCollider>();
        box.isTrigger = true;
        box.center = new Vector3(0f, 0.5f, 0f);
        box.size = new Vector3(2.5f, 2.5f, 2.5f);

        var labelGo = new GameObject("Label");
        labelGo.transform.SetParent(go.transform, false);
        labelGo.transform.localPosition = new Vector3(0f, 2.25f, 0f);
        var mesh = labelGo.AddComponent<TextMesh>();
        mesh.anchor = TextAnchor.MiddleCenter;
        mesh.alignment = TextAlignment.Center;
        mesh.characterSize = 0.25f;
        mesh.fontSize = 64;
        mesh.color = Color.white;
        mesh.text = "…";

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
        // Prefer PrefabUtility instantiate into a fresh scene so fileIDs/GUIDs stay valid.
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
