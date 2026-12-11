using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Effects
{
    [CreateAssetMenu(
        fileName = "AddTapDamageFractionEffect",
        menuName = "Action Platformer/Effects/Add Tap Damage Fraction")]
    public sealed class AddTapDamageFractionEffectTemplate : EffectTemplate
    {
        [SerializeField]
        private float amount = 0.1f;

        public float Amount => this.amount;

        public override IEffect Create(EffectSituation situation)
        {
            return new AddTapDamageFractionEffect(situation, this.amount);
        }
    }
}
