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
            if (boon is not Domain.Boons.IBoonTemplate)
            {
                return false;
            }

            view = CardTooltipBuilder.ForBoon(boon, rank, CardTextContext.FromHost(null, rank));
            return view != null;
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
            var context = CardTextContext.FromHost(host, choice != null ? choice.OfferRank : 1);
            if (stats != null)
            {
                context.Stats = stats;
            }

            return CardTooltipBuilder.ForChoice(choice, context);
        }

        public static string Breakdown(OfferingChoice choice, IRunHost host)
        {
            var context = CardTextContext.FromHost(host, choice != null ? choice.OfferRank : 1);
            if (choice != null && choice.IsBoon)
            {
                return CardTooltipBuilder.Breakdown(choice.Boon, choice.OfferRank, context);
            }

            var view = CardTooltipBuilder.ForChoice(choice, context);
            return view.DisplayName + "\n" + view.Description;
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
