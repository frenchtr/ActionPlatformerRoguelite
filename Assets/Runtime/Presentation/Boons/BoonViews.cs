using TravisRFrench.ActionPlatformerRoguelite.Content.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Boons
{
    /// <summary>
    /// Builds a <see cref="BoonView"/> from authored presentation. Relics still read <see cref="IBoon"/> display fields.
    /// </summary>
    public static class BoonViews
    {
        public static bool TryCreate(IBoon boon, int rank, out BoonView view)
        {
            view = null;
            if (boon is IBoonTemplate template
                && BoonPresentationIndex.TryGet(template, out var presentation))
            {
                view = new BoonView(
                    presentation.Icon,
                    presentation.DisplayName,
                    presentation.DescribeRank(rank < 1 ? 1 : rank),
                    presentation.RankText(rank));
                return true;
            }

            return false;
        }

        public static BoonView ForChoice(OfferingChoice choice)
        {
            return ForChoice(choice, ResolveStats(null));
        }

        public static BoonView ForChoice(OfferingChoice choice, IRunHost host)
        {
            IPlayerStats stats = null;
            host?.TryGet(out stats);
            return ForChoice(choice, stats ?? ResolveStats(host), host);
        }

        public static BoonView ForChoice(OfferingChoice choice, IPlayerStats stats)
        {
            return ForChoice(choice, stats, null);
        }

        public static BoonView ForChoice(OfferingChoice choice, IPlayerStats stats, IRunHost host)
        {
            if (choice == null)
            {
                return new BoonView(null, string.Empty, string.Empty, string.Empty);
            }

            if (choice.IsBoon && TryCreate(choice.Boon, choice.OfferRank, out var view))
            {
                var live = ConditionalBoonCardText.Describe(choice.Boon, choice.OfferRank, stats, host);
                if (!string.IsNullOrEmpty(live) && live != view.Description)
                {
                    return new BoonView(view.Icon, view.DisplayName, live, view.RankText);
                }

                return view;
            }

            var rank = choice.OfferRank < 1 ? 1 : choice.OfferRank;
            var description = choice.IsBoon
                ? ConditionalBoonCardText.Describe(choice.Boon, rank, stats ?? ResolveStats(null), host)
                : choice.Description;
            return new BoonView(
                choice.Icon,
                choice.DisplayName,
                description,
                string.Empty);
        }

        private static IPlayerStats ResolveStats(IRunHost host)
        {
            if (host != null && host.TryGet<IPlayerStats>(out var stats))
            {
                return stats;
            }

            var graph = Object.FindFirstObjectByType<PlayerStatGraphBehaviour>();
            return graph;
        }
    }
}
