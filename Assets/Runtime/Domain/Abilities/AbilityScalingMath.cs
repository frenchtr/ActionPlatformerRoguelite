using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities
{
    /// <summary>
    /// Ratio math for Ability damage, derived radius, and scaled counts.
    /// Damage and radius keep decimals. Scaled counts floor, with the base count as the minimum.
    /// </summary>
    public static class AbilityScalingMath
    {
        public static float ResolveDamage(
            float attackPower,
            float abilityPower,
            float attackPowerRatio,
            float abilityPowerRatio,
            float flat)
        {
            var amount = (attackPower * attackPowerRatio) + (abilityPower * abilityPowerRatio) + flat;
            return Mathf.Max(0f, amount);
        }

        public static float ResolveRadius(
            float authoredRadius,
            float abilityRadius,
            float abilityRadiusBase,
            float abilityRadiusRatio,
            float abilityPower,
            float abilityPowerRadiusRatio)
        {
            var fromAbilityRadius = (abilityRadius - abilityRadiusBase) * abilityRadiusRatio;
            var fromAbilityPower = abilityPower * abilityPowerRadiusRatio;
            return Mathf.Max(0f, authoredRadius + fromAbilityRadius + fromAbilityPower);
        }

        public static int ResolveCount(
            int baseCount,
            float abilityPower,
            float abilityPowerCountRatio,
            float flat)
        {
            var floorBase = Mathf.Max(1, baseCount);
            var scaled = floorBase + (abilityPower * abilityPowerCountRatio) + flat;
            var floored = Mathf.FloorToInt(scaled);
            return Mathf.Max(floorBase, floored);
        }
    }
}
