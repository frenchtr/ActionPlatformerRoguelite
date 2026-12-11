using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

// Verifies EnchantedForestCrossroads DestinationA/B wire RuneA/RuneD feedback lights
// and that idle pads keep lights enabled at low intensity (selected peaks via intensity).
public static class VerifyCrossroadsSwitchLights
{
    const string PrefabPath = "Assets/Scenes/SyntyKitbash/EnchantedForestCrossroads.prefab";
    const string DestInteractableGuid = "5973d1c7a43c47b086ccac792fe0c410";
    const float IdleIntensity = 0f;
    const float SelectedIntensity = 1.3f;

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
            report.Append(" runeAIntensity=").Append(lightA.intensity);
            report.Append(" runeDIntensity=").Append(lightD.intensity);

            if (!lightA.enabled || !lightD.enabled)
            {
                return "FAIL expected idle lights enabled (intensity-driven) " + report;
            }

            if (lightA.intensity > 0.05f || lightD.intensity > 0.05f)
            {
                return "FAIL expected idle lights at ~0 intensity " + report;
            }

            var mbA = FindMonoByScriptGuid(destA.gameObject, DestInteractableGuid);
            var mbB = FindMonoByScriptGuid(destB.gameObject, DestInteractableGuid);
            var wiredA = mbA != null ? GetFirstFeedbackLight(mbA) : null;
            var wiredB = mbB != null ? GetFirstFeedbackLight(mbB) : null;
            report.Append(" wiredA=").Append(wiredA != null ? wiredA.name : "null");
            report.Append(" wiredB=").Append(wiredB != null ? wiredB.name : "null");
            if (wiredA == lightA && wiredB == lightD)
            {
                report.Append(" runtimeWiring=OK");
            }
            else
            {
                // Domain may lack Input System / Runtime scripts; fall back to prefab YAML wiring.
                if (!PrefabYamlWiresFeedbackLights(out var yamlReport))
                {
                    return "FAIL feedbackLights wiring missing " + yamlReport + " " + report;
                }

                report.Append(" yamlWiring=OK ").Append(yamlReport);
            }

            // Emulate selection intensity feedback without requiring full runtime Input System.
            lightA.intensity = SelectedIntensity;
            lightD.intensity = IdleIntensity;
            report.Append(" selectA=").Append(lightA.intensity).Append('/').Append(lightD.intensity);
            lightA.intensity = IdleIntensity;
            lightD.intensity = SelectedIntensity;
            report.Append(" selectB=").Append(lightA.intensity).Append('/').Append(lightD.intensity);
            lightA.intensity = IdleIntensity;
            lightD.intensity = IdleIntensity;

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

    static bool PrefabYamlWiresFeedbackLights(out string detail)
    {
        var absolute = Path.GetFullPath(PrefabPath);
        if (!File.Exists(absolute))
        {
            absolute = PrefabPath;
        }

        if (!File.Exists(absolute))
        {
            detail = "missing prefab file";
            return false;
        }

        var text = File.ReadAllText(absolute);
        var runeA = Regex.Match(
            text,
            @"m_Name: RuneA\n(?:.*\n){0,80}?--- !u!108 &(\d+)\nLight:");
        var runeD = Regex.Match(
            text,
            @"m_Name: RuneD\n(?:.*\n){0,80}?--- !u!108 &(\d+)\nLight:");
        if (!runeA.Success || !runeD.Success)
        {
            detail = "could not locate RuneA/D Light fileIDs";
            return false;
        }

        var idA = runeA.Groups[1].Value;
        var idD = runeD.Groups[1].Value;
        var wired = Regex.Matches(text, @"feedbackLights:\n  - \{fileID: (\d+)\}");
        if (wired.Count < 2)
        {
            detail = "feedbackLights arrays missing";
            return false;
        }

        var foundA = false;
        var foundD = false;
        foreach (Match match in wired)
        {
            if (match.Groups[1].Value == idA)
            {
                foundA = true;
            }

            if (match.Groups[1].Value == idD)
            {
                foundD = true;
            }
        }

        detail = $"runeA={idA} runeD={idD} foundA={foundA} foundD={foundD}";
        return foundA && foundD;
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
