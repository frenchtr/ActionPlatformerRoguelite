using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms;
using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs;

using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
namespace TravisRFrench.ActionPlatformerRoguelite.Application.Runs
{
    /// <summary>
    /// Depth curve for a run. t = 0 on the first combat room and t = 1 on the boss.
    /// Health lerps 1 → 1.4 and damage lerps 1 → 1.7. Movement and telegraphs stay put.
    /// </summary>
    public static class RunThreatCurve
    {
        public const float MaxHealthMultiplier = 1.4f;

        public const float MaxDamageMultiplier = 1.7f;

        public static float Progress(int combatOrdinal, int expectedCombatRooms)
        {
            if (expectedCombatRooms <= 0)
            {
                return 0f;
            }

            return Mathf.Clamp01(combatOrdinal / (float)expectedCombatRooms);
        }

        public static float HealthMultiplier(float t)
        {
            return Mathf.Lerp(1f, MaxHealthMultiplier, Mathf.Clamp01(t));
        }

        public static float DamageMultiplier(float t)
        {
            return Mathf.Lerp(1f, MaxDamageMultiplier, Mathf.Clamp01(t));
        }

        /// <summary>
        /// Combat rooms the recipe expects (horde + elite weight over the mid-room count).
        /// Falls back to counting those rooms on <paramref name="chain"/> when the recipe has no weights.
        /// </summary>
        public static int ExpectedCombatRooms(RunRoomSequenceRecipe recipe, RunSequence chain)
        {
            if (recipe != null)
            {
                var pools = recipe.MidRoomPools;
                var combat = 0f;
                var total = 0f;
                if (pools != null)
                {
                    for (var i = 0; i < pools.Length; i++)
                    {
                        var weight = Mathf.Max(0f, pools[i].Weight);
                        if (weight <= 0f)
                        {
                            continue;
                        }

                        total += weight;
                        var type = pools[i].RoomType;
                        if (type == RoomType.Horde || type == RoomType.Elite)
                        {
                            combat += weight;
                        }
                    }
                }

                if (total > 0f)
                {
                    return Mathf.Max(1, Mathf.RoundToInt(recipe.MidRoomCount * (combat / total)));
                }
            }

            return Mathf.Max(1, CountCombatRooms(chain));
        }

        public static int CountCombatRooms(RunSequence chain)
        {
            if (chain == null)
            {
                return 0;
            }

            var count = 0;
            for (var i = 0; i < chain.Count; i++)
            {
                var type = chain.GetRoomType(i);
                if (type == RoomType.Horde || type == RoomType.Elite)
                {
                    count++;
                }
            }

            return count;
        }
    }
}
