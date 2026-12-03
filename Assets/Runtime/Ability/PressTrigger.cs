namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Ability
{
    /// <summary>Fires immediately on Pull. Release is ignored.</summary>
    public sealed class PressTrigger : AbilityTrigger
    {
        public override void Pull()
        {
            this.RaiseTriggered();
        }

        public override void Release()
        {
        }
    }
}
