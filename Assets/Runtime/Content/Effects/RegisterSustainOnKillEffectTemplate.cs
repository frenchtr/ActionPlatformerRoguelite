using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;

namespace TravisRFrench.ActionPlatformerRoguelite.Content.Effects
{
    [CreateAssetMenu(
        fileName = "RegisterSustainOnKillEffect",
        menuName = "Action Platformer/Effects/Register Sustain On Kill")]
    public sealed class RegisterSustainOnKillEffectTemplate : ContentEffectTemplate
    {
        [SerializeField]
        private float healthAmount;

        [SerializeField]
        private float manaAmount;

        public float HealthAmount => this.healthAmount;

        public float ManaAmount => this.manaAmount;

        public override IEffect Create(EffectContext context)
        {
            return new RegisterSustainOnKillEffect(context, this.healthAmount, this.manaAmount);
        }
    }
}