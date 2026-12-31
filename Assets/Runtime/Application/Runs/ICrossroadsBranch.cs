using System.Threading.Tasks;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms.Gates;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;

namespace TravisRFrench.ActionPlatformerRoguelite.Application.Runs
{
    /// <summary>
    /// Rooms/Runs Crossroads branch surface. Hides the streamer and navigator.
    /// ChooseBranch rewrites the Sequence for the chosen path.
    /// </summary>
    public interface ICrossroadsBranch
    {
        int CurrentChainIndex { get; }

        int ChainCount { get; }

        bool TryGetChainEntry(int index, out EncounterChainEntry entry);

        bool TryFindIndex(LevelModule module, out int chainIndex);

        void SuspendChainIndex(int chainIndex);

        void ClearChainIndexSuspend(int chainIndex);

        Task UnloadChainIndexIfLoadedAsync(int chainIndex);

        bool TryGetModule(int chainIndex, out LevelModule module);

        bool TryGetGate(int chainIndex, out Gate gate);

        Task<LevelModule> EnsureLoadedAsync(int chainIndex, string sceneName, LevelModule alignToPrevious);

        void PickDestinations(
            out RoomType first,
            out RoomType second,
            out string firstScene,
            out string secondScene);

        Task<LevelModule> LoadBranchCandidateAsync(string candidateId, string sceneName);

        bool TryGetBranchCandidate(string candidateId, out LevelModule module);

        void SnapBranchCandidateToPortalEast(string candidateId, LevelModule portalGate);

        /// <summary>
        /// Rewrites the Sequence slot for the chosen Crossroads path.
        /// </summary>
        bool ChooseBranch(int nextCombatIndex, string sceneName, RoomType roomType);

        Task<LevelModule> PromoteBranchCandidateAsync(
            string winningCandidateId,
            int chainIndex,
            LevelModule portalGate);

        Task RewireSeamAsync();
    }
}
