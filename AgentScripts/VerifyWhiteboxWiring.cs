using System.Text;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class VerifyWhiteboxWiring
{
    public static string Run()
    {
        var results = new StringBuilder();
        foreach (var path in new[] { "Assets/Scenes/Hub/Hub.unity", "Assets/Scenes/Run/RunShell.unity" })
        {
            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            var run = Object.FindFirstObjectByType<RunController>();
            var so = new SerializedObject(run);
            var chain = so.FindProperty("chainDefinition").objectReferenceValue;
            var begin = so.FindProperty("beginOnStart").boolValue;
            var exit = so.FindProperty("hubExitAnchor").objectReferenceValue as Transform;
            results.AppendLine(
                $"{scene.name}: chain={(chain != null)} beginOnStart={begin} exit={(exit != null ? exit.name : "null")} chainName={(chain != null ? chain.name : "null")}");

            var floors = 0;
            var ceilings = 0;
            var benches = 0;
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
            {
                if (t.name == "Floor")
                {
                    floors++;
                }

                if (t.name == "Ceiling")
                {
                    ceilings++;
                }

                if (t.name == "Landmark_Bench")
                {
                    benches++;
                }
            }

            results.AppendLine($"  floors={floors} ceilings={ceilings} bench={benches}");
        }

        EditorSceneManager.OpenScene("Assets/Scenes/Run/Rooms/GapStub.unity", OpenSceneMode.Single);
        var room = Object.FindFirstObjectByType<RoomController>();
        results.AppendLine($"Gap: type={room.RoomType}");
        var floorGo = GameObject.Find("Floor");
        if (floorGo != null)
        {
            var mf = floorGo.GetComponent<MeshFilter>();
            var size = mf != null && mf.sharedMesh != null ? mf.sharedMesh.bounds.size : Vector3.zero;
            results.AppendLine($"Gap floor pos={floorGo.transform.position} meshSize={size}");
        }

        var benchGo = GameObject.Find("Landmark_Bench");
        results.AppendLine($"Gap bench={(benchGo != null)} pos={(benchGo != null ? benchGo.transform.position.ToString() : "-")}");

        // Spot-check combat rooms for containment pieces.
        foreach (var path in new[]
                 {
                     "Assets/Scenes/Run/Rooms/HordeStub.unity",
                     "Assets/Scenes/Run/Rooms/EliteStub.unity",
                     "Assets/Scenes/Run/Rooms/BossStub.unity",
                     "Assets/Scenes/Run/Rooms/ShopStub.unity",
                 })
        {
            EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            var floors = 0;
            var ceilings = 0;
            var seals = 0;
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
            {
                if (t.name == "Floor")
                {
                    floors++;
                }

                if (t.name == "Ceiling")
                {
                    ceilings++;
                }

                if (t.name is "EntranceSeal" or "ExitSeal")
                {
                    seals++;
                }
            }

            var r = Object.FindFirstObjectByType<RoomController>();
            results.AppendLine($"{r.RoomType}: floors={floors} ceilings={ceilings} seals={seals}");
        }

        return results.ToString();
    }
}
