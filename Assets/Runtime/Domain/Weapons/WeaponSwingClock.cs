using TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Weapons
{
    /// <summary>
        /// Maps a cast onto the swing clock. The hit pose is the impact, and it arrives
        /// as the active window closes. Windup, when present, is time before that window.
        /// Recovery is the follow-through after that hit. The clip plays that tail at authored speed.
    /// </summary>
    public static class WeaponSwingClock
    {
        public static void Copy(
            AbilityState state,
            float phaseRemaining,
            float activeRemaining,
            float activeDuration,
            out float secondsUntilImpact,
            out float followThrough)
        {
            secondsUntilImpact = 0f;
            followThrough = 0f;
            switch (state)
            {
                case AbilityState.Windup:
                    secondsUntilImpact = Mathf.Max(0f, phaseRemaining) + Mathf.Max(0f, activeDuration);
                    break;
                case AbilityState.Firing:
                case AbilityState.Channeling:
                    secondsUntilImpact = Mathf.Max(0f, activeRemaining);
                    break;
                case AbilityState.Recovery:
                    followThrough = Mathf.Max(0f, phaseRemaining);
                    break;
            }
        }
    }
}
