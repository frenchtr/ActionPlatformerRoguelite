using System.Collections.Generic;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.Sustain
{
    /// <summary>
    /// On-hit and on-kill sustain stop stacking once the restore per event is large.
    /// </summary>
    public static class SustainCaps
    {
        public const float MaxHealth = 8f;

        public const float MaxMana = 8f;

        public static bool TryFit(IReadOnlyList<SustainRestoreAmounts> entries, ref float health, ref float mana)
        {
            var healthUsed = 0f;
            var manaUsed = 0f;
            if (entries != null)
            {
                for (var i = 0; i < entries.Count; i++)
                {
                    healthUsed += entries[i].Health;
                    manaUsed += entries[i].Mana;
                }
            }

            health = Mathf.Clamp(health, 0f, Mathf.Max(0f, MaxHealth - healthUsed));
            mana = Mathf.Clamp(mana, 0f, Mathf.Max(0f, MaxMana - manaUsed));
            return health != 0f || mana != 0f;
        }
    }
}
