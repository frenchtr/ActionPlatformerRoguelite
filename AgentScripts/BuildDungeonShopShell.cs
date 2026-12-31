using System.Text;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Core;
using TravisRFrench.ActionPlatformerRoguelite.Infrastructure.Core;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms;
using TravisRFrench.ActionPlatformerRoguelite.Application.Shops;
using TravisRFrench.ActionPlatformerRoguelite.Content.Shops;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Shops;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Shops;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Dungeon Shop shell.
// Experience: quiet enclosed stall the player can walk through and leave.
// Encounter type: shop.
// Restrictions: PolygonDungeon grid, ceiling, doors as the only exits, open toward the camera.
// The counter is the landmark. No set dressing.
public static class BuildDungeonShopShell
{
    public static string All()
    {
        const string PrefabPath = "Assets/Runtime/Content/Rooms/Environments/Shop.prefab";
        const string ScenePath = "Assets/Scenes/Gameplay/Rooms/Shop.unity";
        const string Wall = "Assets/ThirdParty/Synty/PolygonDungeon/Prefabs/Environments/Walls/SM_Env_Wall_01.prefab";
        const string Ceiling = "Assets/ThirdParty/Synty/PolygonDungeon/Prefabs/Environments/Walls/SM_Env_Ceiling_Stone_Flat_01.prefab";
        const string Tiles = "Assets/ThirdParty/Synty/PolygonDungeon/Prefabs/Environments/Floors/SM_Env_Tiles_02.prefab";
        const string Table = "Assets/ThirdParty/Synty/PolygonDungeon/Prefabs/Props/SM_Prop_Table_01.prefab";
        const string DoorPath = "Assets/Runtime/Content/Rooms/Environments/Doors/Door.prefab";
        const float Spread = 12.5f;

        var preview = EditorSceneManager.NewPreviewScene();
        var rootObject = new GameObject("Shop");
        EditorSceneManager.MoveGameObjectToScene(rootObject, preview);
        var root = rootObject.transform;

        var couplers = Group("Couplers", root);
        var west = Coupler("West", couplers, new Vector3(-12.5f - Spread, 0f, 0f));
        var east = Coupler("East", couplers, new Vector3(12.5f + Spread, 0f, 0f));

        var shell = Group("Shell", root);
        PlaceMany(Tiles, shell, TilesAt, true);
        PlaceMany(Wall, shell, WallsAt, true);
        PlaceMany(Ceiling, shell, CeilingsAt, true);
        PlaceInsertedBay(Tiles, Wall, Ceiling, shell);

        var doors = Group("Doors", root);
        Place(DoorPath, "DoorWest", new Vector3(-7.5f - Spread, 0f, -0.5f), 90f, doors);
        Place(DoorPath, "DoorEast", new Vector3(7.4425507f + Spread, 0f, -0.71529317f), 90f, doors);

        var triggers = Group("Triggers", root);
        var enter = Volume("Enter", triggers, new Vector3(54f, 10f, 20f), new Vector3(0f, 5f, 0f));
        var approach = Volume("Approach", triggers, new Vector3(58f, 10f, 24f), new Vector3(0f, 5f, 0f));

        var counter = BuildCounter(root, Table);

        var module = rootObject.AddComponent<LevelModule>();
        var room = rootObject.AddComponent<Room>();
        var bus = AssetDatabase.LoadAssetAtPath<Object>(
            AssetDatabase.GUIDToAssetPath("c96a6d90602823a428fda4f52769b95d"));

        var moduleSo = new SerializedObject(module);
        moduleSo.FindProperty("next").objectReferenceValue = east;
        moduleSo.FindProperty("previous").objectReferenceValue = west;
        moduleSo.ApplyModifiedPropertiesWithoutUndo();

        var roomSo = new SerializedObject(room);
        roomSo.FindProperty("roomType").enumValueIndex = (int)RoomType.Shop;
        roomSo.FindProperty("roomId").stringValue = "Shop";
        roomSo.FindProperty("levelModule").objectReferenceValue = module;
        roomSo.FindProperty("enterTrigger").objectReferenceValue = enter;
        roomSo.FindProperty("approachTrigger").objectReferenceValue = approach;
        roomSo.FindProperty("signalBus").objectReferenceValue = bus;
        roomSo.ApplyModifiedPropertiesWithoutUndo();

        var shellCount = shell.childCount;
        var westX = west.transform.localPosition.x;
        var eastX = east.transform.localPosition.x;
        var prefab = PrefabUtility.SaveAsPrefabAsset(rootObject, PrefabPath);
        EditorSceneManager.ClosePreviewScene(preview);
        if (prefab == null)
        {
            return "failed to save " + PrefabPath;
        }

        WriteThinScene(ScenePath, PrefabPath, "Shop");
        AssetDatabase.SaveAssets();

        var report = new StringBuilder();
        report.Append("saved ").Append(PrefabPath);
        report.Append(" scene=").Append(ScenePath);
        report.Append(" shell=").Append(shellCount);
        report.Append(" west=").Append(westX);
        report.Append(" east=").Append(eastX);
        report.Append(" counter=").Append(counter);
        return report.ToString();
    }

