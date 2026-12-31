using TravisRFrench.ActionPlatformerRoguelite.Domain.Gold;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Health;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.MetaProgression
{
    /// <summary>
    /// Applies owned meta upgrade effects to a new run (starting gold / max HP).
    /// Persistence and purchase rules stay on <see cref="IMetaProgressionService"/>.
    /// </summary>
    public interface IMetaEffectApplicator
    {
        void ApplyOwnedUpgrades(IGoldWallet gold, global::TravisRFrench.ActionPlatformerRoguelite.Domain.Health.Health health);
    }
}
