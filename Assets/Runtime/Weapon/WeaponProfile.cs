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

        public static WeaponProfile Shortsword { get; } = new WeaponProfile
        {
            WindupDuration = 0.08f,
            ActiveDuration = 0.12f,
            RecoveryDuration = 0.23f,
            Damage = 14f,
            HitboxSize = new Vector3(2f, 1.6f, 1.5f),
            ForwardOffset = 1.3f,
            ImpactShake = 0f,
            RiposteMultiplier = 1.5f,
            ParryRange = 3.6f,
            ChipDamageFraction = 0.65f,
        };

        public static WeaponProfile Cleaver { get; } = new WeaponProfile
        {
            WindupDuration = 0.24f,
            ActiveDuration = 0.2f,
            RecoveryDuration = 0.58f,
            Damage = 36f,
            HitboxSize = new Vector3(3.6f, 2f, 1.5f),
            ForwardOffset = 2.2f,
            ImpactShake = 0.85f,
            RiposteMultiplier = 1.5f,
            ParryRange = 2.4f,
            ChipDamageFraction = 0.3f,
        };
    }
}
