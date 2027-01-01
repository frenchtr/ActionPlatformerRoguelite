using TravisRFrench.ActionPlatformerRoguelite.Domain.Stats;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Effects
{
    [CreateAssetMenu(
        fileName = "DealDamageEffect",
        menuName = "Action Platformer/Effects/Deal Damage")]
    public sealed class DealDamageEffectTemplate : EffectTemplate
    {
        [SerializeField]
        private float amount;

        [SerializeField]
        private DamageType damageType;

        [SerializeField]
        private Keyword keyword;

        public float Amount => this.amount;

        public DamageType DamageType => this.damageType;

        public Keyword Keyword => this.keyword;

        public override IEffect Create(EffectPayload payload)
        {
            return new DealDamageEffect(payload, this.amount, this.damageType, this.keyword);
        }
    }
}
