using System;
using System.Threading.Tasks;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms.Gates;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using RunPacingDebug = TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.RunPacingDebug;

namespace TravisRFrench.ActionPlatformerRoguelite.Application.Runs
{
    /// <summary>
    /// Rooms/Runs Crossroads branch flow. Owns streamer and navigator work so
    /// Presentation never sees those internals.
    /// </summary>
    public sealed class CrossroadsBranchFlow : ICrossroadsBranch
    {
        private readonly Func<ModuleStreamer> getStreamer;
        private readonly Func<EncounterChainNavigator> getNavigator;
        private readonly Func<EncounterChainDefinition> getDefinition;
        private readonly Func<RunRoomSequenceRecipe> getRecipe;
        private readonly Func<Task> rewireSeam;

        public CrossroadsBranchFlow(
            Func<ModuleStreamer> getStreamer,
            Func<EncounterChainNavigator> getNavigator,
            Func<EncounterChainDefinition> getDefinition,
            Func<RunRoomSequenceRecipe> getRecipe,
            Func<Task> rewireSeam)
        {
            this.getStreamer = getStreamer ?? throw new ArgumentNullException(nameof(getStreamer));
            this.getNavigator = getNavigator ?? throw new ArgumentNullException(nameof(getNavigator));
            this.getDefinition = getDefinition ?? throw new ArgumentNullException(nameof(getDefinition));
            this.getRecipe = getRecipe ?? throw new ArgumentNullException(nameof(getRecipe));
            this.rewireSeam = rewireSeam ?? throw new ArgumentNullException(nameof(rewireSeam));
        }

        public int CurrentChainIndex => this.getNavigator()?.CurrentChainIndex ?? 0;

        public int ChainCount => this.getDefinition()?.Count ?? 0;

        public bool TryGetChainEntry(int index, out EncounterChainEntry entry)
        {
            var definition = this.getDefinition();
            if (definition == null || index < 0 || index >= definition.Count)
            {
                entry = default;
                return false;
            }

            entry = definition.GetEntry(index);
            return true;
        }

        public bool TryFindIndex(LevelModule module, out int chainIndex)
        {
            var streamer = this.getStreamer();
            if (streamer == null)
            {
                chainIndex = -1;
                return false;
            }

            return streamer.TryFindIndex(module, out chainIndex);
        }

        public void SuspendChainIndex(int chainIndex)
        {
            this.getStreamer()?.SuspendChainIndex(chainIndex);
        }

        public void ClearChainIndexSuspend(int chainIndex)
        {
            this.getStreamer()?.ClearChainIndexSuspend(chainIndex);
        }

        public Task UnloadChainIndexIfLoadedAsync(int chainIndex)
        {
            var streamer = this.getStreamer();
            return streamer != null
                ? streamer.UnloadChainIndexIfLoadedAsync(chainIndex)
                : Task.CompletedTask;
        }

        public bool TryGetModule(int chainIndex, out LevelModule module)
        {
            var streamer = this.getStreamer();
            if (streamer == null)
            {
                module = null;
                return false;
            }

            return streamer.TryGet(chainIndex, out module);
        }

        public bool TryGetGate(int chainIndex, out Gate gate)
        {
            var streamer = this.getStreamer();
            if (streamer == null)
            {
                gate = null;
                return false;
            }

            return streamer.TryGetGate(chainIndex, out gate);
        }

        public Task<LevelModule> EnsureLoadedAsync(
            int chainIndex,
            string sceneName,
            LevelModule alignToPrevious)
        {
            var streamer = this.getStreamer();
            return streamer != null
                ? streamer.EnsureLoadedAsync(chainIndex, sceneName, alignToPrevious)
                : Task.FromResult<LevelModule>(null);
        }

        public void PickDestinations(
            out RoomType first,
            out RoomType second,
            out string firstScene,
            out string secondScene)
        {
            EncounterChainBuilder.PickCrossroadsDestinations(
                this.getRecipe(),
                null,
                RunPacingDebug.Portrait,
                RunPacingDebug.Settings,
                out first,
                out second,
                out firstScene,
                out secondScene);
        }

        public Task<LevelModule> LoadBranchCandidateAsync(string candidateId, string sceneName)
        {
            var streamer = this.getStreamer();
            return streamer != null
                ? streamer.LoadBranchCandidateAsync(candidateId, sceneName)
                : Task.FromResult<LevelModule>(null);
        }

        public bool TryGetBranchCandidate(string candidateId, out LevelModule module)
        {
            var streamer = this.getStreamer();
            if (streamer == null)
            {
                module = null;
                return false;
            }

            return streamer.TryGetBranchCandidate(candidateId, out module);
        }

        public void SnapBranchCandidateToPortalEast(string candidateId, LevelModule portalGate)
        {
            this.getStreamer()?.SnapBranchCandidateToPortalEast(candidateId, portalGate);
        }

        public bool ChooseBranch(int nextCombatIndex, string sceneName, RoomType roomType)
        {
            return CrossroadsBranchCommand.ChooseBranch(
                this.getDefinition(),
                nextCombatIndex,
                sceneName,
                roomType);
        }

        public Task<LevelModule> PromoteBranchCandidateAsync(
            string winningCandidateId,
            int chainIndex,
            LevelModule portalGate)
        {
            var streamer = this.getStreamer();
            return streamer != null
                ? streamer.PromoteBranchCandidateAsync(winningCandidateId, chainIndex, portalGate)
                : Task.FromResult<LevelModule>(null);
        }

        public Task RewireSeamAsync()
        {
            return this.rewireSeam();
        }
    }
}
