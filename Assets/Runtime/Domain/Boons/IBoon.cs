using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.StartingWeapons;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Boons
{
    public interface IBoon : IEffectSource
    {
        string Id { get; }

        string DisplayName { get; }

        string Description { get; }

        Sprite Icon { get; }

        BoonKind Kind { get; }

        /// <summary>
        /// Build directions this boon belongs to. Empty means it is not part of a named direction.
        /// </summary>
        IReadOnlyList<BuildTag> Tags { get; }

        /// <summary>
        /// Frame and ceiling. Defaults to Common when a boon has not authored one.
        /// </summary>
        BoonRarity Rarity => BoonRarity.Common;

        /// <summary>
        /// Takes allowed this run. Zero means the boon stacks without a cap.
        /// </summary>
        int RankCap => 0;

        /// <summary>
        /// True when taking this Boon changes a fight rule. A number-only bump returns false.
        /// Featured deals only fight-rule Boons.
        /// </summary>
        bool ChangesFightRule => true;

        BoonRankMode RankMode => BoonRankMode.Additive;

        IReadOnlyList<float> RankValues => System.Array.Empty<float>();

        string DescribeRank(int rank) => this.Description ?? string.Empty;

        bool CanApply(IRunHost host);

        void Apply(IRunHost host);
    }
}
