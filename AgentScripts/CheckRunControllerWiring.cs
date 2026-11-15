using System.Text;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class CheckRunControllerWiring
{
    public static string Run()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Gameplay.unity", OpenSceneMode.Single);
        var rc = Object.FindAnyObjectByType<RunController>();
        if (rc == null) return "missing RunController";
        var so = new SerializedObject(rc);
        var chain = so.FindProperty("encounterChainDefinition");
        var tracker = so.FindProperty("runEndTracker");
        var player = so.FindProperty("playerRoot");
        return $"chain={(chain.objectReferenceValue != null)} tracker={(tracker.objectReferenceValue != null)} player={(player.objectReferenceValue != null)} beginOnStart={so.FindProperty("beginOnStart").boolValue}";
    }
}
