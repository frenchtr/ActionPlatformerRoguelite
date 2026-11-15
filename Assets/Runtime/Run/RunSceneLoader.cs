using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Run
{
    public static class RunSceneLoader
    {
        public const string HubSceneName = "Hub";

        /// <summary>Persistent shell for <see cref="RunController"/> and run systems.</summary>
        public const string GameplaySceneName = "Gameplay";

        /// <summary>Legacy single-scene run bootstrap (until Gameplay is in the build).</summary>
        public const string RunSceneName = "Run";

        public static void LoadHub()
        {
            SceneManager.LoadScene(HubSceneName);
        }

        public static void LoadRun()
        {
            if (CanStreamGameplay())
            {
                SceneManager.LoadScene(ResolveGameplaySceneName());
                return;
            }

            SceneManager.LoadScene(RunSceneName);
        }

        /// <summary>
        /// Hub as the active scene with Gameplay/Run loaded additively for shared run services.
        /// </summary>
        public static void EnsureGameplayAndHub()
        {
            if (!IsSceneLoaded(HubSceneName))
            {
                SceneManager.LoadScene(HubSceneName);
            }

            EnsureGameplayLoadedAdditive();
        }

        public static async UniTask EnsureGameplayLoadedAdditive()
        {
            var gameplayName = ResolveGameplaySceneName();
            if (string.IsNullOrEmpty(gameplayName) || IsSceneLoaded(gameplayName))
            {
                return;
            }

            if (!UnityEngine.Application.CanStreamedLevelBeLoaded(gameplayName))
            {
                Debug.LogWarning($"[RunSceneLoader] Gameplay scene '{gameplayName}' is not in the build.");
                return;
            }

            await SceneManager.LoadSceneAsync(gameplayName, LoadSceneMode.Additive);
            SceneManager.SetActiveScene(SceneManager.GetSceneByName(gameplayName));
        }

        public static string ResolveGameplaySceneName()
        {
            if (UnityEngine.Application.CanStreamedLevelBeLoaded(GameplaySceneName))
            {
                return GameplaySceneName;
            }

            if (UnityEngine.Application.CanStreamedLevelBeLoaded(RunSceneName))
            {
                return RunSceneName;
            }

            return GameplaySceneName;
        }

        private static bool CanStreamGameplay()
        {
            return UnityEngine.Application.CanStreamedLevelBeLoaded(GameplaySceneName)
                   || UnityEngine.Application.CanStreamedLevelBeLoaded(RunSceneName);
        }

        private static bool IsSceneLoaded(string sceneName)
        {
            for (var i = 0; i < SceneManager.sceneCount; i++)
            {
                var scene = SceneManager.GetSceneAt(i);
                if (scene.isLoaded && scene.name == sceneName)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
