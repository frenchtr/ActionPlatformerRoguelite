using TravisRFrench.ActionPlatformerRoguelite.Runtime.Combat;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.AI.Attacks
{
    /// <summary>
    /// Picks the body X a flank strike commits to: behind the player when the
    /// arena allows it, otherwise a frontal pocket. Pure placement for tests.
    /// </summary>
    public static class FlankStrikePlacement
    {
        public static float ResolveCommitX(
            float targetX,
            int targetFacingSign,
            float strikeDepth,
            bool hasArena,
            float arenaMinX,
            float arenaMaxX,
            out bool committedBehind)
        {
            var depth = Mathf.Max(BackstabDamage.BehindEpsilon + 0.05f, strikeDepth);
            var facing = targetFacingSign < 0 ? -1 : 1;
            var behindX = Clamp(targetX - (facing * depth), hasArena, arenaMinX, arenaMaxX);
            if (BackstabDamage.IsBehind(behindX, targetX, facing))
            {
                committedBehind = true;
                return behindX;
            }

            committedBehind = false;
            return Clamp(targetX + (facing * depth), hasArena, arenaMinX, arenaMaxX);
        }

        private static float Clamp(float x, bool hasArena, float minX, float maxX)
        {
            return hasArena ? Mathf.Clamp(x, minX, maxX) : x;
        }
    }
}
