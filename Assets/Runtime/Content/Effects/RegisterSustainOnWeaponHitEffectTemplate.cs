using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;

namespace TravisRFrench.ActionPlatformerRoguelite.Content.Effects
{
    [CreateAssetMenu(
        fileName = "RegisterSustainOnWeaponHitEffect",
        menuName = "Action Platformer/Effects/Register Sustain On Weapon Hit")]
    public sealed class RegisterSustainOnWeaponHitEffectTemplate : ContentEffectTemplate
    {
        [SerializeField]
        private float healthAmount;

        [SerializeField]
        private float manaAmount;

        public float HealthAmount => this.healthAmount;

        public float ManaAmount => this.manaAmount;

        public override IEffect Create(EffectContext context)
        {
            return new RegisterSustainOnWeaponHitEffect(context, this.healthAmount, this.manaAmount);
        }
    }
}