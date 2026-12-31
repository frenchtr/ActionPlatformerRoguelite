using System.Threading.Tasks;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.Gold;

namespace TravisRFrench.ActionPlatformerRoguelite.Application.Runs
{
    /// <summary>
    /// Runs module interface. Begin, end, and abandon a Run; query and spend Gold;
    /// ChooseBranch; hide streamer and navigator. Runs asks each module to ResetForNewRun.
    /// </summary>
    public interface IRuns : IRunLifecycle
    {
        int CurrentChainIndex { get; }

        IGoldWallet GoldWallet { get; }

        IGoldBalanceSource GoldBalance { get; }

        ICrossroadsBranch Crossroads { get; }

        /// <summary>
        /// Asks each module to reset, then Homes applies Loadout and Home Upgrades.
        /// </summary>
        void ResetForNewRun();

        Task RewireSeamAsync();
    }
}
