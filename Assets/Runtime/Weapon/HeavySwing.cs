using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Weapon
{
    /// <summary>
    /// Authored heavy swing stamped beside the light swing.
    /// The light components stay the tap. A hold reads this for one cast.
    /// </summary>
    public sealed class HeavySwing : MonoBehaviour
    {
        [SerializeField]
        private float windupDuration;

        [SerializeField]
        private float activeDuration;

        [SerializeField]
        private float recoveryDuration;

        [SerializeField]
        private float damage;

        [SerializeField]
        private Vector3 hitboxSize;

        [SerializeField]
        private float forwardOffset;

        [SerializeField]
        private float impactShake;

        public float WindupDuration => this.windupDuration;

        public float ActiveDuration => this.activeDuration;

        public float RecoveryDuration => this.recoveryDuration;

        public float Damage => this.damage;

        public Vector3 HitboxSize => this.hitboxSize;

        public float ForwardOffset => this.forwardOffset;

        public float ImpactShake => this.impactShake;

        public void Stamp(WeaponProfile profile)
        {
            this.windupDuration = Mathf.Max(0f, profile.HeavyWindupDuration);
            this.activeDuration = Mathf.Max(0f, profile.HeavyActiveDuration);
            this.recoveryDuration = Mathf.Max(0f, profile.HeavyRecoveryDuration);
            this.damage = Mathf.Max(0f, profile.HeavyDamage);
            this.hitboxSize = profile.HeavyHitboxSize;
            this.forwardOffset = Mathf.Max(0f, profile.HeavyForwardOffset);
            this.impactShake = Mathf.Max(0f, profile.HeavyImpactShake);
        }
    }
}
