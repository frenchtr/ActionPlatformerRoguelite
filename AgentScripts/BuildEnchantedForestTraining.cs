using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Enchanted Forest Training — design-only kitbash for TeachingHorde.
// Experience: first combat lesson in a compact forest practice clearing.
// Open mid strip for 3 melee spawns; crates / weapon rack / lanterns as dress.
// Smaller than OutdoorArena; wider than Rest/Shop. No characters.
public static class BuildEnchantedForestTraining
{
    const string ScenePath = "Assets/Scenes/SyntyKitbash/EnchantedForestTraining.unity";
    // Whitebox Room_60x20x22 was ±30; teaching fight sits near x=1/5/9 with west landing ~-13.
    // Art doors at ±20; run couplers stay at Travis mid-chain ±60 (wired separately).
    const float HalfWidth = 20f;
    static readonly List<string> Missing = new List<string>();

    public static string All()
    {
        Missing.Clear();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var rootObject = new GameObject("EnchantedForestTraining");
        rootObject.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);

        var ground = Group("Ground", rootObject.transform);
        var gates = Group("Gates", rootObject.transform);
        var shoulders = Group("Shoulders", rootObject.transform);
        var practice = Group("Practice", rootObject.transform);
        var forest = Group("Forest", rootObject.transform);
        var horizon = Group("Horizon", rootObject.transform);
        var lighting = Group("Lighting", rootObject.transform);

