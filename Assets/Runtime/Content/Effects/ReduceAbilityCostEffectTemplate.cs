using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;

namespace TravisRFrench.ActionPlatformerRoguelite.Content.Effects
{
    [CreateAssetMenu(
        fileName = "ReduceAbilityCostEffect",
        menuName = "Action Platformer/Effects/Reduce Ability Cost")]
    public sealed class ReduceAbilityCostEffectTemplate : ContentEffectTemplate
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
