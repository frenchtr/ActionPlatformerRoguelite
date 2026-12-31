using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons.Evolutions;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons.Relics;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Boons
{
    public static class BoonIds
    {
        public static string Of(IBoon boon)
        {
            if (boon == null)
            {
                return string.Empty;
            }

            if (!string.IsNullOrEmpty(boon.Id))
            {
                return boon.Id;
            }

            if (boon is IRelic relic && !string.IsNullOrEmpty(relic.Id))
            {
                return relic.Id;
            }

            if (boon is IEvolution evolution && !string.IsNullOrEmpty(evolution.Id))
            {
                return evolution.Id;
            }

            if (boon is Object asset && !string.IsNullOrEmpty(asset.name))
            {
                return asset.name;
            }

            return boon.DisplayName ?? string.Empty;
        }
    }
}
