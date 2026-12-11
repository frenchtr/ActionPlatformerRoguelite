using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Effects
{
    [CreateAssetMenu(
        fileName = "ReduceAbilityCostEffect",
        menuName = "Action Platformer/Effects/Reduce Ability Cost")]
    public sealed class ReduceAbilityCostEffectTemplate : EffectTemplate
    {
        [SerializeField]
        private float amount = 5f;

        public float Amount => this.amount;

        public override IEffect Create(EffectSituation situation)
        {
            return new ReduceAbilityCostEffect(situation, this.amount);
        }
    }
}
