namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Effects
{
    public sealed class RemoveStatModifiersEffect : Effect
    {
        private readonly EffectStatTarget statTarget;

        public RemoveStatModifiersEffect(EffectSituation situation, EffectStatTarget statTarget)
            : base(situation)
        {
            this.statTarget = statTarget;
        }

        protected override void InvokeEffect()
        {
            if (this.Situation.Source == null)
            {
                return;
            }

            var stat = EffectStatResolver.ResolveStat(this.Situation.Subject, this.statTarget);
            stat?.RemoveModifiersFromSource(this.Situation.Source);
        }
    }
}
