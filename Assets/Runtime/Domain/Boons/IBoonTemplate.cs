using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.StartingWeapons;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Boons
{
    /// <summary>
    /// Authored boon card rules and effects. Presentation data does not live here.
    /// </summary>
    public interface IBoonTemplate
    {
        string Id { get; }

        BoonKind Kind { get; }

        IReadOnlyList<BuildTag> Tags { get; }

        BoonRarity Rarity { get; }

        /// <summary>
        /// Takes allowed this run. Zero means the boon stacks without a cap.
        /// </summary>
        int RankCap { get; }

        BoonRankMode RankMode { get; }

        IReadOnlyList<float> RankValues { get; }

        IReadOnlyList<EffectTemplate> Effects { get; }

        bool IsUnique { get; }

        int MaxStacks { get; }

        WeaponOfferFilter WeaponFilter { get; }

        /// <summary>
        /// Required owned boon, compared by asset identity. Relics stay on the relic path.
        /// </summary>
        IBoon RequiresBoon { get; }

        VerbLock RequiresVerb { get; }

        IReadOnlyList<string> ExcludedIds { get; }

        OfferingPrerequisite[] Prerequisites { get; }

        bool CanApply(IRunHost host);

        void Apply(IRunHost host);
    }
}
