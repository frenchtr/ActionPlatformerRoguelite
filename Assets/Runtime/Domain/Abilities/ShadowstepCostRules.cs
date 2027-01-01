using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities
{
    /// <summary>
    /// Stage gates for Shadowstep costs. Stage 1 spends a charge and no mana.
    /// Stage 2 spends mana and no charge.
    /// </summary>
    internal static class ShadowstepCostRules
    {
        /// <summary>
        /// True while Shadowstep is on Stage 1, so mana and health stay unspent.
        /// </summary>
        public static bool SkipSpendCost(Component component)
        {
            var stage = FindStage(component);
            return stage != null && !stage.IsStrikeCast;
        }

        /// <summary>
        /// True while Shadowstep is cloaked, so Stage 2 spends no charge.
        /// </summary>
        public static bool SkipChargeCost(Component component)
        {
            var stage = FindStage(component);
            return stage != null && stage.IsStrikeCast;
        }

        private static ShadowstepStageCost FindStage(Component component)
        {
            if (component == null)
            {
                return null;
            }

            return component.GetComponent<ShadowstepStageCost>()
                ?? component.GetComponentInParent<ShadowstepStageCost>()
                ?? component.GetComponentInChildren<ShadowstepStageCost>(true);
        }
    }
}
