using System;
using System.Text;
using UnityEditor;
using UnityEngine;

// Reflection-only check that Training Synty prefab + TeachingHorde thin scene are wired.
public static class VerifyTrainingWiring
{
    public static string All()
    {
        var report = new StringBuilder();
        report.AppendLine(CheckPrefab());
        report.AppendLine(CheckGameplay());
        return report.ToString();
    }

    static string CheckPrefab()
    {
        const string path = "Assets/Scenes/SyntyKitbash/EnchantedForestTraining.prefab";
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var sb = new StringBuilder();
            sb.Append(path).Append(" name=").Append(root.name);

            var moduleType = FindType("TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms.LevelModule");
            var roomType = FindType("TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms.Room");
            var directorType = FindType("TravisRFrench.ActionPlatformerRoguelite.Runtime.Room.RoomWaveDirector");
            var module = root.GetComponent(moduleType);
            var room = root.GetComponent(roomType);
            var director = root.GetComponentInChildren(directorType, true);

            sb.Append(" module=").Append(module != null);
            sb.Append(" room=").Append(room != null);
            sb.Append(" director=").Append(director != null);

            if (module != null)
            {
                var prev = GetObject(module, "previous") as Component;
                var next = GetObject(module, "next") as Component;
                sb.Append(" prevX=").Append(prev != null ? prev.transform.localPosition.x.ToString() : "null");
                sb.Append(" nextX=").Append(next != null ? next.transform.localPosition.x.ToString() : "null");
            }

            if (room != null)
            {
                var so = new SerializedObject(room);
                sb.Append(" roomId=").Append(so.FindProperty("roomId").stringValue);
                sb.Append(" roomType=").Append(so.FindProperty("roomType").intValue);
            }

            if (director != null)
            {
                var so = new SerializedObject(director);
                sb.Append(" dirRoomId=").Append(so.FindProperty("roomId").stringValue);
                sb.Append(" budget=").Append(so.FindProperty("maximumBudget").intValue);
                sb.Append(" beginOnEnter=").Append(so.FindProperty("beginOnRoomEnter").boolValue);
                sb.Append(" startOnEnable=").Append(so.FindProperty("startOnEnable").boolValue);
                sb.Append(" spawnCount=").Append(so.FindProperty("spawnPoints").arraySize);
                sb.Append(" formationCount=").Append(so.FindProperty("formations").arraySize);
            }

            var enter = root.transform.Find("Triggers/EnterTrigger") ?? FindNamed(root.transform, "EnterTrigger");
            var box = enter != null ? enter.GetComponent<BoxCollider>() : null;
            sb.Append(" enter=").Append(box != null ? box.size.x + "x" + box.size.y + "x" + box.size.z : "null");

            var snapWest = FindNamed(root.transform, "SnapWest");
            var snapEast = FindNamed(root.transform, "SnapEast");
            sb.Append(" snapW=").Append(snapWest != null ? snapWest.localPosition.x.ToString() : "null");
            sb.Append(" snapE=").Append(snapEast != null ? snapEast.localPosition.x.ToString() : "null");

            var gates = root.transform.Find("Gates");
            sb.Append(" gatesActive=").Append(gates != null && gates.gameObject.activeSelf);

            var ok = module != null
                     && room != null
                     && director != null
                     && box != null
                     && box.size.x >= 120f
                     && box.size.z >= 24f
                     && gates != null
                     && gates.gameObject.activeSelf
                     && snapWest != null
                     && snapEast != null
                     && Mathf.Approximately(snapWest.localPosition.x, -20f)
                     && Mathf.Approximately(snapEast.localPosition.x, 20f);
            if (room != null)
            {
                var so = new SerializedObject(room);
                ok = ok
                     && so.FindProperty("roomId").stringValue == "TeachingHorde"
                     && so.FindProperty("roomType").intValue == 0;
            }

            if (module != null)
            {
                var prev = GetObject(module, "previous") as Component;
                var next = GetObject(module, "next") as Component;
                ok = ok
                     && prev != null
                     && next != null
                     && Mathf.Approximately(prev.transform.localPosition.x, -60f)
                     && Mathf.Approximately(next.transform.localPosition.x, 60f);
            }

            if (director != null)
            {
                var so = new SerializedObject(director);
                ok = ok
                     && so.FindProperty("roomId").stringValue == "TeachingHorde"
                     && so.FindProperty("maximumBudget").intValue == 3
                     && so.FindProperty("beginOnRoomEnter").boolValue
                     && !so.FindProperty("startOnEnable").boolValue
                     && so.FindProperty("spawnPoints").arraySize == 3
                     && so.FindProperty("formations").arraySize >= 1;
            }

            sb.Append(ok ? " OK" : " FAIL");
            return sb.ToString();
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    static string CheckGameplay()
    {
        const string path = "Assets/Scenes/Gameplay/Rooms/TeachingHorde.unity";
        var prefabGuid = AssetDatabase.AssetPathToGUID("Assets/Scenes/SyntyKitbash/EnchantedForestTraining.prefab");
        var text = System.IO.File.ReadAllText(path);
        var hasGuid = text.Contains("guid: " + prefabGuid);
        var hasName = text.Contains("EnchantedForestTraining");
        var hasProBuilder = text.Contains("pb_Mesh");
        var sb = new StringBuilder();
        sb.Append(path);
        sb.Append(" prefabGuid=").Append(prefabGuid);
        sb.Append(" hasGuid=").Append(hasGuid);
        sb.Append(" hasName=").Append(hasName);
        sb.Append(" hasProBuilder=").Append(hasProBuilder);
        sb.Append(hasGuid && hasName && !hasProBuilder ? " OK" : " FAIL");
        return sb.ToString();
    }

    static object GetObject(Component component, string property)
    {
        var so = new SerializedObject(component);
        var prop = so.FindProperty(property);
        return prop != null ? prop.objectReferenceValue : null;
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

    static Type FindType(string typeName)
    {
        var typed = Type.GetType(typeName + ", TravisRFrench.ActionPlatformerRoguelite.Runtime");
        if (typed != null)
        {
            return typed;
        }

        foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            typed = assembly.GetType(typeName);
            if (typed != null)
            {
                return typed;
            }
        }

        return null;
    }
}
