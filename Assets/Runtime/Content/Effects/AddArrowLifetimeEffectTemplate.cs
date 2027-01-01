using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;

namespace TravisRFrench.ActionPlatformerRoguelite.Content.Effects
{
    [CreateAssetMenu(
        fileName = "AddArrowLifetimeEffect",
        menuName = "Action Platformer/Effects/Add Arrow Lifetime")]
    public sealed class AddArrowLifetimeEffectTemplate : ContentEffectTemplate
    {
        [SerializeField]
        private float amount = 0.1f;

        public float Amount => this.amount;

        public override IEffect Create(EffectPayload payload)
        {
            return new AddArrowLifetimeEffect(payload, this.amount);
        }
    }
}
