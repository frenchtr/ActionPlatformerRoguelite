using TravisRFrench.ActionPlatformerRoguelite.Domain.Stats;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Effects
{
    [CreateAssetMenu(
        fileName = "DealDamageEffect",
        menuName = "Action Platformer/Effects/Deal Damage")]
    public sealed class DealDamageEffectTemplate : EffectTemplate, IFixedDamageCard
    {
        [SerializeField]
        private float amount;

        [SerializeField]
        private DamageType damageType;

        [SerializeField]
        private Keyword keyword;

        public float Amount => this.amount;

        public float Magnitude => this.amount;

        public DamageType DamageType => this.damageType;

        IDamageType IFixedDamageCard.DamageType =>
            this.damageType != null ? this.damageType : DamageType.None;

        public Keyword Keyword => this.keyword;

        public float CardValue => DamageTypeLayer.Apply(this.amount, this.damageType);

        public override IEffect Create(EffectPayload payload)
        {
            return new DealDamageEffect(payload, this.amount, this.damageType, this.keyword);
        }

        /// <summary>
        /// Invokes this Effect with a live amount, used when a trigger scales by time or Backstab.
        /// </summary>
        public IEffect Create(EffectPayload payload, float liveAmount)
        {
            return new DealDamageEffect(payload, liveAmount, this.damageType, this.keyword);
        }
    }
}
