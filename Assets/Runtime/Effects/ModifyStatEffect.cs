using TravisRFrench.ActionPlatformerRoguelite.Runtime.Stats;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Effects
{
    public sealed class ModifyStatEffect : Effect
    {
        private readonly EffectStatTarget statTarget;
        private readonly ModifierStackingMode mode;
        private readonly float value;
        private readonly IModifierGroup group;

        public ModifyStatEffect(
            EffectStatTarget statTarget,
            ModifierStackingMode mode,
            float value,
            IModifierGroup group)
        {
            this.statTarget = statTarget;
            this.mode = mode;
            this.value = value;
            this.group = group ?? new PriorityModifierGroup(0);
        }

        protected override void ApplyEffect(EffectContext context)
        {
            var stat = EffectStatResolver.ResolveStat(context.Target, this.statTarget);
            if (stat == null || this.value == 0f)
            {
                return;
            }

            var source = context.Condition != null ? (object)context.Condition : context.Source;
            stat.AddModifier(new StatModifier(this.group, this.mode, this.value, source));
        }
    }
}
