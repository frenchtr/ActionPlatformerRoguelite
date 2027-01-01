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

        public override IEffect Create(EffectSituation situation)
        {
            return new RegisterSustainOnKillEffect(situation, this.healthAmount, this.manaAmount);
        }
    }
}