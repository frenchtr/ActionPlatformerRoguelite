using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms;
using UnityEngine;

using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
namespace TravisRFrench.ActionPlatformerRoguelite.Application.Runs
{
    /// <summary>
    /// Latest combat-room threat. Rooms stamp this onto themselves as they unlock
    /// so a preloaded neighbor does not inherit the room the player is still in.
    /// </summary>
    public static class RunThreat
    {
        public static float HealthMultiplier { get; private set; } = 1f;

        public static float DamageMultiplier { get; private set; } = 1f;

        public static void Reset()
        {
            HealthMultiplier = 1f;
            DamageMultiplier = 1f;
        }

        /// <summary>
        /// Updates multipliers for a horde, elite, or boss entry. Shops and rests leave the curve alone.
        /// </summary>
        public static bool TryApplyForEntry(RunSequence chain, int index, int expectedCombatRooms)
        {
            if (chain == null || index < 0 || index >= chain.Count)
            {
                return false;
            }

            var type = chain.GetRoomType(index);
            if (type == RoomType.Boss)
            {
                ApplyProgress(1f);
                return true;
            }

            if (type != RoomType.Horde && type != RoomType.Elite)
            {
                return false;
            }

            var ordinal = 0;
            for (var i = 0; i < index; i++)
            {
                var earlier = chain.GetRoomType(i);
                if (earlier == RoomType.Horde || earlier == RoomType.Elite)
                {
                    ordinal++;
                }
            }

            ApplyProgress(RunThreatCurve.Progress(ordinal, expectedCombatRooms));
            return true;
        }

        public static void ApplyProgress(float t)
        {
            var clamped = Mathf.Clamp01(t);
            HealthMultiplier = RunThreatCurve.HealthMultiplier(clamped);
            DamageMultiplier = RunThreatCurve.DamageMultiplier(clamped);
        }
    }
}
