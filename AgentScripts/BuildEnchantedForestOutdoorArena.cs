using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Outdoor Enchanted Forest combat arena — same glade language as the shop,
// scaled up for fighting and stripped of stall furniture.
// Experience: kite across a wide forest clearing.
// Encounter: horde. Exits: gated at both ends. Containment: rock shoulders + cliff ring.
public static class BuildEnchantedForestOutdoorArena
{
    const string ScenePath = "Assets/Scenes/SyntyKitbash/EnchantedForestOutdoorArena.unity";
    // ~4× prior HalfWidth 18 → width ~144 with gates at x≈±72.
    const float HalfWidth = 72f;
    static readonly List<string> Missing = new List<string>();

    public static string All()
    {
        Missing.Clear();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var rootObject = new GameObject("EnchantedForestOutdoorArena");
        rootObject.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        var ground = Group("Ground", rootObject.transform);
        var gates = Group("Gates", rootObject.transform);
        var shoulders = Group("Shoulders", rootObject.transform);
        var rim = Group("Rim", rootObject.transform);
        var forest = Group("Forest", rootObject.transform);
        var lighting = Group("Lighting", rootObject.transform);

        BuildGround(ground);
        BuildGates(gates);
        BuildShoulders(shoulders);
        BuildRim(rim);
        BuildForest(forest);
        BuildLighting(lighting);

        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.22f, 0.26f, 0.2f);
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
        sky.transform.localScale = Vector3.one * 5.5f;

        var plane = GameObject.CreatePrimitive(PrimitiveType.Plane);
        plane.name = "GroundFill";
        plane.transform.SetParent(parent, false);
        // Default plane is 10×10; scale covers fight floor + camera approach.
        plane.transform.position = new Vector3(0f, -0.4f, -2f);
        plane.transform.localScale = new Vector3(22f, 1f, 12f);
        var material = AssetDatabase.LoadAssetAtPath<Material>(
            "Assets/Synty/PolygonNatureBiomes/PNB_Enchanted_Forest/Materials/Dirt_Grass_Triplanar_01.mat");
        var renderer = plane.GetComponent<Renderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        var grassExtentX = HalfWidth + 14f;
        for (var x = -grassExtentX; x <= grassExtentX; x += 6f)
        {
            for (var z = -20f; z <= 18f; z += 6f)
            {
                Place("SM_Env_Ground_Grass_01", new Vector3(x, -0.22f, z), new Vector3(0f, (x + z) * 7f, 0f), parent, "Enchanted_Forest");
            }
        }

