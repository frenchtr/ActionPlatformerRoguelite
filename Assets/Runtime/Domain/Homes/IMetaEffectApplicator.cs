using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.Gold;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Homes
{
    /// <summary>
    /// Applies owned meta upgrade effects to a new run (starting gold / max HP).
    /// Persistence and purchase rules stay on <see cref="IMetaProgressionService"/>.
    /// </summary>
    public interface IMetaEffectApplicator
    {
        void ApplyOwnedUpgrades(IGoldWallet gold, global::TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.Health health);
    }
}
