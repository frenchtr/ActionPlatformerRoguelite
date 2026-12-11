using System;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.MetaProgression
{
    [Serializable]
    public sealed class MetaProgressData
    {
        public int balance;
        public string[] ownedUpgradeIds = Array.Empty<string>();

        /// <summary>
        /// Catalog id of the signature ability equipped in the Hub. Empty means the signature pulse.
        /// </summary>
        public string equippedSignatureAbilityId;

        public string equippedWeaponId = string.Empty;
    }
}
