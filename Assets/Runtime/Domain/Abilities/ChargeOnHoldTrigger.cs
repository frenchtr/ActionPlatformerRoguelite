using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities
{
    /// <summary>
    /// Stub: hold to charge, release to fire. Writes charge level into the ability context via Ability when wired.
    /// </summary>
    public sealed class ChargeOnHoldTrigger : AbilityTrigger
    {
        [SerializeField]
        private float maxChargeSeconds = 1f;

        private bool holding;
        private float elapsed;

        public float ChargeLevel { get; private set; }

        /// <summary>
        /// While false, a held charge keeps its level. The bow sets this from the fire button.
        /// </summary>
        public bool ChargeAdvances { get; set; } = true;

        public float MaxChargeSeconds => this.maxChargeSeconds;

        public bool IsHolding => this.holding;

        public void SetMaxChargeSeconds(float seconds)
        {
            this.maxChargeSeconds = Mathf.Max(0f, seconds);
            if (!this.holding)
            {
                return;
            }

            this.ChargeLevel = this.maxChargeSeconds <= 0f
                ? 1f
                : Mathf.Clamp01(this.elapsed / this.maxChargeSeconds);
        }

        public override void Pull()
        {
            this.holding = true;
            this.elapsed = 0f;
            this.ChargeLevel = 0f;
        }

        /// <summary>Drops the draw without firing.</summary>
        public void Cancel()
        {
            this.holding = false;
            this.elapsed = 0f;
            this.ChargeLevel = 0f;
        }

        public override void Release()
        {
            if (!this.holding)
            {
                return;
            }

            this.holding = false;
            this.ChargeLevel = this.maxChargeSeconds <= 0f
                ? 1f
                : Mathf.Clamp01(this.elapsed / this.maxChargeSeconds);
            this.RaiseTriggered();
        }

        public override void Tick(float deltaTime)
        {
            if (!this.holding || !this.ChargeAdvances)
            {
                return;
            }

            this.elapsed += Mathf.Max(0f, deltaTime);
            this.ChargeLevel = this.maxChargeSeconds <= 0f
                ? 1f
                : Mathf.Clamp01(this.elapsed / this.maxChargeSeconds);
        }
    }
}
