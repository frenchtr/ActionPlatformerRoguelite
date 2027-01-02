using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Effects
{
    [CreateAssetMenu(
        fileName = "SpendHealthEffect",
        menuName = "Action Platformer/Effects/Spend Health")]
    public sealed class SpendHealthEffectTemplate : EffectTemplate, IFixedDamageCard
    {
        [SerializeField]
        private float amount;

        [SerializeField]
        private DamageType damageType;

        public float Amount => this.amount;

        public float Magnitude => this.amount;

        public DamageType DamageTypeAsset => this.damageType;

        IDamageType IFixedDamageCard.DamageType =>
            this.damageType != null ? this.damageType : DamageType.None;

        public float CardValue => DamageTypeLayer.Apply(this.amount, this.damageType);

        public override IEffect Create(EffectPayload payload)
        {
            return new SpendHealthEffect(payload, this.amount);
        }
    }
}
