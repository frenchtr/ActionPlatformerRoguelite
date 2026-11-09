using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Run
{
    /// <summary>
    /// Loads room scenes additively by chain index, aligns entrance anchors to the prior exit,
    /// and trims rooms outside a keep-behind / preload-ahead window (0 behind / 2 ahead at run time).
    /// </summary>
    public sealed class RoomSceneLoader
    {
        private readonly Dictionary<int, LoadedRoom> loadedByIndex = new();
        private readonly List<int> loadedOrder = new();

        public IReadOnlyList<int> LoadedIndices => this.loadedOrder;

        public int LoadedCount => this.loadedByIndex.Count;

        public RoomController CurrentRoom { get; private set; }

        public bool IsLoaded(int chainIndex) => this.loadedByIndex.ContainsKey(chainIndex);

        public bool TryGet(int chainIndex, out RoomController room)
        {
            if (this.loadedByIndex.TryGetValue(chainIndex, out var loaded))
            {
                room = loaded.Controller;
                return true;
            }

            room = null;
            return false;
        }

        public Task<RoomController> LoadNextAsync(string sceneName, RoomController previousRoom)
        {
            return this.LoadNextAsync(sceneName, previousRoom != null ? previousRoom.ExitAnchor : null);
        }

        /// <summary>
        /// Legacy single-room load that appends without a chain index. Prefer
        /// <see cref="EnsureLoadedAsync"/> for windowed preload.
        /// </summary>
        public async Task<RoomController> LoadNextAsync(string sceneName, Transform alignEntranceToExit)
        {
            var index = this.loadedOrder.Count == 0 ? 0 : this.loadedOrder[this.loadedOrder.Count - 1] + 1;
            return await this.EnsureLoadedAsync(index, sceneName, alignEntranceToExit);
        }

        public async Task<RoomController> EnsureLoadedAsync(
            int chainIndex,
            string sceneName,
            Transform alignEntranceToExit)
        {
            if (this.loadedByIndex.TryGetValue(chainIndex, out var existing))
            {
                this.CurrentRoom = existing.Controller;
                return existing.Controller;
            }

            if (string.IsNullOrWhiteSpace(sceneName))
            {
                throw new ArgumentException("Scene name is required.", nameof(sceneName));
            }

            var knownHandles = new HashSet<SceneHandle>();
            for (var i = 0; i < SceneManager.sceneCount; i++)
            {
                knownHandles.Add(SceneManager.GetSceneAt(i).handle);
            }

            var operation = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Additive);
            if (operation == null)
            {
                throw new InvalidOperationException($"Failed to start additive load for scene '{sceneName}'.");
            }

            while (!operation.isDone)
            {
                await Task.Yield();
            }

            // Prefer the newly loaded scene handle. GetSceneByName returns the first match, which
            // breaks when the same stub (e.g. HordeStub) is loaded additively more than once.
            var scene = this.FindNewlyLoadedScene(knownHandles, sceneName);
            if (!scene.IsValid() || !scene.isLoaded)
            {
                throw new InvalidOperationException($"Scene '{sceneName}' did not finish loading.");
            }

            var room = this.FindRoomController(scene);
            if (room == null)
            {
                throw new InvalidOperationException($"Scene '{sceneName}' is missing a RoomController.");
            }

            if (alignEntranceToExit != null)
            {
                AlignEntranceToExit(room, alignEntranceToExit);
            }

            var loaded = new LoadedRoom(chainIndex, scene, room);
            this.loadedByIndex[chainIndex] = loaded;
            this.InsertLoadedIndex(chainIndex);
            this.CurrentRoom = room;
            return room;
        }

        public async Task UnloadOutsideWindowAsync(int currentIndex, int keepBehind, int keepAhead)
        {
            var minKeep = currentIndex - keepBehind;
            var maxKeep = currentIndex + keepAhead;
            var toRemove = new List<int>();
            for (var i = 0; i < this.loadedOrder.Count; i++)
            {
                var index = this.loadedOrder[i];
                if (index < minKeep || index > maxKeep)
                {
                    toRemove.Add(index);
                }
            }

            for (var i = 0; i < toRemove.Count; i++)
            {
                await this.UnloadIndexAsync(toRemove[i]);
            }
        }

        public async Task UnloadRoomsBehindAsync(int keepTrailing = 1)
        {
            if (this.loadedOrder.Count == 0)
            {
                return;
            }

            var currentIndex = this.loadedOrder[this.loadedOrder.Count - 1];
            await this.UnloadOutsideWindowAsync(currentIndex, keepBehind: keepTrailing, keepAhead: 0);
        }

        public async Task UnloadAllAsync()
        {
            var indices = new List<int>(this.loadedOrder);
            for (var i = 0; i < indices.Count; i++)
            {
                await this.UnloadIndexAsync(indices[i]);
            }

            this.CurrentRoom = null;
        }

        private async Task UnloadIndexAsync(int chainIndex)
        {
            if (!this.loadedByIndex.TryGetValue(chainIndex, out var room))
            {
                return;
            }

            if (room.Scene.IsValid() && room.Scene.isLoaded)
            {
                var operation = SceneManager.UnloadSceneAsync(room.Scene);
                if (operation != null)
                {
                    while (!operation.isDone)
                    {
                        await Task.Yield();
                    }
                }
            }

            this.loadedByIndex.Remove(chainIndex);
            this.loadedOrder.Remove(chainIndex);
            if (ReferenceEquals(this.CurrentRoom, room.Controller))
            {
                this.CurrentRoom = null;
            }
        }

        private void InsertLoadedIndex(int chainIndex)
        {
            var insertAt = this.loadedOrder.Count;
            for (var i = 0; i < this.loadedOrder.Count; i++)
            {
                if (this.loadedOrder[i] > chainIndex)
                {
                    insertAt = i;
                    break;
                }
            }

            this.loadedOrder.Insert(insertAt, chainIndex);
        }

        private static void AlignEntranceToExit(RoomController next, Transform previousExit)
        {
            if (next.EntranceAnchor == null || previousExit == null)
            {
                return;
            }

            var root = next.transform.root;
            var delta = previousExit.position - next.EntranceAnchor.position;
            root.position += delta;
        }

        private RoomController FindRoomController(Scene scene)
        {
            var roots = scene.GetRootGameObjects();
            for (var i = 0; i < roots.Length; i++)
            {
                var room = roots[i].GetComponentInChildren<RoomController>(true);
                if (room != null)
                {
                    return room;
                }
            }

            return null;
        }

        private Scene FindNewlyLoadedScene(HashSet<SceneHandle> knownHandles, string baseName)
        {
            Scene newest = default;
            for (var i = 0; i < SceneManager.sceneCount; i++)
            {
                var scene = SceneManager.GetSceneAt(i);
                if (!scene.isLoaded || knownHandles.Contains(scene.handle))
                {
                    continue;
                }

                if (scene.name == baseName || scene.name.StartsWith(baseName + " ", StringComparison.Ordinal))
                {
                    newest = scene;
                }
            }

            if (newest.IsValid())
            {
                return newest;
            }

            // Fallback: last loaded scene matching the name.
            for (var i = 0; i < SceneManager.sceneCount; i++)
            {
                var scene = SceneManager.GetSceneAt(i);
                if (!scene.isLoaded)
                {
                    continue;
                }

                if (scene.name == baseName || scene.name.StartsWith(baseName + " ", StringComparison.Ordinal))
                {
                    newest = scene;
                }
            }

            return newest;
        }

        public readonly struct LoadedRoom
        {
            public LoadedRoom(int chainIndex, Scene scene, RoomController controller)
            {
                this.ChainIndex = chainIndex;
                this.Scene = scene;
                this.Controller = controller;
            }

            public int ChainIndex { get; }

            public Scene Scene { get; }

            public RoomController Controller { get; }
        }
    }
}
