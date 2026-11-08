using System.Linq;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Enemy;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Room;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Pulls FirstArena wave spawns into the side-view camera band and tightens patrol.
/// </summary>
public static class RetargetArenaSpawns
{
    private const string ArenaPrefabPath = "Assets/Runtime/Arena/FirstArenaLevel.prefab";
    private const string EnemyPrefabPath = "Assets/Runtime/Enemy/PatrolSlashEnemy.prefab";

    // Side-view at ~14m / FOV60 frames roughly ±8 around the player. Keep spawns inside that.
    private static readonly Vector3[] SpawnLocals =
    {
        new(-4f, 0f, 0f),
        new(-1.5f, 0f, 0f),
        new(1.5f, 0f, 0f),
        new(4f, 0f, 0f),
    };

    public static string Run()
    {
        var spawnMsg = RetargetSpawns();
        var patrolMsg = TightenPatrol();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        return spawnMsg + " | " + patrolMsg;
    }

    private static string RetargetSpawns()
    {
        var root = PrefabUtility.LoadPrefabContents(ArenaPrefabPath);
        try
        {
            var spawnRoot = root.transform.Find("WaveSpawnPoints");
            if (spawnRoot == null)
            {
                throw new System.InvalidOperationException("WaveSpawnPoints missing");
            }

            for (var i = 0; i < spawnRoot.childCount && i < SpawnLocals.Length; i++)
            {
                spawnRoot.GetChild(i).localPosition = SpawnLocals[i];
            }

            PrefabUtility.SaveAsPrefabAsset(root, ArenaPrefabPath);
            return "spawns=" + string.Join(",", SpawnLocals.Select(p => p.x.ToString("0.#")));
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static string TightenPatrol()
    {
        var root = PrefabUtility.LoadPrefabContents(EnemyPrefabPath);
        try
        {
            var brain = root.GetComponent<EnemyPatrolBrain>();
            var so = new SerializedObject(brain);
            so.FindProperty("patrolHalfWidth").floatValue = 2f;
            so.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, EnemyPrefabPath);
            return "patrolHalfWidth=2";
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }
}