        // Exit stubs only: each gate ↔ segment snap edge (±HalfWidth). Mid-floor stays clear.
        // Gate carries the matching edge-to-edge path so abutting edges seam cleanly.
        const float pathZ = 1.25f;
        const float step = 2.5f;
        const float edgePad = 1f;
        const float stubInward = 5f;
        PlacePathRange(parent, -HalfWidth - edgePad, -HalfWidth + stubInward, pathZ, step);
        PlacePathRange(parent, HalfWidth - stubInward, HalfWidth + edgePad, pathZ, step);
        EnsureSnap(parent.parent, HalfWidth);
    }

    static void PlacePathRange(Transform parent, float xMin, float xMax, float pathZ, float step)
    {
        var index = Mathf.RoundToInt(xMin / step);
        for (var x = xMin; x <= xMax + 0.01f; x += step)
        {
            var tile = Mathf.Abs(index) % 2 == 0 ? "SM_Env_Footpath_01" : "SM_Env_Footpath_02";
            Place(tile, new Vector3(x, 0f, pathZ), Vector3.zero, parent, "PolygonElvenRealm");
            index++;
        }
    }

    static void EnsureSnap(Transform root, float halfWidth)
    {
        void Marker(string name, float x)
        {
            var existing = root.Find(name);
            if (existing != null)
            {
                Object.DestroyImmediate(existing.gameObject);
            }

            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            go.transform.position = new Vector3(x, 0f, 0f);
        }

        Marker("SnapWest", -halfWidth);
        Marker("SnapEast", halfWidth);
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

    static void BuildShoulders(Transform parent)
    {
        // Gate flanks — Travis sunk a few south rocks so mesh bottoms sit flush / out of eyeline.
        Place("SM_Env_Rock_01", new Vector3(-HalfWidth - 1.3f, 0f, -3.4f), new Vector3(0f, 18f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Env_Rock_Round_01", new Vector3(-HalfWidth - 2f, 0f, -6.6f), new Vector3(0f, -24f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Env_Rock_02", new Vector3(-HalfWidth - 1.4f, -3.8f, -10.6f), new Vector3(0f, 32f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Env_Rock_01", new Vector3(-HalfWidth - 1.3f, 0f, 3.35f), new Vector3(0f, 160f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Env_Rock_02", new Vector3(-HalfWidth - 1.6f, 0f, 7.2f), new Vector3(0f, -12f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Env_Rock_01", new Vector3(-HalfWidth - 1.5f, 0f, 11f), new Vector3(0f, 40f, 0f), parent, "PolygonElvenRealm");

        Place("SM_Env_Rock_02", new Vector3(HalfWidth + 1.4f, 0f, -3.5f), new Vector3(0f, -20f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Env_Rock_01", new Vector3(HalfWidth + 1.5f, -1.18f, -7.3f), new Vector3(0f, 28f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Env_Rock_Round_01", new Vector3(HalfWidth + 2.1f, -1f, -10.9f), new Vector3(0f, 14f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Env_Rock_01", new Vector3(HalfWidth + 1.2f, 0f, 3.35f), new Vector3(0f, 200f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Env_Rock_02", new Vector3(HalfWidth + 2f, 0f, 7.1f), new Vector3(0f, 8f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Env_Rock_01", new Vector3(HalfWidth + 1.6f, 0f, 11.2f), new Vector3(0f, -30f, 0f), parent, "PolygonElvenRealm");

        // Travis gap fill west of the south-west shoulder (offset from old HalfWidth 18).
        Place("SM_Env_Rock_02", new Vector3(-HalfWidth - 4.73f, -1f, -9.18f), new Vector3(0f, -70.939f, 0f), parent, "PolygonElvenRealm");

        Place("SM_Env_Hedge_Bush_01", new Vector3(-HalfWidth + 0.45f, 0f, -1.85f), new Vector3(0f, 20f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Env_Hedge_Bush_01", new Vector3(-HalfWidth + 0.55f, 0f, 1.9f), new Vector3(0f, -15f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Env_Hedge_Bush_01", new Vector3(HalfWidth - 0.5f, 0f, -1.9f), new Vector3(0f, 10f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Env_Hedge_Bush_01", new Vector3(HalfWidth - 0.55f, 0f, 1.85f), new Vector3(0f, -28f, 0f), parent, "PolygonElvenRealm");
    }

    static void BuildRim(Transform parent)
    {
        // Back cliff ring — covers the horizon and contains the north edge.
        var index = 0;
        for (var x = -HalfWidth - 8f; x <= HalfWidth + 8f; x += 6f)
        {
            var yaw = (index % 2 == 0 ? -12f : 14f) + (index % 3) * 4f;
            Place("SM_Env_Rock_Cliff_01", new Vector3(x, 2f, 12.5f + (index % 2) * 1.2f), new Vector3(0f, yaw, 0f), parent, "PolygonElvenRealm");
            index++;
        }

        Place("SM_Env_Rock_Cliff_02", new Vector3(-40f, 1.2f, 15.5f), new Vector3(0f, 8f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Env_Rock_Cliff_02", new Vector3(32f, 1.2f, 16f), new Vector3(0f, -10f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Env_Rock_Cliff_02", new Vector3(-10f, 1.2f, 15.5f), new Vector3(0f, 8f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Env_Rock_Cliff_02", new Vector3(8f, 1.2f, 16f), new Vector3(0f, -10f, 0f), parent, "PolygonElvenRealm");

        // Camera-side rim: low / sunk (Travis) so rocks do not wall off the fight or sit in eyeline.
        // Extend with width; keep center sparse and buried.
        Place("SM_Env_Rock_02", new Vector3(-56f, -4.03f, -11f), new Vector3(0f, 22f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Env_Rock_01", new Vector3(-40f, -1.5f, -12.5f), new Vector3(0f, -16f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Env_Rock_02", new Vector3(-28f, -4.03f, -11.2f), new Vector3(0f, -20f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Env_Rock_01", new Vector3(-14f, -1.5f, -12.5f), new Vector3(0f, -16f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Env_Rock_Round_01", new Vector3(0f, -1f, -13f), new Vector3(0f, 8f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Env_Rock_01", new Vector3(14f, -2.51f, -12.2f), new Vector3(0f, 30f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Env_Rock_02", new Vector3(28f, -4.21f, -11.2f), new Vector3(0f, -20f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Env_Rock_01", new Vector3(40f, -2.51f, -12.2f), new Vector3(0f, 30f, 0f), parent, "PolygonElvenRealm");
        Place("SM_Env_Rock_02", new Vector3(56f, -4.21f, -11f), new Vector3(0f, 22f, 0f), parent, "PolygonElvenRealm");
    }

    static void BuildForest(Transform parent)
    {
        // Canopy behind / around — trunks stay off the fight plane; side trees track width.
        Place("SM_Env_Tree_Giant_01", new Vector3(-32f, 11f, 28f), new Vector3(0f, 20f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Tree_Giant_02", new Vector3(36f, 11f, 30f), new Vector3(0f, -15f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Tree_Giant_01", new Vector3(-8f, 11f, 32f), new Vector3(0f, -8f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Tree_Giant_02", new Vector3(12f, 11f, 34f), new Vector3(0f, 22f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Tree_Large_01", new Vector3(-56f, 0f, 20f), new Vector3(0f, 25f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Tree_Large_02", new Vector3(-20f, 0f, 22f), new Vector3(0f, -18f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Tree_Large_01", new Vector3(16f, 0f, 22f), new Vector3(0f, 40f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Tree_Large_02", new Vector3(52f, 0f, 18f), new Vector3(0f, 12f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Tree_Large_01", new Vector3(-40f, 0f, 18f), new Vector3(0f, -12f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Tree_Large_02", new Vector3(40f, 0f, 20f), new Vector3(0f, 28f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Tree_Medium_01", new Vector3(-24f, 0f, 14f), new Vector3(0f, -30f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Tree_Medium_02", new Vector3(28f, 0f, 14.5f), new Vector3(0f, 16f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Tree_Medium_01", new Vector3(-6f, 0f, 15f), new Vector3(0f, 18f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Tree_Medium_02", new Vector3(10f, 0f, 15.5f), new Vector3(0f, -22f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Tree_Small_01", new Vector3(-HalfWidth - 6f, 0f, 4f), new Vector3(0f, 20f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Tree_Small_02", new Vector3(HalfWidth + 6f, 0f, 3.5f), new Vector3(0f, -25f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Tree_Small_01", new Vector3(-HalfWidth - 4f, 0f, -8f), new Vector3(0f, 55f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Tree_Small_02", new Vector3(HalfWidth + 5f, 0f, -7f), new Vector3(0f, 10f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Tree_Small_01", new Vector3(-48f, 0f, 6f), new Vector3(0f, 30f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Tree_Small_02", new Vector3(48f, 0f, 5f), new Vector3(0f, -18f, 0f), parent, "Enchanted_Forest");

        // Sparse edge dressing only — clear kite space in the middle. Gate-adjacent props track HalfWidth.
        var edge = HalfWidth - 3f;
        Place("SM_Env_Mushroom_01", new Vector3(-edge, 0f, 5.5f), new Vector3(0f, 15f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Mushroom_03", new Vector3(edge + 0.2f, 0f, 5.8f), new Vector3(0f, -20f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Mushroom_Small_Group_01", new Vector3(-edge + 3f, 0f, 4.2f), new Vector3(0f, 28f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Mushroom_Small_Group_02", new Vector3(edge - 2.6f, 0f, 4.1f), new Vector3(0f, -14f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Fern_01", new Vector3(-edge + 5f, 0f, 4.4f), new Vector3(0f, 20f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Fern_02", new Vector3(edge - 5.5f, 0f, 4.3f), new Vector3(0f, -16f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Moss_Lumps_02", new Vector3(-edge + 7f, 0f, 4.6f), new Vector3(0f, 12f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Moss_Lumps_01", new Vector3(edge - 7.5f, 0f, 4.55f), new Vector3(0f, -8f, 0f), parent, "Enchanted_Forest");
        Place("SM_Prop_Crystal_02", new Vector3(-edge + 0.5f, 0f, 3.2f), new Vector3(0f, 25f, 0f), parent, "Enchanted_Forest");
        Place("SM_Prop_Crystal_04", new Vector3(edge + 0.8f, 0f, 3.4f), new Vector3(0f, -20f, 0f), parent, "Enchanted_Forest");
        Place("SM_Prop_Lantern_Stand_02", new Vector3(-edge - 1f, 0f, -2.5f), new Vector3(0f, 15f, 0f), parent, "Enchanted_Forest");
        Place("SM_Prop_Lantern_02", new Vector3(edge + 1.2f, 1.4f, 2.2f), new Vector3(0f, -70f, 0f), parent, "PolygonElvenRealm");

        // Low mid-field dressing stays near center / slightly south — not between camera and play plane as tall props.
        Place("SM_Env_Fern_01", new Vector3(-6f, 0f, -4.5f), new Vector3(0f, 14f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Fern_02", new Vector3(5.5f, 0f, -5f), new Vector3(0f, -24f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Mushroom_Small_05", new Vector3(-3f, 0f, -5.5f), new Vector3(0f, 18f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Mushroom_Small_02", new Vector3(3.2f, 0f, -5.2f), Vector3.zero, parent, "Enchanted_Forest");
        Place("SM_Env_Moss_Lumps_03", new Vector3(0.5f, 0f, -6.5f), new Vector3(0f, 10f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Roots_Low_01", new Vector3(-4f, 0f, -7.5f), new Vector3(0f, 25f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Roots_Low_02", new Vector3(4.5f, 0f, -7.8f), new Vector3(0f, -18f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Fern_01", new Vector3(-36f, 0f, -4.5f), new Vector3(0f, 14f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Fern_02", new Vector3(36f, 0f, -5f), new Vector3(0f, -24f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Moss_Lumps_03", new Vector3(-24f, 0f, -6.5f), new Vector3(0f, 10f, 0f), parent, "Enchanted_Forest");
        Place("SM_Env_Moss_Lumps_01", new Vector3(24f, 0f, -6.2f), new Vector3(0f, -8f, 0f), parent, "Enchanted_Forest");
    }

    static void BuildLighting(Transform parent)
    {
        var key = new GameObject("Key");
        key.transform.SetParent(parent, false);
        key.transform.rotation = Quaternion.Euler(58f, -32f, 0f);
        var directional = key.AddComponent<Light>();
        directional.type = LightType.Directional;
        directional.color = new Color(0.86f, 0.95f, 0.78f);
        directional.intensity = 1.05f;
        directional.shadows = LightShadows.Soft;

        var edge = HalfWidth - 3f;
        Point(parent, "WestLantern", new Vector3(-edge - 1f, 1.3f, -2.4f), new Color(1f, 0.72f, 0.4f), 1.4f, 5.5f);
        Point(parent, "EastLantern", new Vector3(edge + 1.2f, 1.5f, 2.1f), new Color(0.55f, 0.85f, 1f), 1.3f, 5.5f);
        Point(parent, "CrystalWest", new Vector3(-edge + 0.5f, 1.5f, 3.2f), new Color(0.5f, 0.7f, 1f), 1.3f, 4.5f);
        Point(parent, "CrystalEast", new Vector3(edge + 0.8f, 1.3f, 3.4f), new Color(0.7f, 0.5f, 1f), 1.2f, 4.5f);
        Point(parent, "Clearing", new Vector3(0f, 5f, 1f), new Color(1f, 0.9f, 0.7f), 1.5f, 28f);
        Point(parent, "WestClearing", new Vector3(-36f, 5f, 1f), new Color(1f, 0.9f, 0.7f), 1.2f, 22f);
        Point(parent, "EastClearing", new Vector3(36f, 5f, 1f), new Color(1f, 0.9f, 0.7f), 1.2f, 22f);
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
