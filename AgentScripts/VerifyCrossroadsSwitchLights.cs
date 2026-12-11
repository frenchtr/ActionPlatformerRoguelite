using System.Text;
using UnityEditor;
using UnityEngine;

// Verifies EnchantedForestCrossroads DestinationA/B wire RuneA/RuneD feedback lights
// and that SetHighlighted-style enable/disable is represented in the prefab (idle off).
public static class VerifyCrossroadsSwitchLights
{
    const string PrefabPath = "Assets/Scenes/SyntyKitbash/EnchantedForestCrossroads.prefab";
    const string DestInteractableGuid = "5973d1c7a43c47b086ccac792fe0c410";

    public static string All()
    {
        var report = new StringBuilder();
        var root = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            var destA = FindNamed(root.transform, "DestinationA");
            var destB = FindNamed(root.transform, "DestinationB");
            var runeA = FindNamed(root.transform, "RuneA");
            var runeD = FindNamed(root.transform, "RuneD");
            if (destA == null || destB == null || runeA == null || runeD == null)
            {
                return "FAIL missing Destination/Rune nodes";
            }

            var lightA = runeA.GetComponent<Light>();
            var lightD = runeD.GetComponent<Light>();
            if (lightA == null || lightD == null)
            {
                return "FAIL missing RuneA/RuneD Light components";
            }

            report.Append("runeAEnabled=").Append(lightA.enabled);
            report.Append(" runeDEnabled=").Append(lightD.enabled);

            var mbA = FindMonoByScriptGuid(destA.gameObject, DestInteractableGuid);
            var mbB = FindMonoByScriptGuid(destB.gameObject, DestInteractableGuid);
            if (mbA == null || mbB == null)
            {
                return "FAIL missing CrossroadsDestinationInteractable on destinations " + report;
            }

            var wiredA = GetFirstFeedbackLight(mbA);
            var wiredB = GetFirstFeedbackLight(mbB);
            report.Append(" wiredA=").Append(wiredA != null ? wiredA.name : "null");
            report.Append(" wiredB=").Append(wiredB != null ? wiredB.name : "null");

            if (wiredA != lightA || wiredB != lightD)
            {
                return "FAIL feedbackLights not pointing at RuneA/RuneD " + report;
            }

            if (lightA.enabled || lightD.enabled)
            {
                return "FAIL expected idle lights disabled " + report;
            }

            // Emulate selection feedback without runtime type (compile may lack Input System).
            lightA.enabled = true;
            lightD.enabled = false;
            report.Append(" selectA=").Append(lightA.enabled).Append('/').Append(lightD.enabled);
            lightA.enabled = false;
            lightD.enabled = true;
            report.Append(" selectB=").Append(lightA.enabled).Append('/').Append(lightD.enabled);
            lightA.enabled = false;
            lightD.enabled = false;

            var boxA = destA.GetComponent<BoxCollider>();
            var boxB = destB.GetComponent<BoxCollider>();
            if (boxA == null || !boxA.isTrigger || boxB == null || !boxB.isTrigger)
            {
                return "FAIL destinations need trigger BoxColliders " + report;
            }

            report.Append(" OK");
            return report.ToString();
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    static Light GetFirstFeedbackLight(MonoBehaviour mb)
    {
        var so = new SerializedObject(mb);
        var prop = so.FindProperty("feedbackLights");
        if (prop == null || !prop.isArray || prop.arraySize < 1)
        {
            return null;
        }

        return prop.GetArrayElementAtIndex(0).objectReferenceValue as Light;
    }

    static MonoBehaviour FindMonoByScriptGuid(GameObject go, string guid)
    {
        var expected = AssetDatabase.GUIDToAssetPath(guid);
        foreach (var mb in go.GetComponents<MonoBehaviour>())
        {
            if (mb == null)
            {
                continue;
            }

            var path = AssetDatabase.GetAssetPath(MonoScript.FromMonoBehaviour(mb));
            if (path == expected)
            {
                return mb;
            }
        }

        // Missing-script fallback: walk serialized components via YAML object names.
        foreach (var mb in go.GetComponents<MonoBehaviour>())
        {
            if (mb == null)
            {
                continue;
            }

            var so = new SerializedObject(mb);
            if (so.FindProperty("feedbackLights") != null && so.FindProperty("promptPrefix") != null)
            {
                return mb;
            }
        }

        return null;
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
}
