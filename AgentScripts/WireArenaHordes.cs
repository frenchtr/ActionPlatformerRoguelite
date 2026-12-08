using System.Linq;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Room;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Places RoomWaveDirector + spawn points on FirstArenaLevel and adds KillableBehaviour
/// to PatrolSlashEnemy so RunEndTracker can count kills via KilledSignal.
/// </summary>
public static class WireArenaHordes
{
    private const string ArenaPrefabPath = "Assets/Runtime/Arena/FirstArenaLevel.prefab";
    private const string EnemyPrefabPath = "Assets/Runtime/Enemy/PatrolSlashEnemy.prefab";
    private const string SignalBusPath = "Assets/Runtime/Core/Signals/Scriptable Signal Bus.asset";
    private const string RunScenePath = "Assets/Scenes/Run.unity";

    public static string Run()
    {
        var bus = AssetDatabase.LoadAssetAtPath<ScriptableSignalBus>(SignalBusPath);
        var enemy = AssetDatabase.LoadAssetAtPath<GameObject>(EnemyPrefabPath);
        if (bus == null)
        {
            throw new System.InvalidOperationException($"Missing signal bus at {SignalBusPath}");
        }

        if (enemy == null)
        {
            throw new System.InvalidOperationException($"Missing enemy prefab at {EnemyPrefabPath}");
        }

        EnsureEnemyKillable(enemy, bus);
        var spawnSummary = WireArenaPrefab(bus, enemy);
        EnsureNoPrototypeWaveDirector();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        return spawnSummary;
    }

    private static void EnsureEnemyKillable(GameObject enemyPrefab, ScriptableSignalBus bus)
    {
        var root = PrefabUtility.LoadPrefabContents(EnemyPrefabPath);
        try
        {
            var killable = root.GetComponent<KillableBehaviour>();
            if (killable == null)
            {
                killable = root.AddComponent<KillableBehaviour>();
            }

            var so = new SerializedObject(killable);
            so.FindProperty("destroyOnKill").boolValue = false;
            so.FindProperty("signalBus").objectReferenceValue = bus;
            so.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, EnemyPrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static string WireArenaPrefab(ScriptableSignalBus bus, GameObject enemyPrefab)
    {
        var root = PrefabUtility.LoadPrefabContents(ArenaPrefabPath);
        try
        {
            // Rename placeholder single WaveSpawn into a spawn-points folder.
            var existingWaveSpawn = root.transform.Find("WaveSpawn");
            Transform spawnRoot;
            if (existingWaveSpawn != null)
            {
                existingWaveSpawn.name = "WaveSpawnPoints";
                spawnRoot = existingWaveSpawn;
            }
            else
            {
                spawnRoot = root.transform.Find("WaveSpawnPoints");
                if (spawnRoot == null)
                {
                    var go = new GameObject("WaveSpawnPoints");
                    go.transform.SetParent(root.transform, false);
                    spawnRoot = go.transform;
                }
            }

            // Clear old children and place four arena-floor spawns.
            for (var i = spawnRoot.childCount - 1; i >= 0; i--)
            {
                Object.DestroyImmediate(spawnRoot.GetChild(i).gameObject);
            }

            spawnRoot.localPosition = Vector3.zero;
            var positions = new[]
            {
                new Vector3(-10f, 0f, 0f),
                new Vector3(-2f, 0f, 0f),
                new Vector3(6f, 0f, 0f),
                new Vector3(12f, 0f, 0f),
            };

            var spawnPoints = new Transform[positions.Length];
            for (var i = 0; i < positions.Length; i++)
            {
                var point = new GameObject($"Spawn_{i}");
                point.transform.SetParent(spawnRoot, false);
                point.transform.localPosition = positions[i];
                spawnPoints[i] = point.transform;
            }

            var directorTransform = root.transform.Find("RoomWaveDirector");
            GameObject directorGo;
            if (directorTransform == null)
            {
                directorGo = new GameObject("RoomWaveDirector", typeof(RoomWaveDirector));
                directorGo.transform.SetParent(root.transform, false);
            }
            else
            {
                directorGo = directorTransform.gameObject;
                if (directorGo.GetComponent<RoomWaveDirector>() == null)
                {
                    directorGo.AddComponent<RoomWaveDirector>();
                }
            }

            var director = directorGo.GetComponent<RoomWaveDirector>();
            var so = new SerializedObject(director);
            so.FindProperty("roomId").stringValue = "FirstArena";
            so.FindProperty("spawnTable").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<SpawnTable>("Assets/Runtime/Room/SpawnTable.asset");
            var slash = AssetDatabase.LoadAssetAtPath<Formation>(
                "Assets/Runtime/Room/Formations/Formation_Slash.asset");
            var formations = so.FindProperty("formations");
            formations.arraySize = 1;
            formations.GetArrayElementAtIndex(0).objectReferenceValue = slash;
            so.FindProperty("maximumBudget").intValue = 0;
            so.FindProperty("signalBus").objectReferenceValue = bus;
            so.FindProperty("startOnEnable").boolValue = true;
            so.FindProperty("endlessMode").boolValue = true;

            var spawnProp = so.FindProperty("spawnPoints");
            spawnProp.arraySize = spawnPoints.Length;
            for (var i = 0; i < spawnPoints.Length; i++)
            {
                spawnProp.GetArrayElementAtIndex(i).objectReferenceValue = spawnPoints[i];
            }

            so.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, ArenaPrefabPath);
            return
                $"Wired RoomWaveDirector on {ArenaPrefabPath} roomId=FirstArena " +
                $"spawns={string.Join(",", positions.Select(p => p.x))} " +
                $"enemy={EnemyPrefabPath} killable=added(destroyOnKill=false)";
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static void EnsureNoPrototypeWaveDirector()
    {
        // Prototype no longer hosts the encounter after the main merge; confirm and log.
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/Prototype.unity", OpenSceneMode.Single);
        var found = Object.FindObjectsByType<RoomWaveDirector>(FindObjectsSortMode.None);
        var names = string.Join(", ", found.Select(d => d.gameObject.name));
        Debug.Log(
            found.Length == 0
                ? "[WireArenaHordes] Prototype has no RoomWaveDirector (expected)."
                : $"[WireArenaHordes] WARNING Prototype still has RoomWaveDirector(s): {names}");
        EditorSceneManager.OpenScene(RunScenePath, OpenSceneMode.Single);
    }
}
