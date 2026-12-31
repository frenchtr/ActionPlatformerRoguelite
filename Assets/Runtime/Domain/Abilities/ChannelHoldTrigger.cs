namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities
{
    /// <summary>Pull begins a cast/channel (<see cref="ITrigger.Triggered"/>). Release ends it (<see cref="ITrigger.Stopped"/>).</summary>
    public sealed class ChannelHoldTrigger : AbilityTrigger
    {
        private bool held;

        public override void Pull()
        {
            if (this.held)
            {
                return;
            }

            this.held = true;
            this.RaiseTriggered();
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
    }
}
