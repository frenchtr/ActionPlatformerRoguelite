using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;

namespace TravisRFrench.ActionPlatformerRoguelite.Content.Effects
{
    [CreateAssetMenu(
        fileName = "AddIncomingDamageReductionEffect",
        menuName = "Action Platformer/Effects/Add Incoming Damage Reduction")]
    public sealed class AddIncomingDamageReductionEffectTemplate : ContentEffectTemplate
    {
        [SerializeField]
        [Range(0f, 1f)]
        private float reductionFraction = 0.1f;

        public float ReductionFraction => this.reductionFraction;

        public override IEffect Create(EffectSituation situation)
        {
            return new AddIncomingDamageReductionEffect(situation, this.reductionFraction);
        }
    }
}