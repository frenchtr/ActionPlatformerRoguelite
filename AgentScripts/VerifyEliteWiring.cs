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

        var so = new SerializedObject(dir);
        w.WriteLine($"beginOnRoomEnter={so.FindProperty("beginOnRoomEnter").boolValue}");
        w.WriteLine($"startOnEnable={so.FindProperty("startOnEnable").boolValue}");
        w.WriteLine($"elitePrefab={(so.FindProperty("elitePrefab").objectReferenceValue != null)}");
        w.WriteLine($"escortPrefab={(so.FindProperty("escortPrefab").objectReferenceValue != null)}");
        w.WriteLine($"escortSpawnPoints={so.FindProperty("escortSpawnPoints").arraySize}");
        w.WriteLine($"roomRef={(so.FindProperty("room").objectReferenceValue != null)}");
        w.WriteLine("OK");
        w.Flush();
        Debug.Log("[VerifyEliteWiring] wrote " + log);
    }
}
