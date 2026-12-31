using System.Collections.Generic;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Combat.FloatingText
{
    /// <summary>
    /// Side lanes for numbers that share a body. Lane 0 sits on the crown.
    /// Odd lanes step right, even lanes step left, so a horizontal gap survives the rise.
    /// </summary>
    public static class FloatingTextStack
    {
        public static Vector2 Offset(int lane, Vector2 step)
        {
            if (lane <= 0)
            {
                return Vector2.zero;
            }

            var column = (lane + 1) / 2;
            var sign = lane % 2 == 1 ? 1f : -1f;
            return new Vector2(sign * column * step.x, lane * step.y);
        }

        public static int LowestFreeLane(IReadOnlyList<int> occupied)
        {
            var lane = 0;
            while (Contains(occupied, lane))
            {
                lane++;
            }

            return lane;
        }

        private static bool Contains(IReadOnlyList<int> occupied, int lane)
        {
            if (occupied == null)
            {
                return false;
            }

            for (var i = 0; i < occupied.Count; i++)
            {
                if (occupied[i] == lane)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
