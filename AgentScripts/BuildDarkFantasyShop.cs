using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class BuildDarkFantasyShop
{
    const string ScenePath = "Assets/Scenes/SyntyKitbash/DarkFantasyShop.unity";
    const float Module = 2.5f;
    const float Storey = 3.01f;
    const float HalfWidth = 10f;
    const float CeilingY = 6.02f;
    const float BeamY = 5.94f;
    const float CorniceY = 6.28f;
    const float BackZ = 5f;
    const float NearEdge = -17.5f;

    public static string All()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        DestroyIfPresent("DarkFantasyShop");
        DestroyIfPresent("ShopCamera");

        var rootObject = new GameObject("DarkFantasyShop");
        rootObject.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        var shell = Group("Shell", rootObject.transform);
        var dressing = Group("Dressing", rootObject.transform);
        var lighting = Group("Lighting", rootObject.transform);

        BuildShell(shell);
        BuildDressing(dressing);
        BuildLighting(lighting);

        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.07f, 0.055f, 0.06f);
        RenderSettings.skybox = null;

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        return "saved " + scene.path + " root=" + rootObject.transform.position;
    }

    static void DestroyIfPresent(string name)
    {
        var existing = GameObject.Find(name);
        if (existing != null)
        {
            Object.DestroyImmediate(existing);
        }
    }

    static void BuildShell(Transform parent)
    {
        for (var z = NearEdge; z < BackZ; z += Module)
        {
            for (var i = 0; i < 8; i++)
            {
                var x = -HalfWidth + (i + 1) * Module;
                Place("SM_Bld_Base_Floor_01", new Vector3(x, 0f, z), Vector3.zero, parent);
                Place("SM_Bld_Base_Floor_01", new Vector3(x, CeilingY, z + Module), new Vector3(180f, 0f, 0f), parent);
            }

            var crossesGate = z > -2.6f && z < 0.1f;
            if (!crossesGate)
            {
                Place("SM_Bld_Base_Wall_01", new Vector3(-HalfWidth, 0f, z), new Vector3(0f, 90f, 0f), parent);
                Place("SM_Bld_Base_Wall_01", new Vector3(HalfWidth, 0f, z + Module), new Vector3(0f, -90f, 0f), parent);
            }

            Place("SM_Bld_Base_Wall_01", new Vector3(-HalfWidth, Storey, z), new Vector3(0f, 90f, 0f), parent);
            Place("SM_Bld_Base_Wall_01", new Vector3(HalfWidth, Storey, z + Module), new Vector3(0f, -90f, 0f), parent);
            Place("SM_Bld_Trim_03", new Vector3(-HalfWidth, CorniceY, z), new Vector3(0f, 90f, 0f), parent);
            Place("SM_Bld_Trim_03", new Vector3(HalfWidth, CorniceY, z + Module), new Vector3(0f, -90f, 0f), parent);

            foreach (var x in new[] { -5f, 0f, 5f, 10f })
            {
                Place("SM_Bld_Beam_02", new Vector3(x, BeamY, z + 1.25f), Vector3.zero, parent);
            }
        }

        Place("SM_Bld_Base_Wall_Half_02", new Vector3(-HalfWidth, 0f, -2.5f), new Vector3(0f, 90f, 0f), parent);
        var westFarJamb = Place("SM_Bld_Base_Wall_Half_02", new Vector3(-HalfWidth, 0f, 1.02f), new Vector3(0f, 90f, 0f), parent);
        westFarJamb.transform.localScale = new Vector3(1.184f, 1f, 1f);
        var eastNearJamb = Place("SM_Bld_Base_Wall_Half_02", new Vector3(HalfWidth, 0f, -1.02f), new Vector3(0f, -90f, 0f), parent);
        eastNearJamb.transform.localScale = new Vector3(1.184f, 1f, 1f);
        var eastFarJamb = Place("SM_Bld_Base_Wall_Half_02", new Vector3(HalfWidth, 0f, 2.5f), new Vector3(0f, -90f, 0f), parent);
        eastFarJamb.transform.localScale = new Vector3(1.184f, 1f, 1f);

        for (var i = 0; i < 8; i++)
        {
            var x = -HalfWidth + (i + 1) * Module;
            var upper = i == 1 || i == 2 || i == 5 || i == 6
                ? "SM_Bld_Base_Wall_Window_01"
                : "SM_Bld_Base_Wall_01";
            Place("SM_Bld_Base_Wall_01", new Vector3(x, 0f, BackZ), Vector3.zero, parent);
            Place(upper, new Vector3(x, Storey, BackZ), Vector3.zero, parent);
            Place("SM_Bld_Trim_03", new Vector3(-HalfWidth + i * Module, CorniceY, BackZ), new Vector3(0f, 180f, 0f), parent);
        }

        Place("SM_Bld_Base_Floor_01", new Vector3(-HalfWidth, 0f, -2.5f), Vector3.zero, parent);
        Place("SM_Bld_Base_Floor_01", new Vector3(-HalfWidth, 0f, 0f), Vector3.zero, parent);
        Place("SM_Bld_Base_Floor_01", new Vector3(HalfWidth + Module, 0f, -2.5f), Vector3.zero, parent);
        Place("SM_Bld_Base_Floor_01", new Vector3(HalfWidth + Module, 0f, 0f), Vector3.zero, parent);

        Place("SM_Bld_Beam_02", new Vector3(-HalfWidth - 0.08f, 3.18f, -2.35f), new Vector3(0f, 90f, 0f), parent);
        Place("SM_Bld_Beam_02", new Vector3(HalfWidth + 0.08f, 3.18f, 2.35f), new Vector3(0f, -90f, 0f), parent);

        var west = Place("SM_Bld_Gates_Cemetary_02", new Vector3(-HalfWidth - 0.22f, 0f, -1.36f), new Vector3(0f, 90f, 0f), parent);
        west.name = "WestGate";
        var east = Place("SM_Bld_Gates_Cemetary_02", new Vector3(HalfWidth + 0.22f, 0f, 1.36f), new Vector3(0f, -90f, 0f), parent);
        east.name = "EastGate";
    }

    static void BuildDressing(Transform parent)
    {
        // West bay: arms dumped inside the yard gate, not yet blessed.
        Place("SM_Prop_Flag_Dark_01", new Vector3(-6.7f, 0f, 4.86f), Vector3.zero, parent);
        Place("SM_Prop_Rack_Weapon_01", new Vector3(-8.2f, 0f, 4.5f), new Vector3(0f, 180f, 0f), parent);
        Place("SM_Wep_Sword_01", new Vector3(-8.55f, 0.42f, 4.22f), new Vector3(0f, 196f, 8f), parent);
        Place("SM_Wep_Axe_01", new Vector3(-7.8f, 0.47f, 4.28f), new Vector3(0f, -18f, -7f), parent);
        Place("SM_Wep_Shield_01", new Vector3(-8.15f, 2.15f, 4.82f), new Vector3(0f, 180f, 0f), parent);
        Place("SM_Prop_Crate_02", new Vector3(-9.25f, 0f, 4.35f), new Vector3(0f, 12f, 0f), parent);
        Place("SM_Prop_Crate_01", new Vector3(-9.2f, 0.5f, 4.4f), new Vector3(0f, -8f, 0f), parent);
        Place("SM_Prop_Barrel_Open_01", new Vector3(-9.15f, 0f, 3.35f), new Vector3(0f, 20f, 0f), parent);
        Place("SM_Prop_Table_Small_01", new Vector3(-7.6f, 0f, 2.55f), new Vector3(0f, 8f, 0f), parent);
        Place("SM_Wep_Crossbow_01", new Vector3(-7.55f, 1.07f, 2.5f), new Vector3(0f, 74f, 0f), parent);
        Place("SM_Prop_Book_01", new Vector3(-7.9f, 0.89f, 2.72f), new Vector3(0f, 16f, 0f), parent);
        Place("SM_Prop_Bottle_01", new Vector3(-7.28f, 0.89f, 2.38f), Vector3.zero, parent);
        Place("SM_Prop_Bookshelf_Double_01", new Vector3(-5.4f, 0f, 4.88f), new Vector3(0f, 180f, 0f), parent);
        Place("SM_Prop_Book_01", new Vector3(-3.05f, 0f, 3.95f), new Vector3(0f, 24f, 0f), parent);
        Place("SM_Prop_Book_01_Open_01", new Vector3(-2.72f, 0f, 4.12f), new Vector3(0f, -15f, 0f), parent);
        Place("SM_Chr_Gravedigger_Male_01", new Vector3(-5.05f, 0f, 1.55f), new Vector3(0f, 96f, 0f), parent);

        // Counter: the only place she works. One blade out for the buyer.
        Place("SM_Prop_Counter_Bar_01", new Vector3(-0.7f, 0f, 1.79f), Vector3.zero, parent);
        Place("SM_Prop_Counter_Bar_01", new Vector3(1.7f, 0f, 1.79f), Vector3.zero, parent);
        Place("SM_Wep_Sword_01", new Vector3(0.15f, 1.3f, 1.78f), new Vector3(0f, 8f, 90f), parent);
        Place("SM_Prop_Bottle_01", new Vector3(-1.35f, 1.07f, 1.62f), Vector3.zero, parent);
        Place("SM_Prop_Bottle_02", new Vector3(-1.18f, 1.07f, 1.86f), Vector3.zero, parent);
        Place("SM_Prop_Goblet_01", new Vector3(-0.85f, 1.07f, 1.58f), Vector3.zero, parent);
        Place("SM_Prop_Book_01_Open_01", new Vector3(1.85f, 1.07f, 1.72f), new Vector3(0f, -12f, 0f), parent);
        Place("SM_Prop_Candle_01", new Vector3(1.35f, 1.07f, 1.92f), Vector3.zero, parent);
        Place("SM_Prop_Book_02", new Vector3(2.45f, 1.07f, 1.6f), new Vector3(0f, 18f, 0f), parent);
        Place("SM_Prop_Book_03", new Vector3(2.52f, 1.15f, 1.66f), new Vector3(0f, 6f, 0f), parent);
        Place("SM_Prop_Bell_01", new Vector3(2.55f, 1.61f, 1.95f), new Vector3(0f, 180f, 0f), parent);
        Place("SM_Prop_Candelabra_01", new Vector3(-2.55f, 0f, 2.35f), new Vector3(0f, 20f, 0f), parent);
        Place("SM_Prop_Stool_Bar_01", new Vector3(-2.35f, 0f, 1.05f), new Vector3(0f, 12f, 0f), parent);
        Place("SM_Chr_Priest_Female_01", new Vector3(3.65f, 0f, 2.15f), new Vector3(0f, 208f, 0f), parent);
        Place("SM_Prop_Chandelier_01", new Vector3(0.55f, 5.15f, 1.85f), Vector3.zero, parent);
        Place("SM_Prop_Candle_Wall_01", new Vector3(-1.15f, 2.15f, 4.92f), new Vector3(0f, 180f, 0f), parent);
        Place("SM_Prop_Candle_Wall_01", new Vector3(3.15f, 1.95f, 4.92f), new Vector3(0f, 180f, 0f), parent);

        // East bay: the chapel she would not strip. Vials are a still, not a display.
        Place("SM_Prop_Holy_Water_01", new Vector3(4.95f, 0f, 3.9f), new Vector3(0f, 18f, 0f), parent);
        Place("SM_Prop_Table_01", new Vector3(7.05f, 0f, 2.55f), new Vector3(0f, 176f, 0f), parent);
        Place("SM_Prop_Bottle_01", new Vector3(6.45f, 0.78f, 2.7f), Vector3.zero, parent);
        Place("SM_Prop_Bottle_02", new Vector3(6.62f, 0.78f, 2.42f), Vector3.zero, parent);
        Place("SM_Prop_Bottle_01", new Vector3(6.78f, 0.78f, 2.68f), new Vector3(0f, 0f, 80f), parent);
        Place("SM_Prop_Bowl_01", new Vector3(7.35f, 0.78f, 2.55f), Vector3.zero, parent);
        Place("SM_Prop_Book_Open_02", new Vector3(7.7f, 0.78f, 2.4f), new Vector3(0f, 24f, 0f), parent);
        Place("SM_Prop_Altar_Table_01", new Vector3(8.15f, 0f, 4.32f), Vector3.zero, parent);
        Place("SM_Prop_Candle_01", new Vector3(7.55f, 0.86f, 4.22f), Vector3.zero, parent);
        Place("SM_Prop_Candle_03", new Vector3(7.85f, 0.86f, 4.4f), Vector3.zero, parent);
        Place("SM_Prop_Book_01_Open_01", new Vector3(8.7f, 0.86f, 4.18f), new Vector3(0f, -20f, 0f), parent);
        Place("SM_Wep_Staff_01", new Vector3(7.05f, 0.88f, 4.55f), new Vector3(0f, 8f, 0f), parent);
        Place("SM_Wep_Shield_01", new Vector3(9.15f, 2.45f, 4.8f), new Vector3(0f, 180f, 0f), parent);
        Place("SM_Prop_Chest_01", new Vector3(9.3f, 0f, 3.45f), new Vector3(0f, 196f, 0f), parent);
        Place("SM_Prop_Rug_01", new Vector3(7.4f, 0.02f, 3.35f), new Vector3(0f, 12f, 0f), parent);

        // The walked line, and what gets left at the edges of it.
        Place("SM_Prop_Rug_02", new Vector3(-0.8f, 0.02f, 0f), new Vector3(0f, 90f, 0f), parent);
        Place("SM_Prop_Pew_01_Damaged_01", new Vector3(-3.6f, 0f, -2.85f), new Vector3(0f, 8f, 0f), parent);
        Place("SM_Prop_Barrel_01", new Vector3(-8.15f, 0f, -3.65f), new Vector3(0f, 24f, 0f), parent);
        Place("SM_Prop_Crate_01", new Vector3(-6.55f, 0f, -4.15f), new Vector3(0f, -14f, 0f), parent);
        Place("SM_Prop_Crate_02", new Vector3(-6.4f, 0.4f, -4.05f), new Vector3(0f, 10f, 0f), parent);
        Place("SM_Prop_Lantern_01", new Vector3(-9.35f, 0.15f, -2.05f), new Vector3(0f, 30f, 0f), parent);
        Place("SM_Prop_Candle_Wall_01", new Vector3(-HalfWidth, 1.55f, -2.15f), new Vector3(0f, 90f, 0f), parent);
        Place("SM_Prop_Chair_01", new Vector3(5.35f, 0f, -3.05f), new Vector3(0f, 28f, 0f), parent);
        Place("SM_Prop_Barrel_Open_01", new Vector3(8.55f, 0f, -3.35f), new Vector3(0f, -18f, 0f), parent);
        Place("SM_Prop_Candle_Wall_01", new Vector3(HalfWidth, 1.7f, 2.25f), new Vector3(0f, -90f, 0f), parent);
    }

    static void BuildLighting(Transform parent)
    {
        var key = new GameObject("Key");
        key.transform.SetParent(parent, false);
        key.transform.rotation = Quaternion.Euler(48f, -35f, 0f);
        var directional = key.AddComponent<Light>();
        directional.type = LightType.Directional;
        directional.color = new Color(1f, 0.82f, 0.62f);
        directional.intensity = 0.42f;
        directional.shadows = LightShadows.Soft;

        Point(parent, "CounterLight", new Vector3(0.4f, 2.3f, 1.9f), new Color(1f, 0.62f, 0.28f), 3.4f, 7.5f);
        Point(parent, "ChandelierLight", new Vector3(0.55f, 4.5f, 1.85f), new Color(1f, 0.72f, 0.4f), 2.1f, 8.5f);
        Point(parent, "AltarLight", new Vector3(8.15f, 1.7f, 4.1f), new Color(1f, 0.7f, 0.38f), 1.5f, 4.2f);
        Point(parent, "FontLight", new Vector3(4.95f, 1.5f, 3.6f), new Color(0.75f, 0.84f, 0.62f), 1.05f, 3.6f);
        Point(parent, "LanternLight", new Vector3(-9.2f, 1.15f, -1.9f), new Color(1f, 0.68f, 0.36f), 1.35f, 4.2f);
        Point(parent, "EastCandleLight", new Vector3(9.6f, 2.05f, 2.25f), new Color(1f, 0.64f, 0.32f), 0.9f, 3.2f);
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

    static GameObject Place(string name, Vector3 position, Vector3 euler, Transform parent)
    {
        var path = Find(name);
        if (path == null)
        {
            Debug.LogWarning("Missing Dark Fantasy prefab " + name);
            return null;
        }

        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        instance.transform.SetParent(parent, false);
        instance.transform.SetPositionAndRotation(position, Quaternion.Euler(euler));
        return instance;
    }

    static string Find(string name)
    {
        foreach (var guid in AssetDatabase.FindAssets(name + " t:Prefab"))
        {
            var candidate = AssetDatabase.GUIDToAssetPath(guid);
            if (candidate.EndsWith("/" + name + ".prefab") && candidate.Contains("PolygonDarkFantasy"))
            {
                return candidate;
            }
        }

        return null;
    }
}
