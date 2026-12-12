using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Enchanted Forest Hub / Home — design-only kitbash.
// Experience: refuge / wonder — a lived-in woodland home base between runs.
// Type: hub / event (quieter than combat; not a fight space).
// Outdoor glade with a light elven pavilion, resting nook, workbench, seating.
public static class BuildEnchantedForestHub
{
    const string ScenePath = "Assets/Scenes/SyntyKitbash/EnchantedForestHub.unity";
    const float HalfWidth = 12f;
    static readonly List<string> Missing = new List<string>();

    public static string All()
    {
        Missing.Clear();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var rootObject = new GameObject("EnchantedForestHub");
        rootObject.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);

        var ground = Group("Ground", rootObject.transform);
        var gates = Group("Gates", rootObject.transform);
        var shoulders = Group("Shoulders", rootObject.transform);
        var pavilion = Group("Pavilion", rootObject.transform);
        var home = Group("Home", rootObject.transform);
        var forest = Group("Forest", rootObject.transform);
        var horizon = Group("Horizon", rootObject.transform);
        var lighting = Group("Lighting", rootObject.transform);

        BuildGround(ground);
        BuildGates(gates);
        BuildShoulders(shoulders);
        BuildPavilion(pavilion);
        BuildHome(home);
        BuildForest(forest);
        BuildHorizon(horizon);
        BuildLighting(lighting);

        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.2f, 0.24f, 0.18f);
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
        plane.transform.localScale = new Vector3(12f, 1f, 12f);
        var material = AssetDatabase.LoadAssetAtPath<Material>(
            "Assets/Synty/PolygonNatureBiomes/PNB_Enchanted_Forest/Materials/Dirt_Grass_Triplanar_01.mat");
        var renderer = plane.GetComponent<Renderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        for (var x = -22f; x <= 22f; x += 6f)
        {
            for (var z = -18f; z <= 16f; z += 6f)
            {
                Place("SM_Env_Ground_Grass_01", new Vector3(x, -0.22f, z), new Vector3(0f, (x + z) * 7f, 0f), parent, "Enchanted_Forest");
            }
        }

        // Soft path between the gates — lived-in, not a market aisle.
        for (var x = -HalfWidth + 0.5f; x <= HalfWidth - 0.5f; x += 2.5f)
        {
            var tile = Mathf.Abs(x % 5f) < 0.1f ? "SM_Env_Footpath_02" : "SM_Env_Footpath_01";
            Place(tile, new Vector3(x, 0f, 1.1f), Vector3.zero, parent, "PolygonElvenRealm");
        }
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
        Place("SM_Env_Rock_02", new Vector3(-HalfWidth - 1.4f, 0f, -10.6f), new Vector3(0f, 32f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Env_Rock_01", new Vector3(-HalfWidth - 1.3f, 0f, 3.35f), new Vector3(0f, 160f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Env_Rock_02", new Vector3(-HalfWidth - 1.6f, 0f, 7.2f), new Vector3(0f, -12f, 0f), parent, "PolygonElvenRealm");

        Place("SM_Env_Rock_02", new Vector3(HalfWidth + 1.4f, 0f, -3.5f), new Vector3(0f, -20f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Env_Rock_01", new Vector3(HalfWidth + 1.5f, 0f, -7.3f), new Vector3(0f, 28f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Env_Rock_Round_01", new Vector3(HalfWidth + 2.1f, 0f, -10.9f), new Vector3(0f, 14f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Env_Rock_01", new Vector3(HalfWidth + 1.2f, 0f, 3.35f), new Vector3(0f, 200f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Env_Rock_02", new Vector3(HalfWidth + 2f, 0f, 7.1f), new Vector3(0f, 8f, 0f), parent, "PolygonElvenRealm");

        Place("SM_Env_Hedge_Bush_01", new Vector3(-HalfWidth + 0.45f, 0f, -1.85f), new Vector3(0f, 20f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Env_Hedge_Bush_01", new Vector3(-HalfWidth + 0.55f, 0f, 1.9f), new Vector3(0f, -15f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Env_Hedge_Bush_01", new Vector3(HalfWidth - 0.5f, 0f, -1.9f), new Vector3(0f, 10f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Env_Hedge_Bush_01", new Vector3(HalfWidth - 0.55f, 0f, 1.85f), new Vector3(0f, -28f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Env_Fern_03", new Vector3(-HalfWidth + 0.7f, 0f, -2.6f), new Vector3(0f, 40f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Fern_01", new Vector3(HalfWidth - 0.8f, 0f, 2.5f), new Vector3(0f, -20f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Moss_Lumps_03", new Vector3(-HalfWidth - 0.4f, 0f, -2.2f), new Vector3(0f, 15f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Moss_Lumps_04", new Vector3(HalfWidth + 0.6f, 0f, 2.3f), new Vector3(0f, -10f, 0f), parent, "Enchanted_Forest");
    }

    static void BuildPavilion(Transform parent)
    {
        // Light open gazebo behind the play strip — architecture without walling the camera.
        Place("SM_Bld_Gazebo_02", new Vector3(0f, 0f, 4.2f), new Vector3(0f, 0f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Bld_Floor_Round_01", new Vector3(0f, 0.02f, 4.2f), Vector3.zero, parent, "PolygonElvenRealm");
        Place("SM_Bld_Awning_01", new Vector3(-3.4f, 0f, 3.6f), new Vector3(0f, 15f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Prop_Magic_Well_01", new Vector3(0.15f, 0f, 5.1f), new Vector3(0f, -18f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Prop_Flowerbed_03", new Vector3(-1.6f, 0f, 5.4f), new Vector3(0f, 20f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Prop_Flowerbed_02", new Vector3(1.7f, 0f, 5.35f), new Vector3(0f, -12f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Prop_LanternStand_01", new Vector3(-2.2f, 0f, 3.4f), new Vector3(0f, 25f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Prop_LanternStand_01", new Vector3(2.3f, 0f, 3.35f), new Vector3(0f, -30f, 0f), parent, "PolygonElvenRealm");
    }

    static void BuildHome(Transform parent)
    {
        BuildRestNook(parent);
        BuildWorkbench(parent);
        BuildSeating(parent);
    }

    static void BuildRestNook(Transform parent)
    {
        // West resting nook — intimate bed / couch pocket against soft moss.
        Place("SM_Prop_Rug_03", new Vector3(-5.2f, 0.02f, 2.6f), new Vector3(0f, 8f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Prop_Bed_Branches_01", new Vector3(-6.1f, 0f, 3.35f), new Vector3(0f, 180f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Prop_Bedside_Table_01", new Vector3(-4.55f, 0f, 3.55f), new Vector3(0f, -20f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Prop_Lantern_01", new Vector3(-4.55f, 0.72f, 3.55f), new Vector3(0f, 15f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Prop_Couch_02", new Vector3(-3.6f, 0f, 2.35f), new Vector3(0f, 110f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Item_Spellbook_Open_01", new Vector3(-4.4f, 0.72f, 3.4f), new Vector3(0f, -25f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Prop_Crystal_05", new Vector3(-7.1f, 0f, 2.8f), new Vector3(0f, 30f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Mushroom_Small_Group_01", new Vector3(-7.4f, 0f, 2.1f), new Vector3(0f, 18f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Moss_Lumps_01", new Vector3(-5.8f, 0f, 1.7f), new Vector3(0f, 12f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Fern_Koru_01", new Vector3(-6.8f, 0f, 1.9f), new Vector3(0f, -20f, 0f), parent, "Enchanted_Forest");
    }

    static void BuildWorkbench(Transform parent)
    {
        // East workbench / chest corner — gear between runs, not a shop counter.
        Place("SM_Prop_Rug_02", new Vector3(5.4f, 0.02f, 2.7f), new Vector3(0f, -6f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Prop_Desk_02", new Vector3(5.6f, 0f, 3.4f), new Vector3(0f, 180f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Prop_Chair_02", new Vector3(5.5f, 0f, 2.35f), new Vector3(0f, 8f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Prop_Cabinet_02", new Vector3(7.6f, 0f, 3.85f), new Vector3(0f, 180f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Prop_Crate_01", new Vector3(7.9f, 0f, 2.55f), new Vector3(0f, 22f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Prop_Crate_03", new Vector3(8.35f, 0.45f, 2.7f), new Vector3(0f, -15f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Prop_Barrel_01", new Vector3(4.35f, 0f, 3.7f), new Vector3(0f, 40f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Prop_Shelf_01", new Vector3(6.9f, 0f, 4.2f), new Vector3(0f, 180f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Item_Spellbook_02", new Vector3(6.5f, 0.55f, 3.95f), new Vector3(0f, 12f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Item_Spellbook_04", new Vector3(7.1f, 0.62f, 4.0f), new Vector3(0f, -8f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Item_Quill_01", new Vector3(5.35f, 0.82f, 3.25f), new Vector3(80f, 35f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Item_Inkwell_01", new Vector3(5.75f, 0.82f, 3.2f), Vector3.zero, parent, "PolygonElvenRealm");
        Place("SM_Item_Elixir_01", new Vector3(5.95f, 0.82f, 3.45f), Vector3.zero, parent, "PolygonElvenRealm");
        Place("SM_Prop_Crystal_02", new Vector3(8.6f, 0f, 3.5f), new Vector3(0f, -25f, 0f), parent, "Enchanted_Forest");
        Place("SM_Prop_Lantern_02", new Vector3(4.6f, 1.35f, 2.9f), new Vector3(0f, -55f, 0f), parent, "PolygonElvenRealm");
    }

    static void BuildSeating(Transform parent)
    {
        // Central gathering — quiet table + bench facing the pavilion.
        Place("SM_Prop_Rug_01", new Vector3(0.1f, 0.02f, 1.7f), new Vector3(0f, 5f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Prop_Table_01", new Vector3(0.2f, 0f, 2.05f), new Vector3(0f, -8f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Prop_Bench_Seat_01", new Vector3(-0.9f, 0f, 1.15f), new Vector3(0f, 8f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Prop_Chair_01", new Vector3(1.35f, 0f, 1.25f), new Vector3(0f, -20f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Prop_Chair_03", new Vector3(1.1f, 0f, 2.75f), new Vector3(0f, 160f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Prop_Stool_01", new Vector3(-1.15f, 0f, 2.55f), new Vector3(0f, 35f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Item_Glass_01", new Vector3(0.05f, 0.78f, 2.0f), Vector3.zero, parent, "PolygonElvenRealm");
        Place("SM_Item_Glass_02", new Vector3(0.45f, 0.78f, 2.15f), Vector3.zero, parent, "PolygonElvenRealm");
        Place("SM_Item_Elixir_04", new Vector3(-0.25f, 0.78f, 2.2f), Vector3.zero, parent, "PolygonElvenRealm");
        Place("SM_Prop_Lantern_Stand_02", new Vector3(-2.4f, 0f, 0.6f), new Vector3(0f, 18f, 0f), parent, "Enchanted_Forest");
        Place("SM_Prop_Lantern_03", new Vector3(2.55f, 0f, 0.55f), new Vector3(0f, -40f, 0f), parent, "PolygonElvenRealm");
    }

    static void BuildForest(Transform parent)
    {
        BuildCanopy(parent);

        Place("SM_Env_Tree_Medium_01", new Vector3(-4f, 0f, 12f), new Vector3(0f, 20f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Tree_Medium_02", new Vector3(7f, 0f, 11.5f), new Vector3(0f, -24f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Tree_Small_01", new Vector3(-16f, 0f, 3.5f), new Vector3(0f, 12f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Tree_Small_02", new Vector3(16f, 0f, 3.2f), new Vector3(0f, -30f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Tree_Small_01", new Vector3(-15.5f, 0f, -7.5f), new Vector3(0f, 55f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Tree_Small_02", new Vector3(15.8f, 0f, -6.8f), new Vector3(0f, 10f, 0f), parent, "Enchanted_Forest");

        Place("SM_Env_Mushroom_01", new Vector3(-8.5f, 0f, 4.8f), new Vector3(0f, 15f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Mushroom_03", new Vector3(9.2f, 0f, 4.6f), new Vector3(0f, -20f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Mushroom_Small_05", new Vector3(3.2f, 0f, -2.8f), new Vector3(0f, 18f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Mushroom_Small_02", new Vector3(-3.8f, 0f, -3.1f), Vector3.zero, parent, "Enchanted_Forest");
        Place("SM_Env_Mushroom_Small_Group_02", new Vector3(1.4f, 0f, -4.2f), new Vector3(0f, 22f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Mushroom_Small_Group_03", new Vector3(-1.2f, 0f, -5.6f), new Vector3(0f, 35f, 0f), parent, "Enchanted_Forest");

        Place("SM_Env_Fern_01", new Vector3(-4.8f, 0f, -2.4f), new Vector3(0f, 20f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Fern_02", new Vector3(5.2f, 0f, -3.0f), new Vector3(0f, -16f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Fern_03", new Vector3(-9.0f, 0f, 2.2f), new Vector3(0f, 40f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Fern_Koru_02", new Vector3(2.8f, 0f, -4.8f), new Vector3(0f, -40f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Moss_Lumps_02", new Vector3(-2.2f, 0f, -3.8f), new Vector3(0f, 12f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Moss_Lumps_04", new Vector3(4.6f, 0f, -4.4f), new Vector3(0f, -18f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Leaves_01", new Vector3(-0.8f, 0.02f, -1.4f), new Vector3(0f, 15f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Leaves_02", new Vector3(2.1f, 0.02f, 0.8f), new Vector3(0f, -20f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Log_04", new Vector3(0.3f, 0.12f, -6.2f), new Vector3(0f, 78f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Roots_Low_01", new Vector3(-3.2f, 0f, -5.4f), new Vector3(0f, 25f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Roots_Low_02", new Vector3(3.8f, 0f, -5.8f), new Vector3(0f, -18f, 0f), parent, "Enchanted_Forest");

        Place("SM_Env_Flowers_02", new Vector3(-4.2f, 0f, -1.35f), new Vector3(0f, 12f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Env_Flowers_04", new Vector3(-1.1f, 0f, -1.25f), new Vector3(0f, -18f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Env_Flowers_05", new Vector3(2.0f, 0f, -1.4f), new Vector3(0f, 24f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Env_Flowers_06", new Vector3(4.8f, 0f, -1.2f), new Vector3(0f, -8f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Prop_Crystal_04", new Vector3(-0.6f, 0f, 3.9f), new Vector3(0f, 18f, 0f), parent, "Enchanted_Forest");

        Place("SM_Env_Ground_Grass_Flat_01", new Vector3(2.5f, -0.05f, -2.4f), new Vector3(0f, 8f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Ground_Grass_Flat_01", new Vector3(-2.5f, -0.05f, -3.2f), new Vector3(0f, 20f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Undergrowth_Fern_01", new Vector3(-2.8f, 0f, -2.0f), Vector3.zero, parent, "Enchanted_Forest");
        Place("SM_Env_Undergrowth_Fern_03", new Vector3(2.2f, 0f, -5.2f), new Vector3(0f, 20f, 0f), parent, "Enchanted_Forest");
    }

    static void BuildCanopy(Transform parent)
    {
        Place("SM_Env_Tree_Giant_01", new Vector3(-9f, 11f, 36f), new Vector3(0f, 20f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Tree_Giant_02", new Vector3(12f, 11f, 38f), new Vector3(0f, -15f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Tree_Large_01", new Vector3(-13f, 0f, 22f), new Vector3(0f, 25f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Tree_Large_02", new Vector3(3f, 0f, 24f), new Vector3(0f, -18f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Tree_Large_01", new Vector3(18f, 0f, 20f), new Vector3(0f, 40f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Tree_Large_02", new Vector3(-24f, 0f, 16f), new Vector3(0f, 12f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Tree_Large_02", new Vector3(-6f, 0f, 18f), new Vector3(0f, 55f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Tree_Large_01", new Vector3(10f, 0f, 18.5f), new Vector3(0f, -35f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Tree_Medium_01", new Vector3(-18f, 0f, 12f), new Vector3(0f, -30f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Tree_Medium_02", new Vector3(16f, 0f, 12.5f), new Vector3(0f, 16f, 0f), parent, "Enchanted_Forest");
    }

    static void BuildHorizon(Transform parent)
    {
        var index = 0;
        for (var x = -HalfWidth - 10f; x <= HalfWidth + 10f; x += 6f)
        {
            var yaw = (index % 2 == 0 ? -12f : 14f) + (index % 3) * 4f;
            Place("SM_Env_Rock_Cliff_01", new Vector3(x, 2f, 12.8f + (index % 2) * 1.2f), new Vector3(0f, yaw, 0f), parent, "PolygonElvenRealm");
            index++;
        }

        Place("SM_Env_Rock_Cliff_02", new Vector3(-10f, 1.2f, 15.5f), new Vector3(0f, 8f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Env_Rock_Cliff_02", new Vector3(8f, 1.2f, 16f), new Vector3(0f, -10f, 0f), parent, "PolygonElvenRealm");

        // Camera-side rim — low, out to the edges so it does not wall off the hub.
        Place("SM_Env_Rock_02", new Vector3(-10f, 0f, -11f), new Vector3(0f, 22f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Env_Rock_01", new Vector3(-5f, 0f, -12.2f), new Vector3(0f, -16f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Env_Rock_Round_01", new Vector3(0f, 0f, -12.8f), new Vector3(0f, 8f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Env_Rock_01", new Vector3(5.5f, 0f, -12f), new Vector3(0f, 30f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Env_Rock_02", new Vector3(10.5f, 0f, -11.2f), new Vector3(0f, -20f, 0f), parent, "PolygonElvenRealm");
    }

    static void BuildLighting(Transform parent)
    {
        var key = new GameObject("Key");
        key.transform.SetParent(parent, false);
        key.transform.rotation = Quaternion.Euler(52f, -28f, 0f);
        var directional = key.AddComponent<Light>();
        directional.type = LightType.Directional;
        directional.color = new Color(0.82f, 0.92f, 0.74f);
        directional.intensity = 0.85f;
        directional.shadows = LightShadows.Soft;

        Point(parent, "PavilionGlow", new Vector3(0.1f, 2.4f, 4.2f), new Color(0.55f, 0.85f, 1f), 1.8f, 7f);
        Point(parent, "RestLantern", new Vector3(-4.55f, 1.3f, 3.4f), new Color(1f, 0.72f, 0.42f), 1.5f, 5f);
        Point(parent, "WorkbenchLantern", new Vector3(4.6f, 1.5f, 2.9f), new Color(1f, 0.78f, 0.48f), 1.4f, 5f);
        Point(parent, "TableCandle", new Vector3(0.2f, 1.4f, 2.0f), new Color(1f, 0.85f, 0.55f), 1.2f, 4.5f);
        Point(parent, "CrystalRest", new Vector3(-7.1f, 1.2f, 2.8f), new Color(0.5f, 0.7f, 1f), 1.2f, 4f);
        Point(parent, "CrystalWork", new Vector3(8.6f, 1.2f, 3.5f), new Color(0.65f, 0.5f, 1f), 1.1f, 4f);
        Point(parent, "PathWest", new Vector3(-2.4f, 1.4f, 0.6f), new Color(1f, 0.7f, 0.4f), 1.1f, 4.5f);
        Point(parent, "PathEast", new Vector3(2.55f, 1.3f, 0.55f), new Color(0.55f, 0.9f, 0.7f), 1.0f, 4.5f);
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
