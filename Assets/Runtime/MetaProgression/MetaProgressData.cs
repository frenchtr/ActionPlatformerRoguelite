using System;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.MetaProgression
{
    [Serializable]
    public sealed class MetaProgressData
    {
        public int balance;
        public string[] ownedUpgradeIds = Array.Empty<string>();
        public string equippedWeaponId = string.Empty;
    }
}
