using TravisRFrench.ActionPlatformerRoguelite.Domain.Stats;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Effects
{
    public sealed class ModifyStatEffect : Effect
    {
        private readonly EffectStatTarget statTarget;
        private readonly ModifierStackingMode mode;
        private readonly float value;
        private readonly IModifierGroup group;

        public ModifyStatEffect(
            EffectPayload payload,
            EffectStatTarget statTarget,
            ModifierStackingMode mode,
            float value,
            IModifierGroup group)
            : base(payload)
        {
            this.statTarget = statTarget;
            this.mode = mode;
            this.value = value;
            this.group = group ?? new PriorityModifierGroup(0);
        }

        public ModifyStatEffect(
            EffectSituation situation,
            EffectStatTarget statTarget,
            ModifierStackingMode mode,
            float value,
            IModifierGroup group)
            : base(situation)
        {
            this.statTarget = statTarget;
            this.mode = mode;
            this.value = value;
            this.group = group ?? new PriorityModifierGroup(0);
        }

        protected override void InvokeEffect()
        {
            var stat = EffectStatResolver.ResolveStat(this.Host, this.statTarget);
            if (stat == null || this.value == 0f)
            {
                return;
            }

            stat.AddModifier(new StatModifier(this.group, this.mode, this.value, this.SourceObject));
        }
    }
}
