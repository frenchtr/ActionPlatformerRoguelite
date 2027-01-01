using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;

namespace TravisRFrench.ActionPlatformerRoguelite.Content.Effects
{
    [CreateAssetMenu(
        fileName = "AddTapDamageFractionEffect",
        menuName = "Action Platformer/Effects/Add Tap Damage Fraction")]
    public sealed class AddTapDamageFractionEffectTemplate : ContentEffectTemplate
    {
        [SerializeField]
        private float amount = 0.1f;

        public float Amount => this.amount;

        public override IEffect Create(EffectPayload payload)
        {
            return new AddTapDamageFractionEffect(payload, this.amount);
        }
    }
}
