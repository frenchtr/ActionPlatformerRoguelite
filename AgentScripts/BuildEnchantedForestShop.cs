using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class BuildEnchantedForestShop
{
    const string ScenePath = "Assets/Scenes/SyntyKitbash/EnchantedForestShop.unity";
    static readonly List<string> Missing = new List<string>();

    public static string All()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var rootObject = new GameObject("EnchantedForestShop");
        rootObject.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        var ground = Group("Ground", rootObject.transform);
        var gates = Group("Gates", rootObject.transform);
        var stall = Group("Stall", rootObject.transform);
        var forest = Group("Forest", rootObject.transform);
        var shoulders = Group("Shoulders", rootObject.transform);
        var horizon = Group("Horizon", rootObject.transform);
        var lighting = Group("Lighting", rootObject.transform);

        BuildGround(ground);
        BuildGates(gates);
        BuildShoulders(shoulders);
        BuildStall(stall);
        BuildForest(forest);
        BuildHorizon(horizon);
        BuildLighting(lighting);

        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.22f, 0.26f, 0.2f);
        RenderSettings.skybox = null;

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        var report = new StringBuilder("saved " + ScenePath);
        if (Missing.Count == 0)
        {
            report.Append(" missing=none");
        }
        else
        {
            report.Append(" missing=" + string.Join(", ", Missing));
        }

        return report.ToString();
    }

    static void BuildGround(Transform parent)
    {
        var sky = Place("SM_Env_Skydome_01", new Vector3(0f, -2f, 0f), Vector3.zero, parent, "PolygonElvenRealm");
        sky.transform.localScale = Vector3.one * 3f;
        FillGround(parent);

        for (var x = -20f; x <= 20f; x += 6f)
        {
            for (var z = -18f; z <= 16f; z += 6f)
            {
                Place("SM_Env_Ground_Grass_01", new Vector3(x, -0.22f, z), new Vector3(0f, (x + z) * 7f, 0f), parent, "Enchanted_Forest");
            }
        }

        var pathZ = 1.25f;
        for (var x = -12.5f; x <= 15f; x += 2.5f)
        {
            var tile = Mathf.Abs(x % 5f) < 0.1f ? "SM_Env_Footpath_02" : "SM_Env_Footpath_01";
            Place(tile, new Vector3(x, 0f, pathZ), Vector3.zero, parent, "PolygonElvenRealm");
        }
    }

    static void FillGround(Transform parent)
    {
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
    }

    static void BuildGates(Transform parent)
    {
        Place("SM_Bld_Base_Wall_Door_Double_01", new Vector3(-10f, 0f, -1.25f), new Vector3(0f, 90f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Bld_Base_Wall_Door_Double_01", new Vector3(10f, 0f, 1.25f), new Vector3(0f, -90f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Bld_Wall_Beam_01", new Vector3(-10f, 3.15f, -1.25f), new Vector3(0f, 90f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Bld_Wall_Beam_01", new Vector3(10f, 3.15f, 1.25f), new Vector3(0f, -90f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Bld_Pillar_01", new Vector3(-10.2f, 0f, -1.35f), Vector3.zero, parent, "PolygonElvenRealm");
        Place("SM_Bld_Pillar_01", new Vector3(-10.2f, 0f, 1.35f), Vector3.zero, parent, "PolygonElvenRealm");
        Place("SM_Bld_Pillar_01", new Vector3(10.2f, 0f, -1.35f), Vector3.zero, parent, "PolygonElvenRealm");
        Place("SM_Bld_Pillar_01", new Vector3(10.2f, 0f, 1.35f), Vector3.zero, parent, "PolygonElvenRealm");

        var westLeft = Place("SM_Bld_Double_Door_Left_01", new Vector3(-10f, 0f, -1.04f), new Vector3(0f, 90f, 0f), parent, "PolygonElvenRealm");
        westLeft.name = "WestDoorLeft";
        westLeft.transform.localScale = new Vector3(1.12f, 1f, 1f);
        var westRight = Place("SM_Bld_Double_Door_Right_01", new Vector3(-10f, 0f, 1.04f), new Vector3(0f, 90f, 0f), parent, "PolygonElvenRealm");
        westRight.name = "WestDoorRight";
        westRight.transform.localScale = new Vector3(1.12f, 1f, 1f);
        var eastLeft = Place("SM_Bld_Double_Door_Left_01", new Vector3(10f, 0f, 1.04f), new Vector3(0f, -90f, 0f), parent, "PolygonElvenRealm");
        eastLeft.name = "EastDoorLeft";
        eastLeft.transform.localScale = new Vector3(1.12f, 1f, 1f);
        var eastRight = Place("SM_Bld_Double_Door_Right_01", new Vector3(10f, 0f, -1.04f), new Vector3(0f, -90f, 0f), parent, "PolygonElvenRealm");
        eastRight.name = "EastDoorRight";
        eastRight.transform.localScale = new Vector3(1.12f, 1f, 1f);
    }

    static void BuildShoulders(Transform parent)
    {
        // Each rock's inner face crosses the gate line, and the run overlaps in Z
        // from in front of the camera-side approach through behind the stall.
        Place("SM_Env_Rock_01", new Vector3(-11.3f, 0f, -3.4f), new Vector3(0f, 18f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Env_Rock_Round_01", new Vector3(-12f, 0f, -6.6f), new Vector3(0f, -24f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Env_Rock_02", new Vector3(-11.4f, 0f, -10.6f), new Vector3(0f, 32f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Env_Rock_01", new Vector3(-11.3f, 0f, 3.35f), new Vector3(0f, 160f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Env_Rock_02", new Vector3(-11.6f, 0f, 7.2f), new Vector3(0f, -12f, 0f), parent, "PolygonElvenRealm");

        Place("SM_Env_Rock_02", new Vector3(11.4f, 0f, -3.5f), new Vector3(0f, -20f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Env_Rock_01", new Vector3(11.5f, 0f, -7.3f), new Vector3(0f, 28f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Env_Rock_Round_01", new Vector3(12.1f, 0f, -10.9f), new Vector3(0f, 14f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Env_Rock_01", new Vector3(11.2f, 0f, 3.35f), new Vector3(0f, 200f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Env_Rock_02", new Vector3(12f, 0f, 7.1f), new Vector3(0f, 8f, 0f), parent, "PolygonElvenRealm");

        Place("SM_Env_Hedge_Bush_01", new Vector3(-9.55f, 0f, -1.85f), new Vector3(0f, 20f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Env_Hedge_Bush_01", new Vector3(-9.45f, 0f, 1.9f), new Vector3(0f, -15f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Env_Hedge_Bush_01", new Vector3(9.5f, 0f, -1.9f), new Vector3(0f, 10f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Env_Hedge_Bush_01", new Vector3(9.45f, 0f, 1.85f), new Vector3(0f, -28f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Env_Fern_03", new Vector3(-9.3f, 0f, -2.6f), new Vector3(0f, 40f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Fern_01", new Vector3(9.2f, 0f, 2.5f), new Vector3(0f, -20f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Moss_Lumps_03", new Vector3(-10.4f, 0f, -2.2f), new Vector3(0f, 15f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Moss_Lumps_04", new Vector3(10.6f, 0f, 2.3f), new Vector3(0f, -10f, 0f), parent, "Enchanted_Forest");
    }

    static void BuildStall(Transform parent)
    {
        Place("SM_Prop_Desk_01", new Vector3(-1.55f, 0f, 2.55f), Vector3.zero, parent, "PolygonElvenRealm");
        Place("SM_Prop_Desk_01", new Vector3(1.55f, 0f, 2.55f), Vector3.zero, parent, "PolygonElvenRealm");
        Place("SM_Item_Spellbook_Open_01", new Vector3(1.2f, 0.82f, 2.45f), new Vector3(0f, -16f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Item_Quill_01", new Vector3(1.6f, 0.84f, 2.55f), new Vector3(80f, 35f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Item_Inkwell_01", new Vector3(1.9f, 0.82f, 2.35f), Vector3.zero, parent, "PolygonElvenRealm");
        Place("SM_Item_Elixir_01", new Vector3(-2.2f, 0.82f, 2.35f), Vector3.zero, parent, "PolygonElvenRealm");
        Place("SM_Item_Elixir_04", new Vector3(-1.95f, 0.82f, 2.6f), Vector3.zero, parent, "PolygonElvenRealm");
        Place("SM_Item_Elixir_06", new Vector3(-1.7f, 0.82f, 2.32f), new Vector3(0f, 0f, 78f), parent, "PolygonElvenRealm");
        Place("SM_Item_Glass_01", new Vector3(-0.65f, 0.82f, 2.4f), Vector3.zero, parent, "PolygonElvenRealm");
        Place("SM_Item_Glass_02", new Vector3(-0.4f, 0.82f, 2.65f), Vector3.zero, parent, "PolygonElvenRealm");
        Place("SM_Prop_Chair_02", new Vector3(-2.7f, 0f, 1.55f), new Vector3(0f, 12f, 0f), parent, "PolygonElvenRealm");

        Place("SM_Prop_Shelf_01", new Vector3(-6.2f, 0f, 4.2f), new Vector3(0f, 180f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Item_Spellbook_02", new Vector3(-6.8f, 0.55f, 3.95f), new Vector3(0f, 10f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Item_Spellbook_04", new Vector3(-6.35f, 0.62f, 4.0f), new Vector3(0f, -8f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Item_Elixir_Holder_01", new Vector3(-5.5f, 0.4f, 3.9f), new Vector3(0f, 180f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Prop_Crate_01", new Vector3(-8.4f, 0f, 3.6f), new Vector3(0f, 20f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Prop_Crystal_02", new Vector3(-7.6f, 0f, 2.7f), new Vector3(0f, 25f, 0f), parent, "Enchanted_Forest");
        Place("SM_Prop_Crystal_05", new Vector3(-8.15f, 0.55f, 3.7f), Vector3.zero, parent, "Enchanted_Forest");

        Place("SM_Prop_Table_02", new Vector3(6.3f, 0f, 3.2f), new Vector3(0f, 168f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Prop_Distiller_01", new Vector3(6.15f, 0.75f, 3.1f), new Vector3(0f, 18f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Item_TestTube_01", new Vector3(6.65f, 0.75f, 3.35f), Vector3.zero, parent, "PolygonElvenRealm");
        Place("SM_Item_TestTube_02", new Vector3(6.85f, 0.75f, 3.12f), Vector3.zero, parent, "PolygonElvenRealm");
        Place("SM_Item_Elixir_07", new Vector3(5.85f, 0.75f, 3.35f), Vector3.zero, parent, "PolygonElvenRealm");
        Place("SM_Prop_Cabinet_01", new Vector3(8.5f, 0f, 4.15f), new Vector3(0f, 180f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Item_Spellbook_Open_03", new Vector3(8.9f, 1.15f, 3.95f), new Vector3(0f, -10f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Prop_Crystal_04", new Vector3(7.4f, 0f, 4.3f), new Vector3(0f, -20f, 0f), parent, "Enchanted_Forest");
    }

    static void BuildForest(Transform parent)
    {
        BuildCanopy(parent);
        Place("SM_Env_Tree_Medium_01", new Vector3(-2.5f, 0f, 14f), new Vector3(0f, 20f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Tree_Medium_02", new Vector3(9f, 0f, 13.2f), new Vector3(0f, -24f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Tree_Medium_01", new Vector3(-16f, 0f, -11f), new Vector3(0f, 40f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Tree_Medium_02", new Vector3(16.5f, 0f, -12f), new Vector3(0f, -15f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Tree_Small_01", new Vector3(-15.5f, 0f, 4.2f), new Vector3(0f, 12f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Tree_Small_02", new Vector3(15.4f, 0f, 3.2f), new Vector3(0f, -30f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Tree_Small_01", new Vector3(-15.2f, 0f, -8.5f), new Vector3(0f, 55f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Tree_Small_02", new Vector3(15.6f, 0f, -7.2f), new Vector3(0f, 10f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Tree_Small_02", new Vector3(4.5f, 0f, 8.5f), new Vector3(0f, -40f, 0f), parent, "Enchanted_Forest");

        Place("SM_Env_Mushroom_01", new Vector3(-8.2f, 0f, 5.2f), new Vector3(0f, 15f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Mushroom_03", new Vector3(8.8f, 0f, 5.6f), new Vector3(0f, -20f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Mushroom_Small_Group_01", new Vector3(-4.6f, 0f, 3.4f), new Vector3(0f, 28f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Mushroom_Small_01", new Vector3(4.2f, 0f, 3.6f), new Vector3(0f, -12f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Mushroom_Small_05", new Vector3(3.4f, 0f, -3.2f), new Vector3(0f, 18f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Mushroom_Small_02", new Vector3(-6.5f, 0f, -3.6f), Vector3.zero, parent, "Enchanted_Forest");

        Place("SM_Env_Fern_01", new Vector3(-5.5f, 0f, -2.8f), new Vector3(0f, 20f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Fern_02", new Vector3(6.2f, 0f, -3.4f), new Vector3(0f, -16f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Fern_03", new Vector3(-9.2f, 0f, 2.4f), new Vector3(0f, 40f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Fern_01", new Vector3(9.4f, 0f, -2.2f), new Vector3(0f, 8f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Fern_02", new Vector3(-3.2f, 0f, 4.6f), new Vector3(0f, -25f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Leaves_01", new Vector3(-1f, 0.02f, -1.6f), new Vector3(0f, 15f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Leaves_02", new Vector3(2.4f, 0.02f, 1.4f), new Vector3(0f, -20f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Moss_Lumps_02", new Vector3(-7.5f, 0f, -4.4f), new Vector3(0f, 12f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Flowers_01", new Vector3(-11.2f, 0f, 0.6f), new Vector3(0f, 20f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Env_Flowers_03", new Vector3(11.4f, 0f, -0.8f), new Vector3(0f, -12f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Prop_Lantern_Stand_02", new Vector3(-8.6f, 0f, -2.3f), new Vector3(0f, 15f, 0f), parent, "Enchanted_Forest");
        Place("SM_Prop_Lantern_02", new Vector3(8.8f, 1.4f, 2.1f), new Vector3(0f, -70f, 0f), parent, "PolygonElvenRealm");

        BuildUndergrowth(parent);
    }

    static void BuildCanopy(Transform parent)
    {
        Place("SM_Env_Tree_Giant_01", new Vector3(-10f, 11f, 46f), new Vector3(0f, 20f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Tree_Giant_02", new Vector3(14f, 11f, 48f), new Vector3(0f, -15f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Tree_Large_01", new Vector3(-14f, 0f, 26f), new Vector3(0f, 25f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Tree_Large_02", new Vector3(4f, 0f, 28f), new Vector3(0f, -18f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Tree_Large_01", new Vector3(22f, 0f, 24f), new Vector3(0f, 40f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Tree_Large_02", new Vector3(-30f, 0f, 18f), new Vector3(0f, 12f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Tree_Large_02", new Vector3(-8f, 0f, 20f), new Vector3(0f, 55f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Tree_Large_01", new Vector3(12f, 0f, 21f), new Vector3(0f, -35f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Tree_Large_02", new Vector3(-24f, 0f, 22f), new Vector3(0f, 70f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Tree_Medium_01", new Vector3(-6f, 0f, 18f), new Vector3(0f, -30f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Tree_Medium_02", new Vector3(14f, 0f, 17.5f), new Vector3(0f, 16f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Tree_Medium_01", new Vector3(0.5f, 0f, 20f), new Vector3(0f, 8f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Tree_Small_01", new Vector3(-20f, 0f, 13f), new Vector3(0f, 20f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Tree_Small_02", new Vector3(18f, 0f, 13.5f), new Vector3(0f, -25f, 0f), parent, "Enchanted_Forest");
    }

    static void BuildUndergrowth(Transform parent)
    {
        Place("SM_Env_Log_04", new Vector3(0.4f, 0.15f, -6.4f), new Vector3(0f, 78f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Roots_Cluster_01", new Vector3(-3.4f, 0f, -5.2f), new Vector3(0f, 25f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Roots_Low_01", new Vector3(3.6f, 0f, -4.6f), new Vector3(0f, -18f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Roots_Low_02", new Vector3(-6.4f, 0f, -7.2f), new Vector3(0f, 40f, 0f), parent, "Enchanted_Forest");

        Place("SM_Env_Ground_Grass_Flat_01", new Vector3(3f, -0.05f, -2.2f), new Vector3(0f, 8f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Ground_Grass_Flat_01", new Vector3(-2f, -0.05f, -3.4f), new Vector3(0f, 20f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Ground_Grass_Flat_01", new Vector3(7f, -0.05f, -6.5f), new Vector3(0f, -12f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Ground_Grass_Flat_01", new Vector3(-5f, -0.05f, -8f), Vector3.zero, parent, "Enchanted_Forest");

        Place("SM_Env_Moss_Lumps_01", new Vector3(2.6f, 0f, -3.6f), new Vector3(0f, 16f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Moss_Lumps_02", new Vector3(-3.8f, 0f, -7.4f), new Vector3(0f, -22f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Moss_Lumps_04", new Vector3(6.4f, 0f, -5.6f), new Vector3(0f, 30f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Moss_Lumps_01", new Vector3(-1.2f, 0f, -4.8f), new Vector3(0f, 8f, 0f), parent, "Enchanted_Forest");

        Place("SM_Env_Fern_01", new Vector3(-2.4f, 0f, -2.6f), new Vector3(0f, 14f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Fern_02", new Vector3(1.6f, 0f, -3.1f), new Vector3(0f, -24f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Fern_03", new Vector3(4.4f, 0f, -2.4f), new Vector3(0f, 36f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Fern_01", new Vector3(-6.2f, 0f, -4.2f), new Vector3(0f, -10f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Fern_02", new Vector3(7.4f, 0f, -4.1f), new Vector3(0f, 18f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Fern_Koru_01", new Vector3(-0.8f, 0f, -2.8f), new Vector3(0f, 20f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Fern_Koru_02", new Vector3(3.1f, 0f, -5.4f), new Vector3(0f, -40f, 0f), parent, "Enchanted_Forest");

        Place("SM_Env_Mushroom_Small_Group_02", new Vector3(1.8f, 0f, -4.4f), new Vector3(0f, 22f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Mushroom_Small_03", new Vector3(-4.2f, 0f, -3.4f), new Vector3(0f, -8f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Mushroom_Small_06", new Vector3(5.2f, 0f, -6.8f), Vector3.zero, parent, "Enchanted_Forest");
        Place("SM_Env_Mushroom_Small_Group_03", new Vector3(-1.6f, 0f, -6.6f), new Vector3(0f, 35f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Mushroom_Small_07", new Vector3(-6.8f, 0f, -5.8f), new Vector3(0f, 20f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Mushroom_Small_Group_05", new Vector3(3.8f, 0f, -8.2f), new Vector3(0f, -12f, 0f), parent, "Enchanted_Forest");

        Place("SM_Env_Rock_Pebbles_01", new Vector3(-1.4f, 0f, -3.2f), new Vector3(0f, 15f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Rock_Pebbles_03", new Vector3(4.8f, 0f, -3.8f), new Vector3(0f, -20f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Rock_Pebbles_05", new Vector3(0.6f, 0f, -7.6f), Vector3.zero, parent, "Enchanted_Forest");

        Place("SM_Env_Flowers_02", new Vector3(-4.6f, 0f, -1.55f), new Vector3(0f, 12f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Env_Flowers_04", new Vector3(-1.4f, 0f, -1.45f), new Vector3(0f, -18f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Env_Flowers_05", new Vector3(2.2f, 0f, -1.6f), new Vector3(0f, 24f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Env_Flowers_06", new Vector3(5.4f, 0f, -1.4f), new Vector3(0f, -8f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Env_Flowers_07", new Vector3(-7.2f, 0f, 1.7f), new Vector3(0f, 16f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Env_Flowers_08", new Vector3(4.8f, 0f, 1.65f), new Vector3(0f, -22f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Env_Leaves_03", new Vector3(0.2f, 0.02f, -2.4f), new Vector3(0f, 10f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Leaves_01", new Vector3(-5.2f, 0.02f, -5.6f), new Vector3(0f, -14f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Undergrowth_Fern_01", new Vector3(-3.2f, 0f, -2.2f), Vector3.zero, parent, "Enchanted_Forest");
        Place("SM_Env_Undergrowth_Fern_03", new Vector3(2.4f, 0f, -5.8f), new Vector3(0f, 20f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Undergrowth_Fern_05", new Vector3(6.2f, 0f, -2.8f), new Vector3(0f, -16f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Undergrowth_Fern_07", new Vector3(-0.4f, 0f, -8.4f), new Vector3(0f, 8f, 0f), parent, "Enchanted_Forest");

        Place("SM_Env_Mushroom_Small_04", new Vector3(-5.4f, 0f, 1.85f), new Vector3(0f, 12f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Mushroom_Small_Group_04", new Vector3(6.6f, 0f, 1.7f), new Vector3(0f, -18f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Fern_02", new Vector3(-3.6f, 0f, 1.75f), new Vector3(0f, 28f, 0f), parent, "Enchanted_Forest");
        Place("SM_Prop_Crystal_05", new Vector3(4.8f, 0f, 2.15f), new Vector3(0f, 15f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Moss_Lumps_03", new Vector3(7.2f, 0f, -1.8f), new Vector3(0f, 6f, 0f), parent, "Enchanted_Forest");
    }

    static void BuildHorizon(Transform parent)
    {
        var index = 0;
        for (var x = -32f; x <= 32f; x += 6f)
        {
            var yaw = (index % 2 == 0 ? -12f : 14f) + (index % 3) * 4f;
            Place("SM_Env_Rock_Cliff_01", new Vector3(x, 2f, 13.5f + (index % 2) * 1.4f), new Vector3(0f, yaw, 0f), parent, "PolygonElvenRealm");
            index++;
        }

        Place("SM_Env_Rock_Cliff_02", new Vector3(-14f, 1.2f, 16.5f), new Vector3(0f, 8f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Env_Rock_Cliff_02", new Vector3(8f, 1.2f, 17f), new Vector3(0f, -10f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Env_Rock_Cliff_02", new Vector3(26f, 1.2f, 15.5f), new Vector3(0f, 16f, 0f), parent, "PolygonElvenRealm");

        var rocks = new[] { "SM_Env_Rock_02", "SM_Env_Rock_01", "SM_Env_Rock_Round_01" };
        index = 0;
        for (var x = -30f; x <= 30f; x += 7f)
        {
            Place(rocks[index % rocks.Length], new Vector3(x, 0f, 11.5f), new Vector3(0f, index * 28f, 0f), parent, "PolygonElvenRealm");
            index++;
        }
    }

    static void BuildLighting(Transform parent)
    {
        var key = new GameObject("Key");
        key.transform.SetParent(parent, false);
        key.transform.rotation = Quaternion.Euler(58f, -32f, 0f);
        var directional = key.AddComponent<Light>();
        directional.type = LightType.Directional;
        directional.color = new Color(0.86f, 0.95f, 0.78f);
        directional.intensity = 0.95f;
        directional.shadows = LightShadows.Soft;

        Point(parent, "StallLight", new Vector3(0.2f, 2.2f, 2.5f), new Color(1f, 0.8f, 0.52f), 2.4f, 7f);
        Point(parent, "StillLight", new Vector3(6.3f, 1.7f, 3.2f), new Color(0.5f, 0.9f, 0.62f), 1.4f, 4.5f);
        Point(parent, "CrystalLight", new Vector3(-7.6f, 1.6f, 2.8f), new Color(0.5f, 0.7f, 1f), 1.5f, 4f);
        Point(parent, "WestLantern", new Vector3(-8.6f, 1.2f, -2.2f), new Color(1f, 0.72f, 0.4f), 1.3f, 4.5f);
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
