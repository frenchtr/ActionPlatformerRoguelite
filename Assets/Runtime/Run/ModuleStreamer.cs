using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using KinematicCharacterController;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Event;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms.Gates;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Shop;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.SceneManagement;
using RoomModule = TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms.Room;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Run
{
    /// <summary>
    /// Additively loads encounter chain scenes, snaps + links modules, maintains Caps and a sliding window,
    /// and recenters the Hub to world origin after re-anchor.
    /// </summary>
    public sealed class ModuleStreamer
    {
        private readonly Dictionary<int, LoadedChunk> loadedByIndex = new();
        private readonly Dictionary<string, LoadedChunk> branchCandidates = new();
        private readonly HashSet<int> suspendedChainIndices = new();
        private LoadedChunk? westCap;
        private LoadedChunk? eastCap;
        private int eastCapHubIndex = -1;
        private int activeLoads;

        private struct LoadedChunk
        {
            public Scene Scene;
            public LevelModule Module;
        }

        public int LoadedCount =>
            this.loadedByIndex.Count
            + (this.westCap.HasValue ? 1 : 0)
            + (this.eastCap.HasValue ? 1 : 0);

        public bool HasWestCap => this.westCap.HasValue && this.westCap.Value.Module != null;

        public bool HasEastCap => this.eastCap.HasValue && this.eastCap.Value.Module != null;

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

        /// <summary>Finds the chain index currently holding <paramref name="module"/>, if any.</summary>
        public bool TryFindIndex(LevelModule module, out int chainIndex)
        {
            chainIndex = -1;
            if (module == null)
            {
                return false;
            }

            foreach (var pair in this.loadedByIndex)
            {
                if (pair.Value.Module == module)
                {
                    chainIndex = pair.Key;
                    return true;
                }
            }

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

        /// <summary>
        /// Blocks additive load of a chain index until <see cref="ClearChainIndexSuspend"/> —
        /// used while Crossroads candidates occupy the next combat slot off-chain.
        /// </summary>
        public void SuspendChainIndex(int chainIndex)
        {
            this.suspendedChainIndices.Add(chainIndex);
        }

        public void ClearChainIndexSuspend(int chainIndex)
        {
            this.suspendedChainIndices.Remove(chainIndex);
        }

        public bool IsChainIndexSuspended(int chainIndex) =>
            this.suspendedChainIndices.Contains(chainIndex);

        /// <summary>
        /// False when the slot is owned by a Crossroads slate, or the player is already inside it.
        /// An unloaded slot can still be retargeted; preload will pick up the new scene.
        /// </summary>
        public bool CanReplaceLoaded(int chainIndex)
        {
            if (this.IsChainIndexSuspended(chainIndex))
            {
                return false;
            }

            if (!this.TryGetRoom(chainIndex, out var room) || room == null)
            {
                return true;
            }

            return !room.IsPlayerInside();
        }

        /// <summary>
        /// Unloads a chain module and loads <paramref name="sceneName"/> in its place,
        /// snapped onto the previous module. Shifts anything already linked further east
        /// by the same delta so the chain does not gap. No-ops when the index is not loaded.
        /// </summary>
        public async Task ReplaceLoadedAsync(int chainIndex, string sceneName, Func<bool> acceptLoad = null)
        {
            if (this.IsChainIndexSuspended(chainIndex))
            {
                return;
            }

            if (!this.TryGet(chainIndex, out var existing) || existing == null)
            {
                return;
            }

            if (this.TryGetRoom(chainIndex, out var room) && room != null && room.IsPlayerInside())
            {
                Debug.Log(
                    $"[ModuleStreamer] Leaving index {chainIndex} loaded — the player is already inside.");
                return;
            }

            this.TryGet(chainIndex - 1, out var alignTo);
            this.TryGet(chainIndex + 1, out var east);

            await this.UnloadIndexAsync(chainIndex);
            if (acceptLoad != null && !acceptLoad())
            {
                return;
            }

            var loaded = await this.EnsureLoadedAsync(chainIndex, sceneName, alignTo, acceptLoad);
            if (loaded == null || east == null)
            {
                return;
            }

            var eastBefore = east.transform.position;
            LevelModuleAlign.SnapAndLinkPreviousOntoNext(east, loaded);
            var delta = east.transform.position - eastBefore;
            var further = east.LinkedNext;
            while (further != null)
            {
                LevelModuleAlign.TranslateModule(further.transform, delta, resetMotorVelocity: true);
                further = further.LinkedNext;
            }
        }

        public async Task UnloadChainIndexIfLoadedAsync(int chainIndex)
        {
            await this.UnloadIndexAsync(chainIndex);
        }

        /// <summary>
        /// Loads a branch candidate scene that is not registered in the chain window.
        /// Keyed by a stable id (e.g. "0" / "1" for the two Crossroads destinations).
        /// </summary>
        public async Task<LevelModule> LoadBranchCandidateAsync(string candidateId, string sceneName)
        {
            if (string.IsNullOrEmpty(candidateId))
            {
                throw new ArgumentException("Candidate id is required.", nameof(candidateId));
            }

            if (this.branchCandidates.TryGetValue(candidateId, out var existing) && existing.Module != null)
            {
                return existing.Module;
            }

            var module = await this.LoadAndFindModuleAsync(
                sceneName,
                $"branch candidate '{candidateId}'",
                acceptLoad: null,
                loaded =>
                {
                    // Keep dormant until promoted through a normal seam unlock.
                    var room = loaded.GetComponent<RoomModule>()
                        ?? loaded.GetComponentInChildren<RoomModule>(true);
                    if (room != null)
                    {
                        // Room starts locked; do not unlock inhabitants here.
                    }

                    loaded.ClearLinks();
                    // Park far below the play plane so staging geometry cannot intersect the chain.
                    loaded.transform.position = new Vector3(0f, -500f - (this.branchCandidates.Count * 50f), 0f);

                    this.branchCandidates[candidateId] = new LoadedChunk
                    {
                        Scene = loaded.gameObject.scene,
                        Module = loaded,
                    };
                });

            return module;
        }

        public bool TryGetBranchCandidate(string candidateId, out LevelModule module)
        {
            module = null;
            if (string.IsNullOrEmpty(candidateId)
                || !this.branchCandidates.TryGetValue(candidateId, out var chunk))
            {
                return false;
            }

            module = chunk.Module;
            return module != null;
        }

        /// <summary>
        /// Snaps a staged candidate onto the portal gate's east coupler and links adjacency.
        /// Does not register the candidate in <see cref="loadedByIndex"/>.
        /// </summary>
        public void SnapBranchCandidateToPortalEast(string candidateId, LevelModule portalGate)
        {
            if (portalGate == null
                || !this.branchCandidates.TryGetValue(candidateId, out var chunk)
                || chunk.Module == null)
            {
                return;
            }

            foreach (var pair in this.branchCandidates)
            {
                if (pair.Value.Module == null)
                {
                    continue;
                }

                pair.Value.Module.ClearLinks();
                if (pair.Key != candidateId)
                {
                    pair.Value.Module.transform.position =
                        new Vector3(0f, -500f - (pair.Key.GetHashCode() & 0xFF), 0f);
                }
            }

            LevelModuleAlign.SnapAndLinkPreviousOntoNext(chunk.Module, portalGate);
            var gate = portalGate.GetComponent<Gate>() ?? portalGate.GetComponentInChildren<Gate>(true);
            if (gate != null && gate.IsPortal && !gate.AirlockEngaged)
            {
                // East stays locked until airlock engage / commit unlocks it.
                gate.PrepareAirlock();
            }
        }

        /// <summary>
        /// Registers the winning candidate at a chain index and drops other staged candidates.
        /// </summary>
        public async Task<LevelModule> PromoteBranchCandidateAsync(
            string winningCandidateId,
            int chainIndex,
            LevelModule portalGate)
        {
            if (!this.branchCandidates.TryGetValue(winningCandidateId, out var winner)
                || winner.Module == null)
            {
                Debug.LogError(
                    $"[ModuleStreamer] Cannot promote missing branch candidate '{winningCandidateId}'.");
                return null;
            }

            // Keep the index suspended until the winner is registered so a concurrent
            // preload cannot spawn a provisional module into the same slot.
            if (this.loadedByIndex.ContainsKey(chainIndex))
            {
                await this.UnloadIndexAsync(chainIndex);
            }

            if (portalGate != null)
            {
                LevelModuleAlign.SnapAndLinkPreviousOntoNext(winner.Module, portalGate);
            }

            var room = winner.Module.GetComponent<RoomModule>()
                ?? winner.Module.GetComponentInChildren<RoomModule>(true);
            ShopRoomIds.Assign(room, chainIndex);

            this.loadedByIndex[chainIndex] = winner;
            this.branchCandidates.Remove(winningCandidateId);
            this.ClearChainIndexSuspend(chainIndex);

            await this.UnloadAllBranchCandidatesAsync();
            return winner.Module;
        }

        public async Task UnloadAllBranchCandidatesAsync()
        {
            if (this.branchCandidates.Count == 0)
            {
                return;
            }

            var ids = new List<string>(this.branchCandidates.Keys);
            for (var i = 0; i < ids.Count; i++)
            {
                var id = ids[i];
                if (!this.branchCandidates.TryGetValue(id, out var chunk))
                {
                    continue;
                }

                this.branchCandidates.Remove(id);
                await this.UnloadChunkAsync(chunk, $"branch candidate '{id}'");
            }
        }

        public async Task<LevelModule> EnsureLoadedAsync(
            int chainIndex,
            string sceneName,
            LevelModule alignToPrevious,
            Func<bool> acceptLoad = null)
        {
            if (acceptLoad != null && !acceptLoad())
            {
                return null;
            }

            if (this.TryGet(chainIndex, out var existing) && existing != null)
            {
                return existing;
            }

            if (this.suspendedChainIndices.Contains(chainIndex))
            {
                Debug.Log(
                    $"[ModuleStreamer] Skipping load of suspended chain index {chainIndex} ('{sceneName}').");
                return null;
            }

            var module = await this.LoadAndFindModuleAsync(
                sceneName,
                $"index {chainIndex}",
                acceptLoad,
                loaded =>
                {
                    var room = loaded.GetComponent<RoomModule>()
                        ?? loaded.GetComponentInChildren<RoomModule>(true);
                    ShopRoomIds.Assign(room, chainIndex);
                    EventRoomIds.Assign(room, chainIndex);

                    var posBefore = loaded.transform.position;
                    var prevNull = loaded.PreviousCoupler == null;
                    var alignNextNull = alignToPrevious == null || alignToPrevious.NextCoupler == null;
                    Vector3? anchorNext = alignToPrevious != null && alignToPrevious.NextCoupler != null
                        ? alignToPrevious.NextCoupler.Position
                        : null;
                    if (alignToPrevious != null)
                    {
                        LevelModuleAlign.SnapAndLinkPreviousOntoNext(loaded, alignToPrevious);
                    }

                    // #region agent log
                    try { System.IO.File.AppendAllText("/opt/cursor/logs/debug.log", "{\"hypothesisId\":\"H2\",\"location\":\"RoomSceneLoader.EnsureLoadedAsync\",\"message\":\"aligned\",\"data\":{\"chainIndex\":" + chainIndex + ",\"sceneName\":\"" + sceneName + "\",\"posBefore\":\"" + posBefore.ToString("F2") + "\",\"posAfter\":\"" + loaded.transform.position.ToString("F2") + "\",\"prevCouplerNull\":" + prevNull.ToString().ToLower() + ",\"alignNextNull\":" + alignNextNull.ToString().ToLower() + ",\"anchorNext\":\"" + (anchorNext.HasValue ? anchorNext.Value.ToString("F2") : "n/a") + "\",\"prevCouplerAfter\":\"" + (loaded.PreviousCoupler != null ? loaded.PreviousCoupler.Position.ToString("F2") : "null") + "\",\"nextCouplerAfter\":\"" + (loaded.NextCoupler != null ? loaded.NextCoupler.Position.ToString("F2") : "null") + "\"},\"timestamp\":" + System.DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + "}\n"); } catch { }
                    // #endregion

                    var gate = loaded.GetComponent<Gate>() ?? loaded.GetComponentInChildren<Gate>(true);
                    gate?.PrepareAirlock();

                    this.loadedByIndex[chainIndex] = new LoadedChunk
                    {
                        Scene = loaded.gameObject.scene,
                        Module = loaded,
                    };
                });
            if (module == null)
            {
                return null;
            }

            Debug.Log(
                $"[ModuleStreamer] Loaded index={chainIndex} scene='{module.gameObject.scene.name}' " +
                $"handle={module.gameObject.scene.handle}");
            return module;
        }

        /// <summary>
        /// Loads a Cap (Gate scene) west of the Hub: moving.next onto hub.previous. Throat never armed.
        /// </summary>
        public async Task<LevelModule> EnsureWestCapAsync(
            string sceneName,
            LevelModule hub,
            Func<bool> acceptLoad = null)
        {
            if (acceptLoad != null && !acceptLoad())
            {
                return null;
            }

            if (this.HasWestCap)
            {
                return this.westCap.Value.Module;
            }

            if (hub == null)
            {
                Debug.LogError("[ModuleStreamer] Cannot snap west Cap — hub LevelModule is null.");
                return null;
            }

            var module = await this.LoadAndFindModuleAsync(
                sceneName,
                "west Cap",
                acceptLoad,
                loaded =>
                {
                    LevelModuleAlign.SnapAndLinkNextOntoPrevious(loaded, hub);
                    this.ConfigureCap(loaded, blockFarEastCoupler: false);

                    this.westCap = new LoadedChunk
                    {
                        Scene = loaded.gameObject.scene,
                        Module = loaded,
                    };
                });
            if (module == null)
            {
                return null;
            }

            Debug.Log(
                $"[ModuleStreamer] Loaded west Cap scene='{module.gameObject.scene.name}' " +
                $"at {module.transform.position}");
            return module;
        }

        /// <summary>
        /// Loads a Cap east of a Hub as a dead-end seal until the real next-run Gate is linked.
        /// </summary>
        public async Task<LevelModule> EnsureEastCapAsync(
            string sceneName,
            LevelModule hub,
            int hubChainIndex,
            Func<bool> acceptLoad = null)
        {
            if (acceptLoad != null && !acceptLoad())
            {
                return null;
            }

            if (this.HasEastCap && this.eastCapHubIndex == hubChainIndex)
            {
                return this.eastCap.Value.Module;
            }

            if (hub == null)
            {
                Debug.LogError("[ModuleStreamer] Cannot snap east Cap — hub LevelModule is null.");
                return null;
            }

            if (this.eastCap.HasValue)
            {
                await this.UnloadEastCapAsync();
            }

            var module = await this.LoadAndFindModuleAsync(
                sceneName,
                "east Cap",
                acceptLoad,
                loaded =>
                {
                    LevelModuleAlign.SnapAndLinkPreviousOntoNext(loaded, hub);
                    this.ConfigureCap(loaded, blockFarEastCoupler: true);

                    this.eastCapHubIndex = hubChainIndex;
                    this.eastCap = new LoadedChunk
                    {
                        Scene = loaded.gameObject.scene,
                        Module = loaded,
                    };
                });
            if (module == null)
            {
                return null;
            }

            Debug.Log(
                $"[ModuleStreamer] Loaded east Cap scene='{module.gameObject.scene.name}' " +
                $"at {module.transform.position} for hub index={hubChainIndex}");
            return module;
        }

        public async Task UnloadIndicesAfterAsync(int keepThroughIndex)
        {
            var toUnload = new List<int>();
            foreach (var index in this.loadedByIndex.Keys)
            {
                if (index > keepThroughIndex)
                {
                    toUnload.Add(index);
                }
            }

            for (var i = 0; i < toUnload.Count; i++)
            {
                await this.UnloadIndexAsync(toUnload[i]);
            }
        }

        public async Task UnloadEastCapAsync()
        {
            if (!this.eastCap.HasValue)
            {
                return;
            }

            var chunk = this.eastCap.Value;
            this.eastCap = null;
            this.eastCapHubIndex = -1;
            await this.UnloadChunkAsync(chunk, "east Cap");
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
            try { System.IO.File.AppendAllText("/opt/cursor/logs/debug.log", "{\"hypothesisId\":\"H3\",\"location\":\"RoomSceneLoader.UnloadOutsideWindowAsync\",\"message\":\"unload plan\",\"data\":{\"currentIndex\":" + currentIndex + ",\"minIndex\":" + minIndex + ",\"maxIndex\":" + maxIndex + ",\"toUnload\":\"" + string.Join(",", toUnload) + "\",\"unloadsGate5\":" + toUnload.Contains(5).ToString().ToLower() + "},\"timestamp\":" + System.DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + "}\n"); } catch { }
            // #endregion

            for (var i = 0; i < toUnload.Count; i++)
            {
                await this.UnloadIndexAsync(toUnload[i]);
            }

            if (minIndex > 0)
            {
                await this.UnloadWestCapAsync();
            }

            if (this.eastCapHubIndex >= 0
                && (this.eastCapHubIndex < minIndex || this.eastCapHubIndex > maxIndex))
            {
                await this.UnloadEastCapAsync();
            }
        }

        /// <summary>
        /// Waits until scene loads started by this streamer have registered or discarded.
        /// A run reset has to do this before unloading, or a combat-room preload finishes
        /// afterwards and leaves the previous gate in the world.
        /// </summary>
        public async Task WaitForLoadsIdleAsync()
        {
            while (this.activeLoads > 0)
            {
                await Task.Yield();
            }
        }

        public async Task UnloadAllAsync()
        {
            var indices = new List<int>(this.loadedByIndex.Keys);
            for (var i = 0; i < indices.Count; i++)
            {
                await this.UnloadIndexAsync(indices[i]);
            }

            await this.UnloadAllBranchCandidatesAsync();
            this.suspendedChainIndices.Clear();
            await this.UnloadWestCapAsync();
            await this.UnloadEastCapAsync();
        }

        /// <summary>
        /// Unloads every chain module and Cap except <paramref name="keepModule"/>,
        /// then registers that module at chain index 0 for the next loop.
        /// </summary>
        public async Task ReanchorKeepingModuleAsStartAsync(LevelModule keepModule)
        {
            if (keepModule == null)
            {
                throw new ArgumentNullException(nameof(keepModule));
            }

            await this.UnloadWestCapAsync();
            await this.UnloadEastCapAsync();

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

            keepModule.ClearLinks();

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

        /// <summary>
        /// Shifts every loaded module root and the player by the same delta so Hub sits near world origin.
        /// Relative player–world pose is unchanged (floating-origin hygiene, not a gameplay warp).
        /// </summary>
        public void RecenterHubToOrigin(LevelModule hub, Transform playerRoot)
        {
            if (hub == null)
            {
                return;
            }

            var delta = -hub.transform.position;
            if (delta.sqrMagnitude < 1e-8f)
            {
                return;
            }

            this.ApplyWorldDelta(delta, playerRoot);
            Debug.Log($"[ModuleStreamer] Recentered Hub to origin (delta={delta}).");
        }

        /// <summary>Test / tooling: apply a world delta to all streamed modules and optional player.</summary>
        public void ApplyWorldDelta(Vector3 delta, Transform playerRoot)
        {
            foreach (var pair in this.loadedByIndex)
            {
                var module = pair.Value.Module;
                if (module != null)
                {
                    LevelModuleAlign.TranslateModule(module.transform, delta, resetMotorVelocity: false);
                }
            }

            if (this.westCap.HasValue && this.westCap.Value.Module != null)
            {
                LevelModuleAlign.TranslateModule(this.westCap.Value.Module.transform, delta, resetMotorVelocity: false);
            }

            if (this.eastCap.HasValue && this.eastCap.Value.Module != null)
            {
                LevelModuleAlign.TranslateModule(this.eastCap.Value.Module.transform, delta, resetMotorVelocity: false);
            }

            var playerDelta = Vector3.zero;
            if (playerRoot != null)
            {
                var before = playerRoot.position;
                var motor = playerRoot.GetComponent<KinematicCharacterMotor>()
                            ?? playerRoot.GetComponentInChildren<KinematicCharacterMotor>(true);
                if (motor != null && motor.Transform != null)
                {
                    motor.SetPosition(motor.TransientPosition + delta, bypassInterpolation: true);
                }
                else
                {
                    playerRoot.position += delta;
                    if (motor != null)
                    {
                        motor.InitialTickPosition = playerRoot.position;
                    }
                }

                playerDelta = playerRoot.position - before;
            }

            Physics.SyncTransforms();

            if (playerRoot != null && playerDelta.sqrMagnitude > 1e-8f)
            {
                WarpCinemachine(playerRoot, playerDelta);
            }
        }

        private static void WarpCinemachine(Transform playerRoot, Vector3 delta)
        {
            // Shift tracked virtual cameras' internal damping/composer state by the same
            // floating-origin delta so framing stays seamless instead of catching up across the void.
            CinemachineCore.OnTargetObjectWarped(playerRoot, delta);
            var children = playerRoot.GetComponentsInChildren<Transform>(true);
            for (var i = 0; i < children.Length; i++)
            {
                if (children[i] != null && children[i] != playerRoot)
                {
                    CinemachineCore.OnTargetObjectWarped(children[i], delta);
                }
            }

            // Shift unpacked output cameras immediately so the current frame never renders
            // at pre-shift coordinates before CinemachineBrain runs its next update.
            var brains = UnityEngine.Object.FindObjectsByType<CinemachineBrain>(FindObjectsSortMode.None);
            for (var i = 0; i < brains.Length; i++)
            {
                var brain = brains[i];
                if (brain != null && !brain.transform.IsChildOf(playerRoot))
                {
                    brain.transform.position += delta;
                }
            }
        }

        /// <summary>
        /// Collects module roots currently tracked (chain + caps) for tests.
        /// </summary>
        public void CopyLoadedModules(List<LevelModule> into)
        {
            if (into == null)
            {
                return;
            }

            into.Clear();
            foreach (var pair in this.loadedByIndex)
            {
                if (pair.Value.Module != null)
                {
                    into.Add(pair.Value.Module);
                }
            }

            if (this.HasWestCap)
            {
                into.Add(this.westCap.Value.Module);
            }

            if (this.HasEastCap)
            {
                into.Add(this.eastCap.Value.Module);
            }
        }

        private void ConfigureCap(LevelModule cap, bool blockFarEastCoupler)
        {
            if (cap == null)
            {
                return;
            }

            var gate = cap.GetComponent<Gate>() ?? cap.GetComponentInChildren<Gate>(true);
            if (gate != null)
            {
                gate.ResolveDoors();
                gate.MarkAsCap();
                if (gate.ThroatTrigger != null)
                {
                    var throatCollider = gate.ThroatTrigger.GetComponent<Collider>();
                    if (throatCollider != null)
                    {
                        throatCollider.enabled = false;
                    }
                }

                if (!blockFarEastCoupler)
                {
                    gate.EastLockable?.Lock(animate: false);
                }
                else
                {
                    gate.WestLockable?.Lock(animate: false);
                }
            }

            if (!blockFarEastCoupler || cap.NextCoupler == null)
            {
                return;
            }

            var blocker = cap.NextCoupler.GetComponent<Collider>();
            if (blocker == null)
            {
                var box = cap.NextCoupler.gameObject.AddComponent<BoxCollider>();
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

        private async Task UnloadWestCapAsync()
        {
            if (!this.westCap.HasValue)
            {
                return;
            }

            var chunk = this.westCap.Value;
            this.westCap = null;
            await this.UnloadChunkAsync(chunk, "west Cap");
        }

        private async Task UnloadIndexAsync(int chainIndex)
        {
            if (!this.loadedByIndex.TryGetValue(chainIndex, out var chunk))
            {
                return;
            }

            this.loadedByIndex.Remove(chainIndex);
            await this.UnloadChunkAsync(chunk, $"index {chainIndex}");
        }

        private async Task UnloadChunkAsync(LoadedChunk chunk, string label)
        {
            chunk.Module?.ClearLinks();

            if (!chunk.Scene.isLoaded)
            {
                return;
            }

            var unload = SceneManager.UnloadSceneAsync(chunk.Scene);
            if (unload != null)
            {
                await AwaitAsyncOperation(unload);
            }

            Debug.Log($"[ModuleStreamer] Unloaded {label} scene='{chunk.Scene.name}'");
        }

        private async Task<LevelModule> LoadAndFindModuleAsync(
            string sceneName,
            string contextLabel,
            Func<bool> acceptLoad,
            Action<LevelModule> onLoaded = null)
        {
            if (string.IsNullOrEmpty(sceneName))
            {
                Debug.LogError($"[ModuleStreamer] Missing scene name for {contextLabel}.");
                return null;
            }

            if (!UnityEngine.Application.CanStreamedLevelBeLoaded(sceneName))
            {
                Debug.LogError(
                    $"[ModuleStreamer] Scene '{sceneName}' is not in the build settings ({contextLabel}).");
                return null;
            }

            this.activeLoads++;
            try
            {
                var handlesBefore = CaptureSceneHandles();
                var loadOperation = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Additive);
                if (loadOperation == null)
                {
                    Debug.LogError($"[ModuleStreamer] Failed to start load for '{sceneName}' ({contextLabel}).");
                    return null;
                }

                if (!loadOperation.isDone)
                {
                    await AwaitAsyncOperation(loadOperation);
                }

                if (!TryFindNewlyLoadedScene(sceneName, handlesBefore, out var scene))
                {
                    Debug.LogError(
                        $"[ModuleStreamer] Could not resolve scene handle for '{sceneName}' after load ({contextLabel}).");
                    return null;
                }

                if (acceptLoad != null && !acceptLoad())
                {
                    Debug.Log(
                        $"[ModuleStreamer] Discarding stale load of '{sceneName}' ({contextLabel}).");
                    await AwaitAsyncOperation(SceneManager.UnloadSceneAsync(scene));
                    return null;
                }

                var module = FindLevelModuleInScene(scene);
                if (module == null)
                {
                    Debug.LogError($"[ModuleStreamer] No LevelModule in scene '{scene.name}' ({contextLabel}).");
                    return null;
                }

                onLoaded?.Invoke(module);
                return module;
            }
            finally
            {
                this.activeLoads--;
            }
        }

        private static ulong[] CaptureSceneHandles()
        {
            var handles = new ulong[SceneManager.sceneCount];
            for (var i = 0; i < handles.Length; i++)
            {
                handles[i] = SceneManager.GetSceneAt(i).handle.GetRawData();
            }

            return handles;
        }

        private static bool TryFindNewlyLoadedScene(string sceneName, ulong[] handlesBefore, out Scene scene)
        {
            scene = default;
            var found = false;
            for (var i = 0; i < SceneManager.sceneCount; i++)
            {
                var candidate = SceneManager.GetSceneAt(i);
                if (!SceneLoadIdentity.BelongsToThisLoad(
                        candidate.handle.GetRawData(),
                        candidate.name,
                        candidate.isLoaded,
                        sceneName,
                        handlesBefore))
                {
                    continue;
                }

                scene = candidate;
                found = true;
            }

            return found;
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
            if (operation == null || operation.isDone)
            {
                return Task.CompletedTask;
            }

            var tcs = new TaskCompletionSource<bool>();
            operation.completed += _ => tcs.TrySetResult(true);
            return tcs.Task;
        }
    }
}
