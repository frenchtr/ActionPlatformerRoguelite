using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Effects
{
    [CreateAssetMenu(
        fileName = "AddIncomingDamageReductionEffect",
        menuName = "Action Platformer/Effects/Add Incoming Damage Reduction")]
    public sealed class AddIncomingDamageReductionEffectTemplate : EffectTemplate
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