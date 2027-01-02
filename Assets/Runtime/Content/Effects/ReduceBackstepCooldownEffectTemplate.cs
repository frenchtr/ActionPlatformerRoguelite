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

        public override IEffect Create(EffectContext context)
        {
            return new ReduceBackstepCooldownEffect(context, this.amount);
        }
    }
}
