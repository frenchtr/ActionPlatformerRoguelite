using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Run
{
    /// <summary>
    /// Multiplies recipe weights by a small utility score. It never assigns a room on its own.
    /// </summary>
    public static class RoomOfferUtility
    {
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
            var missingHealth = Mathf.Clamp01(1f - portrait.HealthFraction);
            var missingMana = Mathf.Clamp01(1f - portrait.ManaFraction);

            if (type == RoomType.Rest)
            {
                factor *= 1f
                    + (missingHealth * settings.HealthRestWeight)
                    + (missingMana * settings.ManaRestWeight);
            }

            if (type == RoomType.Shop)
            {
                var gold = Mathf.Max(0, portrait.Gold);
                var half = settings.GoldHalfSaturation;
                factor *= 1f + (gold / (gold + half));
            }

            if (type == RoomType.Horde || type == RoomType.Elite)
            {
                var streak = Mathf.Max(0, portrait.ConsecutiveFights);
                factor *= 1f / (1f + (streak * settings.FightFatiguePerStreak));
                var damp = 1f - (Mathf.Clamp01(portrait.Intensity) * settings.IntensityFightDamp);
                factor *= Mathf.Max(settings.FightIntensityFloor, damp);
            }

            if (type == RoomType.Rest
                || type == RoomType.Shop
                || type == RoomType.Event
                || type == RoomType.Crossroads)
            {
                factor *= 1f + (Mathf.Clamp01(portrait.Intensity) * settings.IntensityValleyBoost);
            }

            if (portrait.HasPenalty && portrait.PenalizedType == type)
            {
                factor *= settings.RepeatPenalty;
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
                var boost = 1f + (intensity * resolved.IntensityValleyBoost);
                weights[crossroads] += intensity * resolved.CrossroadsOfferWeight * boost;
            }
        }
    }
}
