using UnityEditor;
using UnityEngine;

/// <summary>
/// Matches KCC ExampleCharacter: kinematic Rigidbody on the player so Unity trigger
/// callbacks fire against static trigger volumes.
/// unity command script run --file AgentScripts/EnsurePlayerKinematicRigidbody.cs --entry EnsurePlayerKinematicRigidbody.Run
/// </summary>
public static class EnsurePlayerKinematicRigidbody
{
    private const string PrefabPath = "Assets/Runtime/PlayerCharacter/PlayerCharacter.prefab";

    public static string Run()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        if (prefab == null)
        {
            return "missing prefab";
        }

        var root = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            var body = root.GetComponent<Rigidbody>();
            if (body == null)
            {
                body = root.AddComponent<Rigidbody>();
            }

            body.isKinematic = true;
            body.useGravity = false;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            return $"ok kinematic={body.isKinematic} path={PrefabPath}";
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }
}