    // One bar of dungeon tables on the back floor tile, off the door line.
    // The interact volume sits on the player side of that bar.
    static string BuildCounter(Transform root, string tablePath)
    {
        var counter = Group("Counter", root);
        counter.localPosition = new Vector3(0f, 0f, 2.5f);

        var probe = Place(tablePath, "Probe", Vector3.zero, 0f, counter);
        var bounds = RendererBounds(probe);
        var yaw = 0f;
        var length = bounds.size.x;
        var depth = bounds.size.z;
        if (depth > length)
        {
            yaw = 90f;
            length = bounds.size.z;
            depth = bounds.size.x;
        }

        Object.DestroyImmediate(probe);

        const float TargetWidth = 6f;
        var count = Mathf.Max(2, Mathf.CeilToInt(TargetWidth / Mathf.Max(0.5f, length)));
        var step = length;
        var origin = -step * (count - 1) * 0.5f;
        for (var i = 0; i < count; i++)
        {
            Place(tablePath, null, new Vector3(origin + (i * step), 0f, 0f), yaw, counter);
        }

        var span = (step * (count - 1)) + length;
        var trigger = ShopCounter(
            counter,
            new Vector3(span + 1f, 3f, Mathf.Max(3.5f, depth + 2.5f)),
            new Vector3(0f, 1.5f, -(depth * 0.5f) - 0.6f));

        var lightObject = new GameObject("CounterLight");
        lightObject.transform.SetParent(counter, false);
        lightObject.transform.localPosition = new Vector3(0f, 2.4f, 0f);
        var light = lightObject.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = new Color(1f, 0.7490196f, 0.5019608f, 1f);
        light.intensity = 6f;
        light.range = 10f;
        light.shadows = LightShadows.None;

        return count + " tables span=" + span.ToString("0.00")
            + " trigger=" + trigger.name
            + " size=" + bounds.size;
    }

    static ShopCounterInteractable ShopCounter(Transform parent, Vector3 size, Vector3 center)
    {
        var go = new GameObject("ShopCounter");
        go.transform.SetParent(parent, false);
        var box = go.AddComponent<BoxCollider>();
        box.isTrigger = true;
        box.size = size;
        box.center = center;
        var interactable = go.AddComponent<ShopCounterInteractable>();
        var serialized = new SerializedObject(interactable);
        serialized.FindProperty("signalBus").objectReferenceValue = LoadGuid("c96a6d90602823a428fda4f52769b95d");
        serialized.FindProperty("inputGate").objectReferenceValue = LoadGuid("9386319385d2752998df3905ee9a7ebb");
        serialized.FindProperty("uiService").objectReferenceValue = LoadGuid("b90860fea269448bacf60a9b2d60a099");
        serialized.FindProperty("playerTag").stringValue = "Player";
        serialized.FindProperty("promptLabel").stringValue = "Shop";
        serialized.ApplyModifiedPropertiesWithoutUndo();
        return interactable;
    }

    static Object LoadGuid(string guid)
    {
        return AssetDatabase.LoadAssetAtPath<Object>(AssetDatabase.GUIDToAssetPath(guid));
    }

    static Bounds RendererBounds(GameObject go)
    {
        var renderers = go.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0)
        {
            throw new System.InvalidOperationException("Table prefab has no renderer.");
        }

        var bounds = renderers[0].bounds;
        for (var i = 1; i < renderers.Length; i++)
        {
            bounds.Encapsulate(renderers[i].bounds);
        }

