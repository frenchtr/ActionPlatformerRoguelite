using TravisRFrench.ActionPlatformerRoguelite.Content.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.StartingWeapons;
using TravisRFrench.Signals;

namespace TravisRFrench.ActionPlatformerRoguelite.Application.Rewards
{
    /// <summary>
    /// Rewards grant entry. Offerings, Shops, Events, and Dialogs request a grant here.
    /// Rewards asks Boons, Vitals, Gold, Experience, Conditions, and Homes/Keepsakes
    /// to apply their own part.
    /// </summary>
    public interface IRewards
    {
        void BindPool(CompositeOfferingPool pool);

        void ClearPool(CompositeOfferingPool pool);

        /// <summary>
        /// Grants a boon or heal choice. Boons publish <c>BoonGrantedSignal</c> with
        /// <paramref name="source"/>.
        /// </summary>
        bool Grant(
            OfferingChoice choice,
            IRunHost host,
            RunChoiceSource source,
            ISignalBus signalBus = null);

        bool Grant(
            IBoon boon,
            IRunHost host,
            RunChoiceSource source,
            ISignalBus signalBus = null);

        bool Grant(HealOffering heal, IRunHost host);
    }
}
