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

        public EncounterWindowCoordinator(EncounterChainNavigator navigator)
        {
            this.navigator = navigator ?? throw new ArgumentNullException(nameof(navigator));
        }

        public EncounterChainDefinition EncounterChainDefinition { get; set; }

        public int KeepBehind { get; set; } = 1;

        public int PreloadAhead { get; set; } = 2;

        public bool PreloadHubWestGate { get; set; } = true;

        public bool PreloadTrailingHubEastGate { get; set; } = true;

        public string HubWestGateSceneName { get; set; } = "Gate";

        public ModuleStreamer Streamer => this.streamer;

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
            if (this.EncounterChainDefinition == null)
            {
                Debug.LogError("[EncounterWindowCoordinator] EncounterChainDefinition is not assigned.");
                this.prepareTask = null;
                return;
            }

            await RunSceneLoader.EnsureHubLoadedAdditive();

            if (this.streamer == null || this.navigator.Chain == null)
            {
                this.navigator.Bind(new EncounterChain(this.EncounterChainDefinition));
                this.streamer = new ModuleStreamer();
                await this.RegisterStartHubIfPresentAsync();
            }

            await this.EnsureWestCapAsync();
            await this.EnsurePreloadWindowAsync();
            await this.EnsureTrailingHubEastCapAsync();
            Debug.Log(
                $"[EncounterWindowCoordinator] Preload ready at hub index {this.navigator.CurrentChainIndex} " +
                $"(ahead={this.PreloadAhead}, westCap={this.streamer.HasWestCap}, " +
                $"eastCap={this.streamer.HasEastCap}, loaded={this.streamer.LoadedCount}).");
        }

        public async Task EnsureWestCapAsync()
        {
            if (!this.PreloadHubWestGate || this.streamer == null)
            {
                return;
            }

            var chain = this.navigator.Chain;
            if (chain == null)
            {
                return;
            }

            if (!this.streamer.TryGet(chain.StartHubIndex, out var hub) || hub == null)
            {
                return;
            }

            var sceneName = string.IsNullOrEmpty(this.HubWestGateSceneName) ? "Gate" : this.HubWestGateSceneName;
            await this.streamer.EnsureWestCapAsync(sceneName, hub);
        }

        public async Task EnsurePreloadWindowAsync()
        {
            var chain = this.navigator.Chain;
            if (this.streamer == null || chain == null)
            {
                return;
            }

            var currentChainIndex = this.navigator.CurrentChainIndex;
            var previous = this.streamer.TryGet(currentChainIndex, out var currentModule)
                ? currentModule
                : null;

            for (var index = currentChainIndex + 1;
                 index <= currentChainIndex + this.PreloadAhead && index < chain.Count;
                 index++)
            {
                // Crossroads suspends the provisional next combat. Do not punch through the hole
                // and snap later modules onto the wrong west neighbor (e.g. Rest onto Crossroads).
                if (this.streamer.IsChainIndexSuspended(index))
                {
                    break;
                }

                if (this.streamer.TryGet(index, out _))
                {
                    if (this.streamer.TryGet(index, out var loaded))
                    {
                        previous = loaded;
                    }

                    continue;
                }

                var sceneName = chain.GetSceneName(index);
                var alignTo = index == currentChainIndex + 1
                    ? previous
                    : this.streamer.TryGet(index - 1, out var prior)
                        ? prior
                        : previous;

                // Immediate east neighbor must exist before anything further can align correctly.
                if (index > currentChainIndex + 1 && !this.streamer.TryGet(index - 1, out _))
                {
                    break;
                }

                var loadedModule = await this.streamer.EnsureLoadedAsync(index, sceneName, alignTo);
                if (loadedModule != null)
                {
                    previous = loadedModule;
                    continue;
                }

                // Failed load (missing build entry, etc.) — stop so we don't bridge the gap.
                break;
            }

            await this.streamer.UnloadOutsideWindowAsync(currentChainIndex, this.KeepBehind, this.PreloadAhead);

            // Start Hub with a real east Gate no longer needs an east Cap.
            if (currentChainIndex == chain.StartHubIndex
                && this.streamer.TryGet(chain.StartHubIndex + 1, out _))
            {
                await this.streamer.UnloadEastCapAsync();
            }
        }

        public async Task EnsureTrailingHubAfterBossIfNeededAsync()
        {
            var chain = this.navigator.Chain;
            if (this.streamer == null || chain == null)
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

            if (!this.streamer.TryGet(bossIndex, out var previous) || previous == null)
            {
                return;
            }

            for (var index = bossIndex + 1; index <= trailingHub; index++)
            {
                if (this.streamer.TryGet(index, out var existing) && existing != null)
                {
                    previous = existing;
                    continue;
                }

                var sceneName = chain.GetSceneName(index);
                var loaded = await this.streamer.EnsureLoadedAsync(index, sceneName, previous);
                if (loaded == null)
                {
                    return;
                }

                previous = loaded;
            }
        }

        public async Task EnsureTrailingHubEastCapAsync()
        {
            var chain = this.navigator.Chain;
            if (!this.PreloadTrailingHubEastGate || this.streamer == null || chain == null)
            {
                return;
            }

            // Between-run start Hub seals east via the real chain Gate at index 1.
            if (this.navigator.CurrentChainIndex == chain.StartHubIndex
                && this.streamer.TryGet(chain.StartHubIndex + 1, out _))
            {
                await this.streamer.UnloadEastCapAsync();
                return;
            }

            var trailingHubIndex = chain.TrailingHubIndex;
            if (!this.streamer.TryGet(trailingHubIndex, out var hub) || hub == null)
            {
                return;
            }

            var sceneName = string.IsNullOrEmpty(this.HubWestGateSceneName) ? "Gate" : this.HubWestGateSceneName;
            await this.streamer.EnsureEastCapAsync(sceneName, hub, trailingHubIndex);
        }

        public async Task RegisterStartHubIfPresentAsync()
        {
            var chain = this.navigator.Chain;
            if (this.streamer == null || chain == null)
            {
                return;
            }

            if (TryFindStartHubLevelModule(out var hubModule, out var hubScene))
            {
                this.streamer.RegisterExisting(chain.StartHubIndex, hubScene, hubModule);
                return;
            }

            var entry = chain.GetSceneName(chain.StartHubIndex);
            await this.streamer.EnsureLoadedAsync(chain.StartHubIndex, entry, null);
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
