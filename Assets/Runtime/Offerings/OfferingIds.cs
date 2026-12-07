using TravisRFrench.ActionPlatformerRoguelite.Runtime.Evolutions;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Relics;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Offerings
{
    public static class OfferingIds
    {
        public static string Of(IOffering offering)
        {
            if (offering == null)
            {
                return string.Empty;
            }

            if (offering is IRelic relic && !string.IsNullOrEmpty(relic.Id))
            {
                return relic.Id;
            }

            if (offering is IEvolution evolution && !string.IsNullOrEmpty(evolution.Id))
            {
                return evolution.Id;
            }

            if (offering is Object asset && !string.IsNullOrEmpty(asset.name))
            {
                return asset.name;
            }

            return offering.DisplayName ?? string.Empty;
        }
    }
}
