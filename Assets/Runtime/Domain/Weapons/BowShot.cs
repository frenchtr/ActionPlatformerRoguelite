using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Weapons
{
    /// <summary>
    /// Tunable shot for a charged bow. Full draw uses <see cref="MaxSpeed"/> and full weapon damage.
    /// A tap uses <see cref="MinDamageFraction"/> and <see cref="MinSpeed"/>.
    /// Damage across the draw follows <see cref="DamageByDraw"/>.
    /// </summary>
    public sealed class BowShot : MonoBehaviour
    {
        [SerializeField]
        private float fullDamage = 30f;

        [SerializeField]
        private float minDamageFraction = 0.35f;

        /// <summary>
        /// Damage fraction by draw charge, from 0 to 1. Tune this on the bow.
        /// An empty curve falls back to a line from <see cref="MinDamageFraction"/> to full damage.
        /// </summary>
        [SerializeField]
        private AnimationCurve damageByDraw = AnimationCurve.Linear(0f, 0.35f, 1f, 1f);

        [SerializeField]
        private float minSpeed = 16f;

        [SerializeField]
        private float maxSpeed = 48f;

        /// <summary>
        /// Downward acceleration for a tap. A full draw uses none of it.
        /// </summary>
        [SerializeField]
        private float tapDropAcceleration = 12f;

        [SerializeField]
        private float lifetime = 0.6f;

        [SerializeField]
        private Vector3 hitboxSize = new(0.4f, 0.4f, 0.6f);

        [SerializeField]
        private LayerMask hitMask = ~0;

        [SerializeField]
        private GameObject arrowVisual;

        public float FullDamage
        {
            get => this.fullDamage;
            set => this.fullDamage = Mathf.Max(0f, value);
        }

        public float MinDamageFraction
        {
            get => this.minDamageFraction;
            set => this.minDamageFraction = Mathf.Clamp01(value);
        }

        public AnimationCurve DamageByDraw
        {
            get => this.damageByDraw;
            set => this.damageByDraw = value;
        }

        public float DamageFraction(float charge)
        {
            charge = Mathf.Clamp01(charge);
            if (this.damageByDraw == null || this.damageByDraw.length == 0)
            {
                return Mathf.Lerp(this.minDamageFraction, 1f, charge);
            }

            return Mathf.Max(0f, this.damageByDraw.Evaluate(charge));
        }

        public float MinSpeed
        {
            get => this.minSpeed;
            set => this.minSpeed = Mathf.Max(0f, value);
        }

        public float MaxSpeed
        {
            get => this.maxSpeed;
            set => this.maxSpeed = Mathf.Max(0f, value);
        }

        public float TapDropAcceleration
        {
            get => this.tapDropAcceleration;
            set => this.tapDropAcceleration = Mathf.Max(0f, value);
        }

        public float Lifetime
        {
            get => this.lifetime;
            set => this.lifetime = Mathf.Max(0f, value);
        }

        public Vector3 HitboxSize
        {
            get => this.hitboxSize;
            set => this.hitboxSize = value;
        }

        public LayerMask HitMask
        {
            get => this.hitMask;
            set => this.hitMask = value;
        }

        public GameObject ArrowVisual
        {
            get => this.arrowVisual;
            set => this.arrowVisual = value;
        }

        public void AddHitboxSize(float additive)
        {
            if (additive == 0f)
            {
                return;
            }

            this.hitboxSize.x = Mathf.Max(0f, this.hitboxSize.x + additive);
            this.hitboxSize.y = Mathf.Max(0f, this.hitboxSize.y + additive);
        }

        public const float TapFractionCap = 0.85f;

        public void AddSpeed(float amount)
        {
            if (amount == 0f)
            {
                return;
            }

            this.minSpeed = Mathf.Max(0f, this.minSpeed + amount);
            this.maxSpeed = Mathf.Max(0f, this.maxSpeed + amount);
        }

        public void AddLifetime(float amount)
        {
            if (amount == 0f)
            {
                return;
            }

            this.lifetime = Mathf.Max(0.05f, this.lifetime + amount);
        }

        /// <summary>
        /// Raises the tap-damage fraction and stops short of a free full-damage tap.
        /// </summary>
        public void AddTapFraction(float amount)
        {
            if (amount <= 0f)
            {
                return;
            }

            this.minDamageFraction = Mathf.Min(TapFractionCap, this.minDamageFraction + amount);
        }
    }
}
