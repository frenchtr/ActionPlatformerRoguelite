using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.ExperienceBar
{
    /// <summary>
    /// How many pictorial orbs a grant spawns. The grant's XP is still one fill release.
    /// </summary>
    public static class XpOrbLedger
    {
        public const int MaxInFlight = 5;

        public static int SpawnCount(float amount, float required, int inFlight, int maxInFlight = MaxInFlight)
        {
            if (amount <= 0f || maxInFlight <= 0)
            {
                return 0;
            }

            var room = maxInFlight - Mathf.Max(0, inFlight);
            if (room <= 0)
            {
                return 0;
            }

            return Mathf.Min(room, Desired(amount, required));
        }

        public static int Desired(float amount, float required)
        {
            if (amount <= 0f)
            {
                return 0;
            }

            if (required <= 0f)
            {
                return 1;
            }

            var ratio = amount / required;
            if (ratio <= 0.34f)
            {
                return 1;
            }

            if (ratio <= 0.67f)
            {
                return 2;
            }

            if (ratio <= 1f)
            {
                return 3;
            }

            if (ratio <= 2f)
            {
                return 4;
            }

            return 5;
        }

        public static float Scale(float amount, float required)
        {
            if (required <= 0f)
            {
                return 1f;
            }

            var ratio = Mathf.Clamp(amount / required, 0f, 2.5f);
            return Mathf.Lerp(0.75f, 1.6f, Mathf.Clamp01(ratio / 1.5f));
        }
    }
}
