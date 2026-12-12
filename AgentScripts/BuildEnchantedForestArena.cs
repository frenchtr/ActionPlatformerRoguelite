using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Enchanted Forest horde arena kitbash.
// Experience: kite freely in a wide forest clearing that still contains you.
// Encounter: horde. Restrictions: walls + ceiling at 6, flat, no mid-floor obstacles,
// gated exits only, camera clear, root at origin with the door line on y=0 / z=0.
public static class BuildEnchantedForestArena
{
    const string ScenePath = "Assets/Scenes/SyntyKitbash/EnchantedForestArena.unity";
    const float Module = 2.5f;
    const float Storey = 3.01f;
    const float HalfWidth = 15f;
    const float CeilingY = 6.02f;
    const float BeamY = 5.99f;
    const float BackZ = 5f;
    const float NearEdge = -17.5f;
    static readonly List<string> Missing = new List<string>();

    public static string All()
    {
        Missing.Clear();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var rootObject = new GameObject("EnchantedForestArena");
        rootObject.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        var shell = Group("Shell", rootObject.transform);
        var gates = Group("Gates", rootObject.transform);
        var exterior = Group("Exterior", rootObject.transform);
        var lighting = Group("Lighting", rootObject.transform);

        BuildShell(shell);
        BuildGates(gates);
        BuildExterior(exterior);
        BuildLighting(lighting);

        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.2f, 0.24f, 0.18f);
        RenderSettings.skybox = null;

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        var report = new StringBuilder("saved " + ScenePath + " width=" + (HalfWidth * 2f) + " height=" + CeilingY);
        report.Append(Missing.Count == 0 ? " missing=none" : " missing=" + string.Join(", ", Missing));
        return report.ToString();
    }

    static void BuildShell(Transform parent)
    {
        var floorCount = Mathf.RoundToInt((HalfWidth * 2f) / Module);
        for (var z = NearEdge; z < BackZ; z += Module)
        {
            for (var i = 0; i < floorCount; i++)
            {
                var x = -HalfWidth + (i + 1) * Module;
                Place("SM_Bld_Base_Floor_01", new Vector3(x, 0f, z), Vector3.zero, parent, "PolygonElvenRealm");
                Place("SM_Bld_Base_Floor_01", new Vector3(x, CeilingY, z + Module), new Vector3(180f, 0f, 0f), parent, "PolygonElvenRealm");
            }

            var crossesGate = z > -2.6f && z < 0.1f;
            if (!crossesGate)
            {
                Place("SM_Bld_Base_Wall_01", new Vector3(-HalfWidth, 0f, z), new Vector3(0f, 90f, 0f), parent, "PolygonElvenRealm");
                Place("SM_Bld_Base_Wall_01", new Vector3(HalfWidth, 0f, z + Module), new Vector3(0f, -90f, 0f), parent, "PolygonElvenRealm");
            }

            Place("SM_Bld_Base_Wall_01", new Vector3(-HalfWidth, Storey, z), new Vector3(0f, 90f, 0f), parent, "PolygonElvenRealm");
            Place("SM_Bld_Base_Wall_01", new Vector3(HalfWidth, Storey, z + Module), new Vector3(0f, -90f, 0f), parent, "PolygonElvenRealm");

            for (var i = 0; i < floorCount; i++)
            {
                var x = -HalfWidth + (i + 1) * Module - Module * 0.5f;
                Place("SM_Bld_Wall_Beam_01", new Vector3(x, BeamY, z + 1.25f), Vector3.zero, parent, "PolygonElvenRealm");
            }
        }

        // Gate bay: half walls + door frame centered on z=0.
        Place("SM_Bld_Base_Wall_Half_02", new Vector3(-HalfWidth, 0f, -2.5f), new Vector3(0f, 90f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Bld_Base_Wall_Half_02", new Vector3(-HalfWidth, 0f, 1.25f), new Vector3(0f, 90f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Bld_Base_Wall_Half_02", new Vector3(HalfWidth, 0f, -1.25f), new Vector3(0f, -90f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Bld_Base_Wall_Half_02", new Vector3(HalfWidth, 0f, 2.5f), new Vector3(0f, -90f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Bld_Base_Wall_Door_Double_01", new Vector3(-HalfWidth, 0f, -1.25f), new Vector3(0f, 90f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Bld_Base_Wall_Door_Double_01", new Vector3(HalfWidth, 0f, 1.25f), new Vector3(0f, -90f, 0f), parent, "PolygonElvenRealm");

        for (var i = 0; i < floorCount; i++)
        {
            var x = -HalfWidth + (i + 1) * Module;
            var upper = i == 2 || i == 3 || i == 8 || i == 9
                ? "SM_Bld_Base_Wall_Window_01"
                : "SM_Bld_Base_Wall_01";
            Place("SM_Bld_Base_Wall_01", new Vector3(x, 0f, BackZ), Vector3.zero, parent, "PolygonElvenRealm");
            Place(upper, new Vector3(x, Storey, BackZ), Vector3.zero, parent, "PolygonElvenRealm");
        }

        // Threshold pads just outside the gates.
        Place("SM_Bld_Base_Floor_01", new Vector3(-HalfWidth, 0f, -2.5f), Vector3.zero, parent, "PolygonElvenRealm");
        Place("SM_Bld_Base_Floor_01", new Vector3(-HalfWidth, 0f, 0f), Vector3.zero, parent, "PolygonElvenRealm");
        Place("SM_Bld_Base_Floor_01", new Vector3(HalfWidth + Module, 0f, -2.5f), Vector3.zero, parent, "PolygonElvenRealm");
        Place("SM_Bld_Base_Floor_01", new Vector3(HalfWidth + Module, 0f, 0f), Vector3.zero, parent, "PolygonElvenRealm");
    }

    static void BuildGates(Transform parent)
    {
        Place("SM_Bld_Wall_Beam_01", new Vector3(-HalfWidth, 3.15f, -1.25f), new Vector3(0f, 90f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Bld_Wall_Beam_01", new Vector3(HalfWidth, 3.15f, 1.25f), new Vector3(0f, -90f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Bld_Pillar_01", new Vector3(-HalfWidth - 0.2f, 0f, -1.35f), Vector3.zero, parent, "PolygonElvenRealm");
        Place("SM_Bld_Pillar_01", new Vector3(-HalfWidth - 0.2f, 0f, 1.35f), Vector3.zero, parent, "PolygonElvenRealm");
        Place("SM_Bld_Pillar_01", new Vector3(HalfWidth + 0.2f, 0f, -1.35f), Vector3.zero, parent, "PolygonElvenRealm");
        Place("SM_Bld_Pillar_01", new Vector3(HalfWidth + 0.2f, 0f, 1.35f), Vector3.zero, parent, "PolygonElvenRealm");

        var westLeft = Place("SM_Bld_Double_Door_Left_01", new Vector3(-HalfWidth, 0f, -1.04f), new Vector3(0f, 90f, 0f), parent, "PolygonElvenRealm");
        westLeft.name = "WestDoorLeft";
        westLeft.transform.localScale = new Vector3(1.12f, 1f, 1f);
        var westRight = Place("SM_Bld_Double_Door_Right_01", new Vector3(-HalfWidth, 0f, 1.04f), new Vector3(0f, 90f, 0f), parent, "PolygonElvenRealm");
        westRight.name = "WestDoorRight";
        westRight.transform.localScale = new Vector3(1.12f, 1f, 1f);
        var eastLeft = Place("SM_Bld_Double_Door_Left_01", new Vector3(HalfWidth, 0f, 1.04f), new Vector3(0f, -90f, 0f), parent, "PolygonElvenRealm");
        eastLeft.name = "EastDoorLeft";
        eastLeft.transform.localScale = new Vector3(1.12f, 1f, 1f);
        var eastRight = Place("SM_Bld_Double_Door_Right_01", new Vector3(HalfWidth, 0f, -1.04f), new Vector3(0f, -90f, 0f), parent, "PolygonElvenRealm");
        eastRight.name = "EastDoorRight";
        eastRight.transform.localScale = new Vector3(1.12f, 1f, 1f);
    }

    static void BuildExterior(Transform parent)
    {
        var sky = Place("SM_Env_Skydome_01", new Vector3(0f, -2f, 0f), Vector3.zero, parent, "PolygonElvenRealm");
        sky.transform.localScale = Vector3.one * 3f;

        // Grass carpet over the sealed floor so the fight space reads as a forest clearing.
        for (var x = -HalfWidth + 2.5f; x <= HalfWidth - 2.5f; x += 5f)
        {
            for (var z = NearEdge + 2.5f; z <= BackZ - 1f; z += 5f)
            {
                Place("SM_Env_Ground_Grass_Flat_01", new Vector3(x, 0.02f, z), new Vector3(0f, (x + z) * 11f, 0f), parent, "Enchanted_Forest");
            }
        }

        // Canopy and cliffs sit behind the back wall so the windows look into the forest.
        Place("SM_Env_Tree_Large_01", new Vector3(-10f, 0f, 14f), new Vector3(0f, 22f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Tree_Large_02", new Vector3(2f, 0f, 15.5f), new Vector3(0f, -18f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Tree_Large_01", new Vector3(14f, 0f, 14f), new Vector3(0f, 40f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Tree_Medium_01", new Vector3(-5f, 0f, 9.5f), new Vector3(0f, -12f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Tree_Medium_02", new Vector3(7f, 0f, 9.8f), new Vector3(0f, 16f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Tree_Medium_01", new Vector3(-16f, 0f, 10f), new Vector3(0f, 30f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Tree_Medium_02", new Vector3(17f, 0f, 10.5f), new Vector3(0f, -25f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Tree_Small_01", new Vector3(-20f, 0f, 6f), new Vector3(0f, 18f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Tree_Small_02", new Vector3(21f, 0f, 5.5f), new Vector3(0f, -14f, 0f), parent, "Enchanted_Forest");

        Place("SM_Env_Rock_Cliff_01", new Vector3(-12f, 1.5f, 12.5f), new Vector3(0f, 12f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Env_Rock_Cliff_01", new Vector3(4f, 1.5f, 13.2f), new Vector3(0f, -18f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Env_Rock_Cliff_01", new Vector3(16f, 1.5f, 12.2f), new Vector3(0f, 28f, 0f), parent, "PolygonElvenRealm");

        // Outside the west / east gates only — keep the fight floor empty.
        Place("SM_Env_Mushroom_01", new Vector3(-17.5f, 0f, 2.5f), new Vector3(0f, 20f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Mushroom_03", new Vector3(17.8f, 0f, -2.2f), new Vector3(0f, -16f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Fern_01", new Vector3(-16.5f, 0f, -1.5f), new Vector3(0f, 18f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Fern_02", new Vector3(16.6f, 0f, 1.8f), new Vector3(0f, -12f, 0f), parent, "Enchanted_Forest");
        Place("SM_Prop_Crystal_02", new Vector3(-16.8f, 0f, 0.8f), new Vector3(0f, 25f, 0f), parent, "Enchanted_Forest");
        Place("SM_Prop_Crystal_04", new Vector3(16.9f, 0f, -0.6f), new Vector3(0f, -20f, 0f), parent, "Enchanted_Forest");
        Place("SM_Prop_Lantern_Stand_02", new Vector3(-16.2f, 0f, -2.4f), new Vector3(0f, 15f, 0f), parent, "Enchanted_Forest");
        Place("SM_Prop_Lantern_02", new Vector3(16.4f, 1.4f, 2.2f), new Vector3(0f, -70f, 0f), parent, "PolygonElvenRealm");

        // Wall-flush dressing only — nothing that blocks kite lines across the open floor.
        Place("SM_Env_Vines_01", new Vector3(-10f, 5.4f, 4.85f), new Vector3(0f, 180f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Vines_02", new Vector3(-3f, 5.5f, 4.85f), new Vector3(0f, 180f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Vines_03", new Vector3(4f, 5.35f, 4.85f), new Vector3(0f, 180f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Vines_04", new Vector3(11f, 5.45f, 4.85f), new Vector3(0f, 180f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Vines_01", new Vector3(-HalfWidth + 0.15f, 4.8f, -6f), new Vector3(0f, 90f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Vines_02", new Vector3(HalfWidth - 0.15f, 4.9f, 3f), new Vector3(0f, -90f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Moss_Lumps_02", new Vector3(-13.5f, 0f, 4.7f), new Vector3(0f, 12f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Moss_Lumps_01", new Vector3(-6f, 0f, 4.7f), new Vector3(0f, -8f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Moss_Lumps_03", new Vector3(5.5f, 0f, 4.7f), new Vector3(0f, 20f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Moss_Lumps_04", new Vector3(13f, 0f, 4.7f), new Vector3(0f, -16f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Mushroom_Small_Group_01", new Vector3(-14f, 0f, 4.45f), new Vector3(0f, 20f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Mushroom_Small_Group_02", new Vector3(13.2f, 0f, 4.4f), new Vector3(0f, -14f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Fern_03", new Vector3(-12.5f, 0f, 4.5f), new Vector3(0f, 28f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Fern_01", new Vector3(11.8f, 0f, 4.5f), new Vector3(0f, -22f, 0f), parent, "Enchanted_Forest");
        Place("SM_Prop_Crystal_05", new Vector3(-8.5f, 0f, 4.6f), new Vector3(0f, 15f, 0f), parent, "Enchanted_Forest");
        Place("SM_Prop_Crystal_05", new Vector3(8.2f, 0f, 4.6f), new Vector3(0f, -10f, 0f), parent, "Enchanted_Forest");
        Place("SM_Prop_Lantern_02", new Vector3(-7f, 2.4f, 4.7f), new Vector3(0f, 180f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Prop_Lantern_02", new Vector3(7.5f, 2.5f, 4.7f), new Vector3(0f, 180f, 0f), parent, "PolygonElvenRealm");
    }

    static void BuildLighting(Transform parent)
    {
        var key = new GameObject("Key");
        key.transform.SetParent(parent, false);
        key.transform.rotation = Quaternion.Euler(55f, -28f, 0f);
        var directional = key.AddComponent<Light>();
        directional.type = LightType.Directional;
        directional.color = new Color(0.84f, 0.94f, 0.76f);
        directional.intensity = 1.05f;
        directional.shadows = LightShadows.Soft;

        Point(parent, "WestLantern", new Vector3(-16.2f, 1.3f, -2.3f), new Color(1f, 0.72f, 0.42f), 1.4f, 5f);
        Point(parent, "EastLantern", new Vector3(16.4f, 1.5f, 2.1f), new Color(0.55f, 0.85f, 1f), 1.3f, 5f);
        Point(parent, "CrystalWest", new Vector3(-16.8f, 1.4f, 0.8f), new Color(0.55f, 0.65f, 1f), 1.2f, 4f);
        Point(parent, "CrystalEast", new Vector3(16.9f, 1.2f, -0.6f), new Color(0.7f, 0.5f, 1f), 1.1f, 4f);
        Point(parent, "HallWarm", new Vector3(0f, 4.2f, 1.5f), new Color(1f, 0.85f, 0.6f), 1.6f, 12f);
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
