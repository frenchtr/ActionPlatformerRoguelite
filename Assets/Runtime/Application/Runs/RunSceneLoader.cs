using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TravisRFrench.ActionPlatformerRoguelite.Application.Runs
{
    /// <summary>
    /// Scene boot helpers. <see cref="GameplaySceneName"/> is the process entry;
    /// Hub and encounter modules load additively under that shell.
    /// </summary>
    public static class RunSceneLoader
    {
        public const string HubSceneName = "Hub";

        /// <summary>Persistent shell for <see cref="RunController"/> and run systems.</summary>
        public const string GameplaySceneName = "Gameplay";

        /// <summary>Legacy single-scene run bootstrap (until Gameplay is in the build).</summary>
        public const string RunSceneName = "Run";

        public static void LoadHub()
        {
            LoadHubAsync().Forget();
        }

        /// <summary>
        /// Returns to a clean Hub under the living Gameplay shell.
        /// Unloads the Hub scene if present, then loads Hub additively.
        /// Does not destroy Gameplay.
        /// </summary>
        public static async UniTask LoadHubAsync()
        {
            await EnsureGameplayPresentAsync();

            if (IsSceneLoaded(HubSceneName))
            {
                var hub = SceneManager.GetSceneByName(HubSceneName);
                if (hub.IsValid() && hub.isLoaded)
                {
                    var unload = SceneManager.UnloadSceneAsync(hub);
                    if (unload != null)
                    {
                        while (!unload.isDone)
                        {
                            await UniTask.Yield();
                        }
                    }
                }
            }

            await EnsureHubLoadedAdditive();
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
        /// Ensures Gameplay is the resident shell and Hub is loaded additively under it.
        /// Preferred entry: start on Gameplay, then call this (or only <see cref="EnsureHubLoadedAdditive"/>).
        /// </summary>
        public static async UniTask EnsureGameplayAndHubAsync()
        {
            await EnsureGameplayPresentAsync();
            await EnsureHubLoadedAdditive();
        }

        /// <summary>
        /// Loads Hub additively when missing. Keeps Gameplay as the active scene.
        /// </summary>
        public static async UniTask EnsureHubLoadedAdditive()
        {
            if (IsSceneLoaded(HubSceneName))
            {
                return;
            }

            if (!UnityEngine.Application.CanStreamedLevelBeLoaded(HubSceneName))
            {
                Debug.LogError($"[RunSceneLoader] Hub scene '{HubSceneName}' is not in the build settings.");
                return;
            }

            var load = SceneManager.LoadSceneAsync(HubSceneName, LoadSceneMode.Additive);
            if (load == null)
            {
                Debug.LogError("[RunSceneLoader] Failed to start additive Hub load.");
                return;
            }

            while (!load.isDone)
            {
                await UniTask.Yield();
            }

            // Keep Gameplay as the active scene for shell services.
            var gameplayName = ResolveGameplaySceneName();
            if (!string.IsNullOrEmpty(gameplayName) && IsSceneLoaded(gameplayName))
            {
                var gameplay = SceneManager.GetSceneByName(gameplayName);
                if (gameplay.IsValid() && gameplay.isLoaded)
                {
                    SceneManager.SetActiveScene(gameplay);
                }
            }

            Debug.Log("[RunSceneLoader] Hub loaded additively under Gameplay.");
        }

        /// <summary>
        /// Unloads Hub and every generated encounter scene, leaving the Gameplay or Run shell.
        /// </summary>
        public static async UniTask UnloadGeneratedRunScenesAsync()
        {
            var shell = ResolveGameplaySceneName();
            var pending = new List<AsyncOperation>();
            for (var i = SceneManager.sceneCount - 1; i >= 0; i--)
            {
                var scene = SceneManager.GetSceneAt(i);
                if (!scene.IsValid() || !RunSceneRetention.ShouldUnloadOnRunReset(scene.name, shell))
                {
                    continue;
                }

                // Also cancel a module whose additive load has not flipped isLoaded yet.
                var unload = SceneManager.UnloadSceneAsync(scene);
                if (unload != null)
                {
                    pending.Add(unload);
                }
            }

            for (var i = 0; i < pending.Count; i++)
            {
                while (!pending[i].isDone)
                {
                    await UniTask.Yield();
                }
            }
        }

        /// <summary>
        /// Ensures the Gameplay (or legacy Run) shell is loaded. Prefer starting Play on Gameplay;
        /// this only recovers if something else is the single scene.
        /// </summary>
        public static async UniTask EnsureGameplayPresentAsync()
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

            // If only Hub (or something else) is loaded, bounce to Gameplay Single then Hub additive.
            await LoadSceneSingleAsync(gameplayName);
            await EnsureHubLoadedAdditive();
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

        private static async UniTask LoadSceneSingleAsync(string sceneName)
        {
            var load = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single);
            if (load == null)
            {
                SceneManager.LoadScene(sceneName, LoadSceneMode.Single);
                return;
            }

            while (!load.isDone)
            {
                await UniTask.Yield();
            }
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
