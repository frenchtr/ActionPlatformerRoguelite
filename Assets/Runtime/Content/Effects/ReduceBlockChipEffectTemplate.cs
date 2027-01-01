using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;

namespace TravisRFrench.ActionPlatformerRoguelite.Content.Effects
{
    [CreateAssetMenu(
        fileName = "ReduceBlockChipEffect",
        menuName = "Action Platformer/Effects/Reduce Block Chip")]
    public sealed class ReduceBlockChipEffectTemplate : ContentEffectTemplate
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
