using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Run
{
    /// <summary>
    /// Multiplies recipe weights by a small utility score. It never assigns a room on its own.
    /// </summary>
    public static class RoomOfferUtility
    {
        private const float FullStreakFights = 3f;

        /// <summary>
        /// A vital that is not on the player counts as full.
        /// </summary>
        public static float ResolveVitalFraction(bool present, float fraction)
        {
            return present ? Mathf.Clamp01(fraction) : 1f;
        }

        public static float Multiplier(RoomType type, in RoomPacingPortrait portrait, RoomPacingSettings settings)
        {
            var factor = 1f;
            var resolved = settings.ResolveUnset();
            var intensity = Mathf.Clamp01(portrait.Intensity);
            var tension = Mathf.Clamp01(portrait.Tension);
            var fatigue = Mathf.Clamp01(portrait.Fatigue);
            var missingHealth = Mathf.Clamp01(1f - portrait.HealthFraction);
            var missingMana = Mathf.Clamp01(1f - portrait.ManaFraction);

            if (type == RoomType.Rest)
            {
                factor *= 1f
                    + (missingHealth * resolved.HealthRestWeight)
                    + (missingMana * resolved.ManaRestWeight)
                    + (tension * resolved.RestTensionWeight)
                    + (fatigue * resolved.RestFatigueWeight);
            }

            if (type == RoomType.Shop)
            {
                var gold = Mathf.Max(0, portrait.Gold);
                var half = resolved.GoldHalfSaturation;
                factor *= 1f + (gold / (gold + half));
            }

            if (type == RoomType.Horde)
            {
                var streak = Mathf.Max(0, portrait.ConsecutiveFights);
                factor *= 1f / (1f + (streak * resolved.FightFatiguePerStreak));
                factor *= FightDamp(Mathf.Max(intensity, Mathf.Max(tension, fatigue)), resolved);
            }

            if (type == RoomType.Elite)
            {
                factor *= FightDamp(Mathf.Max(tension, fatigue), resolved);
            }

            if (type == RoomType.Event || type == RoomType.Crossroads)
            {
                var streak = StreakNorm(portrait.ConsecutiveFights);
                var boost = 1f
                    + (intensity * resolved.IntensityValleyBoost)
                    + (streak * resolved.EventStreakWeight);
                factor *= boost * FightDamp(fatigue, resolved);
            }

            if (portrait.HasPenalty && portrait.PenalizedType == type)
            {
                factor *= resolved.RepeatPenalty;
            }

            return Mathf.Max(0f, factor);
        }

        public static void Apply(float[] weights, in RoomPacingPortrait portrait, RoomPacingSettings settings)
        {
            if (weights == null)
            {
                return;
            }

            var resolved = settings.ResolveUnset();
            var types = (RoomType[])System.Enum.GetValues(typeof(RoomType));
            for (var i = 0; i < types.Length; i++)
            {
                var type = types[i];
                var index = (int)type;
                if ((uint)index >= (uint)weights.Length)
                {
                    continue;
                }

                weights[index] = Mathf.Max(0f, weights[index]) * Multiplier(type, portrait, resolved);
            }

            var crossroads = (int)RoomType.Crossroads;
            if ((uint)crossroads < (uint)weights.Length)
            {
                var intensity = Mathf.Clamp01(portrait.Intensity);
                var fatigue = Mathf.Clamp01(portrait.Fatigue);
                var offer = intensity + StreakNorm(portrait.ConsecutiveFights);
                weights[crossroads] += offer * resolved.CrossroadsOfferWeight * FightDamp(fatigue, resolved);
            }
        }

        private static float StreakNorm(int consecutiveFights)
        {
            return Mathf.Clamp01(Mathf.Max(0, consecutiveFights) / FullStreakFights);
        }

        private static float FightDamp(float pressure, RoomPacingSettings settings)
        {
            var damp = 1f - (Mathf.Clamp01(pressure) * settings.IntensityFightDamp);
            return Mathf.Max(settings.FightIntensityFloor, damp);
        }
    }
}
