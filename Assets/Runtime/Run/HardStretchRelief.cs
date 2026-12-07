using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Run
{
    /// <summary>
    /// Pure pacing rule: after a combat stretch, missing health raises Rest and Shop weights
    /// together so their recipe ratio stays put.
    /// </summary>
    public static class HardStretchRelief
    {
        public static bool IsCombat(RoomType type)
        {
            return type == RoomType.Horde || type == RoomType.Elite;
        }

        public static bool IsHardStretch(
            int consecutiveCombatRooms,
            float healthFraction,
            HardStretchReliefSettings settings)
        {
            if (consecutiveCombatRooms < settings.CombatRoomsInAStretch)
            {
                return false;
            }

            return healthFraction < 1f;
        }

        /// <summary>
        /// 1 at full health. Otherwise <c>1 + missingFraction * boost</c>.
        /// </summary>
        public static float WeightMultiplier(float healthFraction, HardStretchReliefSettings settings)
        {
            if (healthFraction >= 1f)
            {
                return 1f;
            }

            var missing = Mathf.Clamp01(1f - healthFraction);
            return 1f + (missing * settings.MissingHealthBoost);
        }

        /// <summary>
        /// Multiplies Rest and Shop when <see cref="IsHardStretch"/> is true. Other weights stay.
        /// </summary>
        public static void ApplyWeights(
            float[] weights,
            int consecutiveCombatRooms,
            float healthFraction,
            HardStretchReliefSettings settings)
        {
            if (weights == null || !IsHardStretch(consecutiveCombatRooms, healthFraction, settings))
            {
                return;
            }

            var multiplier = WeightMultiplier(healthFraction, settings);
            Scale(weights, RoomType.Rest, multiplier);
            Scale(weights, RoomType.Shop, multiplier);
        }

        public static int CountConsecutiveCombatEndingAt(IReadOnlyList<RoomType> midRooms, int currentMidIndex)
        {
            if (midRooms == null || currentMidIndex < 0 || currentMidIndex >= midRooms.Count)
            {
                return 0;
            }

            if (!IsCombat(midRooms[currentMidIndex]))
            {
                return 0;
            }

            var count = 0;
            for (var i = currentMidIndex; i >= 0; i--)
            {
                if (!IsCombat(midRooms[i]))
                {
                    break;
                }

                count++;
            }

            return count;
        }

        private static void Scale(float[] weights, RoomType type, float multiplier)
        {
            var index = (int)type;
            if ((uint)index >= (uint)weights.Length)
            {
                return;
            }

            weights[index] = Mathf.Max(0f, weights[index]) * multiplier;
        }
    }
}
