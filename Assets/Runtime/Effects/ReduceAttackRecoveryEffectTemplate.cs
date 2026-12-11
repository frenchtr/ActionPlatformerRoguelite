using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Effects
{
    [CreateAssetMenu(
        fileName = "ReduceAttackRecoveryEffect",
        menuName = "Action Platformer/Effects/Reduce Attack Recovery")]
    public sealed class ReduceAttackRecoveryEffectTemplate : EffectTemplate
    {
        [SerializeField]
        private float amount = 0.05f;

        public float Amount => this.amount;

        public override IEffect Create(EffectSituation situation)
        {
            return new ReduceAttackRecoveryEffect(situation, this.amount);
        }
    }
}
