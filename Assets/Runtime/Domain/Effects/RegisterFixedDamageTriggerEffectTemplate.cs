using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Effects
{
    [CreateAssetMenu(
        fileName = "RegisterFixedDamageTriggerEffect",
        menuName = "Action Platformer/Effects/Register Fixed Damage Trigger")]
    public sealed class RegisterFixedDamageTriggerEffectTemplate : EffectTemplate, IFixedDamageCard
    {
        [SerializeField]
        private FixedDamageTrigger trigger;

        [SerializeField]
        private EffectTemplate damageEffect;

        [SerializeField]
        private float radius = 3.5f;

        [SerializeField]
        private float quietSeconds;

        [SerializeField]
        private bool scaleByDeltaTime;

        public FixedDamageTrigger Trigger => this.trigger;

        public EffectTemplate DamageEffect => this.damageEffect;

        public float Radius => this.radius;

        public float QuietSeconds => this.quietSeconds;

        public bool ScaleByDeltaTime => this.scaleByDeltaTime;

        public float Magnitude => this.damageEffect is IFixedDamageCard card ? card.Magnitude : 0f;

        public IDamageType DamageType =>
            this.damageEffect is IFixedDamageCard card ? card.DamageType : null;

        public float CardValue => this.damageEffect is IFixedDamageCard card ? card.CardValue : 0f;

        public override IEffect Create(EffectContext context)
        {
            return new RegisterFixedDamageTriggerEffect(
                context,
                this.trigger,
                this.damageEffect,
                this.radius,
                this.quietSeconds,
                this.scaleByDeltaTime);
        }
    }
}
