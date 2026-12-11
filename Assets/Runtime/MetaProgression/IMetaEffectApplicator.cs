using TravisRFrench.ActionPlatformerRoguelite.Runtime.Gold;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.MetaProgression
{
    /// <summary>
    /// Applies owned meta upgrade effects to a new run (starting gold / max HP).
    /// Persistence and purchase rules stay on <see cref="IMetaProgressionService"/>.
    /// </summary>
    public interface IMetaEffectApplicator
    {
        void ApplyOwnedUpgrades(IGoldWallet gold, global::TravisRFrench.ActionPlatformerRoguelite.Runtime.Health.Health health);
    }
}
