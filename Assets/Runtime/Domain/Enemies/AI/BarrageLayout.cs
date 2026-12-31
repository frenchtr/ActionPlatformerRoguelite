using System;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI
{
    /// <summary>
    /// Picks the x positions of a slam barrage: the first zone targets the player while
    /// remaining zones distribute across evenly divided arena slots to preserve dodgeable gaps.
    /// </summary>
    public static class BarrageLayout
    {
        public static float[] Build(float minX, float maxX, int count, float targetX, Func<float> nextRandom)
        {
            count = Mathf.Max(1, count);
            var xs = new float[count];
            xs[0] = Mathf.Clamp(targetX, minX, maxX);

            var others = count - 1;
            if (others == 0)
            {
                return xs;
            }

            var slot = (maxX - minX) / others;
            for (var i = 0; i < others; i++)
            {
                var center = minX + (slot * (i + 0.5f));
                var sample = nextRandom != null ? nextRandom() : 0.5f;
                var jitter = (sample - 0.5f) * slot * 0.6f;
                xs[i + 1] = Mathf.Clamp(center + jitter, minX, maxX);
            }

            return xs;
        }
    }
}
