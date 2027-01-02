using System;
using TravisRFrench.ActionPlatformerRoguelite.Application.Homes;
using TravisRFrench.ActionPlatformerRoguelite.Content.Homes;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Homes;
using TravisRFrench.ActionPlatformerRoguelite.Application.Boons.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Homes.MetaShop
{
    /// <summary>
    /// Shop rows keep the authored purchase line and add the unlocked relic's own description.
    /// </summary>
    public static class MetaShopCopy
    {
        public static string Describe(MetaUpgradeDefinition upgrade)
        {
            if (upgrade == null)
            {
                return string.Empty;
            }

            var body = upgrade.Description?.Trim() ?? string.Empty;
            var explanation = Explain(upgrade.Relic);
            if (string.IsNullOrEmpty(explanation))
            {
                return body;
            }

            if (string.IsNullOrEmpty(body))
            {
                return explanation;
            }

            if (AlreadyExplains(body, upgrade.Relic))
            {
                return body;
            }

            return body + "\n" + explanation;
        }

        private static string Explain(RelicDefinition relic)
        {
            if (relic == null)
            {
                return string.Empty;
            }

            var view = CardTooltipBuilder.ForBoon(relic, 1, CardTextContext.FromHost(null, 1));
            return CardTextResolver.StripRichText(view.Description)?.Trim() ?? string.Empty;
        }

        private static bool AlreadyExplains(string body, RelicDefinition relic)
        {
            var meaning = Explain(relic);
            return !string.IsNullOrEmpty(meaning)
                && body.IndexOf(meaning, StringComparison.OrdinalIgnoreCase) >= 0;
        }
    }
}
