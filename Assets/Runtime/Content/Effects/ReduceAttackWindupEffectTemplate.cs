using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;

namespace TravisRFrench.ActionPlatformerRoguelite.Content.Effects
{
    [CreateAssetMenu(
        fileName = "ReduceAttackWindupEffect",
        menuName = "Action Platformer/Effects/Reduce Attack Windup")]
    public sealed class ReduceAttackWindupEffectTemplate : ContentEffectTemplate
    {
        [SerializeField]
        private float amount = 0.02f;

        public float Amount => this.amount;

        public override IEffect Create(EffectSituation situation)
        {
            return new ReduceAttackWindupEffect(situation, this.amount);
        }
    }
}
