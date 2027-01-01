namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Effects
{
    public sealed class AddBoonMagnitudeEffect : Effect
    {
        public AddBoonMagnitudeEffect(EffectPayload payload, string key, float amount)
            : base(payload)
        {
        }

        protected override void InvokeEffect()
        {
        }
    }
}
