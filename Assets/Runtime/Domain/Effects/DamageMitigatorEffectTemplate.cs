using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Effects
{
    [CreateAssetMenu(
        fileName = "DamageMitigatorEffect",
        menuName = "Action Platformer/Effects/Damage Mitigator")]
    public sealed class DamageMitigatorEffectTemplate : EffectTemplate
    {
        [SerializeField]
        private float mitigationPercentage;

        [SerializeField]
        private float mitigationAmount;

        public float MitigationPercentage => this.mitigationPercentage;

        public float MitigationAmount => this.mitigationAmount;

        public override IEffect Create(EffectPayload payload)
        {
            return new DamageMitigatorEffect(
                payload,
                this.mitigationPercentage,
                this.mitigationAmount);
        }
    }
}
