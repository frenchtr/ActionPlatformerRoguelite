using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Effects
{
    [CreateAssetMenu(
        fileName = "RegisterSustainOnKillEffect",
        menuName = "Action Platformer/Effects/Register Sustain On Kill")]
    public sealed class RegisterSustainOnKillEffectTemplate : EffectTemplate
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