        return bounds;
    }

    static Vector4 Widen(Vector4 piece)
    {
        var x = piece.x;
        if (x < -0.01f)
        {
            x -= 12.5f;
        }
        else if (x > 0.01f)
        {
            x += 12.5f;
        }

        return new Vector4(x, piece.y, piece.z, piece.w);
    }

    static void PlaceInsertedBay(string tiles, string wall, string ceiling, Transform parent)
    {
        var xs = new[] { -10f, -5f, 0f, 5f, 10f };
        var zs = new[] { -7.5f, -2.5f, 2.5f };
        for (var i = 0; i < xs.Length; i++)
        {
            for (var j = 0; j < zs.Length; j++)
            {
                Place(tiles, null, new Vector3(xs[i], 0f, zs[j]), 0f, parent);
                Place(ceiling, null, new Vector3(xs[i], 10.027476f, zs[j]), 0f, parent);
            }

            Place(wall, null, new Vector3(xs[i], 0f, 7.5574436f), 180f, parent);
            Place(wall, null, new Vector3(xs[i], 5f, 7.5574436f), 180f, parent);
        }
    }

    static Transform Group(string name, Transform parent)
    {
        var group = new GameObject(name);
        group.transform.SetParent(parent, false);
        return group.transform;
    }

    static Coupler Coupler(string name, Transform parent, Vector3 position)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = position;
        return go.AddComponent<Coupler>();
    }

    static Trigger Volume(string name, Transform parent, Vector3 size, Vector3 center)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var box = go.AddComponent<BoxCollider>();
        box.isTrigger = true;
        box.size = size;
        box.center = center;
        return go.AddComponent<Trigger>();
    }

    static void PlaceMany(string path, Transform parent, Vector4[] pieces, bool widen)
    {
        for (var i = 0; i < pieces.Length; i++)
        {
            var piece = widen ? Widen(pieces[i]) : pieces[i];
            Place(path, null, new Vector3(piece.x, piece.y, piece.z), piece.w, parent);
        }
    }

    static GameObject Place(string path, string name, Vector3 position, float yaw, Transform parent)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (prefab == null)
        {
            throw new System.InvalidOperationException("Missing prefab " + path);
        }

        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        if (!string.IsNullOrEmpty(name))
        {
            instance.name = name;
        }

        instance.transform.SetParent(parent, false);
        instance.transform.SetLocalPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
        return instance;
    }

    static void WriteThinScene(string scenePath, string prefabPath, string instanceName)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        if (prefab == null)
        {
            throw new System.InvalidOperationException("Missing prefab " + prefabPath);
        }

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
        instance.name = instanceName;
        instance.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        EditorSceneManager.SaveScene(scene, scenePath);
    }

    // Same 5m module as Rest and Passage: spine from x -12.5 to 12.5, chamber in the middle, couplers at the ends.
    static readonly Vector4[] TilesAt =
    {
        new(-7.5f, 0f, -2.5f, 0f),
        new(-2.5f, 0f, -7.5f, 0f),
        new(-2.5f, 0f, -2.5f, 0f),
        new(-2.5f, 0f, 2.5f, 0f),
        new(2.5f, 0f, -7.5f, 0f),
        new(2.5f, 0f, -2.5f, 0f),
        new(2.5f, 0f, 2.5f, 0f),
        new(7.5f, 0f, -7.5f, 0f),
        new(7.5f, 0f, -2.5f, 0f),
        new(7.5f, 0f, 2.5f, 0f),
        new(12.5f, 0f, -2.5f, 0f),
    };

    static readonly Vector4[] WallsAt =
    {
        new(-12.5f, 0f, -7.25f, 180f),
        new(-12.5f, 5f, -7.25f, 180f),
        new(-12.5f, 0f, 3f, 180f),
        new(-7.5f, 0f, -7.25f, 90f),
        new(-7.5f, 4.9710083f, -7.25f, 90f),
        new(-7.5f, 0f, -2.75f, 0f),
        new(-7.5f, 4.9710083f, -2.5f, 90f),
        new(-7.5f, 0f, 2.5f, 90f),
        new(-7.5f, 4.9710083f, 2.5f, 90f),
        new(-7.5f, 0f, 7.5574436f, 180f),
        new(-7.5f, 5f, 7.5574436f, 180f),
        new(-2.5f, 0f, 7.5574436f, 180f),
        new(-2.5f, 5f, 7.5574436f, 180f),
        new(2.5f, 0f, 7.5f, 180f),
        new(2.5f, 5f, 7.5f, 180f),
        new(7.5f, 0f, -7.25f, 180f),
        new(7.5f, 5f, -7.25f, 180f),
        new(7.5f, 0f, -2.5f, -90f),
        new(7.5f, 4.9710083f, -2.5f, -90f),
        new(7.5f, 4.9710083f, 2.5f, -90f),
        new(7.5f, 0f, 2.75f, 180f),
        new(7.5f, 0f, 7.5f, -90f),
        new(7.5f, 4.9710083f, 7.5f, -90f),
        new(12.5f, 0f, -2.75f, 0f),
    };

    static readonly Vector4[] CeilingsAt =
    {
        new(-7.5f, 10.027476f, -7.5f, 0f),
        new(-7.5f, 5f, -2.5f, 0f),
        new(-7.5f, 10.027476f, -2.5f, 0f),
        new(-7.5f, 10.027476f, 2.5f, 0f),
        new(-2.5f, 10.027476f, -7.5f, 0f),
        new(-2.5f, 10.027476f, -2.5f, 0f),
        new(-2.5f, 10.027476f, 2.5f, 0f),
        new(2.5f, 10.027476f, -7.5f, 0f),
        new(2.5f, 10.027476f, -2.5f, 0f),
        new(2.5f, 10.027476f, 2.5f, 0f),
        new(7.5f, 10.027476f, -7.5f, 0f),
        new(7.5f, 10.027476f, -2.5f, 0f),
        new(7.5f, 10.027476f, 2.5f, 0f),
        new(12.5f, 5f, -2.5f, 0f),
    };
}
