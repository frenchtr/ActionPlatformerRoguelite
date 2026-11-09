using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms.Gates;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Run
{
    /// <summary>
    /// Additive-loads room/gate class scenes, spawns kitbash prefabs into <see cref="ClassSceneHost"/>,
    /// aligns modules via couplers, and trims outside a keep-behind / preload-ahead window.
    /// </summary>
    public sealed class RoomSceneLoader
    {
        private readonly Dictionary<int, LoadedRoom> roomsByIndex = new();
        private readonly Dictionary<int, LoadedGate> gatesAfterRoom = new();
        private readonly List<int> loadedRoomOrder = new();
        private readonly List<int> loadedGateOrder = new();

        public IReadOnlyList<int> LoadedRoomIndices => this.loadedRoomOrder;

        public bool IsRoomLoaded(int roomIndex) => this.roomsByIndex.ContainsKey(roomIndex);

        public bool IsGateLoaded(int afterRoomIndex) => this.gatesAfterRoom.ContainsKey(afterRoomIndex);

        public bool TryGetRoom(int roomIndex, out Room room)
        {
            if (this.roomsByIndex.TryGetValue(roomIndex, out var loaded))
            {
                room = loaded.Room;
                return room != null;
            }

            room = null;
            return false;
        }

        public bool TryGetGate(int afterRoomIndex, out Gate gate)
        {
            if (this.gatesAfterRoom.TryGetValue(afterRoomIndex, out var loaded))
            {
                gate = loaded.Gate;
                return gate != null;
            }

            gate = null;
            return false;
        }

        public async Task<Room> EnsureRoomLoadedAsync(
            int roomIndex,
            string sceneName,
            GameObject roomPrefab,
            RoomType roomType,
            LevelModule alignPreviousTo)
        {
            if (this.roomsByIndex.TryGetValue(roomIndex, out var existing))
            {
                return existing.Room;
            }

            var scene = await this.LoadAdditiveSceneAsync(sceneName);
            var host = FindHost(scene);
            var instance = SpawnPrefab(roomPrefab, host);
            var room = instance != null
                ? instance.GetComponent<Room>() ?? instance.GetComponentInChildren<Room>(true)
                : FindInScene<Room>(scene);
            var module = room != null
                ? room.LevelModule ?? room.GetComponent<LevelModule>()
                : FindInScene<LevelModule>(scene);

            if (room == null)
            {
                throw new InvalidOperationException(
                    $"Class scene '{sceneName}' has no Room after prefab spawn.");
            }

            room.Configure(roomType, $"{roomType}_{roomIndex}");

            // Place so this room's previous coupler sits on the prior module's next coupler.
            // Afterwards, Coupler.GetNearestOtherCoupler resolves the cross-scene neighbour.
            if (alignPreviousTo != null && module != null)
            {
                LevelModuleAlign.SnapPreviousOntoNext(module, alignPreviousTo);
            }

            this.roomsByIndex[roomIndex] = new LoadedRoom(roomIndex, scene, room, module);
            InsertSorted(this.loadedRoomOrder, roomIndex);
            return room;
        }

        public async Task<Gate> EnsureGateLoadedAsync(
            int afterRoomIndex,
            string sceneName,
            GameObject gatePrefab,
            LevelModule alignPreviousTo)
        {
            if (this.gatesAfterRoom.TryGetValue(afterRoomIndex, out var existing))
            {
                return existing.Gate;
            }

            var scene = await this.LoadAdditiveSceneAsync(sceneName);
            var host = FindHost(scene);
            var instance = SpawnPrefab(gatePrefab, host);
            var gate = instance != null
                ? instance.GetComponent<Gate>() ?? instance.GetComponentInChildren<Gate>(true)
                : FindInScene<Gate>(scene);
            var module = gate != null
                ? gate.LevelModule ?? gate.GetComponent<LevelModule>()
                : FindInScene<LevelModule>(scene);

            if (gate == null)
            {
                // Prefab may only have LevelModule; add thin Gate coordinator at runtime.
                if (instance != null)
                {
                    gate = instance.GetComponent<Gate>();
                    if (gate == null)
                    {
                        gate = instance.AddComponent<Gate>();
                    }
                }
            }

            if (gate == null)
            {
                throw new InvalidOperationException(
                    $"Gate class scene '{sceneName}' has no Gate after prefab spawn.");
            }

            if (alignPreviousTo != null && module != null)
            {
                LevelModuleAlign.SnapPreviousOntoNext(module, alignPreviousTo);
            }

            this.gatesAfterRoom[afterRoomIndex] = new LoadedGate(afterRoomIndex, scene, gate, module);
            InsertSorted(this.loadedGateOrder, afterRoomIndex);
            return gate;
        }

        public async Task UnloadOutsideWindowAsync(int currentRoomIndex, int keepBehind, int keepAhead)
        {
            var minKeep = currentRoomIndex - keepBehind;
            var maxKeep = currentRoomIndex + keepAhead;

            var roomsToRemove = new List<int>();
            foreach (var index in this.loadedRoomOrder)
            {
                if (index < minKeep || index > maxKeep)
                {
                    roomsToRemove.Add(index);
                }
            }

            for (var i = 0; i < roomsToRemove.Count; i++)
            {
                await this.UnloadRoomAsync(roomsToRemove[i]);
            }

            var gatesToRemove = new List<int>();
            foreach (var afterIndex in this.loadedGateOrder)
            {
                // Gate after room N sits between N and N+1. With KeepBehind=0, drop the gate
                // just crossed (afterIndex < current) once it has been permanently locked.
                if (afterIndex < minKeep || afterIndex > maxKeep)
                {
                    gatesToRemove.Add(afterIndex);
                }
            }

            for (var i = 0; i < gatesToRemove.Count; i++)
            {
                await this.UnloadGateAsync(gatesToRemove[i]);
            }
        }

        public async Task UnloadAllAsync()
        {
            var rooms = new List<int>(this.loadedRoomOrder);
            for (var i = 0; i < rooms.Count; i++)
            {
                await this.UnloadRoomAsync(rooms[i]);
            }

            var gates = new List<int>(this.loadedGateOrder);
            for (var i = 0; i < gates.Count; i++)
            {
                await this.UnloadGateAsync(gates[i]);
            }
        }

        private async Task UnloadRoomAsync(int roomIndex)
        {
            if (!this.roomsByIndex.TryGetValue(roomIndex, out var loaded))
            {
                return;
            }

            await UnloadSceneAsync(loaded.Scene);
            this.roomsByIndex.Remove(roomIndex);
            this.loadedRoomOrder.Remove(roomIndex);
        }

        private async Task UnloadGateAsync(int afterRoomIndex)
        {
            if (!this.gatesAfterRoom.TryGetValue(afterRoomIndex, out var loaded))
            {
                return;
            }

            await UnloadSceneAsync(loaded.Scene);
            this.gatesAfterRoom.Remove(afterRoomIndex);
            this.loadedGateOrder.Remove(afterRoomIndex);
        }

        private async Task<Scene> LoadAdditiveSceneAsync(string sceneName)
        {
            if (string.IsNullOrWhiteSpace(sceneName))
            {
                throw new ArgumentException("Scene name is required.", nameof(sceneName));
            }

            var knownHandles = new HashSet<ulong>();
            for (var i = 0; i < SceneManager.sceneCount; i++)
            {
                knownHandles.Add(SceneManager.GetSceneAt(i).handle.GetRawData());
            }

            var operation = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Additive);
            if (operation == null)
            {
                throw new InvalidOperationException($"Failed to start additive load for '{sceneName}'.");
            }

            while (!operation.isDone)
            {
                await Task.Yield();
            }

            var scene = FindNewlyLoadedScene(knownHandles, sceneName);
            if (!scene.IsValid() || !scene.isLoaded)
            {
                throw new InvalidOperationException($"Scene '{sceneName}' did not finish loading.");
            }

            return scene;
        }

        private static async Task UnloadSceneAsync(Scene scene)
        {
            if (!scene.IsValid() || !scene.isLoaded)
            {
                return;
            }

            var operation = SceneManager.UnloadSceneAsync(scene);
            if (operation == null)
            {
                return;
            }

            while (!operation.isDone)
            {
                await Task.Yield();
            }
        }

        private static GameObject SpawnPrefab(GameObject prefab, ClassSceneHost host)
        {
            if (prefab == null)
            {
                return null;
            }

            var parent = host != null ? host.SpawnRoot : null;
            return parent != null
                ? UnityEngine.Object.Instantiate(prefab, parent)
                : UnityEngine.Object.Instantiate(prefab);
        }

        private static ClassSceneHost FindHost(Scene scene)
        {
            return FindInScene<ClassSceneHost>(scene);
        }

        private static T FindInScene<T>(Scene scene) where T : Component
        {
            var roots = scene.GetRootGameObjects();
            for (var i = 0; i < roots.Length; i++)
            {
                var found = roots[i].GetComponentInChildren<T>(true);
                if (found != null)
                {
                    return found;
                }
            }

            return null;
        }

        private static void InsertSorted(List<int> order, int index)
        {
            var insertAt = order.Count;
            for (var i = 0; i < order.Count; i++)
            {
                if (order[i] > index)
                {
                    insertAt = i;
                    break;
                }
            }

            order.Insert(insertAt, index);
        }

        private static Scene FindNewlyLoadedScene(HashSet<ulong> knownHandles, string baseName)
        {
            Scene newest = default;
            for (var i = 0; i < SceneManager.sceneCount; i++)
            {
                var scene = SceneManager.GetSceneAt(i);
                if (!scene.isLoaded || knownHandles.Contains(scene.handle.GetRawData()))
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

        private readonly struct LoadedRoom
        {
            public LoadedRoom(int roomIndex, Scene scene, Room room, LevelModule module)
            {
                this.RoomIndex = roomIndex;
                this.Scene = scene;
                this.Room = room;
                this.Module = module;
            }

            public int RoomIndex { get; }
            public Scene Scene { get; }
            public Room Room { get; }
            public LevelModule Module { get; }
        }

        private readonly struct LoadedGate
        {
            public LoadedGate(int afterRoomIndex, Scene scene, Gate gate, LevelModule module)
            {
                this.AfterRoomIndex = afterRoomIndex;
                this.Scene = scene;
                this.Gate = gate;
                this.Module = module;
            }

            public int AfterRoomIndex { get; }
            public Scene Scene { get; }
            public Gate Gate { get; }
            public LevelModule Module { get; }
        }
    }
}
