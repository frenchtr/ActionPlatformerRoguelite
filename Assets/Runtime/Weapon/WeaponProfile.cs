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

        public float HeavyWindupDuration;

        public float HeavyActiveDuration;

        public float HeavyRecoveryDuration;

        public float HeavyDamage;

        public Vector3 HeavyHitboxSize;

        public float HeavyForwardOffset;

        public float HeavyImpactShake;

        /// <summary>
        /// Quick cut. Windup, active, and recovery together are about a third of a second.
        /// It parries well and blocks poorly. A hold is a longer cut with more reach.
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
            HeavyWindupDuration = 0.16f,
            HeavyActiveDuration = 0.14f,
            HeavyRecoveryDuration = 0.34f,
            HeavyDamage = 26f,
            HeavyHitboxSize = new Vector3(2.2f, 1.7f, 1.2f),
            HeavyForwardOffset = 1.55f,
            HeavyImpactShake = 0.65f,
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
            HeavyWindupDuration = 0.42f,
            HeavyActiveDuration = 0.20f,
            HeavyRecoveryDuration = 0.82f,
            HeavyDamage = 52f,
            HeavyHitboxSize = new Vector3(3.8f, 2.4f, 1.6f),
            HeavyForwardOffset = 2.8f,
            HeavyImpactShake = 1.45f,
        };

        /// <summary>
        /// Committed overhead. The windup is the longest, the hit is the hardest,
        /// and the reach is a line in front of the body. It parries poorly.
        /// </summary>
        public static WeaponProfile Greatsword { get; } = new WeaponProfile
        {
            WindupDuration = 0.55f,
            ActiveDuration = 0.22f,
            RecoveryDuration = 0.90f,
            Damage = 58f,
            HitboxSize = new Vector3(4.0f, 2.6f, 1.3f),
            ForwardOffset = 3.2f,
            ImpactShake = 1.75f,
            RiposteMultiplier = 1.1f,
            ParryRange = 1.4f,
            ChipDamageFraction = 0.4f,
            HeavyWindupDuration = 0.72f,
            HeavyActiveDuration = 0.26f,
            HeavyRecoveryDuration = 1.10f,
            HeavyDamage = 78f,
            HeavyHitboxSize = new Vector3(4.4f, 2.8f, 1.4f),
            HeavyForwardOffset = 3.6f,
            HeavyImpactShake = 2.25f,
        };
    }
}
