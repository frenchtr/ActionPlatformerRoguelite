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
        private LoadedChunk? hubWestPlug;
        private LoadedChunk? hubEastPlug;
        private int hubEastPlugHubIndex = -1;

        private struct LoadedChunk
        {
            public Scene Scene;
            public LevelModule Module;
        }

        public int LoadedCount =>
            this.loadedByIndex.Count
            + (this.hubWestPlug.HasValue ? 1 : 0)
            + (this.hubEastPlug.HasValue ? 1 : 0);

        public bool HasHubWestPlug => this.hubWestPlug.HasValue;

        public bool HasHubEastPlug => this.hubEastPlug.HasValue;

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

            var module = await this.LoadAndFindModuleAsync(sceneName, $"index {chainIndex}");
            if (module == null)
            {
                // #region agent log
                try { System.IO.File.AppendAllText("/opt/cursor/logs/debug.log", "{\"hypothesisId\":\"A\",\"location\":\"RoomSceneLoader.cs:EnsureLoadedAsync\",\"message\":\"LoadAndFindModuleAsync returned null\",\"data\":{\"chainIndex\":" + chainIndex + ",\"sceneName\":\"" + sceneName + "\"},\"timestamp\":" + System.DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + "}\n"); } catch { }
                // #endregion
                return null;
            }

            var posBefore = module.transform.position;
            var prevNull = module.PreviousCoupler == null;
            var alignNextNull = alignToPrevious == null || alignToPrevious.NextCoupler == null;
            if (alignToPrevious != null)
            {
                LevelModuleAlign.SnapPreviousOntoNext(module, alignToPrevious);
            }

            this.loadedByIndex[chainIndex] = new LoadedChunk
            {
                Scene = module.gameObject.scene,
                Module = module,
            };

            // #region agent log
            try { System.IO.File.AppendAllText("/opt/cursor/logs/debug.log", "{\"hypothesisId\":\"C\",\"location\":\"RoomSceneLoader.cs:EnsureLoadedAsync\",\"message\":\"loaded and aligned\",\"data\":{\"chainIndex\":" + chainIndex + ",\"sceneName\":\"" + sceneName + "\",\"handle\":\"" + module.gameObject.scene.handle.ToString() + "\",\"posBefore\":\"" + posBefore.ToString("F2") + "\",\"posAfter\":\"" + module.transform.position.ToString("F2") + "\",\"prevCouplerNull\":" + prevNull.ToString().ToLower() + ",\"alignNextNull\":" + alignNextNull.ToString().ToLower() + ",\"alignToScene\":\"" + (alignToPrevious != null ? alignToPrevious.gameObject.scene.name : "") + "\",\"alignToPos\":\"" + (alignToPrevious != null ? alignToPrevious.transform.position.ToString("F2") : "n/a") + "\"},\"timestamp\":" + System.DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + "}\n"); } catch { }
            // #endregion

            Debug.Log($"[RoomSceneLoader] Loaded index={chainIndex} scene='{module.gameObject.scene.name}' handle={module.gameObject.scene.handle}");
            return module;
        }

        /// <summary>
        /// Loads a Gate (or other module) west of the start Hub: moving.next onto hub.previous.
        /// Not part of the encounter chain index map; unloaded when the start Hub leaves the window.
        /// </summary>
        public async Task<LevelModule> EnsureHubWestPlugAsync(string sceneName, LevelModule hub)
        {
            if (this.hubWestPlug.HasValue && this.hubWestPlug.Value.Module != null)
            {
                return this.hubWestPlug.Value.Module;
            }

            if (hub == null)
            {
                Debug.LogError("[RoomSceneLoader] Cannot snap hub west plug — hub LevelModule is null.");
                return null;
            }

            var module = await this.LoadAndFindModuleAsync(sceneName, "hub west plug");
            if (module == null)
            {
                return null;
            }

            LevelModuleAlign.SnapNextOntoPrevious(module, hub);

            this.hubWestPlug = new LoadedChunk
            {
                Scene = module.gameObject.scene,
                Module = module,
            };

            Debug.Log(
                $"[RoomSceneLoader] Loaded hub west plug scene='{module.gameObject.scene.name}' " +
                $"handle={module.gameObject.scene.handle} at {module.transform.position}");
            return module;
        }

        /// <summary>
        /// Loads a Gate (or other module) east of a Hub: moving.previous onto hub.next.
        /// Used for the trailing Hub walkout so the right exit is not an open gap.
        /// Not part of the encounter chain index map; unloaded when that Hub leaves the window.
        /// </summary>
        public async Task<LevelModule> EnsureHubEastPlugAsync(string sceneName, LevelModule hub, int hubChainIndex)
        {
            if (this.hubEastPlug.HasValue
                && this.hubEastPlug.Value.Module != null
                && this.hubEastPlugHubIndex == hubChainIndex)
            {
                return this.hubEastPlug.Value.Module;
            }

            if (hub == null)
            {
                Debug.LogError("[RoomSceneLoader] Cannot snap hub east plug — hub LevelModule is null.");
                return null;
            }

            if (this.hubEastPlug.HasValue)
            {
                await this.UnloadHubEastPlugAsync();
            }

            var module = await this.LoadAndFindModuleAsync(sceneName, "hub east plug");
            if (module == null)
            {
                return null;
            }

            LevelModuleAlign.SnapPreviousOntoNext(module, hub);

            // Visual seal only — do not let the player walk through into empty space.
            // The real next-run Gate is loaded when the trailing Hub re-anchors.
            this.SealHubEastPlug(module);

            this.hubEastPlugHubIndex = hubChainIndex;
            this.hubEastPlug = new LoadedChunk
            {
                Scene = module.gameObject.scene,
                Module = module,
            };

            Debug.Log(
                $"[RoomSceneLoader] Loaded hub east plug scene='{module.gameObject.scene.name}' " +
                $"handle={module.gameObject.scene.handle} at {module.transform.position} for hub index={hubChainIndex}");
            return module;
        }

        private void SealHubEastPlug(LevelModule plug)
        {
            if (plug == null)
            {
                return;
            }

            var gate = plug.GetComponent<Gate>() ?? plug.GetComponentInChildren<Gate>(true);
            if (gate != null)
            {
                gate.SetThroatArmed(false);
                if (gate.ThroatTrigger != null)
                {
                    var throatCollider = gate.ThroatTrigger.GetComponent<Collider>();
                    if (throatCollider != null)
                    {
                        throatCollider.enabled = false;
                    }
                }
            }

            // Block the far (east) coupler so the plug is a dead-end until re-anchor replaces it.
            if (plug.NextCoupler != null)
            {
                var blocker = plug.NextCoupler.GetComponent<Collider>();
                if (blocker == null)
                {
                    var box = plug.NextCoupler.gameObject.AddComponent<BoxCollider>();
                    box.size = new Vector3(2f, 20f, 20f);
                    box.center = Vector3.zero;
                    box.isTrigger = false;
                }
                else
                {
                    blocker.enabled = true;
                    blocker.isTrigger = false;
                }
            }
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

            // #region agent log
            try { var _keep = new System.Text.StringBuilder(); foreach (var _k in this.loadedByIndex.Keys) { if (_keep.Length > 0) _keep.Append(','); _keep.Append(_k); } var _unload = string.Join(",", toUnload); System.IO.File.AppendAllText("/opt/cursor/logs/debug.log", "{\"hypothesisId\":\"E\",\"location\":\"RoomSceneLoader.cs:UnloadOutsideWindowAsync\",\"message\":\"unload window\",\"data\":{\"currentIndex\":" + currentIndex + ",\"minIndex\":" + minIndex + ",\"maxIndex\":" + maxIndex + ",\"loadedBefore\":\"" + _keep + "\",\"toUnload\":\"" + _unload + "\",\"unloadsIndex5\":" + toUnload.Contains(5).ToString().ToLower() + "},\"timestamp\":" + System.DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + "}\n"); } catch { }
            // #endregion

            for (var i = 0; i < toUnload.Count; i++)
            {
                await this.UnloadIndexAsync(toUnload[i]);
            }

            // West hub plug only makes sense while the start Hub is still in the window.
            if (minIndex > 0)
            {
                await this.UnloadHubWestPlugAsync();
            }

            // East hub plug only makes sense while its Hub is still in the window.
            if (this.hubEastPlugHubIndex >= 0
                && (this.hubEastPlugHubIndex < minIndex || this.hubEastPlugHubIndex > maxIndex))
            {
                await this.UnloadHubEastPlugAsync();
            }
        }

        public async Task UnloadAllAsync()
        {
            var indices = new List<int>(this.loadedByIndex.Keys);
            for (var i = 0; i < indices.Count; i++)
            {
                await this.UnloadIndexAsync(indices[i]);
            }

            await this.UnloadHubWestPlugAsync();
            await this.UnloadHubEastPlugAsync();
        }

        /// <summary>
        /// Unloads every chain module and hub plug except <paramref name="keepModule"/>,
        /// then registers that module at chain index 0 for the next loop.
        /// </summary>
        public async Task ReanchorKeepingModuleAsStartAsync(LevelModule keepModule)
        {
            if (keepModule == null)
            {
                throw new ArgumentNullException(nameof(keepModule));
            }

            await this.UnloadHubWestPlugAsync();
            await this.UnloadHubEastPlugAsync();

            var toUnload = new List<int>();
            var keepIndex = -1;
            foreach (var pair in this.loadedByIndex)
            {
                if (ReferenceEquals(pair.Value.Module, keepModule))
                {
                    keepIndex = pair.Key;
                }
                else
                {
                    toUnload.Add(pair.Key);
                }
            }

            for (var i = 0; i < toUnload.Count; i++)
            {
                await this.UnloadIndexAsync(toUnload[i]);
            }

            if (keepIndex < 0)
            {
                this.RegisterExisting(0, keepModule.gameObject.scene, keepModule);
                return;
            }

            if (keepIndex == 0)
            {
                return;
            }

            var chunk = this.loadedByIndex[keepIndex];
            this.loadedByIndex.Remove(keepIndex);
            this.loadedByIndex[0] = chunk;
        }

        private async Task UnloadHubWestPlugAsync()
        {
            if (!this.hubWestPlug.HasValue)
            {
                return;
            }

            var chunk = this.hubWestPlug.Value;
            this.hubWestPlug = null;

            if (!chunk.Scene.isLoaded)
            {
                return;
            }

            var unload = SceneManager.UnloadSceneAsync(chunk.Scene);
            if (unload != null)
            {
                await AwaitAsyncOperation(unload);
            }

            Debug.Log($"[RoomSceneLoader] Unloaded hub west plug scene='{chunk.Scene.name}'");
        }

        private async Task UnloadHubEastPlugAsync()
        {
            if (!this.hubEastPlug.HasValue)
            {
                return;
            }

            var chunk = this.hubEastPlug.Value;
            this.hubEastPlug = null;
            this.hubEastPlugHubIndex = -1;

            if (!chunk.Scene.isLoaded)
            {
                return;
            }

            var unload = SceneManager.UnloadSceneAsync(chunk.Scene);
            if (unload != null)
            {
                await AwaitAsyncOperation(unload);
            }

            Debug.Log($"[RoomSceneLoader] Unloaded hub east plug scene='{chunk.Scene.name}'");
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

        private async Task<LevelModule> LoadAndFindModuleAsync(string sceneName, string contextLabel)
        {
            if (string.IsNullOrEmpty(sceneName))
            {
                Debug.LogError($"[RoomSceneLoader] Missing scene name for {contextLabel}.");
                // #region agent log
                try { System.IO.File.AppendAllText("/opt/cursor/logs/debug.log", "{\"hypothesisId\":\"A\",\"location\":\"RoomSceneLoader.cs:LoadAndFindModuleAsync\",\"message\":\"missing scene name\",\"data\":{\"context\":\"" + contextLabel + "\"},\"timestamp\":" + System.DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + "}\n"); } catch { }
                // #endregion
                return null;
            }

            if (!UnityEngine.Application.CanStreamedLevelBeLoaded(sceneName))
            {
                Debug.LogError($"[RoomSceneLoader] Scene '{sceneName}' is not in the build settings ({contextLabel}).");
                // #region agent log
                try { System.IO.File.AppendAllText("/opt/cursor/logs/debug.log", "{\"hypothesisId\":\"A\",\"location\":\"RoomSceneLoader.cs:LoadAndFindModuleAsync\",\"message\":\"not in build settings\",\"data\":{\"sceneName\":\"" + sceneName + "\",\"context\":\"" + contextLabel + "\"},\"timestamp\":" + System.DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + "}\n"); } catch { }
                // #endregion
                return null;
            }

            var sceneCountBefore = SceneManager.sceneCount;
            var gateCountBefore = 0;
            for (var gi = 0; gi < SceneManager.sceneCount; gi++)
            {
                var gs = SceneManager.GetSceneAt(gi);
                if (gs.isLoaded && gs.name == sceneName)
                {
                    gateCountBefore++;
                }
            }

            var loadOperation = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Additive);
            if (loadOperation == null)
            {
                Debug.LogError($"[RoomSceneLoader] Failed to start load for '{sceneName}' ({contextLabel}).");
                // #region agent log
                try { System.IO.File.AppendAllText("/opt/cursor/logs/debug.log", "{\"hypothesisId\":\"A\",\"location\":\"RoomSceneLoader.cs:LoadAndFindModuleAsync\",\"message\":\"LoadSceneAsync null\",\"data\":{\"sceneName\":\"" + sceneName + "\",\"context\":\"" + contextLabel + "\"},\"timestamp\":" + System.DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + "}\n"); } catch { }
                // #endregion
                return null;
            }

            await AwaitAsyncOperation(loadOperation);

            if (!TryFindNewlyLoadedScene(sceneName, sceneCountBefore, out var scene))
            {
                Debug.LogError($"[RoomSceneLoader] Could not resolve scene handle for '{sceneName}' after load ({contextLabel}).");
                // #region agent log
                try { var _names = new System.Text.StringBuilder(); for (var _si = 0; _si < SceneManager.sceneCount; _si++) { var _s = SceneManager.GetSceneAt(_si); if (_names.Length > 0) _names.Append(','); _names.Append(_s.name).Append('#').Append(_s.handle.ToString()); } System.IO.File.AppendAllText("/opt/cursor/logs/debug.log", "{\"hypothesisId\":\"A\",\"location\":\"RoomSceneLoader.cs:LoadAndFindModuleAsync\",\"message\":\"scene handle resolve failed\",\"data\":{\"sceneName\":\"" + sceneName + "\",\"context\":\"" + contextLabel + "\",\"sceneCountBefore\":" + sceneCountBefore + ",\"sceneCountAfter\":" + SceneManager.sceneCount + ",\"sameNameBefore\":" + gateCountBefore + ",\"scenes\":\"" + _names + "\"},\"timestamp\":" + System.DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + "}\n"); } catch { }
                // #endregion
                return null;
            }

            var module = FindLevelModuleInScene(scene);
            if (module == null)
            {
                Debug.LogError($"[RoomSceneLoader] No LevelModule in scene '{scene.name}' ({contextLabel}).");
                // #region agent log
                try { System.IO.File.AppendAllText("/opt/cursor/logs/debug.log", "{\"hypothesisId\":\"C\",\"location\":\"RoomSceneLoader.cs:LoadAndFindModuleAsync\",\"message\":\"LevelModule missing\",\"data\":{\"sceneName\":\"" + scene.name + "\",\"handle\":\"" + scene.handle.ToString() + "\",\"context\":\"" + contextLabel + "\"},\"timestamp\":" + System.DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + "}\n"); } catch { }
                // #endregion
                return null;
            }

            // #region agent log
            try { System.IO.File.AppendAllText("/opt/cursor/logs/debug.log", "{\"hypothesisId\":\"A\",\"location\":\"RoomSceneLoader.cs:LoadAndFindModuleAsync\",\"message\":\"scene resolved\",\"data\":{\"sceneName\":\"" + sceneName + "\",\"context\":\"" + contextLabel + "\",\"handle\":\"" + scene.handle.ToString() + "\",\"sameNameBefore\":" + gateCountBefore + ",\"sceneCountBefore\":" + sceneCountBefore + ",\"sceneCountAfter\":" + SceneManager.sceneCount + ",\"prevCouplerNull\":" + (module.PreviousCoupler == null).ToString().ToLower() + ",\"nextCouplerNull\":" + (module.NextCoupler == null).ToString().ToLower() + "},\"timestamp\":" + System.DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + "}\n"); } catch { }
            // #endregion

            return module;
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
