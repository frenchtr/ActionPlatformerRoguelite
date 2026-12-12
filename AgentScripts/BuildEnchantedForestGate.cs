using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Enchanted Forest Gate — design-only kitbash.
// Experience: border checkpoint / region gateway — dual thresholds, grand arch,
// sentinel statues, rock shoulders. Less clutter than the hub.
public static class BuildEnchantedForestGate
{
    const string ScenePath = "Assets/Scenes/SyntyKitbash/EnchantedForestGate.unity";
    const float HalfWidth = 14f;
    static readonly List<string> Missing = new List<string>();

    public static string All()
    {
        Missing.Clear();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var rootObject = new GameObject("EnchantedForestGate");
        rootObject.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);

        var ground = Group("Ground", rootObject.transform);
        var gates = Group("Gates", rootObject.transform);
        var shoulders = Group("Shoulders", rootObject.transform);
        var threshold = Group("Threshold", rootObject.transform);
        var forest = Group("Forest", rootObject.transform);
        var horizon = Group("Horizon", rootObject.transform);
        var lighting = Group("Lighting", rootObject.transform);

        BuildGround(ground);
        BuildGates(gates);
        BuildShoulders(shoulders);
        BuildThreshold(threshold);
        BuildForest(forest);
        BuildHorizon(horizon);
        BuildLighting(lighting);

        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.2f, 0.23f, 0.18f);
        RenderSettings.skybox = null;

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        var report = new StringBuilder("saved " + ScenePath + " width=" + (HalfWidth * 2f));
        report.Append(Missing.Count == 0 ? " missing=none" : " missing=" + string.Join(", ", Missing));
        return report.ToString();
    }

    static void BuildGround(Transform parent)
    {
        var sky = Place("SM_Env_Skydome_01", new Vector3(0f, -2f, 0f), Vector3.zero, parent, "PolygonElvenRealm");
        if (sky != null)
        {
            sky.transform.localScale = Vector3.one * 3.2f;
        }

        var plane = GameObject.CreatePrimitive(PrimitiveType.Plane);
        plane.name = "GroundFill";
        plane.transform.SetParent(parent, false);
        plane.transform.position = new Vector3(0f, -0.4f, -2f);
        plane.transform.localScale = new Vector3(12f, 1f, 11f);
        var material = AssetDatabase.LoadAssetAtPath<Material>(
            "Assets/Synty/PolygonNatureBiomes/PNB_Enchanted_Forest/Materials/Dirt_Grass_Triplanar_01.mat");
        var renderer = plane.GetComponent<Renderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        for (var x = -24f; x <= 24f; x += 6f)
        {
            for (var z = -18f; z <= 16f; z += 6f)
            {
                Place("SM_Env_Ground_Grass_01", new Vector3(x, -0.22f, z), new Vector3(0f, (x + z) * 7f, 0f), parent, "Enchanted_Forest");
            }
        }

        // Full connector path: west snap edge → through both thresholds → east snap edge.
        // Other rooms place matching stubs at ±HalfWidth so abutting edges seam cleanly.
        const float pathZ = 1.25f;
        const float step = 2.5f;
        const float edgePad = 1f;
        var index = Mathf.RoundToInt((-HalfWidth - edgePad) / step);
        for (var x = -HalfWidth - edgePad; x <= HalfWidth + edgePad + 0.01f; x += step)
        {
            var tile = Mathf.Abs(index) % 2 == 0 ? "SM_Env_Footpath_01" : "SM_Env_Footpath_02";
            Place(tile, new Vector3(x, 0f, pathZ), Vector3.zero, parent, "PolygonElvenRealm");
            index++;
        }

        void Marker(string name, float x)
        {
            var existing = parent.parent.Find(name);
            if (existing != null)
            {
                Object.DestroyImmediate(existing.gameObject);
            }

            var go = new GameObject(name);
            go.transform.SetParent(parent.parent, false);
            go.transform.position = new Vector3(x, 0f, 0f);
        }

        Marker("SnapWest", -HalfWidth);
        Marker("SnapEast", HalfWidth);
    }

    static void BuildGates(Transform parent)
    {
        // West — fortified double door (entry checkpoint).
        Place("SM_Bld_Base_Wall_Door_Double_01", new Vector3(-HalfWidth, 0f, -1.25f), new Vector3(0f, 90f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Bld_Wall_Beam_01", new Vector3(-HalfWidth, 3.15f, -1.25f), new Vector3(0f, 90f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Bld_Pillar_01", new Vector3(-HalfWidth - 0.2f, 0f, -1.35f), Vector3.zero, parent, "PolygonElvenRealm");
        Place("SM_Bld_Pillar_01", new Vector3(-HalfWidth - 0.2f, 0f, 1.35f), Vector3.zero, parent, "PolygonElvenRealm");
        Place("SM_Bld_Pillar_03", new Vector3(-HalfWidth + 0.6f, 0f, -2.2f), Vector3.zero, parent, "PolygonElvenRealm");
        Place("SM_Bld_Pillar_03", new Vector3(-HalfWidth + 0.6f, 0f, 2.2f), Vector3.zero, parent, "PolygonElvenRealm");

        var westLeft = Place("SM_Bld_Double_Door_Left_01", new Vector3(-HalfWidth, 0f, -1.04f), new Vector3(0f, 90f, 0f), parent, "PolygonElvenRealm");
        if (westLeft != null)
        {
            westLeft.name = "WestDoorLeft";
            westLeft.transform.localScale = new Vector3(1.12f, 1f, 1f);
        }

        var westRight = Place("SM_Bld_Double_Door_Right_01", new Vector3(-HalfWidth, 0f, 1.04f), new Vector3(0f, 90f, 0f), parent, "PolygonElvenRealm");
        if (westRight != null)
        {
            westRight.name = "WestDoorRight";
            westRight.transform.localScale = new Vector3(1.12f, 1f, 1f);
        }

        // East — grand elven arch portal threshold (special gate, not a normal double door).
        // yaw=90 so the opening faces west↔east and sits on z=0.
        var arch = Place("SM_Bld_Arch_01", new Vector3(HalfWidth, 0f, 0f), new Vector3(0f, 90f, 0f), parent, "PolygonElvenRealm");
        if (arch != null)
        {
            arch.name = "EastGrandArch";
        }

        Place("FX_Rune_Doorway_01", new Vector3(HalfWidth, 2.5f, 0f), new Vector3(0f, 90f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Bld_Arch_02", new Vector3(HalfWidth - 1.8f, 0f, 0f), new Vector3(0f, 90f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Bld_Pillar_02", new Vector3(HalfWidth + 0.3f, 0f, -3.4f), Vector3.zero, parent, "PolygonElvenRealm");
        Place("SM_Bld_Pillar_02", new Vector3(HalfWidth + 0.3f, 0f, 3.4f), Vector3.zero, parent, "PolygonElvenRealm");
        Place("SM_Bld_Pillar_04", new Vector3(HalfWidth - 1.2f, 0f, -2.6f), Vector3.zero, parent, "PolygonElvenRealm");
        Place("SM_Bld_Pillar_04", new Vector3(HalfWidth - 1.2f, 0f, 2.6f), Vector3.zero, parent, "PolygonElvenRealm");
    }

    static void BuildShoulders(Transform parent)
    {
        Place("SM_Env_Rock_01", new Vector3(-HalfWidth - 1.3f, 0f, -3.4f), new Vector3(0f, 18f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Env_Rock_Round_01", new Vector3(-HalfWidth - 2f, 0f, -6.6f), new Vector3(0f, -24f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Env_Rock_02", new Vector3(-HalfWidth - 1.4f, 0f, -10.6f), new Vector3(0f, 32f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Env_Rock_01", new Vector3(-HalfWidth - 1.3f, 0f, 3.35f), new Vector3(0f, 160f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Env_Rock_02", new Vector3(-HalfWidth - 1.6f, 0f, 7.2f), new Vector3(0f, -12f, 0f), parent, "PolygonElvenRealm");

        Place("SM_Env_Rock_02", new Vector3(HalfWidth + 1.4f, 0f, -3.5f), new Vector3(0f, -20f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Env_Rock_01", new Vector3(HalfWidth + 1.5f, 0f, -7.3f), new Vector3(0f, 28f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Env_Rock_Round_01", new Vector3(HalfWidth + 2.1f, 0f, -10.9f), new Vector3(0f, 14f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Env_Rock_01", new Vector3(HalfWidth + 1.2f, 0f, 3.35f), new Vector3(0f, 200f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Env_Rock_02", new Vector3(HalfWidth + 2f, 0f, 7.1f), new Vector3(0f, 8f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Env_Rock_Square_01", new Vector3(HalfWidth + 3.5f, 0f, -5f), new Vector3(0f, 15f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Env_Rock_Square_02", new Vector3(HalfWidth + 3.5f, 0f, 5f), new Vector3(0f, -20f, 0f), parent, "PolygonElvenRealm");

        Place("SM_Env_Hedge_Bush_01", new Vector3(-HalfWidth + 0.45f, 0f, -1.85f), new Vector3(0f, 20f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Env_Hedge_Bush_01", new Vector3(-HalfWidth + 0.55f, 0f, 1.9f), new Vector3(0f, -15f, 0f), parent, "PolygonElvenRealm");
    }

    static void BuildThreshold(Transform parent)
    {
        // Mid-room checkpoint arch — dual-gate feel without cluttering the walk.
        Place("SM_Bld_Arch_02", new Vector3(0f, 0f, 0f), new Vector3(0f, 90f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Bld_Pillar_01", new Vector3(0f, 0f, -2.1f), Vector3.zero, parent, "PolygonElvenRealm");
        Place("SM_Bld_Pillar_01", new Vector3(0f, 0f, 2.1f), Vector3.zero, parent, "PolygonElvenRealm");
        Place("SM_Bld_Wall_Beam_01", new Vector3(0f, 3.0f, 0f), new Vector3(0f, 90f, 0f), parent, "PolygonElvenRealm");

        // Sentinel statues on plinths — stone props, not characters; kept near the path for readability.
        Place("SM_Prop_Statue_Plinth_02", new Vector3(-3.8f, 0f, 2.35f), new Vector3(0f, 15f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Prop_Statue_03", new Vector3(-3.8f, 0.67f, 2.35f), new Vector3(0f, 180f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Prop_Statue_Plinth_02", new Vector3(3.8f, 0f, 2.35f), new Vector3(0f, -15f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Prop_Statue_07", new Vector3(3.8f, 0.67f, 2.35f), new Vector3(0f, 180f, 0f), parent, "PolygonElvenRealm");

        Place("SM_Prop_LanternStand_01", new Vector3(-5.4f, 0f, 1.7f), new Vector3(0f, 20f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Prop_LanternStand_01", new Vector3(5.4f, 0f, 1.7f), new Vector3(0f, -20f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Prop_Signal_Horn_01", new Vector3(-4.6f, 0f, 1.55f), new Vector3(0f, 35f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Prop_Pedestal_01", new Vector3(4.6f, 0f, 1.55f), new Vector3(0f, -25f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Prop_Crystal_04", new Vector3(4.6f, 1.55f, 1.55f), new Vector3(0f, 10f, 0f), parent, "Enchanted_Forest");

        // Sparse moss / fern only — gate rooms stay readable.
        Place("SM_Env_Moss_Lumps_02", new Vector3(-2.2f, 0f, 2.0f), new Vector3(0f, 12f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Moss_Lumps_01", new Vector3(2.3f, 0f, 2.0f), new Vector3(0f, -10f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Fern_01", new Vector3(-6.0f, 0f, 2.6f), new Vector3(0f, 20f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Fern_02", new Vector3(6.1f, 0f, 2.5f), new Vector3(0f, -16f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Flowers_01", new Vector3(-1.5f, 0f, -1.2f), new Vector3(0f, 12f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Env_Flowers_03", new Vector3(1.6f, 0f, -1.15f), new Vector3(0f, -8f, 0f), parent, "PolygonElvenRealm");
    }

    static void BuildForest(Transform parent)
    {
        Place("SM_Env_Tree_Giant_01", new Vector3(-8f, 11f, 32f), new Vector3(0f, 20f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Tree_Giant_02", new Vector3(10f, 11f, 34f), new Vector3(0f, -15f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Tree_Large_01", new Vector3(-12f, 0f, 18f), new Vector3(0f, 25f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Tree_Large_02", new Vector3(4f, 0f, 20f), new Vector3(0f, -18f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Tree_Large_01", new Vector3(16f, 0f, 17f), new Vector3(0f, 40f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Tree_Large_02", new Vector3(-20f, 0f, 15f), new Vector3(0f, 12f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Tree_Medium_01", new Vector3(-6f, 0f, 12f), new Vector3(0f, -30f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Tree_Medium_02", new Vector3(8f, 0f, 12.5f), new Vector3(0f, 16f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Tree_Small_01", new Vector3(-18f, 0f, 3f), new Vector3(0f, 12f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Tree_Small_02", new Vector3(18f, 0f, 2.8f), new Vector3(0f, -30f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Tree_Small_01", new Vector3(-17f, 0f, -7f), new Vector3(0f, 55f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Tree_Small_02", new Vector3(17.5f, 0f, -6.5f), new Vector3(0f, 10f, 0f), parent, "Enchanted_Forest");

        Place("SM_Env_Fern_01", new Vector3(-4f, 0f, -2.8f), new Vector3(0f, 20f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Fern_02", new Vector3(4.2f, 0f, -3f), new Vector3(0f, -16f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Moss_Lumps_03", new Vector3(-1.5f, 0f, -3.5f), new Vector3(0f, 12f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Moss_Lumps_04", new Vector3(1.8f, 0f, -3.8f), new Vector3(0f, -18f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Leaves_01", new Vector3(-0.5f, 0.02f, -1.5f), new Vector3(0f, 15f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Roots_Low_01", new Vector3(-3.2f, 0f, -5.2f), new Vector3(0f, 25f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Roots_Low_02", new Vector3(3.5f, 0f, -5.5f), new Vector3(0f, -18f, 0f), parent, "Enchanted_Forest");
    }

    static void BuildHorizon(Transform parent)
    {
        var index = 0;
        for (var x = -HalfWidth - 10f; x <= HalfWidth + 10f; x += 6f)
        {
            var yaw = (index % 2 == 0 ? -12f : 14f) + (index % 3) * 4f;
            Place("SM_Env_Rock_Cliff_01", new Vector3(x, 2f, 12.5f + (index % 2) * 1.2f), new Vector3(0f, yaw, 0f), parent, "PolygonElvenRealm");
            index++;
        }

        Place("SM_Env_Rock_Cliff_02", new Vector3(-10f, 1.2f, 15f), new Vector3(0f, 8f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Env_Rock_Cliff_02", new Vector3(8f, 1.2f, 15.5f), new Vector3(0f, -10f, 0f), parent, "PolygonElvenRealm");

        Place("SM_Env_Rock_02", new Vector3(-11f, 0f, -11f), new Vector3(0f, 22f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Env_Rock_01", new Vector3(-5f, 0f, -12f), new Vector3(0f, -16f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Env_Rock_Round_01", new Vector3(0f, 0f, -12.5f), new Vector3(0f, 8f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Env_Rock_01", new Vector3(5.5f, 0f, -12f), new Vector3(0f, 30f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Env_Rock_02", new Vector3(11f, 0f, -11.2f), new Vector3(0f, -20f, 0f), parent, "PolygonElvenRealm");
    }

    static void BuildLighting(Transform parent)
    {
        var key = new GameObject("Key");
        key.transform.SetParent(parent, false);
        key.transform.rotation = Quaternion.Euler(55f, -30f, 0f);
        var directional = key.AddComponent<Light>();
        directional.type = LightType.Directional;
        directional.color = new Color(0.86f, 0.92f, 0.78f);
        directional.intensity = 0.95f;
        directional.shadows = LightShadows.Soft;

        Point(parent, "WestGate", new Vector3(-HalfWidth + 1f, 2.5f, 0f), new Color(1f, 0.78f, 0.5f), 1.6f, 7f);
        Point(parent, "MidArch", new Vector3(0f, 3f, 0f), new Color(0.7f, 0.85f, 1f), 1.5f, 6f);
        Point(parent, "EastArch", new Vector3(HalfWidth - 0.5f, 3.5f, 0f), new Color(0.55f, 0.8f, 1f), 2.0f, 9f);
        Point(parent, "StatueWest", new Vector3(-3.6f, 2.2f, 3.0f), new Color(1f, 0.85f, 0.55f), 1.2f, 4.5f);
        Point(parent, "StatueEast", new Vector3(3.6f, 2.2f, 3.0f), new Color(0.55f, 0.9f, 0.7f), 1.2f, 4.5f);
        Point(parent, "Clearing", new Vector3(0f, 5f, 1f), new Color(0.95f, 0.9f, 0.7f), 1.2f, 14f);
    }

    static void Point(Transform parent, string name, Vector3 position, Color color, float intensity, float range)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = position;
        var light = go.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = color;
        light.intensity = intensity;
        light.range = range;
        light.shadows = LightShadows.None;
    }

    static Transform Group(string name, Transform parent)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        return go.transform;
    }

    static GameObject Place(string name, Vector3 position, Vector3 euler, Transform parent, string pack)
    {
        var path = Find(name, pack);
        if (path == null)
        {
            Missing.Add(pack + "/" + name);
            return null;
        }

        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        instance.transform.SetParent(parent, false);
        instance.transform.SetPositionAndRotation(position, Quaternion.Euler(euler));
        return instance;
    }

    static string Find(string name, string pack)
    {
        foreach (var guid in AssetDatabase.FindAssets(name + " t:Prefab"))
        {
            var candidate = AssetDatabase.GUIDToAssetPath(guid);
            if (candidate.EndsWith("/" + name + ".prefab") && candidate.Contains(pack))
            {
                return candidate;
            }
        }

        return null;
    }
}
