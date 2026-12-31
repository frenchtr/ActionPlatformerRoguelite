using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities
{
    /// <summary>Stub: each Pull adds charge; fires when threshold is met.</summary>
    public sealed class ChargeOnTapTrigger : AbilityTrigger
    {
        [SerializeField]
        private int tapsRequired = 3;

        private int taps;

        public override void Pull()
        {
            this.taps++;
            if (this.taps < Mathf.Max(1, this.tapsRequired))
            {
                return;
            }

            this.taps = 0;
            this.RaiseTriggered();
        }

        public override void Release()
        {
        }
    }
}
