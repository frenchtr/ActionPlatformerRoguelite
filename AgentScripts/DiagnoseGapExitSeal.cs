using System.Text;
using System.Threading.Tasks;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class DiagnoseGapExitSeal
{
    public static async Task<string> Run()
    {
        var sb = new StringBuilder();
        Time.timeScale = 1f;
        EditorApplication.isPaused = false;
        await Task.Yield();

        if (SceneManager.GetActiveScene().name == "Hub")
        {
            Object.FindFirstObjectByType<HubBeginRunTrigger>()?.BeginRun();
            for (var i = 0; i < 100 && Object.FindFirstObjectByType<RunController>()?.ActiveRoom == null; i++)
            {
                await Task.Delay(50);
            }
        }

        var run = Object.FindFirstObjectByType<RunController>();
        for (var i = 0; i < 80 && run != null && run.ActiveRoom == null; i++)
        {
            await Task.Delay(50);
        }

        var room = run?.ActiveRoom;
        sb.AppendLine($"room={(room != null ? room.RoomType.ToString() : "null")} state={(room != null ? room.State.ToString() : "n/a")}");
        if (run != null)
        {
            var runSo = new SerializedObject(run);
            var hubSeal = runSo.FindProperty("hubExitSeal").objectReferenceValue as RoomSeal;
            sb.AppendLine($"hubExitSealRef={(hubSeal != null)} hubExitSeal.IsSealed={(hubSeal != null && hubSeal.IsSealed)}");
        }

        if (room == null)
        {
            return sb.ToString();
        }

        var so = new SerializedObject(room);
        var exitSeal = so.FindProperty("exitSeal").objectReferenceValue as RoomSeal;
        var entranceSeal = so.FindProperty("entranceSeal").objectReferenceValue as RoomSeal;
        var exitTrigger = so.FindProperty("exitTrigger").objectReferenceValue as RoomExitTrigger;
        sb.AppendLine($"exitSealRef={(exitSeal != null)} entranceSealRef={(entranceSeal != null)} exitTriggerRef={(exitTrigger != null)}");
        if (exitSeal != null)
        {
            sb.AppendLine($"exitSeal.IsSealed={exitSeal.IsSealed} active={exitSeal.gameObject.activeInHierarchy}");
            var sealSo = new SerializedObject(exitSeal);
            var blockers = sealSo.FindProperty("blockers");
            sb.AppendLine($"blockers={blockers.arraySize}");
            for (var i = 0; i < blockers.arraySize; i++)
            {
                var go = blockers.GetArrayElementAtIndex(i).objectReferenceValue as GameObject;
                sb.AppendLine($"  blocker[{i}]={(go != null ? go.name : "null")} active={(go != null && go.activeSelf)} pos={(go != null ? go.transform.position.ToString() : "-")}");
                if (go != null)
                {
                    var col = go.GetComponent<Collider>();
                    sb.AppendLine($"    collider={(col != null)} enabled={(col != null && col.enabled)}");
                }
            }
        }

        // Also find any ExitSeal in loaded scenes regardless of wiring.
        foreach (var seal in Object.FindObjectsByType<RoomSeal>(FindObjectsSortMode.None))
        {
            sb.AppendLine($"foundSeal={seal.name} IsSealed={seal.IsSealed} path={GetPath(seal.transform)}");
        }

        // Gate_Exit wall pieces that might still block even if seal opens.
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
        {
            if (t.name.Contains("Gate_Exit") || t.name == "Wall_Header" || t.name.StartsWith("Wall_"))
            {
                var col = t.GetComponent<Collider>();
                if (col != null)
                {
                    sb.AppendLine($"wallPiece={GetPath(t)} pos={t.position} size={(col is BoxCollider b ? b.size.ToString() : col.bounds.size.ToString())}");
                }
            }
        }

        return sb.ToString();
    }

    private static string GetPath(Transform t)
    {
        var path = t.name;
        while (t.parent != null)
        {
            t = t.parent;
            path = t.name + "/" + path;
        }

        return path;
    }
}
