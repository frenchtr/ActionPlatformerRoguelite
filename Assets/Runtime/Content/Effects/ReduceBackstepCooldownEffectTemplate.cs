using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;

namespace TravisRFrench.ActionPlatformerRoguelite.Content.Effects
{
    [CreateAssetMenu(
        fileName = "ReduceBackstepCooldownEffect",
        menuName = "Action Platformer/Effects/Reduce Backstep Cooldown")]
    public sealed class ReduceBackstepCooldownEffectTemplate : ContentEffectTemplate
    {
        [SerializeField]
        private float amount = 0.05f;

        public float Amount => this.amount;

        public override IEffect Create(EffectPayload payload)
        {
            return new ReduceBackstepCooldownEffect(payload, this.amount);
        }
    }
}
