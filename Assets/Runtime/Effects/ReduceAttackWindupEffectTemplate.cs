using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Effects
{
    [CreateAssetMenu(
        fileName = "ReduceAttackWindupEffect",
        menuName = "Action Platformer/Effects/Reduce Attack Windup")]
    public sealed class ReduceAttackWindupEffectTemplate : EffectTemplate
    {
        [SerializeField]
        private float amount = 0.05f;

        public float Amount => this.amount;

        public override IEffect Create(EffectSituation situation)
        {
            return new ReduceAttackWindupEffect(situation, this.amount);
        }
    }
}
