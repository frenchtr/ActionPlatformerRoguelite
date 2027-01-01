using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Content.Effects
{
    [CreateAssetMenu(
        fileName = "RegisterManaStrikeHitEffect",
        menuName = "Action Platformer/Effects/Register Mana Strike Hit")]
    public sealed class RegisterManaStrikeHitEffectTemplate : ContentEffectTemplate
    {
        [SerializeField]
        private float baseCost = 4f;

        public float BaseCost => this.baseCost;

        public override IEffect Create(EffectPayload payload)
        {
            return new RegisterManaStrikeHitEffect(payload, this.baseCost);
        }
    }
}
