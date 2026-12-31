using System.Collections.Generic;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI
{
    /// <summary>
    /// Pure helper that picks and deflects the best in-window parryable attack.
    /// Kept allocation-light and physics-free for EditMode coverage.
    /// </summary>
    public static class ParryAttempt
    {
        /// <summary>
        /// Attempts to deflect the nearest in-window attack within <paramref name="maxRange"/>,
        /// preferring targets the player is facing.
        /// </summary>
        public static bool TryDeflectNearest(
            Vector3 playerPosition,
            int facingSign,
            float maxRange,
            IReadOnlyList<IParryableAttack> candidates,
            Component parrier,
            out IParryableAttack deflected)
        {
            deflected = null;
            if (candidates == null || candidates.Count == 0 || maxRange <= 0f)
            {
                return false;
            }

            var facing = facingSign < 0 ? -1f : 1f;
            var maxRangeSq = maxRange * maxRange;
            IParryableAttack best = null;
            var bestScore = float.PositiveInfinity;

            for (var i = 0; i < candidates.Count; i++)
            {
                var candidate = candidates[i];
                if (candidate == null)
                {
                    continue;
                }

                if (candidate is UnityEngine.Object unityCandidate && unityCandidate == null)
                {
                    continue;
                }

                if (!candidate.IsParryWindowOpen)
                {
                    continue;
                }

                var delta = candidate.WorldPosition - playerPosition;
                var distSq = delta.sqrMagnitude;
                if (distSq > maxRangeSq)
                {
                    continue;
                }

                // Prefer targets in facing half-plane; still allow behind if nothing else.
                var alongFacing = delta.x * facing;
                var facingPenalty = alongFacing >= 0f ? 0f : 1000f;
                var score = distSq + facingPenalty;
                if (score >= bestScore)
                {
                    continue;
                }

                bestScore = score;
                best = candidate;
            }

            if (best == null || !best.TryDeflect(parrier))
            {
                return false;
            }

            deflected = best;
            return true;
        }
    }
}
