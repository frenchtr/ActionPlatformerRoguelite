using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Effects
{
    [CreateAssetMenu(
        fileName = "ReduceBlockChipEffect",
        menuName = "Action Platformer/Effects/Reduce Block Chip")]
    public sealed class ReduceBlockChipEffectTemplate : EffectTemplate
    {
        [SerializeField]
        private float amount = 0.1f;

        public float Amount => this.amount;

        public override IEffect Create(EffectSituation situation)
        {
            return new ReduceBlockChipEffect(situation, this.amount);
        }
    }
}
