using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Effects
{
    /// <summary>
    /// Arms a relic-owned fixed-damage trigger on the player.
    /// </summary>
    public sealed class RegisterFixedDamageTriggerEffect : Effect
    {
        private readonly FixedDamageTrigger trigger;
        private readonly EffectTemplate damageEffect;
        private readonly float radius;
        private readonly float quietSeconds;
        private readonly bool scaleByDeltaTime;

        public RegisterFixedDamageTriggerEffect(
            EffectContext context,
            FixedDamageTrigger trigger,
            EffectTemplate damageEffect,
            float radius,
            float quietSeconds,
            bool scaleByDeltaTime)
            : base(context)
        {
            this.trigger = trigger;
            this.damageEffect = damageEffect;
            this.radius = radius;
            this.quietSeconds = quietSeconds;
            this.scaleByDeltaTime = scaleByDeltaTime;
        }

        protected override void InvokeEffect()
        {
            if (this.damageEffect == null)
            {
                return;
            }

            var relay = this.Host.FixedDamageRelicRelay
                ?? this.Context.Originator?.GetComponent<IFixedDamageRelicRelay>();
            relay?.Register(
                this.trigger,
                this.damageEffect,
                this.radius,
                this.quietSeconds,
                this.scaleByDeltaTime,
                this.Context.Source);
        }
    }
}
