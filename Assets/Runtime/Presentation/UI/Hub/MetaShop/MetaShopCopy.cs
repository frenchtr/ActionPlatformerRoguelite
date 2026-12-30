using System;
using TravisRFrench.ActionPlatformerRoguelite.Application.MetaProgression;
using TravisRFrench.ActionPlatformerRoguelite.Content.MetaProgression;
using TravisRFrench.ActionPlatformerRoguelite.Domain.MetaProgression;
using TravisRFrench.ActionPlatformerRoguelite.Application.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Content.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Relics;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Hub.MetaShop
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

            return relic.Description?.Trim() ?? string.Empty;
        }

        private static bool AlreadyExplains(string body, RelicDefinition relic)
        {
            var meaning = relic.Description?.Trim();
            return !string.IsNullOrEmpty(meaning)
                && body.IndexOf(meaning, StringComparison.OrdinalIgnoreCase) >= 0;
        }
    }
}
