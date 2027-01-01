namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Effects
{
    public sealed class RemoveStatModifiersEffect : Effect
    {
        private readonly EffectStatTarget statTarget;

        public RemoveStatModifiersEffect(EffectPayload payload, EffectStatTarget statTarget)
            : base(payload)
        {
            this.statTarget = statTarget;
        }

        protected override void InvokeEffect()
        {
            if (this.SourceObject == null)
            {
                return;
            }

            var stat = EffectStatResolver.ResolveStat(this.Host, this.statTarget);
            stat?.RemoveModifiersFromSource(this.SourceObject);
        }
    }
}
