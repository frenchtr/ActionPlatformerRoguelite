using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms.Gates;
using UnityEngine;
using UnityEngine.SceneManagement;
using RoomModule = TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms.Room;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Run
{
    /// <summary>
    /// Additively loads encounter chain scenes, aligns modules, and maintains a sliding unload window.
    /// Duplicate scene names are disambiguated by the scene instance loaded from each additive load.
    /// </summary>
    public sealed class RoomSceneLoader
    {
        private readonly Dictionary<int, LoadedChunk> loadedByIndex = new();

        private struct LoadedChunk
        {
            public Scene Scene;
            public LevelModule Module;
        }

        public int LoadedCount => this.loadedByIndex.Count;

        public void RegisterExisting(int chainIndex, Scene scene, LevelModule module)
        {
            if (module == null)
            {
                throw new ArgumentNullException(nameof(module));
            }

            this.loadedByIndex[chainIndex] = new LoadedChunk
            {
                Scene = scene,
                Module = module,
            };
        }

        public bool TryGet(int chainIndex, out LevelModule module)
        {
            if (this.loadedByIndex.TryGetValue(chainIndex, out var chunk))
            {
                module = chunk.Module;
                return module != null;
            }

            module = null;
            return false;
        }

        public bool TryGetRoom(int chainIndex, out RoomModule room)
        {
            room = null;
            if (!this.TryGet(chainIndex, out var module) || module == null)
            {
                return false;
            }

            room = module.GetComponent<RoomModule>() ?? module.GetComponentInChildren<RoomModule>(true);
            return room != null;
        }

        public bool TryGetGate(int chainIndex, out Gate gate)
        {
            gate = null;
            if (!this.TryGet(chainIndex, out var module) || module == null)
            {
                return false;
            }

            gate = module.GetComponent<Gate>() ?? module.GetComponentInChildren<Gate>(true);
            return gate != null;
        }

        public async Task<LevelModule> EnsureLoadedAsync(
            int chainIndex,
            string sceneName,
            LevelModule alignToPrevious)
        {
            if (this.TryGet(chainIndex, out var existing) && existing != null)
            {
                return existing;
            }

            if (string.IsNullOrEmpty(sceneName))
            {
                Debug.LogError($"[RoomSceneLoader] Missing scene name for chain index {chainIndex}.");
                return null;
            }

            if (!UnityEngine.Application.CanStreamedLevelBeLoaded(sceneName))
            {
                Debug.LogError($"[RoomSceneLoader] Scene '{sceneName}' is not in the build settings (index {chainIndex}).");
                return null;
            }

            var sceneCountBefore = SceneManager.sceneCount;
            var loadOperation = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Additive);
            if (loadOperation == null)
            {
                Debug.LogError($"[RoomSceneLoader] Failed to start load for '{sceneName}'.");
                return null;
            }

            await AwaitAsyncOperation(loadOperation);

            if (!TryFindNewlyLoadedScene(sceneName, sceneCountBefore, out var scene))
            {
                Debug.LogError($"[RoomSceneLoader] Could not resolve scene handle for '{sceneName}' after load.");
                return null;
            }

            var module = FindLevelModuleInScene(scene);
            if (module == null)
            {
                Debug.LogError($"[RoomSceneLoader] No LevelModule in scene '{scene.name}' (index {chainIndex}).");
                return null;
            }

            if (alignToPrevious != null)
            {
                LevelModuleAlign.SnapPreviousOntoNext(module, alignToPrevious);
            }

            this.loadedByIndex[chainIndex] = new LoadedChunk
            {
                Scene = scene,
                Module = module,
            };

            Debug.Log($"[RoomSceneLoader] Loaded index={chainIndex} scene='{scene.name}' handle={scene.handle}");
            return module;
        }

        public async Task UnloadOutsideWindowAsync(int currentIndex, int keepBehind, int keepAhead)
        {
            var minIndex = Mathf.Max(0, currentIndex - keepBehind);
            var maxIndex = currentIndex + keepAhead;
            var toUnload = new List<int>();

            foreach (var index in this.loadedByIndex.Keys)
            {
                if (index < minIndex || index > maxIndex)
                {
                    toUnload.Add(index);
                }
            }

            for (var i = 0; i < toUnload.Count; i++)
            {
                await this.UnloadIndexAsync(toUnload[i]);
            }
        }

        public async Task UnloadAllAsync()
        {
            var indices = new List<int>(this.loadedByIndex.Keys);
            for (var i = 0; i < indices.Count; i++)
            {
                await this.UnloadIndexAsync(indices[i]);
            }
        }

        private async Task UnloadIndexAsync(int chainIndex)
        {
            if (!this.loadedByIndex.TryGetValue(chainIndex, out var chunk))
            {
                return;
            }

            this.loadedByIndex.Remove(chainIndex);

            if (!chunk.Scene.isLoaded)
            {
                return;
            }

            var unload = SceneManager.UnloadSceneAsync(chunk.Scene);
            if (unload != null)
            {
                await AwaitAsyncOperation(unload);
            }

            Debug.Log($"[RoomSceneLoader] Unloaded index={chainIndex} scene='{chunk.Scene.name}'");
        }

        private static bool TryFindNewlyLoadedScene(string sceneName, int sceneCountBefore, out Scene scene)
        {
            for (var i = sceneCountBefore; i < SceneManager.sceneCount; i++)
            {
                var candidate = SceneManager.GetSceneAt(i);
                if (candidate.isLoaded && candidate.name == sceneName)
                {
                    scene = candidate;
                    return true;
                }
            }

            scene = default;
            return false;
        }

        private static LevelModule FindLevelModuleInScene(Scene scene)
        {
            if (!scene.IsValid() || !scene.isLoaded)
            {
                return null;
            }

            var roots = scene.GetRootGameObjects();
            for (var i = 0; i < roots.Length; i++)
            {
                var root = roots[i];
                if (root == null)
                {
                    continue;
                }

                var module = root.GetComponent<LevelModule>();
                if (module != null)
                {
                    return module;
                }

                module = root.GetComponentInChildren<LevelModule>(true);
                if (module != null)
                {
                    return module;
                }
            }

            return null;
        }

        private static Task AwaitAsyncOperation(AsyncOperation operation)
        {
            if (operation == null)
            {
                return Task.CompletedTask;
            }

            if (operation.isDone)
            {
                return Task.CompletedTask;
            }

            var tcs = new TaskCompletionSource<bool>();
            operation.completed += _ => tcs.TrySetResult(true);
            return tcs.Task;
        }
    }
}
