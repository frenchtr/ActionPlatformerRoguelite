using System;
using System.Text;
using UnityEditor;
using UnityEngine;

// Reflection-only check that Rest/Event Synty prefabs carry Room/LevelModule/couplers/interactables.
public static class VerifyRestEventWiring
{
    public static string All()
    {
        var report = new StringBuilder();
        report.AppendLine(Check(
            "Assets/Scenes/SyntyKitbash/EnchantedForestRest.prefab",
            "Rest",
            5,
            "TravisRFrench.ActionPlatformerRoguelite.Runtime.Rest.RestHealInteractable"));
        report.AppendLine(Check(
            "Assets/Scenes/SyntyKitbash/EnchantedForestEvent.prefab",
            "Event",
            4,
            "TravisRFrench.ActionPlatformerRoguelite.Runtime.Event.EventNpcInteractable"));
        report.AppendLine(CheckGameplay(
            "Assets/Scenes/Gameplay/Rooms/Rest.unity",
            "3983a7c8cc35be7238c713167df56cb8",
            "EnchantedForestRest"));
        report.AppendLine(CheckGameplay(
            "Assets/Scenes/Gameplay/Rooms/Event.unity",
            "ebc1eec8ae61dc6f89c0a96d97989cfe",
            "EnchantedForestEvent"));
        return report.ToString();
    }

    static string Check(string path, string roomId, int roomType, string interactableTypeName)
    {
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var sb = new StringBuilder();
            sb.Append(path).Append(" name=").Append(root.name);

            var moduleType = FindType("TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms.LevelModule");
            var roomTypeT = FindType("TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms.Room");
            var module = root.GetComponent(moduleType);
            var room = root.GetComponent(roomTypeT);
            sb.Append(" module=").Append(module != null);
            sb.Append(" room=").Append(room != null);

            if (module != null)
            {
                var prev = GetSerializedObject(module, "previous") as Component;
                var next = GetSerializedObject(module, "next") as Component;
                sb.Append(" prevX=").Append(prev != null ? prev.transform.localPosition.x.ToString() : "null");
                sb.Append(" nextX=").Append(next != null ? next.transform.localPosition.x.ToString() : "null");
            }

            if (room != null)
            {
                var so = new SerializedObject(room);
                sb.Append(" roomId=").Append(so.FindProperty("roomId").stringValue);
                sb.Append(" roomType=").Append(so.FindProperty("roomType").intValue);
                sb.Append(" expectId=").Append(roomId);
                sb.Append(" expectType=").Append(roomType);
            }

            var enter = root.transform.Find("Triggers/EnterTrigger")
                        ?? FindNamed(root.transform, "EnterTrigger");
            var box = enter != null ? enter.GetComponent<BoxCollider>() : null;
            sb.Append(" enter=").Append(box != null ? box.size.x + "x" + box.size.y + "x" + box.size.z : "null");

            var interactableType = FindType(interactableTypeName);
            var interactable = interactableType != null
                ? root.GetComponentInChildren(interactableType, true)
                : null;
            sb.Append(" interactable=").Append(interactable != null);

            var gates = root.transform.Find("Gates");
            sb.Append(" gatesActive=").Append(gates != null && gates.gameObject.activeSelf);

            var ok = module != null
                     && room != null
                     && box != null
                     && box.size.x >= 120f
                     && box.size.z >= 24f
                     && interactable != null
                     && gates != null
                     && gates.gameObject.activeSelf;
            if (room != null)
            {
                var so = new SerializedObject(room);
                ok = ok
                     && so.FindProperty("roomId").stringValue == roomId
                     && so.FindProperty("roomType").intValue == roomType;
            }

            if (module != null)
            {
                var prev = GetSerializedObject(module, "previous") as Component;
                var next = GetSerializedObject(module, "next") as Component;
                ok = ok
                     && prev != null
                     && next != null
                     && Mathf.Abs(prev.transform.localPosition.x + 60f) < 0.01f
                     && Mathf.Abs(next.transform.localPosition.x - 60f) < 0.01f;
            }

            sb.Append(" ok=").Append(ok ? "1" : "0");
            return sb.ToString();
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    static string CheckGameplay(string scenePath, string prefabGuid, string instanceName)
    {
        var text = System.IO.File.ReadAllText(scenePath);
        var hasGuid = text.Contains("guid: " + prefabGuid);
        var hasName = text.Contains("value: " + instanceName);
        var hasRoom60 = text.Contains("Room_60");
        return scenePath
               + " guid=" + hasGuid
               + " name=" + hasName
               + " room60=" + hasRoom60
               + " ok=" + (hasGuid && hasName && !hasRoom60 ? "1" : "0");
    }

    static UnityEngine.Object GetSerializedObject(Component component, string property)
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
