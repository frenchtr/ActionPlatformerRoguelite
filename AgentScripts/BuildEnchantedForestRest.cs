using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Enchanted Forest Rest — design-only kitbash.
// Experience: quiet recovery beat — soft seating, lanterns, moss, a small fire nook and well.
// Intimate footprint; not a combat clearing. No characters.
public static class BuildEnchantedForestRest
{
    const string ScenePath = "Assets/Scenes/SyntyKitbash/EnchantedForestRest.unity";
    const float HalfWidth = 11f;
    static readonly List<string> Missing = new List<string>();

    public static string All()
    {
        Missing.Clear();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var rootObject = new GameObject("EnchantedForestRest");
        rootObject.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);

        var ground = Group("Ground", rootObject.transform);
        var gates = Group("Gates", rootObject.transform);
        var shoulders = Group("Shoulders", rootObject.transform);
        var rest = Group("Rest", rootObject.transform);
        var forest = Group("Forest", rootObject.transform);
        var horizon = Group("Horizon", rootObject.transform);
        var lighting = Group("Lighting", rootObject.transform);

        BuildGround(ground);
        BuildGates(gates);
        BuildShoulders(shoulders);
        BuildRest(rest);
        BuildForest(forest);
        BuildHorizon(horizon);
        BuildLighting(lighting);

        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.28f, 0.32f, 0.24f);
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
            sky.transform.localScale = Vector3.one * 2.8f;
        }

        var plane = GameObject.CreatePrimitive(PrimitiveType.Plane);
        plane.name = "GroundFill";
        plane.transform.SetParent(parent, false);
        plane.transform.position = new Vector3(0f, -0.45f, 0f);
        plane.transform.localScale = new Vector3(8f, 1f, 7f);
        var material = AssetDatabase.LoadAssetAtPath<Material>(
            "Assets/Synty/PolygonNatureBiomes/PNB_Enchanted_Forest/Materials/Dirt_Grass_Triplanar_01.mat");
        var renderer = plane.GetComponent<Renderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        for (var x = -18f; x <= 18f; x += 6f)
        {
            for (var z = -16f; z <= 14f; z += 6f)
            {
                Place("SM_Env_Ground_Grass_01", new Vector3(x, -0.22f, z), new Vector3(0f, (x + z) * 7f, 0f), parent, "Enchanted_Forest");
            }
        }

        // Exit stubs only — snap plane is ±HalfWidth on y=0 / z≈0 so abutting
        // segments meet cleanly (same language as OutdoorArena). Couplers live farther out.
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
        Place("SM_Env_Rock_02", new Vector3(-HalfWidth - 1.4f, 0f, -9.5f), new Vector3(0f, 32f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Env_Rock_01", new Vector3(-HalfWidth - 1.3f, 0f, 3.35f), new Vector3(0f, 160f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Env_Rock_02", new Vector3(-HalfWidth - 1.6f, 0f, 6.5f), new Vector3(0f, -12f, 0f), parent, "PolygonElvenRealm");

        Place("SM_Env_Rock_02", new Vector3(HalfWidth + 1.4f, 0f, -3.5f), new Vector3(0f, -20f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Env_Rock_01", new Vector3(HalfWidth + 1.5f, 0f, -7f), new Vector3(0f, 28f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Env_Rock_Round_01", new Vector3(HalfWidth + 2.1f, 0f, -9.8f), new Vector3(0f, 14f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Env_Rock_01", new Vector3(HalfWidth + 1.2f, 0f, 3.35f), new Vector3(0f, 200f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Env_Rock_02", new Vector3(HalfWidth + 2f, 0f, 6.4f), new Vector3(0f, 8f, 0f), parent, "PolygonElvenRealm");

        Place("SM_Env_Hedge_Bush_01", new Vector3(-HalfWidth + 0.45f, 0f, -1.85f), new Vector3(0f, 20f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Env_Hedge_Bush_01", new Vector3(-HalfWidth + 0.55f, 0f, 1.9f), new Vector3(0f, -15f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Env_Hedge_Bush_01", new Vector3(HalfWidth - 0.5f, 0f, -1.9f), new Vector3(0f, 10f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Env_Hedge_Bush_01", new Vector3(HalfWidth - 0.55f, 0f, 1.85f), new Vector3(0f, -28f, 0f), parent, "PolygonElvenRealm");
    }

    static void BuildRest(Transform parent)
    {
        // Soft seating on the play strip — kept forward so the preview camera reads it.
        Place("SM_Prop_Rug_03", new Vector3(-2.2f, 0.02f, 2.1f), new Vector3(0f, 8f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Prop_Couch_02", new Vector3(-2.8f, 0f, 2.85f), new Vector3(0f, 155f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Prop_Bench_Seat_01", new Vector3(-0.6f, 0f, 1.85f), new Vector3(0f, -8f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Prop_Chair_01", new Vector3(0.35f, 0f, 2.9f), new Vector3(0f, 195f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Prop_Stool_01", new Vector3(-1.45f, 0f, 1.55f), new Vector3(0f, 35f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Prop_Table_01", new Vector3(-1.5f, 0f, 2.35f), new Vector3(0f, -12f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Prop_Bedside_Table_01", new Vector3(-3.7f, 0f, 2.2f), new Vector3(0f, -20f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Prop_Lantern_01", new Vector3(-3.7f, 0.72f, 2.2f), new Vector3(0f, 15f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Item_Spellbook_Open_01", new Vector3(-3.55f, 0.72f, 2.05f), new Vector3(0f, -25f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Item_Glass_01", new Vector3(-1.35f, 0.78f, 2.25f), Vector3.zero, parent, "PolygonElvenRealm");
        Place("SM_Item_Elixir_04", new Vector3(-1.65f, 0.78f, 2.4f), Vector3.zero, parent, "PolygonElvenRealm");
        Place("SM_Bld_Awning_01", new Vector3(-2.4f, 0f, 3.1f), new Vector3(0f, 10f, 0f), parent, "PolygonElvenRealm");

        // Small fire / camp nook — pebbles + logs + elven fire FX (no giant rocks, no characters).
        Place("SM_Env_Rock_Pebbles_03", new Vector3(1.7f, 0f, 2.6f), new Vector3(0f, 40f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Rock_Pebbles_01", new Vector3(1.35f, 0f, 2.35f), new Vector3(0f, -20f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Log_02", new Vector3(2.6f, 0.08f, 2.15f), new Vector3(0f, 55f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Log_01", new Vector3(0.7f, 0.08f, 2.95f), new Vector3(0f, -25f, 0f), parent, "Enchanted_Forest");
        Place("FX_Fire_01", new Vector3(1.7f, 0.25f, 2.55f), Vector3.zero, parent, "PolygonElvenRealm");
        Place("FX_Fireflies_01", new Vector3(1.7f, 1.3f, 2.55f), Vector3.zero, parent, "PolygonElvenRealm");

        // Quiet well beat on the east pocket.
        Place("SM_Prop_Magic_Well_01", new Vector3(3.4f, 0f, 2.9f), new Vector3(0f, -25f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Prop_Flowerbed_03", new Vector3(4.5f, 0f, 3.3f), new Vector3(0f, 15f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Prop_Flowerbed_02", new Vector3(2.5f, 0f, 3.5f), new Vector3(0f, -12f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Prop_LanternStand_01", new Vector3(4.3f, 0f, 1.9f), new Vector3(0f, -30f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Prop_Lantern_Stand_02", new Vector3(-4.4f, 0f, 1.0f), new Vector3(0f, 18f, 0f), parent, "Enchanted_Forest");
        Place("SM_Prop_Lantern_03", new Vector3(5.0f, 0f, 0.95f), new Vector3(0f, -40f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Prop_Lantern_02", new Vector3(0.8f, 1.35f, 1.6f), new Vector3(0f, -55f, 0f), parent, "PolygonElvenRealm");

        // Moss carpet & soft cover toward camera — never walls off the view.
        Place("SM_Env_Moss_Lumps_01", new Vector3(-2.6f, 0f, 1.25f), new Vector3(0f, 12f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Moss_Lumps_02", new Vector3(-0.2f, 0f, 1.35f), new Vector3(0f, -18f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Moss_Lumps_03", new Vector3(2.0f, 0f, 1.3f), new Vector3(0f, 8f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Moss_Lumps_04", new Vector3(3.8f, 0f, 1.55f), new Vector3(0f, -10f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Fern_Koru_01", new Vector3(-3.4f, 0f, 1.45f), new Vector3(0f, -20f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Fern_Koru_02", new Vector3(2.9f, 0f, 1.7f), new Vector3(0f, 30f, 0f), parent, "Enchanted_Forest");
        Place("SM_Prop_Crystal_05", new Vector3(-4.5f, 0f, 2.5f), new Vector3(0f, 25f, 0f), parent, "Enchanted_Forest");
        Place("SM_Prop_Crystal_02", new Vector3(5.1f, 0f, 2.9f), new Vector3(0f, -15f, 0f), parent, "Enchanted_Forest");
        Place("SM_Prop_Crystal_04", new Vector3(-0.2f, 0f, 3.2f), new Vector3(0f, 18f, 0f), parent, "Enchanted_Forest");
        Place("SM_Prop_Crystal_08", new Vector3(2.2f, 0f, 3.0f), new Vector3(0f, -12f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Mushroom_Small_Group_01", new Vector3(-3.9f, 0f, 1.7f), new Vector3(0f, 18f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Mushroom_Small_Group_02", new Vector3(4.0f, 0f, 1.8f), new Vector3(0f, -14f, 0f), parent, "Enchanted_Forest");

        // Giant mushrooms — same readable landmarks as the hub rest pocket.
        Place("SM_Env_Mushroom_01", new Vector3(-3.2f, 0f, 3.6f), new Vector3(0f, 20f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Mushroom_03", new Vector3(3.5f, 0f, 3.5f), new Vector3(0f, -18f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Mushroom_02", new Vector3(0.4f, 0f, 4.0f), new Vector3(0f, 12f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Mushroom_Small_Group_03", new Vector3(-1.8f, 0f, 1.2f), new Vector3(0f, 25f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Mushroom_Small_Group_05", new Vector3(1.5f, 0f, 1.15f), new Vector3(0f, -20f, 0f), parent, "Enchanted_Forest");
    }

    static void BuildForest(Transform parent)
    {
        Place("SM_Env_Tree_Giant_01", new Vector3(-6f, 11f, 28f), new Vector3(0f, 20f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Tree_Giant_02", new Vector3(8f, 11f, 30f), new Vector3(0f, -15f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Tree_Large_01", new Vector3(-10f, 0f, 16f), new Vector3(0f, 25f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Tree_Large_02", new Vector3(3f, 0f, 17f), new Vector3(0f, -18f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Tree_Large_01", new Vector3(12f, 0f, 15f), new Vector3(0f, 40f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Tree_Medium_01", new Vector3(-4f, 0f, 10f), new Vector3(0f, -30f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Tree_Medium_02", new Vector3(6f, 0f, 10.5f), new Vector3(0f, 16f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Tree_Small_01", new Vector3(-13f, 0f, 2f), new Vector3(0f, 12f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Tree_Small_02", new Vector3(13f, 0f, 2.2f), new Vector3(0f, -30f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Tree_Small_01", new Vector3(-12.5f, 0f, -6f), new Vector3(0f, 55f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Tree_Small_02", new Vector3(12.8f, 0f, -5.5f), new Vector3(0f, 10f, 0f), parent, "Enchanted_Forest");

        Place("SM_Env_Fern_01", new Vector3(-3.5f, 0f, -2.4f), new Vector3(0f, 20f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Fern_02", new Vector3(3.2f, 0f, -2.8f), new Vector3(0f, -16f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Mushroom_Small_Group_01", new Vector3(-2.2f, 0f, -3.2f), new Vector3(0f, 22f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Mushroom_Small_Group_03", new Vector3(1.8f, 0f, -3.5f), new Vector3(0f, -12f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Leaves_01", new Vector3(-0.5f, 0.02f, -1.2f), new Vector3(0f, 15f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Leaves_02", new Vector3(1.4f, 0.02f, 0.5f), new Vector3(0f, -20f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Log_04", new Vector3(0.2f, 0.1f, -5.2f), new Vector3(0f, 78f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Roots_Low_01", new Vector3(-2.8f, 0f, -4.6f), new Vector3(0f, 25f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Flowers_04", new Vector3(-1.8f, 0f, -1.15f), new Vector3(0f, -18f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Env_Flowers_06", new Vector3(2.4f, 0f, -1.1f), new Vector3(0f, 12f, 0f), parent, "PolygonElvenRealm");
    }

    static void BuildHorizon(Transform parent)
    {
        var index = 0;
        for (var x = -HalfWidth - 8f; x <= HalfWidth + 8f; x += 6f)
        {
            var yaw = (index % 2 == 0 ? -12f : 14f) + (index % 3) * 4f;
            Place("SM_Env_Rock_Cliff_01", new Vector3(x, 2f, 11.5f + (index % 2) * 1.2f), new Vector3(0f, yaw, 0f), parent, "PolygonElvenRealm");
            index++;
        }

        Place("SM_Env_Rock_Cliff_02", new Vector3(-6f, 1.2f, 14f), new Vector3(0f, 8f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Env_Rock_Cliff_02", new Vector3(6f, 1.2f, 14.5f), new Vector3(0f, -10f, 0f), parent, "PolygonElvenRealm");

        // Camera-side rim stays at the edges so the rest pocket remains readable.
        Place("SM_Env_Rock_02", new Vector3(-9.5f, 0f, -10f), new Vector3(0f, 22f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Env_Rock_01", new Vector3(-6f, 0f, -11f), new Vector3(0f, -16f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Env_Rock_01", new Vector3(6f, 0f, -11f), new Vector3(0f, 30f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Env_Rock_02", new Vector3(9.5f, 0f, -10.2f), new Vector3(0f, -20f, 0f), parent, "PolygonElvenRealm");
    }

    static void BuildLighting(Transform parent)
    {
        var key = new GameObject("Key");
        key.transform.SetParent(parent, false);
        key.transform.rotation = Quaternion.Euler(48f, -22f, 0f);
        var directional = key.AddComponent<Light>();
        directional.type = LightType.Directional;
        directional.color = new Color(0.78f, 0.88f, 0.7f);
        directional.intensity = 1.15f;
        directional.shadows = LightShadows.Soft;

        Point(parent, "FireGlow", new Vector3(1.7f, 1.2f, 2.55f), new Color(1f, 0.55f, 0.25f), 2.8f, 7f);
        Point(parent, "CouchLantern", new Vector3(-3.7f, 1.3f, 2.2f), new Color(1f, 0.72f, 0.42f), 2.0f, 5.5f);
        Point(parent, "WellLantern", new Vector3(4.3f, 1.6f, 1.9f), new Color(0.55f, 0.85f, 1f), 1.8f, 5.5f);
        Point(parent, "TableLantern", new Vector3(0.8f, 1.5f, 1.6f), new Color(1f, 0.8f, 0.5f), 1.7f, 5f);
        Point(parent, "MushroomWest", new Vector3(-3.2f, 2.4f, 3.6f), new Color(1f, 0.55f, 0.7f), 2.2f, 6f);
        Point(parent, "MushroomEast", new Vector3(3.5f, 2.4f, 3.5f), new Color(1f, 0.55f, 0.7f), 2.2f, 6f);
        Point(parent, "PathWest", new Vector3(-4.4f, 1.3f, 1.0f), new Color(1f, 0.7f, 0.4f), 1.4f, 4.5f);
        Point(parent, "PathEast", new Vector3(5.0f, 1.2f, 0.95f), new Color(0.55f, 0.9f, 0.7f), 1.3f, 4.5f);
        Point(parent, "Clearing", new Vector3(0f, 4.5f, 1f), new Color(0.95f, 0.88f, 0.7f), 1.8f, 13f);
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

    // Mirrors KitbashSegmentPath (script run cannot see sibling AgentScripts files).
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
