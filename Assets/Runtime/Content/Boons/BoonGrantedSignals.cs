using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;

namespace TravisRFrench.ActionPlatformerRoguelite.Content.Boons
{
    /// <summary>
    /// Builds a grant signal. Template cards take display fields from presentation, not from gameplay.
    /// </summary>
    public static class BoonGrantedSignals
    {
        public static BoonGrantedSignal Create(IBoon boon, IRunHost host, RunChoiceSource source)
        {
            var rank = RankOf(boon, host);
            if (boon is IBoonTemplate template
                && BoonPresentationIndex.TryGet(template, out var presentation))
            {
                return new BoonGrantedSignal
                {
                    Id = template.Id,
                    DisplayName = presentation.DisplayName,
                    Description = LiveDescription(boon, presentation.DescribeRank(rank), rank, host),
                    Icon = presentation.Icon,
                    Source = source,
                    ShowRarity = true,
                    Rarity = template.Rarity,
                    Rank = rank,
                    RankCap = template.RankCap,
                };
            }

            return new BoonGrantedSignal
            {
                Id = BoonIds.Of(boon),
                DisplayName = boon != null ? boon.DisplayName : string.Empty,
                Description = boon != null ? ConditionalBoonCardText.Describe(boon, rank, host) : string.Empty,
                Icon = boon != null ? boon.Icon : null,
                Source = source,
                ShowRarity = boon != null,
                Rarity = boon != null ? boon.Rarity : BoonRarity.Common,
                Rank = rank,
                RankCap = boon != null ? boon.RankCap : 0,
            };
        }

        private static string LiveDescription(IBoon boon, string authored, int rank, IRunHost host)
        {
            var live = ConditionalBoonCardText.Describe(boon, rank, host);
            return string.IsNullOrEmpty(live) ? authored : live;
        }

        private static int RankOf(IBoon boon, IRunHost host)
        {
            if (boon is IBoonTemplate template)
            {
                var rank = BoonTemplateRules.CurrentRank(template, host);
                return rank < 1 ? 1 : rank;
            }

            var stack = host != null ? BoonOfferRules.StackCount(host, boon) : 0;
            return stack < 1 ? 1 : stack;
        }
    }
}
