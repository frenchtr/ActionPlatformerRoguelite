using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.StartingWeapons;
using TravisRFrench.Signals;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Boons
{
    /// <summary>
    /// Applies a boon and publishes <see cref="BoonGrantedSignal"/> the same way a room reward does.
    /// </summary>
    public static class BoonGrant
    {
        public static void Apply(IBoon boon, IRunHost host)
        {
            boon?.Apply(host);
        }

        public static void ApplyAsReward(IBoon boon, IRunHost host, ISignalBus signalBus, RunChoiceSource source)
        {
            if (boon == null || signalBus == null)
            {
                return;
            }

            Apply(boon, host);
            var rank = RankAfterGrant(boon, host);
            signalBus.Publish(new BoonGrantedSignal
            {
                Id = BoonIds.Of(boon),
                DisplayName = boon.DisplayName,
                Description = ConditionalBoonCardText.Describe(boon, rank, host),
                Icon = boon.Icon,
                Source = source,
                ShowRarity = true,
                Rarity = boon.Rarity,
                Rank = rank,
                RankCap = boon.RankCap,
            });
        }

        private static int RankAfterGrant(IBoon boon, IRunHost host)
        {
            if (boon is IBoonTemplate template)
            {
                var templateRank = BoonTemplateRules.CurrentRank(template, host);
                return templateRank < 1 ? 1 : templateRank;
            }

            var rank = host != null ? BoonOfferRules.StackCount(host, boon) : 0;
            return rank < 1 ? 1 : rank;
        }
    }
}
