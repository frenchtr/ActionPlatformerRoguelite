using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Weapon
{
    /// <summary>
    /// Authored combat numbers stamped onto a weapon prefab.
    /// The prefab is what equip instantiates. These values are the stamp, not a second runtime profile.
    /// </summary>
    public struct WeaponProfile
    {
        public float WindupDuration;

        public float ActiveDuration;

        public float RecoveryDuration;

        public float Damage;

        public Vector3 HitboxSize;

        public float ForwardOffset;

        public float ImpactShake;

        public float RiposteMultiplier;

        public float ParryRange;

        public float ChipDamageFraction;

        /// <summary>
        /// Quick cut. Windup, active, and recovery together are about a third of a second.
        /// It parries well and blocks poorly.
        /// </summary>
        public static WeaponProfile Shortsword { get; } = new WeaponProfile
        {
            WindupDuration = 0.05f,
            ActiveDuration = 0.10f,
            RecoveryDuration = 0.16f,
            Damage = 14f,
            HitboxSize = new Vector3(1.6f, 1.35f, 1.2f),
            ForwardOffset = 1.15f,
            ImpactShake = 0f,
            RiposteMultiplier = 1.75f,
            ParryRange = 3.8f,
            ChipDamageFraction = 0.7f,
        };

        /// <summary>
        /// Heavy chop. The windup is readable and the recovery is the cost of the hit.
        /// It reaches farther, shakes on impact, and blocks better than it parries.
        /// </summary>
        public static WeaponProfile Cleaver { get; } = new WeaponProfile
        {
            WindupDuration = 0.30f,
            ActiveDuration = 0.16f,
            RecoveryDuration = 0.64f,
            Damage = 36f,
            HitboxSize = new Vector3(3.4f, 2.2f, 1.6f),
            ForwardOffset = 2.4f,
            ImpactShake = 1f,
            RiposteMultiplier = 1.25f,
            ParryRange = 2f,
            ChipDamageFraction = 0.25f,
        };
    }
}
