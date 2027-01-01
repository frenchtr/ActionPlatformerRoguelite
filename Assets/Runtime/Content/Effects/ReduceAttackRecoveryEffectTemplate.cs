using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;

namespace TravisRFrench.ActionPlatformerRoguelite.Content.Effects
{
    [CreateAssetMenu(
        fileName = "ReduceAttackRecoveryEffect",
        menuName = "Action Platformer/Effects/Reduce Attack Recovery")]
    public sealed class ReduceAttackRecoveryEffectTemplate : ContentEffectTemplate
    {
        [SerializeField]
        private float amount = 0.05f;

        public float Amount => this.amount;

        public override IEffect Create(EffectPayload payload)
        {
            return new ReduceAttackRecoveryEffect(payload, this.amount);
        }
    }
}
