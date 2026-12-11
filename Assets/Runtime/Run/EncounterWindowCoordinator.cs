using System;
using System.Threading.Tasks;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Run
{
    /// <summary>
    /// Keeps the loaded additive module window and Hub caps aligned with the navigator cursor.
    /// Owns <see cref="ModuleStreamer"/> lifecycle for prepare / preload / death clear.
    /// </summary>
    public sealed class EncounterWindowCoordinator
    {
        private readonly EncounterChainNavigator navigator;

        private ModuleStreamer streamer;
        private Task prepareTask;
        private int streamingEpoch;

        public EncounterWindowCoordinator(EncounterChainNavigator navigator)
        {
            this.navigator = navigator ?? throw new ArgumentNullException(nameof(navigator));
        }

        public EncounterChainDefinition EncounterChainDefinition { get; set; }

        public int KeepBehind { get; set; } = 1;

        public int PreloadAhead { get; set; } = 2;

        /// <summary>
        /// While the cursor is still behind this index, the preload window extends
        /// through it. Used after an endless splice so the first new room's east
        /// gate is loaded before the player can walk into that room.
        /// </summary>
        public int HoldPreloadThroughIndex { get; set; } = -1;

        public bool PreloadHubWestGate { get; set; } = true;

        public bool PreloadTrailingHubEastGate { get; set; } = true;

        /// <summary>
        /// When set, the post-boss Gate and trailing Hub are not force-loaded.
        /// Endless segments stream through the normal preload window instead.
        /// </summary>
        public bool SuppressTrailingHubPreload { get; set; }

        public string HubWestGateSceneName { get; set; } = "Gate";

        public ModuleStreamer Streamer => this.streamer;

        /// <summary>
        /// Bumped when a run reset discards in-flight loads. Callers captured the previous value
        /// must stop before they unwire or unload the chain that replaced them.
        /// </summary>
        public int StreamingEpoch => this.streamingEpoch;

        public void InvalidateStreaming()
        {
            this.streamingEpoch++;
            this.prepareTask = null;
        }

        public bool IsStreamingCurrent(int capturedEpoch)
        {
            return capturedEpoch == this.streamingEpoch;
        }

        public Task EnsurePreparedAsync()
        {
            if (this.prepareTask != null)
            {
                return this.prepareTask;
            }

            this.prepareTask = this.PrepareChainAndPreloadAsync();
            return this.prepareTask;
        }

        public void ClearStreamer()
        {
            this.streamer = null;
            this.prepareTask = null;
        }

        public void MarkPrepared()
        {
            this.prepareTask = Task.CompletedTask;
        }

        public async Task PrepareChainAndPreloadAsync()
        {
            var epoch = this.streamingEpoch;
            if (this.EncounterChainDefinition == null)
            {
                Debug.LogError("[EncounterWindowCoordinator] EncounterChainDefinition is not assigned.");
                this.prepareTask = null;
                return;
            }

            await RunSceneLoader.EnsureHubLoadedAdditive();
            if (!this.IsStreamingCurrent(epoch))
            {
                return;
            }

            if (this.streamer == null || this.navigator.Chain == null)
            {
                this.navigator.Bind(new EncounterChain(this.EncounterChainDefinition));
                this.streamer = new ModuleStreamer();
                await this.RegisterStartHubIfPresentAsync(epoch);
                if (!this.IsStreamingCurrent(epoch))
                {
                    return;
                }
            }

            await this.EnsureWestCapAsync();
            if (!this.IsStreamingCurrent(epoch))
            {
                return;
            }

            await this.EnsurePreloadWindowAsync();
            if (!this.IsStreamingCurrent(epoch))
            {
                return;
            }

            await this.EnsureTrailingHubEastCapAsync();
            if (!this.IsStreamingCurrent(epoch) || this.streamer == null)
            {
                return;
            }

            Debug.Log(
                $"[EncounterWindowCoordinator] Preload ready at hub index {this.navigator.CurrentChainIndex} " +
                $"(ahead={this.PreloadAhead}, westCap={this.streamer.HasWestCap}, " +
                $"eastCap={this.streamer.HasEastCap}, loaded={this.streamer.LoadedCount}).");
        }

        public async Task EnsureWestCapAsync()
        {
            var epoch = this.streamingEpoch;
            var streamer = this.streamer;
            if (!this.PreloadHubWestGate || streamer == null)
            {
                return;
            }

            var chain = this.navigator.Chain;
            if (chain == null || !this.IsStreamingCurrent(epoch))
            {
                return;
            }

            if (!streamer.TryGet(chain.StartHubIndex, out var hub) || hub == null)
            {
                return;
            }

            var sceneName = string.IsNullOrEmpty(this.HubWestGateSceneName) ? "Gate" : this.HubWestGateSceneName;
            await streamer.EnsureWestCapAsync(sceneName, hub, () => this.IsStreamingCurrent(epoch));
        }

        private int EffectiveKeepAhead(int currentChainIndex)
        {
            var ahead = this.PreloadAhead;
            if (this.HoldPreloadThroughIndex > currentChainIndex)
            {
                var needed = this.HoldPreloadThroughIndex - currentChainIndex;
                if (needed > ahead)
                {
                    ahead = needed;
                }
            }

            // A boss's exit gate has to load with the arena. The normal window can
            // reach the boss one step before that gate, which leaves the east side open.
            var chain = this.navigator?.Chain;
            if (chain == null)
            {
                return ahead;
            }

            var last = chain.Count - 1;
            var windowEnd = Mathf.Min(currentChainIndex + ahead, last);
            for (var i = Mathf.Max(0, currentChainIndex); i <= windowEnd; i++)
            {
                if (chain.GetRoomType(i) != RoomType.Boss
                    || i + 1 > last
                    || chain.GetRoomType(i + 1) != RoomType.Gate)
                {
                    continue;
                }

                var needed = i + 1 - currentChainIndex;
                if (needed <= ahead)
                {
                    continue;
                }

                ahead = needed;
                windowEnd = Mathf.Min(currentChainIndex + ahead, last);
            }

            return ahead;
        }

        public async Task EnsurePreloadWindowAsync()
        {
            var epoch = this.streamingEpoch;
            var streamer = this.streamer;
            var chain = this.navigator.Chain;
            if (streamer == null || chain == null || !this.IsStreamingCurrent(epoch))
            {
                return;
            }

            var currentChainIndex = this.navigator.CurrentChainIndex;
            var keepAhead = this.EffectiveKeepAhead(currentChainIndex);
            var previous = streamer.TryGet(currentChainIndex, out var currentModule)
                ? currentModule
                : null;

            // #region agent log
            try { var _sb = new System.Text.StringBuilder(); for (var _i = 0; _i < chain.Count; _i++) { if (streamer.TryGet(_i, out _)) { if (_sb.Length > 0) _sb.Append(','); _sb.Append(_i); } } System.IO.File.AppendAllText("/opt/cursor/logs/debug.log", "{\"hypothesisId\":\"H1\",\"location\":\"RunController.EnsurePreloadWindowAsync:entry\",\"message\":\"preload start\",\"data\":{\"currentIndex\":" + currentChainIndex + ",\"preloadAhead\":" + keepAhead + ",\"keepBehind\":" + this.KeepBehind + ",\"windowMax\":" + (currentChainIndex + keepAhead) + ",\"loaded\":\"" + _sb + "\",\"hasGate5\":" + streamer.TryGet(5, out _).ToString().ToLower() + "},\"timestamp\":" + System.DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + "}\n"); } catch { }
            // #endregion

            for (var index = currentChainIndex + 1;
                 index <= currentChainIndex + keepAhead && index < chain.Count;
                 index++)
            {
                if (!this.IsStreamingCurrent(epoch))
                {
                    return;
                }

                // Crossroads suspends the provisional next combat. Do not punch through the hole
                // and snap later modules onto the wrong west neighbor (e.g. Rest onto Crossroads).
                if (streamer.IsChainIndexSuspended(index))
                {
                    break;
                }

                if (streamer.TryGet(index, out _))
                {
                    if (streamer.TryGet(index, out var loaded))
                    {
                        previous = loaded;
                    }

                    continue;
                }

                var sceneName = chain.GetSceneName(index);
                var alignTo = index == currentChainIndex + 1
                    ? previous
                    : streamer.TryGet(index - 1, out var prior)
                        ? prior
                        : previous;

                // Immediate east neighbor must exist before anything further can align correctly.
                if (index > currentChainIndex + 1 && !streamer.TryGet(index - 1, out _))
                {
                    break;
                }

                var loadedModule = await streamer.EnsureLoadedAsync(
                    index,
                    sceneName,
                    alignTo,
                    () => this.IsStreamingCurrent(epoch));
                // #region agent log
                try { System.IO.File.AppendAllText("/opt/cursor/logs/debug.log", "{\"hypothesisId\":\"H2\",\"location\":\"RunController.EnsurePreloadWindowAsync:load\",\"message\":\"load attempt\",\"data\":{\"index\":" + index + ",\"scene\":\"" + sceneName + "\",\"ok\":" + (loadedModule != null).ToString().ToLower() + ",\"pos\":\"" + (loadedModule != null ? loadedModule.transform.position.ToString("F2") : "null") + "\",\"alignToNull\":" + (alignTo == null).ToString().ToLower() + "},\"timestamp\":" + System.DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + "}\n"); } catch { }
                // #endregion
                if (!this.IsStreamingCurrent(epoch))
                {
                    return;
                }

                if (loadedModule != null)
                {
                    previous = loadedModule;
                    continue;
                }

                // Failed load (missing build entry, etc.) — stop so we don't bridge the gap.
                break;
            }

            if (!this.IsStreamingCurrent(epoch))
            {
                return;
            }

            await streamer.UnloadOutsideWindowAsync(currentChainIndex, this.KeepBehind, keepAhead);

            // #region agent log
            try { var _sb2 = new System.Text.StringBuilder(); for (var _i = 0; _i < chain.Count; _i++) { if (streamer.TryGet(_i, out var _m)) { if (_sb2.Length > 0) _sb2.Append(','); _sb2.Append(_i).Append('@').Append(_m.transform.position.x.ToString("F0")); } } var _g5 = streamer.TryGet(5, out var _gm5); System.IO.File.AppendAllText("/opt/cursor/logs/debug.log", "{\"hypothesisId\":\"H3\",\"location\":\"RunController.EnsurePreloadWindowAsync:exit\",\"message\":\"after unload\",\"data\":{\"currentIndex\":" + currentChainIndex + ",\"loaded\":\"" + _sb2 + "\",\"hasGate5\":" + _g5.ToString().ToLower() + ",\"gate5Pos\":\"" + (_g5 && _gm5 != null ? _gm5.transform.position.ToString("F2") : "n/a") + "\"},\"timestamp\":" + System.DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + "}\n"); } catch { }
            // #endregion

            // Start Hub with a real east Gate no longer needs an east Cap.
            if (!this.IsStreamingCurrent(epoch))
            {
                return;
            }

            if (currentChainIndex == chain.StartHubIndex
                && streamer.TryGet(chain.StartHubIndex + 1, out _))
            {
                await streamer.UnloadEastCapAsync();
            }
        }

        public async Task UnloadAfterIndexAsync(int keepThroughIndex)
        {
            if (this.streamer == null)
            {
                return;
            }

            await this.streamer.UnloadEastCapAsync();
            await this.streamer.UnloadIndicesAfterAsync(keepThroughIndex);
        }

        public bool CanReplaceModule(int chainIndex)
        {
            var streamer = this.streamer;
            if (streamer == null)
            {
                return true;
            }

            return streamer.CanReplaceLoaded(chainIndex);
        }

        public Task ReplaceLoadedModuleAsync(int chainIndex, string sceneName)
        {
            var epoch = this.streamingEpoch;
            var streamer = this.streamer;
            if (streamer == null)
            {
                return Task.CompletedTask;
            }

            return streamer.ReplaceLoadedAsync(
                chainIndex,
                sceneName,
                () => this.IsStreamingCurrent(epoch));
        }

        public async Task EnsureTrailingHubAfterBossIfNeededAsync()
        {
            if (this.SuppressTrailingHubPreload)
            {
                return;
            }

            var epoch = this.streamingEpoch;
            var streamer = this.streamer;
            var chain = this.navigator.Chain;
            if (streamer == null || chain == null || !this.IsStreamingCurrent(epoch))
            {
                return;
            }

            var bossIndex = chain.FindFirstIndex(RoomType.Boss);
            if (bossIndex < 0)
            {
                return;
            }

            var trailingHub = chain.TrailingHubIndex;
            if (this.navigator.CurrentChainIndex < bossIndex && !this.navigator.BossEncounterReached)
            {
                return;
            }

            if (!streamer.TryGet(bossIndex, out var previous) || previous == null)
            {
                return;
            }

            for (var index = bossIndex + 1; index <= trailingHub; index++)
            {
                if (!this.IsStreamingCurrent(epoch))
                {
                    return;
                }

                if (streamer.TryGet(index, out var existing) && existing != null)
                {
                    previous = existing;
                    continue;
                }

                var sceneName = chain.GetSceneName(index);
                var loaded = await streamer.EnsureLoadedAsync(
                    index,
                    sceneName,
                    previous,
                    () => this.IsStreamingCurrent(epoch));
                if (!this.IsStreamingCurrent(epoch) || loaded == null)
                {
                    return;
                }

                previous = loaded;
            }
        }

        public async Task EnsureTrailingHubEastCapAsync()
        {
            if (this.SuppressTrailingHubPreload)
            {
                return;
            }

            var epoch = this.streamingEpoch;
            var streamer = this.streamer;
            var chain = this.navigator.Chain;
            if (!this.PreloadTrailingHubEastGate || streamer == null || chain == null)
            {
                return;
            }

            if (!this.IsStreamingCurrent(epoch))
            {
                return;
            }

            // Between-run start Hub seals east via the real chain Gate at index 1.
            if (this.navigator.CurrentChainIndex == chain.StartHubIndex
                && streamer.TryGet(chain.StartHubIndex + 1, out _))
            {
                await streamer.UnloadEastCapAsync();
                return;
            }

            var trailingHubIndex = chain.TrailingHubIndex;
            if (!streamer.TryGet(trailingHubIndex, out var hub) || hub == null)
            {
                return;
            }

            var sceneName = string.IsNullOrEmpty(this.HubWestGateSceneName) ? "Gate" : this.HubWestGateSceneName;
            await streamer.EnsureEastCapAsync(
                sceneName,
                hub,
                trailingHubIndex,
                () => this.IsStreamingCurrent(epoch));
        }

        public Task RegisterStartHubIfPresentAsync()
        {
            return this.RegisterStartHubIfPresentAsync(this.streamingEpoch);
        }

        public async Task RegisterStartHubIfPresentAsync(int capturedEpoch)
        {
            var streamer = this.streamer;
            var chain = this.navigator.Chain;
            if (streamer == null || chain == null || !this.IsStreamingCurrent(capturedEpoch))
            {
                return;
            }

            if (TryFindStartHubLevelModule(out var hubModule, out var hubScene))
            {
                streamer.RegisterExisting(chain.StartHubIndex, hubScene, hubModule);
                return;
            }

            var entry = chain.GetSceneName(chain.StartHubIndex);
            await streamer.EnsureLoadedAsync(
                chain.StartHubIndex,
                entry,
                null,
                () => this.IsStreamingCurrent(capturedEpoch));
        }

        public static bool TryFindStartHubLevelModule(out LevelModule module, out Scene scene)
        {
            module = null;
            scene = default;

            for (var i = 0; i < SceneManager.sceneCount; i++)
            {
                var candidateScene = SceneManager.GetSceneAt(i);
                if (!candidateScene.isLoaded || candidateScene.name != RunSceneLoader.HubSceneName)
                {
                    continue;
                }

                var roots = candidateScene.GetRootGameObjects();
                for (var r = 0; r < roots.Length; r++)
                {
                    var root = roots[r];
                    if (root == null)
                    {
                        continue;
                    }

                    var found = root.GetComponent<LevelModule>() ?? root.GetComponentInChildren<LevelModule>(true);
                    if (found != null)
                    {
                        module = found;
                        scene = candidateScene;
                        return true;
                    }
                }
            }

            return false;
        }
    }
}
