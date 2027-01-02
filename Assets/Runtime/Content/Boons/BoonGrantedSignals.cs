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
                    Description = ResolveTemplateDescription(presentation, template, rank, host),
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
                Description = ResolveRelicDescription(boon, rank, host),
                Icon = boon != null ? boon.Icon : null,
                Source = source,
                ShowRarity = boon != null,
                Rarity = boon != null ? boon.Rarity : BoonRarity.Common,
                Rank = rank,
                RankCap = boon != null ? boon.RankCap : 0,
            };
        }

        private static string ResolveTemplateDescription(
            BoonPresentation presentation,
            IBoonTemplate template,
            int rank,
            IRunHost host)
        {
            var context = CardTextContext.FromHost(host, rank);
            context.Effects = presentation.Effects;
            context.RankValues = template.RankValues;
            if (template.RankMode == BoonRankMode.Absolute
                && presentation.RankBindings.Count > 0
                && !string.IsNullOrEmpty(presentation.RankDescriptionFormat))
            {
                return CardTextResolver.Resolve(
                    presentation.RankDescriptionFormat,
                    presentation.RankBindings,
                    context);
            }

            if (presentation.Bindings.Count > 0)
            {
                return CardTextResolver.Resolve(presentation.Description, presentation.Bindings, context);
            }

            var authored = presentation.DescribeRank(rank);
            var live = ConditionalBoonCardText.Describe(template as IBoon, rank, host);
            return string.IsNullOrEmpty(live) ? authored : live;
        }

        private static string ResolveRelicDescription(IBoon boon, int rank, IRunHost host)
        {
            if (boon is Relics.RelicDefinition relic
                && (relic.Bindings.Count > 0 || relic.RankBindings.Count > 0))
            {
                var context = CardTextContext.FromHost(host, rank);
                context.Effects = relic.Effects;
                context.RankValues = relic.RankValues;
                if (relic.RankMode == BoonRankMode.Absolute
                    && relic.RankBindings.Count > 0
                    && !string.IsNullOrEmpty(relic.RankDescriptionFormat))
                {
                    return CardTextResolver.Resolve(relic.RankDescriptionFormat, relic.RankBindings, context);
                }

                return CardTextResolver.Resolve(relic.Description, relic.Bindings, context);
            }

            return boon != null ? ConditionalBoonCardText.Describe(boon, rank, host) : string.Empty;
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
