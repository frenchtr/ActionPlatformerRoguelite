using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities
{
    /// <summary>
    /// Semi-auto: while held, raises <see cref="ITrigger.Triggered"/> on an interval (each pulse is a full cast).
    /// Distinct from <see cref="ChannelHoldTrigger"/> + ChannelDelivery.
    /// </summary>
    public sealed class HoldContinuousTrigger : AbilityTrigger
    {
        [SerializeField]
        private float intervalSeconds = 0.25f;

        [SerializeField]
        private bool fireImmediately = true;

        private bool held;
        private float elapsed;

        public override void Pull()
        {
            this.held = true;
            this.elapsed = 0f;
            if (this.fireImmediately)
            {
                this.RaiseTriggered();
            }
        }

        public override void Release()
        {
            if (!this.held)
            {
                return;
            }

            this.held = false;
            this.RaiseStopped();
        }

        public override void Tick(float deltaTime)
        {
            if (!this.held)
            {
                return;
            }

            this.elapsed += Mathf.Max(0f, deltaTime);
            var interval = Mathf.Max(0.01f, this.intervalSeconds);
            while (this.elapsed >= interval)
            {
                this.elapsed -= interval;
                this.RaiseTriggered();
            }
        }
    }
}
