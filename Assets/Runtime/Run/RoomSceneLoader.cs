using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Run
{
    /// <summary>
    /// Loads room scenes additively, aligns entrance anchors to the prior exit, and unloads rooms behind the player.
    /// </summary>
    public sealed class RoomSceneLoader
    {
        private readonly List<LoadedRoom> loadedRooms = new();

        public IReadOnlyList<LoadedRoom> LoadedRooms => this.loadedRooms;

        public RoomController CurrentRoom { get; private set; }

        public Task<RoomController> LoadNextAsync(string sceneName, RoomController previousRoom)
        {
            return this.LoadNextAsync(sceneName, previousRoom != null ? previousRoom.ExitAnchor : null);
        }

        public async Task<RoomController> LoadNextAsync(string sceneName, Transform alignEntranceToExit)
        {
            if (string.IsNullOrWhiteSpace(sceneName))
            {
                throw new ArgumentException("Scene name is required.", nameof(sceneName));
            }

            var knownHandles = new HashSet<int>();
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

            var loaded = new LoadedRoom(scene, room);
            this.loadedRooms.Add(loaded);
            this.CurrentRoom = room;
            return room;
        }

        public async Task UnloadRoomsBehindAsync(int keepTrailing = 1)
        {
            var removeCount = this.loadedRooms.Count - keepTrailing - 1;
            if (removeCount <= 0)
            {
                return;
            }

            for (var i = 0; i < removeCount; i++)
            {
                var room = this.loadedRooms[0];
                var operation = SceneManager.UnloadSceneAsync(room.Scene);
                if (operation != null)
                {
                    while (!operation.isDone)
                    {
                        await Task.Yield();
                    }
                }

                this.loadedRooms.RemoveAt(0);
            }
        }

        public async Task UnloadAllAsync()
        {
            for (var i = this.loadedRooms.Count - 1; i >= 0; i--)
            {
                var room = this.loadedRooms[i];
                if (!room.Scene.IsValid() || !room.Scene.isLoaded)
                {
                    continue;
                }

                var operation = SceneManager.UnloadSceneAsync(room.Scene);
                if (operation != null)
                {
                    while (!operation.isDone)
                    {
                        await Task.Yield();
                    }
                }
            }

            this.loadedRooms.Clear();
            this.CurrentRoom = null;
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

        private Scene FindNewlyLoadedScene(HashSet<int> knownHandles, string baseName)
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
            public LoadedRoom(Scene scene, RoomController controller)
            {
                this.Scene = scene;
                this.Controller = controller;
            }

            public Scene Scene { get; }

            public RoomController Controller { get; }
        }
    }
}
