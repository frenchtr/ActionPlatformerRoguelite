#if UNITY_EDITOR
using System.Text;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Room;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using RoomModule = TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms.Room;

/// <summary>
/// Validates Combat_01–05 have enter-gated RoomWaveDirector wiring under Room.
/// unity command script run --file AgentScripts/VerifyHordeRoomWiring.cs --entry VerifyHordeRoomWiring.Run
/// </summary>
public static class VerifyHordeRoomWiring
{
    private static readonly string[] HordeScenes =
    {
        "Assets/Scenes/Gameplay/Rooms/Combat_01.unity",
        "Assets/Scenes/Gameplay/Rooms/Combat_02.unity",
        "Assets/Scenes/Gameplay/Rooms/Combat_03.unity",
        "Assets/Scenes/Gameplay/Rooms/Combat_04.unity",
        "Assets/Scenes/Gameplay/Rooms/Combat_05.unity",
    };

    public static string Run()
    {
        var log = new StringBuilder();
        var pass = true;

        for (var i = 0; i < HordeScenes.Length; i++)
        {
            var path = HordeScenes[i];
            EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            var room = Object.FindAnyObjectByType<RoomModule>();
            var director = Object.FindAnyObjectByType<RoomWaveDirector>();

            var roomOk = room != null;
            var directorOk = director != null;
            var parentedUnderRoom = directorOk && roomOk && director.transform.IsChildOf(room.transform)
                && director.transform.parent == room.transform;
            var so = directorOk ? new SerializedObject(director) : null;
            var roomId = so?.FindProperty("roomId")?.stringValue;
            var startOnEnable = so?.FindProperty("startOnEnable")?.boolValue ?? true;
            var beginOnRoomEnter = so?.FindProperty("beginOnRoomEnter")?.boolValue ?? false;
            var endless = so?.FindProperty("endlessMode")?.boolValue ?? true;
            var spawnCount = so?.FindProperty("spawnPoints")?.arraySize ?? 0;
            var plan = so?.FindProperty("plan")?.objectReferenceValue;
            var budgets = so?.FindProperty("waveBudgets")?.arraySize ?? 0;
            var applyGuarantees = so?.FindProperty("applyGuarantees")?.boolValue ?? true;
            var bus = so?.FindProperty("signalBus")?.objectReferenceValue;
            var roomRef = so?.FindProperty("room")?.objectReferenceValue;

            // East-half band: every spawn local X must be > 0 so enter-at-center is clear.
            var eastHalf = true;
            var spawnXs = new StringBuilder();
            var spawnProp = so?.FindProperty("spawnPoints");
            if (spawnProp != null)
            {
                for (var s = 0; s < spawnProp.arraySize; s++)
                {
                    var t = spawnProp.GetArrayElementAtIndex(s).objectReferenceValue as Transform;
                    var x = t != null ? t.localPosition.x : float.NaN;
                    if (spawnXs.Length > 0)
                    {
                        spawnXs.Append(',');
                    }

                    spawnXs.Append(x.ToString("0.#"));
                    if (t == null || t.localPosition.x <= 0f)
                    {
                        eastHalf = false;
                    }
                }
            }
            else
            {
                eastHalf = false;
            }

            var expectedRoomId = System.IO.Path.GetFileNameWithoutExtension(path);
            var scenePass = roomOk
                && directorOk
                && parentedUnderRoom
                && roomId == expectedRoomId
                && !startOnEnable
                && beginOnRoomEnter
                && !endless
                && spawnCount >= 3
                && eastHalf
                && plan != null
                && budgets > 0
                && !applyGuarantees
                && bus != null
                && roomRef != null;

            pass &= scenePass;
            log.AppendLine(
                $"{path} room={roomOk} director={directorOk} parentedUnderRoom={parentedUnderRoom} " +
                $"roomId={roomId} startOnEnable={startOnEnable} beginOnRoomEnter={beginOnRoomEnter} " +
                $"endless={endless} spawns={spawnCount} spawnXs={spawnXs} eastHalf={eastHalf} " +
                $"plan={plan != null} budgets={budgets} applyGuarantees={applyGuarantees} " +
                $"bus={bus != null} roomRef={roomRef != null} pass={scenePass}");
        }

        log.AppendLine($"overallPass={pass}");
        Debug.Log(log.ToString());
        if (!pass)
        {
            throw new System.InvalidOperationException("Horde room wiring verification failed.\n" + log);
        }

        return log.ToString().TrimEnd();
    }
}
#endif
