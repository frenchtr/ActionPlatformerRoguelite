using System;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Run
{
    /// <summary>
    /// Inspector knobs for leaning the next Horde toward Rest or Shop after a combat stretch.
    /// </summary>
    [Serializable]
    public struct HardStretchReliefSettings
    {
        [Min(1)]
        [Tooltip(
            "Consecutive Horde or Elite rooms, ending at the room that just cleared, " +
            "before missing health can lean the next Horde toward Rest or Shop.")]
        public int combatRoomsInAStretch;

        [Min(0f)]
        [Tooltip(
            "Rest and Shop weights are multiplied by 1 + missing health fraction times this value. " +
            "Full health leaves the recipe weights alone. Rest and Shop keep their recipe ratio.")]
        public float missingHealthBoost;

        public static HardStretchReliefSettings Default => new HardStretchReliefSettings
        {
            combatRoomsInAStretch = 2,
            missingHealthBoost = 6f,
        };

        public int CombatRoomsInAStretch => this.combatRoomsInAStretch < 1 ? 2 : this.combatRoomsInAStretch;

        public float MissingHealthBoost => this.missingHealthBoost < 0f ? 0f : this.missingHealthBoost;

        /// <summary>
        /// A scene that predates this field deserializes as zeros. That is the default policy, not "boost off".
        /// An explicit boost of 0 still keeps a streak length of at least 1.
        /// </summary>
        public HardStretchReliefSettings ResolveUnset()
        {
            if (this.combatRoomsInAStretch == 0 && this.missingHealthBoost == 0f)
            {
                return Default;
            }

            return this;
        }
    }
}
