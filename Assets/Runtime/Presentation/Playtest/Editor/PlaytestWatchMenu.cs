using TravisRFrench.ActionPlatformerRoguelite.Presentation.Playtest;
using PlayerRoot = TravisRFrench.ActionPlatformerRoguelite.Domain.PlayerCharacter.PlayerCharacter;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Editor.Playtest
{
    [InitializeOnLoad]
    public static class PlaytestWatchMenu
    {
        private const string PrefKey = "ActionPlatformer.Playtest.Watch";
        private const string GameplayScene = "Assets/Scenes/Gameplay.unity";

        private static int retries;

        static PlaytestWatchMenu()
        {
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
        }

        [MenuItem("Tools/Playtest/Watch Bot")]
        public static void Watch()
        {
            if (EditorApplication.isPlaying)
            {
                StartSession();
                return;
            }

            retries = 0;
            EditorPrefs.SetBool(PrefKey, true);
            if (EditorSceneManager.GetActiveScene().path != GameplayScene)
            {
                EditorSceneManager.OpenScene(GameplayScene);
            }

            EditorApplication.isPlaying = true;
        }

        [MenuItem("Tools/Playtest/Stop Bot")]
        public static void Stop()
        {
            if (!EditorApplication.isPlaying)
            {
                EditorPrefs.SetBool(PrefKey, false);
                return;
            }

            var session = Object.FindFirstObjectByType<BotSession>();
            if (session == null)
            {
                Debug.Log("[Playtest] No bot session is running.");
                return;
            }

            session.Stop();
        }

        private static void OnPlayModeStateChanged(PlayModeStateChange state)
        {
            if (state != PlayModeStateChange.EnteredPlayMode || !EditorPrefs.GetBool(PrefKey, false))
            {
                return;
            }

            EditorPrefs.SetBool(PrefKey, false);
            retries = 0;
            EditorApplication.delayCall += StartSession;
        }

        private static void StartSession()
        {
            if (!EditorApplication.isPlaying)
            {
                return;
            }

            var player = Object.FindFirstObjectByType<PlayerRoot>();
            if (player == null)
            {
                if (retries < 30)
                {
                    retries++;
                    EditorApplication.delayCall += StartSession;
                    return;
                }

                Debug.LogError("[Playtest] PlayerCharacter was not found. Open the Gameplay scene and try Watch Bot again.");
                return;
            }

            retries = 0;
            var session = player.GetComponent<BotSession>();
            if (session == null)
            {
                session = player.gameObject.AddComponent<BotSession>();
            }

            session.Begin();
        }
    }
}
