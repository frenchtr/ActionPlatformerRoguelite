using System;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.MetaProgression;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Relics;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Hub.MetaShop
{
    /// <summary>
    /// Shop rows keep the authored purchase line and add what the unlocked relic does.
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

            var meaning = relic.Description?.Trim() ?? string.Empty;
            if (string.IsNullOrEmpty(meaning))
            {
                return string.Empty;
            }

            var term = relic.DisplayName?.Trim() ?? string.Empty;
            if (string.IsNullOrEmpty(term))
            {
                return meaning;
            }

            return term + ": " + meaning;
        }

        private static bool AlreadyExplains(string body, RelicDefinition relic)
        {
            var meaning = relic.Description?.Trim();
            return !string.IsNullOrEmpty(meaning)
                && body.IndexOf(meaning, StringComparison.OrdinalIgnoreCase) >= 0;
        }
    }
}
