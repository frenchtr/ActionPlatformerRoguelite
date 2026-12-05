namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Effects
{
    public sealed class RemoveStatModifiersEffect : Effect
    {
        private readonly EffectStatTarget statTarget;

        public RemoveStatModifiersEffect(EffectStatTarget statTarget)
        {
            this.statTarget = statTarget;
        }

        protected override void ApplyEffect(EffectContext context)
        {
            if (context.Condition == null)
            {
                return;
            }

            var stat = EffectStatResolver.ResolveStat(context.Target, this.statTarget);
            stat?.RemoveModifiersFromSource(context.Condition);
        }
    }
}
