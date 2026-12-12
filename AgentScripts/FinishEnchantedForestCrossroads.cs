using System.Text;
using UnityEditor;
using UnityEngine;

// Finishes Travis's EnchantedForestCrossroads prefab hierarchy without requiring
// project runtime assemblies (Input System may be missing on 6000.6.7): expand
// Enter/Approach to the ±65 coupler span and add DestinationA/B shells at runestones.
// MonoBehaviour wiring for destinations is applied by YAML patch afterward.
public static class FinishEnchantedForestCrossroads
{
    const string PrefabPath = "Assets/Scenes/SyntyKitbash/EnchantedForestCrossroads.prefab";
    const float EnterX = 130f;
    const float EnterY = 10f;
    const float EnterZ = 24f;

    static readonly Vector3 DestinationALocal = new Vector3(-4.2f, 1f, 3.4f);
    static readonly Vector3 DestinationBLocal = new Vector3(4.4f, 1f, 3.3f);

    public static string All()
    {
        var root = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            var report = new StringBuilder();
            var prev = FindNamed(root.transform, "PreviousRoom");
            var next = FindNamed(root.transform, "NextRoom");
            report.Append("prevX=").Append(prev != null ? prev.localPosition.x.ToString() : "null");
            report.Append(" nextX=").Append(next != null ? next.localPosition.x.ToString() : "null");

            var enter = FindNamed(root.transform, "EnterTrigger") ?? FindNamed(root.transform, "Enter");
            var approach = FindNamed(root.transform, "ApproachTrigger") ?? FindNamed(root.transform, "Approach");
            if (enter == null || approach == null)
            {
                return "FAIL missing Enter/Approach " + report;
            }

            SizeVolume(enter, EnterX, EnterY, EnterZ);
            SizeVolume(approach, EnterX, EnterY, EnterZ);
            report.Append(" enter=").Append(EnterX).Append('x').Append(EnterY).Append('x').Append(EnterZ);

            var gates = FindNamed(root.transform, "Gates");
            if (gates != null && !gates.gameObject.activeSelf)
            {
                gates.gameObject.SetActive(true);
            }

            report.Append(" gatesActive=").Append(gates != null && gates.gameObject.activeSelf);

            DestroyNamed(root.transform, "DestinationA");
            DestroyNamed(root.transform, "DestinationB");
            CreateDestinationShell(root.transform, "DestinationA", DestinationALocal);
            CreateDestinationShell(root.transform, "DestinationB", DestinationBLocal);
            report.Append(" destShells=1");

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            AssetDatabase.SaveAssets();
            return report.ToString();
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    static void SizeVolume(Transform volume, float x, float y, float z)
    {
        volume.localPosition = Vector3.zero;
        volume.localRotation = Quaternion.identity;
        volume.localScale = Vector3.one;
        var box = volume.GetComponent<BoxCollider>();
        if (box == null)
        {
            box = volume.gameObject.AddComponent<BoxCollider>();
        }

        box.isTrigger = true;
        box.size = new Vector3(x, y, z);
        box.center = new Vector3(0f, y * 0.5f, 0f);
    }

    static void CreateDestinationShell(Transform parent, string name, Vector3 localPosition)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPosition;
        go.transform.localRotation = Quaternion.identity;
        go.transform.localScale = Vector3.one;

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
    }

    static Transform FindNamed(Transform parent, string name)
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

    static void DestroyNamed(Transform parent, string name)
    {
        var child = FindNamed(parent, name);
        if (child != null && child != parent)
        {
            Object.DestroyImmediate(child.gameObject);
        }
    }
}
