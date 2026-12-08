using System.IO;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Elite;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using RoomModule = TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms.Room;

public static class VerifyEliteWiring
{
    public static void Main()
    {
        var log = "/opt/cursor/artifacts/apr16-elite-wiring.log";
        Directory.CreateDirectory(Path.GetDirectoryName(log));
        using var w = new StreamWriter(log, false);

        EditorSceneManager.OpenScene("Assets/Scenes/Gameplay.unity", OpenSceneMode.Single);
        var flow = Object.FindAnyObjectByType<EliteClearFlowBehaviour>();
        w.WriteLine($"Gameplay.EliteClearFlow present={flow != null}");

        EditorSceneManager.OpenScene("Assets/Scenes/Gameplay/Rooms/Elite.unity", OpenSceneMode.Single);
        var dir = Object.FindAnyObjectByType<EliteEncounterDirector>();
        var room = Object.FindAnyObjectByType<RoomModule>();
        w.WriteLine($"Elite.director present={dir != null} roomId={(dir != null ? dir.RoomId : "null")} hasBegun={(dir != null && dir.HasBegun)}");
        w.WriteLine($"Elite.room present={room != null} roomId={(room != null ? room.RoomId : "null")} roomType={(room != null ? room.RoomType.ToString() : "null")}");

        var parentedUnderRoom = dir != null && room != null && dir.transform.IsChildOf(room.transform);
        w.WriteLine($"Elite.directorParentedUnderRoom={parentedUnderRoom}");
        if (dir != null && room != null)
        {
            w.WriteLine($"Elite.directorParent={(dir.transform.parent != null ? dir.transform.parent.name : "null")}");
            w.WriteLine($"Elite.roomPosition={room.transform.position}");
            w.WriteLine($"Elite.directorPosition={dir.transform.position}");
        }

        var so = new SerializedObject(dir);
        w.WriteLine($"beginOnRoomEnter={so.FindProperty("beginOnRoomEnter").boolValue}");
        w.WriteLine($"startOnEnable={so.FindProperty("startOnEnable").boolValue}");
        w.WriteLine($"plan={(so.FindProperty("plan").objectReferenceValue != null)}");
        w.WriteLine($"spawnPoints={so.FindProperty("spawnPoints").arraySize}");
        w.WriteLine($"waveBudget={so.FindProperty("waveBudget").intValue}");
        w.WriteLine($"applyGuarantees={so.FindProperty("applyGuarantees").boolValue}");
        w.WriteLine($"roomRef={(so.FindProperty("room").objectReferenceValue != null)}");
        if (!parentedUnderRoom)
        {
            w.WriteLine("FAIL: EliteEncounter must be a child of Room");
            w.Flush();
            throw new System.InvalidOperationException(
                "EliteEncounter is not parented under Room in Elite.unity.");
        }

        w.WriteLine("OK");
        w.Flush();
        Debug.Log("[VerifyEliteWiring] wrote " + log);
    }
}