        BuildGround(ground);
        BuildGates(gates);
        BuildShoulders(shoulders);
        BuildPractice(practice);
        BuildForest(forest);
        BuildHorizon(horizon);
        BuildLighting(lighting);

        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.24f, 0.28f, 0.22f);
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
            sky.transform.localScale = Vector3.one * 3.4f;
        }

        var plane = GameObject.CreatePrimitive(PrimitiveType.Plane);
        plane.name = "GroundFill";
        plane.transform.SetParent(parent, false);
        plane.transform.position = new Vector3(0f, -0.4f, -2f);
        plane.transform.localScale = new Vector3(14f, 1f, 11f);
        var material = AssetDatabase.LoadAssetAtPath<Material>(
            "Assets/Synty/PolygonNatureBiomes/PNB_Enchanted_Forest/Materials/Dirt_Grass_Triplanar_01.mat");
        var renderer = plane.GetComponent<Renderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        for (var x = -HalfWidth - 8f; x <= HalfWidth + 8f; x += 6f)
        {
            for (var z = -18f; z <= 16f; z += 6f)
            {
                Place("SM_Env_Ground_Grass_01", new Vector3(x, -0.22f, z), new Vector3(0f, (x + z) * 7f, 0f), parent, "Enchanted_Forest");
            }
        }

        // Exit stubs only — mid floor stays clear for teaching kite space.
        ClearNamed(parent, "EdgePaths");
        RemoveTrackFootpaths(parent, HalfWidth);
        var edgePaths = Group("EdgePaths", parent);
        PlaceExitStubs(edgePaths, HalfWidth);
        EnsureSnapMarkers(parent.root, HalfWidth);
    }

    static void BuildGates(Transform parent)
    {
        Place("SM_Bld_Base_Wall_Door_Double_01", new Vector3(-HalfWidth, 0f, -1.25f), new Vector3(0f, 90f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Bld_Base_Wall_Door_Double_01", new Vector3(HalfWidth, 0f, 1.25f), new Vector3(0f, -90f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Bld_Wall_Beam_01", new Vector3(-HalfWidth, 3.15f, -1.25f), new Vector3(0f, 90f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Bld_Wall_Beam_01", new Vector3(HalfWidth, 3.15f, 1.25f), new Vector3(0f, -90f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Bld_Pillar_01", new Vector3(-HalfWidth - 0.2f, 0f, -1.35f), Vector3.zero, parent, "PolygonElvenRealm");
        Place("SM_Bld_Pillar_01", new Vector3(-HalfWidth - 0.2f, 0f, 1.35f), Vector3.zero, parent, "PolygonElvenRealm");
        Place("SM_Bld_Pillar_01", new Vector3(HalfWidth + 0.2f, 0f, -1.35f), Vector3.zero, parent, "PolygonElvenRealm");
        Place("SM_Bld_Pillar_01", new Vector3(HalfWidth + 0.2f, 0f, 1.35f), Vector3.zero, parent, "PolygonElvenRealm");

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

        var eastLeft = Place("SM_Bld_Double_Door_Left_01", new Vector3(HalfWidth, 0f, 1.04f), new Vector3(0f, -90f, 0f), parent, "PolygonElvenRealm");
        if (eastLeft != null)
        {
            eastLeft.name = "EastDoorLeft";
            eastLeft.transform.localScale = new Vector3(1.12f, 1f, 1f);
        }

        var eastRight = Place("SM_Bld_Double_Door_Right_01", new Vector3(HalfWidth, 0f, -1.04f), new Vector3(0f, -90f, 0f), parent, "PolygonElvenRealm");
        if (eastRight != null)
        {
            eastRight.name = "EastDoorRight";
            eastRight.transform.localScale = new Vector3(1.12f, 1f, 1f);
        }
    }

    static void BuildShoulders(Transform parent)
    {
        Place("SM_Env_Rock_01", new Vector3(-HalfWidth - 1.3f, 0f, -3.4f), new Vector3(0f, 18f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Env_Rock_Round_01", new Vector3(-HalfWidth - 2f, 0f, -6.6f), new Vector3(0f, -24f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Env_Rock_02", new Vector3(-HalfWidth - 1.4f, 0f, -9.8f), new Vector3(0f, 32f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Env_Rock_01", new Vector3(-HalfWidth - 1.3f, 0f, 3.35f), new Vector3(0f, 160f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Env_Rock_02", new Vector3(-HalfWidth - 1.6f, 0f, 6.8f), new Vector3(0f, -12f, 0f), parent, "PolygonElvenRealm");

        Place("SM_Env_Rock_02", new Vector3(HalfWidth + 1.4f, 0f, -3.5f), new Vector3(0f, -20f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Env_Rock_01", new Vector3(HalfWidth + 1.5f, 0f, -7.2f), new Vector3(0f, 28f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Env_Rock_Round_01", new Vector3(HalfWidth + 2.1f, 0f, -10.2f), new Vector3(0f, 14f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Env_Rock_01", new Vector3(HalfWidth + 1.2f, 0f, 3.35f), new Vector3(0f, 200f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Env_Rock_02", new Vector3(HalfWidth + 2f, 0f, 6.9f), new Vector3(0f, 8f, 0f), parent, "PolygonElvenRealm");

        Place("SM_Env_Hedge_Bush_01", new Vector3(-HalfWidth + 0.45f, 0f, -1.85f), new Vector3(0f, 20f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Env_Hedge_Bush_01", new Vector3(-HalfWidth + 0.55f, 0f, 1.9f), new Vector3(0f, -15f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Env_Hedge_Bush_01", new Vector3(HalfWidth - 0.5f, 0f, -1.9f), new Vector3(0f, 10f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Env_Hedge_Bush_01", new Vector3(HalfWidth - 0.55f, 0f, 1.85f), new Vector3(0f, -28f, 0f), parent, "PolygonElvenRealm");
    }

    static void BuildPractice(Transform parent)
    {
        // West landing dress — reads as the whitebox Step/Landing approach without blocking the door track.
        Place("SM_Env_Footpath_Stone_01", new Vector3(-13f, 0f, 1.05f), new Vector3(0f, 90f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Env_Footpath_Stone_02", new Vector3(-15.5f, 0f, 1.05f), new Vector3(0f, 90f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Env_Rock_Pebbles_01", new Vector3(-14.2f, 0f, 2.1f), new Vector3(0f, 18f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Rock_Pebbles_03", new Vector3(-12.4f, 0f, -0.8f), new Vector3(0f, -22f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Log_01", new Vector3(-16.5f, 0.08f, 2.4f), new Vector3(0f, 70f, 0f), parent, "Enchanted_Forest");

        // Practice gear along the north rim — never walls off the side-view camera.
        Place("SM_Prop_Rack_Weapon_01", new Vector3(-6.5f, 0f, 4.2f), new Vector3(0f, 15f, 0f), parent, "PolygonDarkFantasy");
        Place("SM_Wep_Sword_01", new Vector3(-5.6f, 0.95f, 4.0f), new Vector3(0f, 40f, 75f), parent, "PolygonDarkFantasy");
        Place("SM_Wep_Shield_01", new Vector3(-7.2f, 0.85f, 4.35f), new Vector3(10f, -25f, 0f), parent, "PolygonDarkFantasy");
        Place("SM_Prop_Crate_03", new Vector3(-8.2f, 0f, 3.6f), new Vector3(0f, 12f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Prop_Crate_01", new Vector3(-8.9f, 0f, 2.7f), new Vector3(0f, -18f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Prop_Barrel_01", new Vector3(-4.8f, 0f, 4.0f), new Vector3(0f, 25f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Prop_Barrel_02", new Vector3(7.4f, 0f, 3.8f), new Vector3(0f, -30f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Prop_Crate_05", new Vector3(8.6f, 0f, 3.4f), new Vector3(0f, 20f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Prop_Crate_02", new Vector3(9.2f, 0f, 2.5f), new Vector3(0f, -12f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Prop_Post_01", new Vector3(5.2f, 0f, 4.1f), new Vector3(0f, 8f, 0f), parent, "PolygonDarkFantasy");
        Place("SM_Prop_Post_01", new Vector3(3.4f, 0f, 4.35f), new Vector3(0f, -14f, 0f), parent, "PolygonDarkFantasy");
        Place("SM_Prop_LanternStand_01", new Vector3(-10.5f, 0f, 2.2f), new Vector3(0f, 18f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Prop_Lantern_Stand_02", new Vector3(11f, 0f, 2.0f), new Vector3(0f, -22f, 0f), parent, "Enchanted_Forest");
        Place("SM_Prop_Lantern_03", new Vector3(0.2f, 0f, 4.6f), new Vector3(0f, -40f, 0f), parent, "PolygonElvenRealm");

        // Soft mid-field moss only — spawn strip at x≈1/5/9 stays open.
        Place("SM_Env_Moss_Lumps_01", new Vector3(-2.5f, 0f, 2.4f), new Vector3(0f, 12f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Moss_Lumps_03", new Vector3(2.8f, 0f, 2.5f), new Vector3(0f, -10f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Moss_Lumps_02", new Vector3(6.5f, 0f, 2.2f), new Vector3(0f, 8f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Fern_Koru_01", new Vector3(-9.5f, 0f, 1.6f), new Vector3(0f, -20f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Fern_Koru_02", new Vector3(10.2f, 0f, 1.5f), new Vector3(0f, 28f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Mushroom_Small_Group_01", new Vector3(-7.5f, 0f, 1.8f), new Vector3(0f, 18f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Mushroom_Small_Group_03", new Vector3(8.0f, 0f, 1.7f), new Vector3(0f, -14f, 0f), parent, "Enchanted_Forest");
        Place("SM_Prop_Crystal_05", new Vector3(-11.5f, 0f, 3.5f), new Vector3(0f, 25f, 0f), parent, "Enchanted_Forest");
        Place("SM_Prop_Crystal_02", new Vector3(12.2f, 0f, 3.4f), new Vector3(0f, -15f, 0f), parent, "Enchanted_Forest");
    }

    static void BuildForest(Transform parent)
    {
        Place("SM_Env_Tree_Giant_01", new Vector3(-8f, 11f, 30f), new Vector3(0f, 20f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Tree_Giant_02", new Vector3(10f, 11f, 32f), new Vector3(0f, -15f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Tree_Large_01", new Vector3(-14f, 0f, 18f), new Vector3(0f, 25f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Tree_Large_02", new Vector3(4f, 0f, 19f), new Vector3(0f, -18f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Tree_Large_01", new Vector3(16f, 0f, 17f), new Vector3(0f, 40f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Tree_Medium_01", new Vector3(-6f, 0f, 11f), new Vector3(0f, -30f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Tree_Medium_02", new Vector3(8f, 0f, 11.5f), new Vector3(0f, 16f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Tree_Small_01", new Vector3(-HalfWidth - 5f, 0f, 3f), new Vector3(0f, 12f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Tree_Small_02", new Vector3(HalfWidth + 5f, 0f, 2.8f), new Vector3(0f, -30f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Tree_Small_01", new Vector3(-HalfWidth - 4f, 0f, -7f), new Vector3(0f, 55f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Tree_Small_02", new Vector3(HalfWidth + 4.5f, 0f, -6.5f), new Vector3(0f, 10f, 0f), parent, "Enchanted_Forest");

        Place("SM_Env_Fern_01", new Vector3(-4.5f, 0f, -2.6f), new Vector3(0f, 20f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Fern_02", new Vector3(4.2f, 0f, -2.9f), new Vector3(0f, -16f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Mushroom_Small_Group_02", new Vector3(-2.4f, 0f, -3.4f), new Vector3(0f, 22f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Mushroom_Small_Group_04", new Vector3(2.5f, 0f, -3.6f), new Vector3(0f, -12f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Leaves_01", new Vector3(-0.6f, 0.02f, -1.3f), new Vector3(0f, 15f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Leaves_02", new Vector3(1.5f, 0.02f, 0.4f), new Vector3(0f, -20f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Log_04", new Vector3(0.3f, 0.1f, -5.4f), new Vector3(0f, 78f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Roots_Low_01", new Vector3(-3.2f, 0f, -5.0f), new Vector3(0f, 25f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Roots_Low_02", new Vector3(3.4f, 0f, -5.2f), new Vector3(0f, -18f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Flowers_04", new Vector3(-2.0f, 0f, -1.2f), new Vector3(0f, -18f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Env_Flowers_06", new Vector3(2.6f, 0f, -1.1f), new Vector3(0f, 12f, 0f), parent, "PolygonElvenRealm");
    }

    static void BuildHorizon(Transform parent)
    {
        var index = 0;
        for (var x = -HalfWidth - 8f; x <= HalfWidth + 8f; x += 6f)
        {
            var yaw = (index % 2 == 0 ? -12f : 14f) + (index % 3) * 4f;
            Place("SM_Env_Rock_Cliff_01", new Vector3(x, 2f, 12f + (index % 2) * 1.2f), new Vector3(0f, yaw, 0f), parent, "PolygonElvenRealm");
            index++;
        }

        Place("SM_Env_Rock_Cliff_02", new Vector3(-8f, 1.2f, 14.5f), new Vector3(0f, 8f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Env_Rock_Cliff_02", new Vector3(8f, 1.2f, 15f), new Vector3(0f, -10f, 0f), parent, "PolygonElvenRealm");

        // Camera-side rim stays at the far X edges so the side-view play strip stays readable.
        Place("SM_Env_Rock_02", new Vector3(-HalfWidth - 1.5f, 0f, -10.5f), new Vector3(0f, 22f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Env_Rock_01", new Vector3(-HalfWidth + 1.5f, 0f, -11.2f), new Vector3(0f, -16f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Env_Rock_01", new Vector3(HalfWidth - 1.5f, 0f, -11.2f), new Vector3(0f, 30f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Env_Rock_02", new Vector3(HalfWidth + 1.5f, 0f, -10.6f), new Vector3(0f, -20f, 0f), parent, "PolygonElvenRealm");
    }

    static void BuildLighting(Transform parent)
    {
        var key = new GameObject("Key");
        key.transform.SetParent(parent, false);
        key.transform.rotation = Quaternion.Euler(52f, -28f, 0f);
        var directional = key.AddComponent<Light>();
        directional.type = LightType.Directional;
        directional.color = new Color(0.86f, 0.94f, 0.76f);
        directional.intensity = 1.1f;
        directional.shadows = LightShadows.Soft;

        Point(parent, "WestLantern", new Vector3(-10.5f, 1.5f, 2.2f), new Color(1f, 0.72f, 0.4f), 1.6f, 5.5f);
        Point(parent, "EastLantern", new Vector3(11f, 1.4f, 2.0f), new Color(0.55f, 0.85f, 1f), 1.5f, 5.5f);
        Point(parent, "CenterLantern", new Vector3(0.2f, 1.5f, 4.6f), new Color(1f, 0.8f, 0.5f), 1.5f, 5f);
        Point(parent, "WeaponRack", new Vector3(-6.5f, 1.4f, 4.2f), new Color(1f, 0.65f, 0.35f), 1.3f, 4.5f);
        Point(parent, "Clearing", new Vector3(4f, 4.8f, 1f), new Color(0.95f, 0.9f, 0.72f), 1.7f, 16f);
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

    const float PathZ = 1.25f;
    const float PathStep = 2.5f;
    const float EdgePad = 1f;
    const float StubInward = 5f;

    static void ClearNamed(Transform root, string childName)
    {
        var existing = root.Find(childName);
        if (existing != null)
        {
            Object.DestroyImmediate(existing.gameObject);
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
            Place(name, new Vector3(x, 0f, PathZ), Vector3.zero, parent, "PolygonElvenRealm");
            index++;
        }
    }

    static void RemoveTrackFootpaths(Transform searchRoot, float halfWidth)
    {
        var toRemove = new List<GameObject>();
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
            Object.DestroyImmediate(go);
        }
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
